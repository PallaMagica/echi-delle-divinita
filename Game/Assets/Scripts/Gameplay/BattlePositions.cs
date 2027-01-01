using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    // One snapshot after movement. A soldier is listed in every sector from which
    // they can be targeted, in company/seat order so that ties resolve as before.
    internal sealed class BattlePositions
    {
        internal readonly struct Entry
        {
            internal readonly WorkerController Soldier;
            internal readonly Vector2 Position;

            internal Entry(WorkerController soldier)
            {
                Soldier = soldier;
                Position = soldier.transform.position;
            }
        }

        // All queries have radius <= 5. A ten-cell sector needs at most four
        // insertions per soldier and just one lookup per attacker.
        internal const float Radius = 5;
        private static int Sector(float coordinate) => Mathf.FloorToInt(coordinate / (Radius * 2));
        private readonly Dictionary<Vector2Int, List<Entry>> sectors = new();
        private readonly List<List<Entry>> buffers = new();
        private readonly List<Entry> empty = new();

        internal List<Entry> Near(Vector2 position)
        {
            var key = new Vector2Int(Sector(position.x), Sector(position.y));
            return sectors.TryGetValue(key, out var units) ? units : empty;
        }

        internal void Refresh(IReadOnlyList<MilitaryCompany> companies)
        {
            int used = sectors.Count;
            if (used == 0 && companies == null) return;
            for (int i = 0; i < used; i++) buffers[i].Clear();
            sectors.Clear();
            if (companies == null) return;
            for (int j = 0; j < companies.Count; j++)
            {
                var group = companies[j];
                if (group.Order is not (CompanyOrder.Hold or CompanyOrder.Garrison)) continue;
                for (int i = 0; i < MilitaryCompany.Capacity; i++)
                {
                    var soldier = group.Member(i);
                    if (!Skirmish.Ready(soldier) || group.Order == CompanyOrder.Garrison && !soldier.HomeDefense) continue;
                    var entry = new Entry(soldier);
                    var p = entry.Position;
                    int right = Sector(p.x + Radius), top = Sector(p.y + Radius);
                    for (int x = Sector(p.x - Radius); x <= right; x++)
                    for (int y = Sector(p.y - Radius); y <= top; y++)
                    {
                        var key = new Vector2Int(x, y);
                        if (!sectors.TryGetValue(key, out var units))
                        {
                            if (buffers.Count == sectors.Count) buffers.Add(new List<Entry>());
                            units = buffers[sectors.Count];
                            sectors.Add(key, units);
                        }
                        units.Add(entry);
                    }
                }
            }
        }
    }
}
