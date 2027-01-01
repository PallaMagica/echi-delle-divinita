using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Echi.Gameplay
{
    /// <summary>Site plans own the routes. Only prepared cells can receive road work.</summary>
    internal sealed class VillageRoads
    {
        [System.Serializable]
        internal sealed class Segment
        {
            public Vector3Int cell;
            public int level;
            public float seconds;
            [System.NonSerialized] public int owner;
            [System.NonSerialized] public float retryAt;
        }

        private const float WorkSeconds = 2f;
        private static readonly Vector3Int[] Directions =
            { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        private readonly Dictionary<Vector3Int, Segment> segments = new Dictionary<Vector3Int, Segment>();
        private readonly List<Vector3Int> entrances = new List<Vector3Int>();
        private Dictionary<Vector3Int, int> demand;
        private readonly Tile[] tiles = new Tile[3 * 3 * 16];
        private readonly Texture2D sheet = Resources.Load<Texture2D>("village_roads");
        private readonly Tilemap map;
        private readonly Vector3Int center;
        private readonly VillageDevelopment development;

        internal VillageRoads(Tilemap map, Vector2 fire, VillageDevelopment development)
        {
            this.map = map;
            center = map.WorldToCell(fire);
            this.development = development;
        }

        internal int Count => segments.Count;
        internal IEnumerable<Vector3Int> Cells => segments.Keys;

        internal void Lay(IReadOnlyList<Vector3Int> route)
        {
            if (route.Count == 0) return;
            entrances.Add(route[0]);
            demand = null;
            foreach (var cell in route)
            {
                if (segments.ContainsKey(cell)) continue;
                segments.Add(cell, new Segment { cell = cell, level = 1 });
                Draw(cell);
                foreach (var direction in Directions) Draw(cell + direction);
            }
        }

        private void Draw(Vector3Int cell)
        {
            if (!segments.TryGetValue(cell, out var road)) return;
            int mask = 0;
            for (int i = 0; i < Directions.Length; i++)
                if (segments.ContainsKey(cell + Directions[i])) mask |= 1 << i;

            int variant = (int)((uint)(cell.x * 73856093 ^ cell.y * 19349663) % 3);
            int row = (road.level - 1) * 3 + variant;
            int index = row * 16 + mask;
            if (tiles[index] == null)
            {
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.colliderType = Tile.ColliderType.None;
                tile.sprite = Sprite.Create(sheet, new Rect(mask * 16, sheet.height - (row + 1) * 16, 16, 16),
                    new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
                tiles[index] = tile;
            }
            map.SetTile(cell, tiles[index]);
        }

        internal Segment Claim(int worker)
        {
            int target = Mathf.Min(3, development.Era);
            if (target <= 1) return null;
            demand ??= AutomaticVillageLayout.RoadDemand(center, segments.Keys, entrances);
            Segment best = null;
            int bestRank = -1;
            int nearest = int.MaxValue;
            foreach (var road in segments.Values)
            {
                if (road.level >= target || road.owner != 0 || road.retryAt > Time.time) continue;
                int distance = (road.cell - center).sqrMagnitude;
                demand.TryGetValue(road.cell, out var served);
                // Finish the square first, then trunks, neighbourhood streets and individual paths.
                int rank = distance <= 2 ? 3 : served >= 6 ? 2 : served >= 2 ? 1 : 0;
                if (rank < bestRank || (rank == bestRank && distance >= nearest)) continue;
                bestRank = rank;
                best = road;
                nearest = distance;
            }
            if (best != null) best.owner = worker;
            return best;
        }

        internal bool Advance(Segment road, float delta)
        {
            road.seconds += delta;
            if (road.seconds < WorkSeconds) return false;
            road.seconds = 0;
            road.level++;
            Draw(road.cell);
            return true;
        }

        internal Segment[] Capture() => segments.Values.Where(s => s.level > 1 || s.seconds > 0)
            .Select(s => new Segment { cell = s.cell, level = s.level, seconds = s.seconds }).ToArray();

        internal void Restore(Segment[] saved)
        {
            if (saved == null) return;
            foreach (var item in saved)
            {
                if (item == null || !segments.TryGetValue(item.cell, out var road)) continue;
                road.level = Mathf.Clamp(item.level, 1, 3);
                road.seconds = Mathf.Clamp(item.seconds, 0, WorkSeconds);
                Draw(item.cell);
            }
        }

        internal void Dispose()
        {
            foreach (var tile in tiles)
            {
                if (tile == null) continue;
                Object.Destroy(tile.sprite);
                Object.Destroy(tile);
            }
        }
    }
}
