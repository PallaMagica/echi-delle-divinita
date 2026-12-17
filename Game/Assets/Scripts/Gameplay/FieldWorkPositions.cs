using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Session-local, exclusive working cells. Reservations never change crop output.</summary>
    public static class FieldWorkPositions
    {
        private static readonly Dictionary<FieldPlot, Dictionary<int, Vector3Int>> reservations =
            new Dictionary<FieldPlot, Dictionary<int, Vector3Int>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => reservations.Clear();

        public static bool TryReserve(FieldPlot field, int worker, Vector3Int start,
            Func<Vector3Int, bool> reachable, out Vector3Int result)
        {
            result = default;
            PruneDestroyedFields();
            if (field == null || field.Removed || worker == 0 || reachable == null) return false;
            if (field.GetComponent<FieldWorkPositionCleanup>() == null)
                field.gameObject.AddComponent<FieldWorkPositionCleanup>().Initialize(field);
            if (!reservations.TryGetValue(field, out var used))
            { used = new Dictionary<int, Vector3Int>(); reservations.Add(field, used); }
            if (used.TryGetValue(worker, out result)) return true;

            // Spread workers over the footprint; ties favour proximity to this worker.
            var candidates = new List<Vector3Int>(field.Footprint);
            candidates.Sort((a, b) => {
                var spread = Separation(b, used).CompareTo(Separation(a, used));
                if (spread != 0) return spread;
                var distance = Distance(a, start).CompareTo(Distance(b, start));
                if (distance != 0) return distance;
                var y = a.y.CompareTo(b.y);
                return y != 0 ? y : a.x.CompareTo(b.x);
            });
            foreach (var cell in candidates)
            {
                if (used.ContainsValue(cell) || !reachable(cell)) continue;
                used.Add(worker, cell);
                result = cell;
                return true;
            }
            if (used.Count == 0) reservations.Remove(field);
            return false;
        }

        public static void Release(FieldPlot field, int worker)
        {
            if (ReferenceEquals(field, null) || !reservations.TryGetValue(field, out var used)) return;
            used.Remove(worker);
            if (used.Count == 0) reservations.Remove(field);
        }

        public static void ReleaseField(FieldPlot field)
        {
            if (!ReferenceEquals(field, null)) reservations.Remove(field);
        }

        private static void PruneDestroyedFields()
        {
            if (reservations.Count == 0) return;
            List<FieldPlot> dead = null;
            foreach (var field in reservations.Keys)
                if (field == null || field.Removed)
                {
                    if (dead == null) dead = new List<FieldPlot>();
                    dead.Add(field);
                }
            if (dead != null) foreach (var field in dead) reservations.Remove(field);
        }

        private static int Separation(Vector3Int cell, Dictionary<int, Vector3Int> used)
        {
            if (used.Count == 0) return 0;
            var closest = int.MaxValue;
            foreach (var entry in used) closest = Math.Min(closest, Distance(cell, entry.Value));
            return closest;
        }

        private static int Distance(Vector3Int a, Vector3Int b) =>
            Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
}
