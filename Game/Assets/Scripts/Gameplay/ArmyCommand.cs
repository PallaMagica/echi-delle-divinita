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
        private bool ready, mixed;
        public Formation ShapeFor(int index) => !mixed ? shape : units[index].Specialty switch
        {
            Infantry.Cavalry => Formation.Wedge,
            Infantry.Archers => Formation.Line,
            _ => Formation.ShieldWall
        };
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
            mixed = false;
            first.Clear();
            pending.Clear();
            waypoint = null;
        }

        public void Recall()
        {
            foreach (var unit in units) unit.Recall();
            Reset();
        }

        // Local coordinates face north. Keep the centre for the shield wall,
        // leave the rear for ranged units and alternate wings for mounted squads.
        public bool PlanMixed(Vector3Int center, int rotation)
        {
            Reset();
            if (units.Count < 2 || (uint)rotation > 3) return false;
            mixed = true;
            turns = rotation;
            occupied.Clear();
            int foot = 0, riders = 0;
            foreach (var unit in units)
                if (unit.Specialty is not (Infantry.Cavalry or Infantry.Archers)) foot++;
            int half = Mathf.Max(3, 2 * Mathf.CeilToInt(Mathf.Sqrt(foot)) + 1);
            int radius = 5 + Mathf.CeilToInt(Mathf.Sqrt(units.Count * MilitaryCompany.Capacity));
            for (int index = 0; index < units.Count; index++)
            {
                var specialty = units[index].Specialty;
                int wing = specialty == Infantry.Cavalry ? (++riders % 2 == 1 ? 1 : -1) : 0;
                // Search a half-plane in expanding rings around the preferred rank.
                bool placed = Place(0, 0);
                for (int r = 1; r <= radius && !placed; r++)
                {
                    for (int side = -r; side <= r && !placed; side++) placed = Place(side, r);
                    for (int depth = 0; depth < r && !placed; depth++) placed = Place(r, depth) || Place(-r, depth);
                }
                if (!placed) { pending.Clear(); return false; }

                bool Place(int side, int depth)
                {
                    int x = wing == 0 ? side : wing * (half + 4 + depth);
                    int y = wing != 0 ? side : specialty == Infantry.Archers ? -1 - depth : 1 + depth;
                    if (wing == 0 && specialty != Infantry.Archers && Mathf.Abs(x) > half) return false;
                    var offset = new Vector3Int(x, y);
                    for (int t = 0; t < turns; t++) offset = new Vector3Int(offset.y, -offset.x);
                    return TryPlace(center + offset);
                }
            }
            return ready = true;
        }

        // Scan each ring once. Vacant seats do not reserve terrain.
        public bool Plan(Vector3Int center, Formation formation, int rotation)
        {
            pending.Clear();
            ready = false;
            mixed = false;
            if (units.Count == 0 || waypoint == center ||
                waypoint.HasValue && (shape != formation || turns != rotation)) return false;
            shape = formation;
            turns = rotation;
            occupied.Clear();
            // Squads reverse independently, so keep both ends clear of each other.
            if (waypoint.HasValue && units.Count > 1)
                for (int i = 0; i < units.Count; i++) Reserve(units[i], first[i], shape);
            int radius = units.Count == 1 ? 0 : Mathf.CeilToInt(Mathf.Sqrt(units.Count * MilitaryCompany.Capacity)) + 4;
            TryPlace(center);
            if (pending.Count == units.Count) return ready = true;
            for (int r = 1; r <= radius; r++)
                for (int i = -r; i < r; i++)
                {
                    if (Last(new Vector3Int(i, r)) || Last(new Vector3Int(r, -i)) ||
                        Last(new Vector3Int(-i, -r)) || Last(new Vector3Int(-r, i))) return ready = true;
                }
            bool Last(Vector3Int offset) => TryPlace(center + offset) && pending.Count == units.Count;
            pending.Clear();
            return false;
        }

        private bool TryPlace(Vector3Int cell)
        {
            int index = pending.Count;
            var unit = units[index];
            var shape = ShapeFor(index);
            if (waypoint.HasValue && first[index] == cell) return false;
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
                if (unit.Member(i) != null && occupied.Contains(cell + MilitaryCompany.Offset(shape, i, turns))) return false;
            if (!unit.CanStand(cell, shape, turns)) return false;
            pending.Add(cell);
            Reserve(unit, cell, shape);
            return true;
        }

        private void Reserve(MilitaryCompany unit, Vector3Int cell, Formation shape)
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
                if (!units[i].CanDeploy(ShapeFor(i), waypoint.HasValue ? first[i] : pending[i],
                    waypoint.HasValue ? pending[i] : null, turns)) return false;
            for (int i = 0; i < units.Count; i++)
                units[i].ApplyOrder(ShapeFor(i), waypoint.HasValue ? first[i] : pending[i],
                    waypoint.HasValue ? pending[i] : null, turns, flank);
            Reset();
            return true;
        }
    }
}
