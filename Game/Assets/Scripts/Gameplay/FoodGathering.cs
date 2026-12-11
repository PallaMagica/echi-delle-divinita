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
        public string TelemetryActivity => cargo > 0 ? (storage != null && storage.FreeFoodSpace == 0 ? "storage_full_with_cargo" : "return_or_deposit") :
            source != null ? (timer > 0 ? "gathering" : "travel_to_source") :
            storage != null && storage.FreeFoodSpace == 0 ? "storage_full" : "search_or_wait";
        private int cargo;
        private string cargoSource;
        public bool IsGathering => isActiveAndEnabled && source != null && source.Loaded &&
            source.Owner == GetInstanceID() && timer > 0f && cargo == 0;
        public Vector2? WorkTarget => source == null ? (Vector2?)null : source.Position;
        private float timer;
        private float searchAt;
        public void Initialize(Storage depot, WorkerMovement walker)
        { world = FindFirstObjectByType<InfiniteBiomeWorld>(); storage = depot; movement = walker; }
        public bool Tick(bool assigned)
        {
            if (storage == null || world == null) return false;
            if (!assigned && source != null) { source.Release(GetInstanceID()); source = null; timer = 0; }
            if (cargo > 0)
            {
                if (movement.MoveTo(storage.transform.position, 2.2f)) cargo -= storage.DepositFood(cargo, cargoSource);
                return true;
            }
            if (!assigned) return false;
            if (source != null && (!source.Loaded || source.Owner != GetInstanceID()))
            { source.Release(GetInstanceID()); source = null; timer = 0; }
            if (source == null)
            {
                if (Time.time < searchAt || storage.FreeFoodSpace == 0) return true;
                searchAt = Time.time + .5f;
                source = world.ReserveFood(transform.position, GetInstanceID());
                timer = 0;
                return true;
            }
            if (!movement.MoveTo(source.Position, 2.2f))
            {
                if (movement.Unreachable)
                {
                    source.Release(GetInstanceID());
                    source = null;
                    timer = 0;
                    searchAt = Time.time + 5f;
                }
                return true;
            }
            timer += Time.deltaTime;
            if (timer < .8f) return true;
            var sourceKind = source.Regrows ? "berries" : "mushrooms";
            if (world.HarvestFood(source, GetInstanceID())) { cargo++; cargoSource = sourceKind; }
            source.Release(GetInstanceID());
            source = null;
            timer = 0;
            return true;
        }
        private void OnDisable()
        { if (source != null) source.Release(GetInstanceID()); source = null; }
    }
}
