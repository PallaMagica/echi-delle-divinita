#if ECHI_BENCHMARK
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeBootstrap
    {
        // Only used in a disposable playtest scene. Build connected lots without
        // waiting for deliveries or simulating construction before each sample.
        internal Vector2[] PopulateDistrict(int target)
        {
            var map = Terrain.GroundTilemap;
            var center = map.WorldToCell(VillageCenter);
            var streets = new HashSet<Vector3Int>(reservedPathCells.Where(p => !reservedHouseCells.Contains(p)));
            var frontier = new Queue<Vector3Int>(streets.OrderBy(p => p.x).ThenBy(p => p.y));
            var parent = new Dictionary<Vector3Int, Vector3Int>();
            var seen = new HashSet<Vector3Int>(streets);
            var steps = new[] { Vector3Int.right, Vector3Int.up, Vector3Int.left, Vector3Int.down };
            int beds = houses.Sum(h => h.Beds);
            int added = 0;
            while (frontier.Count > 0 && beds < target)
            {
                var cell = frontier.Dequeue();
                foreach (var step in steps)
                {
                    var next = cell + step;
                    if (!seen.Add(next) || !FreeDistrictCell(next) || Terrain.IsFarmlandCell(next) ||
                        Terrain.HasTreeAt(next) || !Terrain.IsVillageTerrainCell(next) ||
                        Terrain.DecorationTilemap.HasTile(next) || Terrain.HasDistrictResource(next)) continue;
                    var delta = next - center;
                    if ((delta.x & 1) != 0 || (delta.y & 1) != 0 ||
                        !AutomaticVillageLayout.HasHouseSpacing(next, reservedHouseCells, Terrain))
                    {
                        parent[next] = cell;
                        frontier.Enqueue(next);
                        continue;
                    }

                    var path = new List<Vector3Int>();
                    for (var p = cell; ; p = parent[p])
                    {
                        path.Add(p);
                        if (!streets.Add(p)) break;
                    }
                    var kind = (added++ % 27) switch
                    {
                        0 => VillageBuilding.Well, 1 => VillageBuilding.Latrine, _ => VillageBuilding.House
                    };
                    var position = map.GetCellCenterWorld(next);
                    var plan = new AutomaticVillageLayout.Plan
                    {
                        HouseWorldPosition = position, EntranceCell = cell, FootprintCells = new[] { next },
                        PathCells = path, VisualOffset = AutomaticVillageLayout.GetHouseVisualOffset(next, Terrain.Seed)
                    };
                    var site = CreateSite(kind, position, plan);
                    site.Restore(new VillageSnapshot.Site { state = ConstructionState.Complete, stone = kind == VillageBuilding.House });
                    Development.RegisterBuilding(site, false);
                    beds += site.Beds;
                    if (beds >= target) break;
                }
            }
            if (beds < target) throw new System.InvalidOperationException($"Only {beds} connected beds for {target}");
            while (population.Capacity < beds) population.AddHouse();
            while (population.Current < target)
            {
                population.RecordBirth();
                AddResident(true);
            }
            Life.AssignHomes(workers);
            Life.SettleFamilies();
            var stops = streets.OrderBy(p => p.x).ThenBy(p => p.y).Select(p => (Vector2)map.GetCellCenterWorld(p)).ToArray();
            Debug.Log($"DISTRICT n={target} houses={houses.Count} beds={beds} streets={stops.Length} sites={Jobs.Constructions.Count}");
            return stops;
        }
    }
}
#endif
