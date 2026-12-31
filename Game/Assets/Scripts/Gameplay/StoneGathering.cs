using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class StoneGathering : MonoBehaviour
    {
        private InfiniteBiomeWorld world;
        private Storage storage;
        private WorkerMovement movement;
        private StoneSource source;
        public string DebugStatus => cargo > 0 ? "porta pietra al deposito" :
            source != null ? (source.Kind == StoneSourceKind.Pebbles ? "raccoglie ciottoli a " : "estrae pietra a ") +
                source.Cell.x + "," + source.Cell.y :
                world != null && world.CanExtractStone ? "cerca pietra" : "cerca ciottoli";
        public string TelemetryActivity => cargo > 0 ? (storage != null && storage.FreeStoneSpace == 0 ? "storage_full_with_cargo" : "return_or_deposit") :
            source != null ? (timer > 0 ? "gathering" : "travel_to_source") :
            storage != null && storage.FreeStoneSpace == 0 ? "storage_full" : "search_or_wait";
        internal void Capture(VillageSnapshot.Resident data)
        {
            data.stone = cargo;
            data.kind = cargoKind;
        }

        internal void Restore(VillageSnapshot.Resident data)
        {
            cargo = data.stone;
            cargoKind = data.kind;
        }

        internal bool HasCargo => cargo > 0;
        private int cargo;
        public bool IsGathering => isActiveAndEnabled && source != null && source.Loaded &&
            source.Owner == GetInstanceID() && timer > 0f && cargo == 0;
        public bool IsMiningRock => IsGathering && source.Kind == StoneSourceKind.Rock;
        public Vector2? WorkTarget => source == null ? (Vector2?)null : source.Position;
        private StoneSourceKind cargoKind;
        private float timer;
        private float searchAt;
        public void Initialize(Storage depot, WorkerMovement walker)
        { world = FindFirstObjectByType<InfiniteBiomeWorld>(); storage = depot; movement = walker; }
        public bool Tick(bool assigned, bool resting = false)
        {
            if (storage == null || world == null) return false;
            if (!assigned && source != null) { source.Release(GetInstanceID()); source = null; timer = 0; }
            if (cargo > 0)
            {
                if (resting && storage.FreeStoneSpace == 0) return false;
                if (movement.MoveTo(storage.transform.position, 2.2f))
                {
                    var accepted = storage.DepositStone(cargo, cargoKind);
                    if (accepted > 0) GetComponent<VillagerVisual>()?.Unload(CargoKind.Stone);
                    cargo -= accepted;
                }
                return true;
            }
            if (!assigned) return false;
            if (source != null && (!source.Loaded || source.Owner != GetInstanceID()))
            { source.Release(GetInstanceID()); source = null; timer = 0; }
            if (source == null)
            {
                if (Time.time < searchAt || storage.FreeStoneSpace == 0) return true;
                searchAt = Time.time + .5f;
                source = world.ReserveStone(transform.position, GetInstanceID());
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
                    searchAt = Time.time + movement.GatheringRetryDelay();
                }
                return true;
            }
            timer += Time.deltaTime * (GetComponent<WorkerController>()?.Routine?.OutdoorRate ?? 1) * (source.Kind == StoneSourceKind.Rock ? storage.WorkRate(ForgedTool.Picks) : 1f);
            if (timer < .8f) return true;
            if (world.HarvestStone(source, GetInstanceID()))
            {
                cargoKind = source.Kind;
                cargo++;
            }
            source.Release(GetInstanceID());
            source = null;
            timer = 0;
            return true;
        }
        private void OnDisable()
        { if (source != null) source.Release(GetInstanceID()); source = null; }
    }
}
