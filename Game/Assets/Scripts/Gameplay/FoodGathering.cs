using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class FoodGathering : MonoBehaviour
    {
        private InfiniteBiomeWorld world;
        private Storage storage;
        private WorkerMovement movement;
        private FoodSource source;
        public string DebugStatus => cargo > 0 ? "porta cibo al deposito" :
            source != null ? "raccoglie a " + source.Cell.x + "," + source.Cell.y : "cerca cibo";
        public string TelemetryActivity => cargo > 0 ? (storage != null && storage.FoodSpaceFor(cargoSource) == 0 ? "storage_full_with_cargo" : "return_or_deposit") :
            source != null ? (timer > 0 ? "gathering" : "travel_to_source") :
            storage != null && storage.FreeFoodSpace == 0 ? "storage_full" : "search_or_wait";
        internal void Capture(VillageSnapshot.Resident data)
        {
            data.food = cargo;
            data.source = cargoSource;
            data.heldFood = heldFood;
        }

        internal void Restore(VillageSnapshot.Resident data)
        {
            cargo = data.food;
            cargoSource = data.source;
            heldFood = data.heldFood;
        }

        internal bool Delivering => cargo > 0 && storage != null && storage.FoodSpaceFor(cargoSource) > 0;
        internal CargoKind Basket => (cargo > 0 ? cargoSource : heldFood) switch
        {
            "berries" => CargoKind.Berries,
            "mushrooms" => CargoKind.Mushrooms,
            _ => CargoKind.None
        };
        private int cargo;
        private string cargoSource;
        // Keep one blocked item while collecting the other kind. Each harvest yields one unit.
        private string heldFood;
        public bool IsGathering => isActiveAndEnabled && source != null && source.Loaded &&
            source.Owner == GetInstanceID() && timer > 0f && cargo == 0;
        public Vector2? WorkTarget => source == null ? (Vector2?)null : source.Position;
        private float timer;
        private float searchAt;
        public double TravelDistance { get; private set; }
        public int UnreachableTrips { get; private set; }

        public void Initialize(Storage depot, WorkerMovement walker)
        { world = FindFirstObjectByType<InfiniteBiomeWorld>(); storage = depot; movement = walker; }
        public bool Tick(bool assigned, bool resting = false)
        {
            if (storage == null || world == null) return false;
            if (!assigned && source != null) { source.Release(GetInstanceID()); source = null; timer = 0; }
            if (!string.IsNullOrEmpty(heldFood) && storage.FoodSpaceFor(heldFood) > 0 &&
                (cargo == 0 || storage.FoodSpaceFor(cargoSource) == 0))
            {
                if (source != null) { source.Release(GetInstanceID()); source = null; timer = 0; }
                string available = heldFood;
                heldFood = cargo == 0 ? null : cargoSource;
                cargoSource = available;
                cargo = 1;
            }
            if (assigned && cargo == 1 && string.IsNullOrEmpty(heldFood) && storage.FreeFoodSpace > 0 &&
                storage.FoodSpaceFor(cargoSource) == 0)
            {
                heldFood = cargoSource;
                cargo = 0;
            }
            if (cargo > 0)
            {
                if (storage.FoodSpaceFor(cargoSource) == 0) return assigned && !resting;
                if (TravelTo(storage.transform.position))
                {
                    var accepted = storage.DepositFood(cargo, cargoSource);
                    if (accepted > 0) GetComponent<VillagerVisual>()?.Unload(Basket);
                    cargo -= accepted;
                }
                return true;
            }
            if (!assigned) return false;
            if (source != null && (!source.Loaded || source.Owner != GetInstanceID() ||
                storage.FoodSpaceFor(source.Regrows ? "berries" : "mushrooms") == 0))
            { source.Release(GetInstanceID()); source = null; timer = 0; }
            if (source == null)
            {
                if (Time.time < searchAt || storage.FreeFoodSpace == 0) return true;
                searchAt = Time.time + .5f;
                bool berries = storage.FoodSpaceFor("berries") > 0;
                bool mushrooms = storage.FoodSpaceFor("mushrooms") > 0;
                if (berries || mushrooms) source = world.ReserveFood(transform.position, GetInstanceID(), berries, mushrooms);
                timer = 0;
                return true;
            }
            if (!TravelTo(source.Position))
            {
                if (movement.Unreachable)
                {
                    UnreachableTrips++;
                    source.Release(GetInstanceID());
                    source = null;
                    timer = 0;
                    searchAt = Time.time + movement.GatheringRetryDelay();
                }
                return true;
            }
            timer += Time.deltaTime * (GetComponent<WorkerController>()?.Routine?.OutdoorRate ?? 1);
            if (timer < world.FoodGatherSeconds) return true;
            var sourceKind = source.Regrows ? "berries" : "mushrooms";
            if (world.HarvestFood(source, GetInstanceID())) { cargo++; cargoSource = sourceKind; }
            source.Release(GetInstanceID());
            source = null;
            timer = 0;
            return true;
        }
        private bool TravelTo(Vector2 destination)
        {
            var before = (Vector2)transform.position;
            var arrived = movement.MoveTo(destination, 2.2f);
            TravelDistance += Vector2.Distance(before, transform.position);
            return arrived;
        }
        private void OnDisable()
        { if (source != null) source.Release(GetInstanceID()); source = null; }
    }
}
