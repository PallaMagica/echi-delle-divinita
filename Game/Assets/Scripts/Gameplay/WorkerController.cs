using UnityEngine;

namespace Echi.Gameplay
{
    public enum WorkerState { Idle, FindResource, MoveToResource, Gathering, MoveToStorage, Depositing, MoveToConstruction, Building }
    public sealed class WorkerController : MonoBehaviour
        {
            private const int CarryCapacity = 2;
            private const float Speed = 2.2f;
            private const float GatherSeconds = .8f;
            private TreeResource[] trees;
            private Storage storage;
            private ConstructionSite construction;
            private ResourceLedger ledger;
            private WorkerMovement movement;
            private TreeResource target;
            private int carried;
            private float workTimer;
            public WorkerState State { get; private set; }
            public int Carried { get { return carried; } }
            public string TargetName { get { return target == null ? "nessuno" : target.name; } }
            public void Initialize(TreeResource[] sources, Storage depot, ConstructionSite site, ResourceLedger resources)
            { trees = sources; storage = depot; construction = site; ledger = resources; movement = gameObject.AddComponent<WorkerMovement>(); State = WorkerState.FindResource; }
            private void Update()
            {
                switch (State)
                {
                    case WorkerState.Idle: State = WorkerState.FindResource; break;
                    case WorkerState.FindResource:
                        if (carried >= CarryCapacity) { State = WorkerState.MoveToStorage; break; }
                        if (construction != null && !construction.IsComplete && ledger.StoredWood >= ConstructionSite.WoodCost) { State = WorkerState.MoveToConstruction; break; }
                        target = FindAvailableTree();
                        if (target == null) { State = WorkerState.Idle; break; }
                        State = WorkerState.MoveToResource; break;
                    case WorkerState.MoveToResource:
                        if (target == null || target.Remaining <= 0) { State = WorkerState.FindResource; break; }
                        if (movement.MoveTo(target.transform.position, Speed)) { workTimer = 0; State = WorkerState.Gathering; } break;
                    case WorkerState.Gathering:
                        if (target == null || target.Remaining <= 0) { State = WorkerState.FindResource; break; }
                        workTimer += Time.deltaTime;
                        if (workTimer >= GatherSeconds && carried < CarryCapacity && target.TryHarvest())
                        { carried++; workTimer = 0; if (carried >= CarryCapacity) State = WorkerState.MoveToStorage; else State = WorkerState.FindResource; }
                        break;
                    case WorkerState.MoveToStorage:
                        if (storage == null) { State = WorkerState.Idle; break; }
                        if (movement.MoveTo(storage.transform.position, Speed)) State = WorkerState.Depositing; break;
                    case WorkerState.Depositing:
                        storage.Deposit(ref carried); State = WorkerState.FindResource; break;
                    case WorkerState.MoveToConstruction:
                        if (construction == null || construction.IsComplete) { State = WorkerState.FindResource; break; }
                        if (movement.MoveTo(construction.transform.position, Speed))
                        { if (construction.TryStart()) { workTimer = 0; State = WorkerState.Building; } else State = WorkerState.FindResource; }
                        break;
                    case WorkerState.Building:
                        if (construction.IsComplete) { State = WorkerState.FindResource; break; }
                        construction.AdvanceBuild(Time.deltaTime);
                        if (construction.IsComplete) State = WorkerState.FindResource;
                        break;
                }
            }
            private TreeResource FindAvailableTree()
            {
                TreeResource best = null; float distance = float.MaxValue;
                if (trees == null) return null;
                foreach (var tree in trees) if (tree != null && tree.Remaining > 0)
                { float d = Vector2.Distance(transform.position, tree.transform.position); if (d < distance) { best = tree; distance = d; } }
                return best;
            }
        }
}



