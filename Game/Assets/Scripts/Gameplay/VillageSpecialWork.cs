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
        private int cargo;
        public bool HasCargo => cargo > 0;
        private ConstructionSite approachedHall;
        private Vector2 hallApproach;
        public string Activity { get; private set; } = "idle";
        private int Owner => GetInstanceID();
        public void Initialize(VillageDevelopment owner, WorkerMovement walker, Storage depot)
        { development = owner; movement = walker; storage = depot; worker = GetComponent<WorkerController>(); }
        public bool Tick(bool farmer, bool researcher)
        {
            if (development == null) return false;
            if (plot != null && (!farmer || plot.Removed)) { plot.Release(Owner); plot = null; movement.ClearRoute(); }
            if (cargo > 0)
            {
                Activity = storage.FreeFoodSpace == 0 ? "storage_full" : "return_with_crop";
                if (movement.MoveTo(storage.transform.position, 2.2f)) cargo -= storage.DepositFood(cargo, "agriculture");
                return true;
            }
            if (researcher)
            {
                Activity = "research_wait";
                var hall = development.ResearchHall;
                if (hall == null || !hall.IsComplete || !development.ResearchPaid || development.ResearchPaused || development.AgricultureUnlocked) return true;
                if (approachedHall != hall || movement.Unreachable)
                {
                    if (!movement.TryGetConstructionApproach(hall.transform.position, out hallApproach)) return true;
                    approachedHall = hall;
                }
                Activity = "travel_to_research";
                if (movement.MoveTo(hallApproach, 2.2f)) { Activity = "researching"; development.WorkResearch(Time.deltaTime); }
                return true;
            }
            if (!farmer) return false;
            if (plot != null && (!plot.OwnedBy(Owner) || !plot.Available(Owner))) { plot.Release(Owner); plot = null; }
            var assigned = development.AssignedField(worker);
            if (plot != assigned && plot != null) { plot.Release(Owner); plot = null; }
            if (plot == null && assigned != null && assigned.Available(Owner))
            { plot = assigned; plot.Claim(Owner); }
            Activity = "waiting_for_field";
            if (plot == null) return true;
            Activity = "travel_to_field";
            if (!movement.MoveTo(plot.transform.position, 2.2f))
            {
                if (movement.Unreachable) { plot.Release(Owner); plot = null; Activity = "field_unreachable"; }
                return true;
            }
            Activity = plot.Stage.ToString();
            if (plot.Stage == CropStage.Ready)
            {
                if (storage.FreeFoodSpace == 0) { Activity = "storage_full"; return true; }
                cargo = plot.Take(Owner, 12);
                plot.Release(Owner); plot = null;
            }
            else plot.Work(Owner, Time.deltaTime);
            return true;
        }
        private void OnDisable() { if (plot != null) plot.Release(Owner); }
    }
}
