using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Assigns one-log gathering reservations and the single construction job.</summary>
    public sealed class VillageJobCoordinator : MonoBehaviour
    {
        private readonly List<WorkerController> workers = new List<WorkerController>();
        private readonly List<WorkerController> waitingWorkers = new List<WorkerController>();
        private TreeResource[] trees;
        private Storage storage;
        private ConstructionSite construction;
        private int nextTreeIndex;

        public IList<WorkerController> Workers { get { return workers.AsReadOnly(); } }
        public TreeResource[] Trees { get { return trees; } }
        public Storage SharedStorage { get { return storage; } }
        public ConstructionSite Construction { get { return construction; } }

        public void Initialize(TreeResource[] resourceTrees, Storage sharedStorage, ConstructionSite site)
        {
            trees = resourceTrees;
            storage = sharedStorage;
            construction = site;
        }

        public void RegisterWorker(WorkerController worker)
        {
            if (worker != null && !workers.Contains(worker)) workers.Add(worker);
        }

        public bool TryReserveTree(WorkerController worker, out TreeResource selectedTree, out Vector2 approachPoint)
        {
            selectedTree = null;
            approachPoint = Vector2.zero;
            if (worker == null || trees == null || trees.Length == 0) return false;
            if (!waitingWorkers.Contains(worker)) waitingWorkers.Add(worker);
            if (waitingWorkers[0] != worker) return false;

            var bestReservationCount = int.MaxValue;
            var bestDistance = float.MaxValue;
            var start = nextTreeIndex % trees.Length;
            for (var offset = 0; offset < trees.Length; offset++)
            {
                var index = (start + offset) % trees.Length;
                var tree = trees[index];
                if (tree == null || tree.AvailableWood <= 0) continue;

                var reservationCount = tree.ReservedWood;
                var distance = Vector2.Distance(worker.transform.position, tree.transform.position);
                if (reservationCount > bestReservationCount ||
                    (reservationCount == bestReservationCount && distance >= bestDistance)) continue;

                selectedTree = tree;
                bestReservationCount = reservationCount;
                bestDistance = distance;
                nextTreeIndex = (index + 1) % trees.Length;
            }

            if (selectedTree == null || !selectedTree.TryReserveOne(worker.WorkerId))
            {
                selectedTree = null;
                return false;
            }

            waitingWorkers.RemoveAt(0);
            approachPoint = GetApproachPoint(selectedTree.transform.position, workers.IndexOf(worker), .9f);
            return true;
        }

        public bool TryClaimBuilder(WorkerController worker, out Vector2 approachPoint)
        {
            approachPoint = Vector2.zero;
            if (worker == null || construction == null || worker.Carried > 0 ||
                !construction.TryClaimBuilder(worker.WorkerId)) return false;

            CancelWaiting(worker);
            approachPoint = GetApproachPoint(construction.transform.position, workers.IndexOf(worker), 1.15f);
            return true;
        }

        public void CancelWaiting(WorkerController worker)
        {
            if (worker != null) waitingWorkers.Remove(worker);
        }

        public Vector2 GetStorageApproach(WorkerController worker)
        {
            var index = worker == null ? 0 : workers.IndexOf(worker);
            return storage == null ? Vector2.zero : GetApproachPoint(storage.transform.position, index, .85f);
        }

        public void ReleaseWorker(WorkerController worker)
        {
            if (worker == null) return;
            CancelWaiting(worker);
            var ownerId = worker.WorkerId;
            if (trees != null)
                foreach (var tree in trees)
                    if (tree != null) tree.ReleaseReservation(ownerId);
            if (construction != null) construction.ReleaseBuilder(ownerId);
        }

        private static Vector2 GetApproachPoint(Vector2 center, int workerIndex, float radius)
        {
            var angle = (workerIndex < 0 ? 0 : workerIndex) * (Mathf.PI * 2f / 5f);
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
    }
}
