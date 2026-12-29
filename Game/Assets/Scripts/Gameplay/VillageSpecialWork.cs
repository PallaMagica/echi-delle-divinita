using UnityEngine;
namespace Echi.Gameplay
{
    public sealed class VillageSpecialWork : MonoBehaviour
    {
        private VillageDevelopment development;
        private WorkerMovement movement;
        private Storage storage;
        private WorkerController worker;
        private FieldPlot plot;
        private Vector3Int fieldCell;
        private bool hasFieldCell;
        public Vector2? FieldVisualTarget => plot != null && hasFieldCell && movement != null
            ? (Vector2?)movement.FieldCellCenter(fieldCell) : null;
        // One trip for a standard 3x3 harvest, including the three extra grains from sickles.
        internal const int GrainCapacity = VillageDevelopment.StandardHarvest + 3;
        private int cargo;
        internal int CropCargo { get => cargo; set => cargo = value; }
        internal Vector2 ResumePosition => hallPresence == HallPresence.Outside ? (Vector2)transform.position : hallApproach;

        public bool HasCargo => cargo > 0;
        private ConstructionSite approachedHall;
        private Vector2 hallApproach;
        internal bool InsideHall => hallPresence == HallPresence.Inside;
        private enum HallPresence { Outside, Entering, Inside, Leaving }
        private HallPresence hallPresence;
        private SpriteRenderer villagerRenderer;
        private bool hidVillager;
        public string Activity { get; private set; } = "idle";
        private int Owner => GetInstanceID();
        public void Initialize(VillageDevelopment owner, WorkerMovement walker, Storage depot)
        { development = owner; movement = walker; storage = depot; worker = GetComponent<WorkerController>(); villagerRenderer = GetComponent<SpriteRenderer>(); }

        // A researcher must return to the reachable approach tile before taking
        // another job; the building cell itself is blocked to normal pathfinding.
        public bool ExitHallIfNeeded(bool stillResearcher)
        {
            if (hallPresence == HallPresence.Outside) return false;
            if (stillResearcher && development != null && approachedHall != null &&
                approachedHall == development.ResearchHall && approachedHall.IsComplete && hallPresence != HallPresence.Leaving)
                return false;
            if (hallPresence != HallPresence.Leaving)
            {
                RestoreVisibility();
                hallPresence = HallPresence.Leaving;
                movement.ClearRoute();
            }
            Activity = "leaving_research";
            var exitPosition = Vector2.MoveTowards(transform.position, hallApproach, 2.2f * Time.deltaTime);
            transform.position = new Vector3(exitPosition.x, exitPosition.y, transform.position.z);
            if (Vector2.Distance(transform.position, hallApproach) <= .04f)
            {
                transform.position = new Vector3(hallApproach.x, hallApproach.y, transform.position.z);
                approachedHall = null;
                hallPresence = HallPresence.Outside;
                movement.ClearRoute();
            }
            return true;
        }

        private void RestoreVisibility()
        {
            if (hidVillager && villagerRenderer != null) villagerRenderer.enabled = true;
            hidVillager = false;
        }
        public bool Tick(bool farmer, bool researcher)
        {
            if (development == null) return false;
            if (!ReferenceEquals(plot, null) && plot == null) ReleasePlot();
            if (plot != null && (!farmer || plot.Removed)) ReleasePlot();
            if (cargo > 0 && !researcher)
            {
                if (storage.FoodSpaceFor("agriculture") == 0) { Activity = "storage_full"; return farmer; }
                Activity = "return_with_crop";
                if (movement.MoveTo(storage.transform.position, 2.2f))
                {
                    var accepted = storage.DepositFood(cargo, "agriculture");
                    if (accepted > 0) GetComponent<VillagerVisual>()?.Unload(CargoKind.Grain);
                    cargo -= accepted;
                }
                return true;
            }
            if (researcher)
            {
                Activity = "research_wait";
                var hall = development.ResearchHall;
                if (hall == null || !hall.IsComplete) return true;
                if (hallPresence == HallPresence.Outside && (approachedHall != hall || movement.Unreachable))
                {
                    if (!movement.TryGetSouthEntranceApproach(hall.transform.position, out hallApproach)) return true;
                    approachedHall = hall;
                }
                if (hallPresence == HallPresence.Outside)
                {
                    Activity = "travel_to_research";
                    if (!movement.MoveTo(hallApproach, 2.2f)) return true;
                    movement.ClearRoute();
                    hallPresence = HallPresence.Entering;
                }
                if (hallPresence == HallPresence.Entering)
                {
                    Activity = "entering_research";
                    var entryPosition = Vector2.MoveTowards(transform.position, hall.transform.position, 2.2f * Time.deltaTime);
                    transform.position = new Vector3(entryPosition.x, entryPosition.y, transform.position.z);
                    if (Vector2.Distance(transform.position, hall.transform.position) > .04f) return true;
                    hallPresence = HallPresence.Inside;
                    if (villagerRenderer != null && villagerRenderer.enabled) { villagerRenderer.enabled = false; hidVillager = true; }
                }
                if (hallPresence == HallPresence.Inside && development.ResearchPaid && !development.ResearchPaused && !development.AgricultureUnlocked)
                { Activity = "researching"; development.WorkResearch(Time.deltaTime); }
                return true;
            }
            if (!farmer) return false;
            var assigned = development.AssignedField(worker);
            var staging = assigned != null && assigned.Stage == CropStage.Growing &&
                assigned.RemainingGrowth <= VillageSteward.DecisionInterval &&
                development.GetComponent<VillageSteward>() is VillageSteward steward && steward.PreparesHarvest;
            if (plot != null && (!plot.OwnedBy(Owner) || (!staging && !plot.Available(Owner)))) ReleasePlot();
            if (plot != assigned && plot != null) ReleasePlot();
            if (plot == null && assigned != null && (staging || assigned.Available(Owner)))
            {
                plot = assigned;
                plot.Claim(Owner);
                if (!plot.OwnedBy(Owner) || !FieldWorkPositions.TryReserve(plot, Owner,
                    movement.CurrentGroundCell, movement.CanReachFieldCell, out fieldCell))
                {
                    ReleasePlot();
                    Activity = "field_unreachable";
                    return true;
                }
                hasFieldCell = true;
            }
            Activity = "waiting_for_field";
            if (plot == null) return true;
            Activity = "travel_to_field";
            if (!movement.MoveTo(movement.FieldCellCenter(fieldCell), 2.2f))
            {
                if (movement.Unreachable) { ReleasePlot(); Activity = "field_unreachable"; }
                return true;
            }
            if (staging) { Activity = "waiting_for_harvest"; return true; }
            Activity = plot.Stage.ToString();
            if (plot.Stage == CropStage.Ready)
            {
                int space = storage.FoodSpaceFor("agriculture");
                if (space == 0) { Activity = "storage_full"; return true; }
                cargo = plot.Take(Owner, Mathf.Min(GrainCapacity, space));
                ReleasePlot();
            }
            else plot.Work(Owner, Time.deltaTime * (worker.Routine?.OutdoorRate ?? 1) * (plot.Stage == CropStage.Harvesting ? storage.WorkRate(ForgedTool.Sickles) : 1f));
            return true;
        }
        private void ReleasePlot()
        {
            if (!ReferenceEquals(plot, null))
            {
                FieldWorkPositions.Release(plot, Owner);
                if (plot != null) plot.Release(Owner);
            }
            plot = null;
            hasFieldCell = false;
            if (movement != null) movement.ClearRoute();
        }

        private void OnDisable()
        {
            ReleasePlot();
            if (hallPresence != HallPresence.Outside)
            {
                transform.position = new Vector3(hallApproach.x, hallApproach.y, transform.position.z);
                hallPresence = HallPresence.Outside;
                approachedHall = null;
            }
            RestoreVisibility();
        }
    }
}
