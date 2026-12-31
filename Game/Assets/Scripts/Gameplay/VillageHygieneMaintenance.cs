using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    [Serializable]
    public sealed class VillageHygieneMaintenance
    {
        public const int Day = VillageLife.DaySeconds;
        public const int LatrineWork = 6;
        public const int StreetThreshold = 2;

        [Serializable]
        public sealed class Task
        {
            public Vector3Int cell;
            public int latrine;
            public bool priority;
            public int worker;
            public bool active => worker > 0;
            public double age, work, waiting;
            public bool Due => latrine > 0 ? age >= Day : work >= StreetThreshold || active || waiting > 0;
            public bool Closed => latrine > 0 && age >= 2 * Day;
            public bool Urgent => latrine > 0 && age >= Day * 1.75;
        }

        public List<Task> tasks = new List<Task>();
        public double travel, cleaning, repairs;
        public bool preferStreet;
        public Task Current => tasks.Find(t => t.active);

        private Task Assigned(int worker)
        {
            if (worker > 0)
                foreach (var task in tasks) if (task.worker == worker) return task;
            return null;
        }

        // The serialized list preserves task order for tie-breaking. Recreate
        // this lookup lazily after loading, then append new jobs to both.
        [NonSerialized] private Dictionary<(Vector3Int, int), Task> byLocation;

        public Task Register(Vector3Int cell, int latrine = 0)
        {
            if (byLocation == null || byLocation.Count != tasks.Count)
            {
                byLocation = new Dictionary<(Vector3Int, int), Task>(tasks.Count);
                foreach (var existing in tasks) byLocation.TryAdd((existing.cell, existing.latrine), existing);
            }
            if (byLocation.TryGetValue((cell, latrine), out var task)) return task;
            task = new Task { cell = cell, latrine = latrine };
            tasks.Add(task);
            byLocation.Add((cell, latrine), task);
            return task;
        }

        public void Advance(double seconds)
        {
            foreach (var t in tasks)
            {
                t.age += seconds;
                if (t.latrine != 0) t.waiting = Math.Max(0, t.age - Day);
                else if (t.Due) t.waiting += seconds;
            }
        }

        private bool Earlier(Task candidate, Task other)
        {
            if (other == null) return true;
            if (candidate.Urgent != other.Urgent) return candidate.Urgent;
            if ((candidate.latrine == 0) != (other.latrine == 0))
                return (candidate.latrine == 0) == preferStreet;
            if (candidate.priority != other.priority) return candidate.priority;
            return candidate.waiting > other.waiting;
        }

        public Task Select(int worker = 1)
        {
            if (worker <= 0) return null;
            var current = Assigned(worker);
            if (current != null && current.latrine > 0) return current;
            Task next = current;
            foreach (var t in tasks)
            {
                if (t.active || !t.Due || (current != null && !t.Urgent)) continue;
                if (Earlier(t, next)) next = t;
            }
            if (current != null) current.worker = 0;
            if (next != null) next.worker = worker;
            return next;
        }

        public bool Work(double seconds, int worker = 1)
        {
            var t = Assigned(worker);
            if (t == null || seconds <= 0) return false;
            if (t.latrine > 0)
            {
                repairs += Math.Min(seconds, LatrineWork - t.work);
                t.work += seconds;
                if (t.work < LatrineWork) return false;
            }
            else
            {
                cleaning += Math.Min(seconds, t.work);
                t.work -= seconds;
                if (t.work > 0) return false;
            }
            preferStreet = t.latrine > 0;
            t.worker = 0;
            t.age = t.work = t.waiting = 0;
            return true;
        }

        internal static bool Number(double value) => value >= 0 && value <= double.MaxValue;
        internal bool Valid()
        {
            if (tasks == null || !Number(travel) || !Number(repairs) || !Number(cleaning)) return false;
            var streets = new HashSet<Vector3Int>();
            var latrines = new HashSet<int>();
            var workers = new HashSet<int>();
            foreach (var t in tasks)
            {
                if (t == null || t.latrine < 0 || !Number(t.age) || !Number(t.work) ||
                    !Number(t.waiting) || t.waiting > t.age || t.worker < 0 || (t.active && !workers.Add(t.worker))) return false;
                if (t.latrine == 0)
                {
                    if (!streets.Add(t.cell) || (t.active && t.work == 0)) return false;
                }
                else if (!latrines.Add(t.latrine) || t.work >= LatrineWork ||
                    (t.active && !t.Due)) return false;
            }
            return true;
        }
    }
}
