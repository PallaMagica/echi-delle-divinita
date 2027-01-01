using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class VillageCommerce
    {
        [Serializable]
        internal sealed class Lot
        {
            // Cells from the market (exclusive) to the building (inclusive).
            public Vector2Int[] route;
        }

        private const int Radius = 8;
        private static readonly Vector2Int[] Steps =
            { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private HashSet<Vector2Int> DistrictTrees()
        {
            var world = village.Terrain;
            var trees = new HashSet<Vector2Int>();
            foreach (var tree in world.HarvestableTrees)
                if (tree != null) trees.Add((Vector2Int)world.GroundTilemap.WorldToCell(tree.transform.position));

            return trees;
        }

        private int PlanDistrict(Vector2Int center, HashSet<Vector2Int> trees, List<Lot> lots = null)
        {
            var world = village.Terrain;
            var queue = new Queue<Vector2Int>();
            var parent = new Dictionary<Vector2Int, Vector2Int> { [center] = center };
            int count = 0;
            queue.Enqueue(center);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var step in Steps)
                {
                    var next = current + step;
                    var delta = next - center;
                    if (delta.sqrMagnitude > Radius * Radius || !parent.TryAdd(next, current)) continue;
                    var cell = (Vector3Int)next;
                    if (trees.Contains(next) || !village.FreeDistrictCell(cell) ||
                        !world.IsWalkableCell(cell) || world.DecorationTilemap.HasTile(cell) ||
                        world.IsFarmlandCell(cell) || world.HasDistrictResource(cell)) continue;

                    // Leave the intervening rows and columns open for through traffic.
                    if ((delta.x & 1) != 0 || (delta.y & 1) != 0)
                    {
                        queue.Enqueue(next);
                        continue;
                    }
                    if (lots != null)
                    {
                        var path = new List<Vector2Int>();
                        for (var p = next; p != center; p = parent[p]) path.Add(p);
                        path.Reverse();
                        lots.Add(new Lot { route = path.ToArray() });
                    }
                    if (++count == 14) return count;
                }
            }
            return count;
        }

        private static bool ValidDistrict(Contact c, HashSet<Vector2Int> occupied)
        {
            if (c.lots == null || c.lots.Length == 0) return true;
            if (c.lots.Length > 14 || string.IsNullOrEmpty(c.economy)) return false;
            var roads = new HashSet<Vector2Int>();
            foreach (var lot in c.lots)
            {
                if (lot?.route == null || lot.route.Length == 0 || lot.route.Length > 200) return false;
                var prev = c.cell;
                for (int i = 0; i < lot.route.Length; i++)
                {
                    var cell = lot.route[i];
                    var delta = cell - c.cell;
                    bool end = i == lot.route.Length - 1;
                    if ((cell - prev).sqrMagnitude != 1 || delta.sqrMagnitude > Radius * Radius ||
                        end != ((delta.x & 1) == 0 && (delta.y & 1) == 0)) return false;
                    if ((end || roads.Add(cell)) && !occupied.Add(cell)) return false;
                    prev = cell;
                }
            }
            return true;
        }

        private void Settle(Contact c)
        {
            if (c.lots == null || c.lots.Length == 0)
            {
                var lots = new List<Lot>();
                PlanDistrict(c.cell, DistrictTrees(), lots);
                c.lots = lots.ToArray();
            }
            var cells = new HashSet<Vector2Int>();
            foreach (var lot in c.lots)
            {
                cells.UnionWith(lot.route);
                village.Terrain.DistrictPlots.Add((Vector3Int)lot.route[lot.route.Length - 1]);
            }
            cells.Add(c.cell);
            foreach (var cell in cells)
            {
                if (cell != c.cell) village.ReserveDiscovery((Vector3Int)cell);
                village.Terrain.DistrictCells.Add((Vector3Int)cell);
            }
            village.Exploration.RevealDistrict(c.cell, Radius);
            c.city.PlaceDistrict(c.site.marker, c.cell, c.lots);
        }

        internal void DisplayDistricts(Camera camera)
        {
            if (camera == null) return;
            Vector2 point = camera.transform.position;
            float range = camera.orthographicSize + Radius + 2;
            foreach (var c in contacts)
            {
                if (c?.site == null) continue;
                Vector2 delta = point - (Vector2)c.site.marker.position;
                bool visible = Mathf.Abs(delta.y) <= range &&
                    Mathf.Abs(delta.x) <= camera.orthographicSize * camera.aspect + Radius + 2;
                c.city.DisplayDistrict(visible, Raid?.City == c.city ? Raid.Data.troops.Length : 0);
            }
        }

        public Vector2 CityCenter(int id) => contacts[id].site.marker.position;
    }
}
