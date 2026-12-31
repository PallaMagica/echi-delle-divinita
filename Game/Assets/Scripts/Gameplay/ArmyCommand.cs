using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public enum CommandScope { Squad, Regiment, Battalion, Army }

    // One selection, shared by the map preview and the final order.
    public sealed class ArmyCommand
    {
        private readonly List<MilitaryCompany> units = new();
        private readonly HashSet<Vector3Int> occupied = new();
        private readonly List<Vector3Int> first = new(), pending = new();
        private Formation shape;
        private int turns;
        private Vector3Int? waypoint;
        private bool ready;
        public IReadOnlyList<MilitaryCompany> Units => units;
        public IReadOnlyList<Vector3Int> Preview => pending;
        public IReadOnlyList<Vector3Int> Start => first;
        public CommandScope Scope { get; private set; }

        public void Select(IReadOnlyList<MilitaryCompany> companies, MilitaryCompany anchor, CommandScope scope)
        {
            Scope = scope;
            units.Clear();
            Reset();
            foreach (var unit in companies)
                if (scope == CommandScope.Army ||
                    scope == CommandScope.Battalion && unit.Battalion == anchor.Battalion ||
                    scope == CommandScope.Regiment && unit.Regiment == anchor.Regiment ||
                    unit == anchor) units.Add(unit);
        }

        public void Reset()
        {
            ready = false;
            first.Clear();
            pending.Clear();
            waypoint = null;
        }

        public void Recall()
        {
            foreach (var unit in units) unit.Recall();
            Reset();
        }

        // Scan each ring once. Vacant seats do not reserve terrain.
        public bool Plan(Vector3Int center, Formation formation, int rotation)
        {
            pending.Clear();
            ready = false;
            if (units.Count == 0 || waypoint == center ||
                waypoint.HasValue && (shape != formation || turns != rotation)) return false;
            shape = formation;
            turns = rotation;
            occupied.Clear();
            // Squads reverse independently, so keep both ends clear of each other.
            if (waypoint.HasValue && units.Count > 1)
                for (int i = 0; i < units.Count; i++) Reserve(units[i], first[i]);
            int radius = units.Count == 1 ? 0 : Mathf.CeilToInt(Mathf.Sqrt(units.Count * MilitaryCompany.Capacity)) + 4;
            if (TryPlace(center)) return ready = true;
            for (int r = 1; r <= radius; r++)
                for (int i = -r; i < r; i++)
                    if (TryPlace(center + new Vector3Int(i, r)) || TryPlace(center + new Vector3Int(r, -i)) ||
                        TryPlace(center + new Vector3Int(-i, -r)) || TryPlace(center + new Vector3Int(-r, i)))
                        return ready = true;
            pending.Clear();
            return false;
        }

        private bool TryPlace(Vector3Int cell)
        {
            int index = pending.Count;
            var unit = units[index];
            if (waypoint.HasValue && first[index] == cell) return false;
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
                if (unit.Member(i) != null && occupied.Contains(cell + MilitaryCompany.Offset(shape, i, turns))) return false;
            if (!unit.CanStand(cell, shape, turns)) return false;
            pending.Add(cell);
            Reserve(unit, cell);
            return pending.Count == units.Count;
        }

        private void Reserve(MilitaryCompany unit, Vector3Int cell)
        {
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
                if (unit.Member(i) != null) occupied.Add(cell + MilitaryCompany.Offset(shape, i, turns));
        }

        public bool BeginPatrol(Vector3Int center, Formation formation, int rotation)
        {
            Reset();
            if (!Plan(center, formation, rotation)) return false;
            first.AddRange(pending);
            waypoint = center;
            ready = false;
            return true;
        }

        public bool Commit(bool flank = false)
        {
            if (!ready) return false;
            if (flank && (!waypoint.HasValue || Scope != CommandScope.Squad ||
                units[0].Specialty != Infantry.Cavalry || units[0].Mounted == 0)) return false;
            // Do not interrupt a battle or an existing patrol until every route is valid.
            for (int i = 0; i < units.Count; i++)
                if (!units[i].CanDeploy(shape, waypoint.HasValue ? first[i] : pending[i],
                    waypoint.HasValue ? pending[i] : null, turns)) return false;
            for (int i = 0; i < units.Count; i++)
                units[i].ApplyOrder(shape, waypoint.HasValue ? first[i] : pending[i],
                    waypoint.HasValue ? pending[i] : null, turns, flank);
            Reset();
            return true;
        }
    }
}
