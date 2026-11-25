using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Echi.Gameplay
{
    /// <summary>
    /// Chooses a compact house lot and connects its entrance to a shared
    /// trailhead beside the campfire, reusing existing path cells when useful.
    /// Planning is read only: callers clear obstacles before painting paths.
    /// </summary>
    public static class AutomaticVillageLayout
    {
        private const int SearchRadius = 12;
        private const int RouteRadius = 20;
        private static readonly Vector3Int[] Directions =
        {
            new Vector3Int(0, -1, 0), new Vector3Int(-1, 0, 0),
            new Vector3Int(1, 0, 0), new Vector3Int(0, 1, 0)
        };

        public sealed class Plan
        {
            public Vector3 HouseWorldPosition { get; internal set; }
            public Vector3Int EntranceCell { get; internal set; }
            public IReadOnlyList<Vector3Int> FootprintCells { get; internal set; }
            public IReadOnlyList<Vector3Int> PathCells { get; internal set; }
            public IReadOnlyList<TreeResource> TreeObstacles { get; internal set; }
            public IReadOnlyList<Vector3Int> DecorationCells { get; internal set; }
        }

        private sealed class Candidate
        {
            public Vector3Int Origin;
            public Vector3Int[] Footprint;
            public Vector3Int Entrance;
            public float PreliminaryScore;
            public float LowerBound;
        }

        private struct QueueEntry
        {
            public Vector3Int Cell;
            public float Cost;
            public float Priority;
            public QueueEntry(Vector3Int cell, float cost, float priority)
            {
                Cell = cell;
                Cost = cost;
                Priority = priority;
            }
        }

        /// <summary>Finds a 2x2 footprint with an orthogonal route to the shared trailhead.</summary>
        public static bool TryPlanHouse(Vector3 campfireWorld, Vector3 storageWorld,
            InfiniteBiomeWorld world, Tilemap baseMap, Tilemap decorMap, Tilemap pathMap,
            IReadOnlyList<TreeResource> trees, out Plan plan)
        {
            return TryPlanHouse(campfireWorld, storageWorld, world, baseMap, decorMap,
                pathMap, trees, null, null, out plan);
        }

        /// <summary>Plans another house while excluding existing and pending building cells.</summary>
        public static bool TryPlanHouse(Vector3 campfireWorld, Vector3 storageWorld,
            InfiniteBiomeWorld world, Tilemap baseMap, Tilemap decorMap, Tilemap pathMap,
            IReadOnlyList<TreeResource> trees, IReadOnlyCollection<Vector3Int> reservedFootprintCells,
            out Plan plan)
        {
            return TryPlanHouse(campfireWorld, storageWorld, world, baseMap, decorMap,
                pathMap, trees, reservedFootprintCells, null, out plan);
        }

        /// <summary>Excludes buildings and pending paths from new lots while reusing paths for routes.</summary>
        public static bool TryPlanHouse(Vector3 campfireWorld, Vector3 storageWorld,
            InfiniteBiomeWorld world, Tilemap baseMap, Tilemap decorMap, Tilemap pathMap,
            IReadOnlyList<TreeResource> trees, IReadOnlyCollection<Vector3Int> reservedFootprintCells,
            IReadOnlyCollection<Vector3Int> reservedPathCells, out Plan plan)
        {
            plan = null;
            if (world == null || baseMap == null || pathMap == null) return false;
            var campfire = baseMap.WorldToCell(campfireWorld);
            var storage = baseMap.WorldToCell(storageWorld);
            var reserved = reservedFootprintCells == null
                ? new HashSet<Vector3Int>() : new HashSet<Vector3Int>(reservedFootprintCells);
            var plannedPaths = reservedPathCells == null
                ? new HashSet<Vector3Int>() : new HashSet<Vector3Int>(reservedPathCells);
            var treeCells = IndexTreeCanopies(baseMap, trees, campfire);
            if (!TryFindTrailhead(campfire, storage, world, baseMap, decorMap, reserved,
                    out var trailhead)) return false;
            // Reserve the same outer-ring cell during this search too: no house
            // may occupy the junction where all later paths will meet.
            plannedPaths.Add(trailhead);
            var terrainCache = new Dictionary<Vector3Int, bool>();
            var candidates = new List<Candidate>();

            for (var radius = 3; radius <= SearchRadius; radius++)
            for (var dy = -radius; dy <= radius; dy++)
            for (var dx = -radius; dx <= radius; dx++)
            {
                if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius) continue;
                var origin = new Vector3Int(campfire.x + dx, campfire.y + dy, 0);
                var footprint = new[] { origin, origin + Vector3Int.right,
                    origin + Vector3Int.up, origin + Vector3Int.right + Vector3Int.up };
                var eligible = true;
                var decorations = 0;
                var coveredTrees = new HashSet<TreeResource>();
                foreach (var cell in footprint)
                {
                    if (!IsTerrainCached(cell, world, baseMap, terrainCache) || IsReservedCore(cell, campfire, storage) ||
                        reserved.Contains(cell) || plannedPaths.Contains(cell) ||
                        pathMap.HasTile(cell) || IsPermanentDecoration(cell, decorMap))
                    {
                        eligible = false;
                        break;
                    }
                    if (decorMap != null && decorMap.HasTile(cell)) decorations++;
                    if (treeCells.TryGetValue(cell, out var occupants))
                        foreach (var tree in occupants) coveredTrees.Add(tree);
                }
                if (!eligible) continue;

                // Consider all four entrances; each is a separate candidate so
                // the route can favor an existing road on any side of the house.
                var entrances = new[]
                {
                    origin + new Vector3Int(1, -1, 0), origin + new Vector3Int(-1, 0, 0),
                    origin + new Vector3Int(2, 0, 0), origin + new Vector3Int(0, 2, 0)
                };
                foreach (var entrance in entrances)
                {
                    if (!IsTerrainCached(entrance, world, baseMap, terrainCache) ||
                        IsReservedCore(entrance, campfire, storage) ||
                        reserved.Contains(entrance) ||
                        IsPermanentDecoration(entrance, decorMap)) continue;
                    var centerDistance = Mathf.Abs(origin.x - campfire.x) + Mathf.Abs(origin.y - campfire.y);
                    candidates.Add(new Candidate
                    {
                        Origin = origin, Footprint = footprint, Entrance = entrance,
                        PreliminaryScore = centerDistance * .35f + decorations * 4f + coveredTrees.Count * 7f
                    });
                }
            }

            // The terrain and path costs are shared by every lot. Solve the
            // route network once instead of running A* for every entrance.
            BuildRouteField(campfire, trailhead, storage, world, baseMap, decorMap,
                pathMap, treeCells, reserved, plannedPaths, terrainCache,
                out var fieldCosts, out var nextToTrailhead);
            candidates.RemoveAll(candidate => !fieldCosts.TryGetValue(candidate.Entrance, out _));
            foreach (var candidate in candidates)
                candidate.LowerBound = candidate.PreliminaryScore + fieldCosts[candidate.Entrance];
            candidates.Sort((a, b) =>
            {
                var score = a.LowerBound.CompareTo(b.LowerBound);
                return score != 0 ? score : CompareCell(a.Origin, b.Origin) != 0
                    ? CompareCell(a.Origin, b.Origin) : CompareCell(a.Entrance, b.Entrance);
            });

            var bestScore = float.MaxValue;
            var fallbackSearches = 0;
            var fallbackOrigins = new HashSet<Vector3Int>();
            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate.LowerBound >= bestScore) break;
                var routeCost = fieldCosts[candidate.Entrance];
                if (!TryTraceFieldRoute(candidate, trailhead, nextToTrailhead, out var route))
                {
                    // A lot can block its own shortest route. Only a few such
                    // distinct lots need a local search around the footprint.
                    if (!fallbackOrigins.Add(candidate.Origin) || fallbackSearches++ >= 12 ||
                        !TryRoute(candidate, campfire, trailhead, storage, world, baseMap, decorMap,
                            pathMap, treeCells, reserved, plannedPaths, terrainCache,
                            out route, out routeCost)) continue;
                }
                var footprintTrees = new HashSet<TreeResource>();
                var decorationCells = new HashSet<Vector3Int>();
                foreach (var cell in candidate.Footprint)
                    CollectObstacles(cell, decorMap, treeCells, footprintTrees, decorationCells);
                foreach (var cell in route)
                    CollectObstacles(cell, decorMap, treeCells, footprintTrees, decorationCells);
                var totalScore = candidate.PreliminaryScore + routeCost +
                    footprintTrees.Count * 2f + decorationCells.Count * 1.5f;
                if (totalScore >= bestScore) continue;

                bestScore = totalScore;
                var lowerLeft = baseMap.GetCellCenterWorld(candidate.Origin);
                var upperRight = baseMap.GetCellCenterWorld(candidate.Origin + Vector3Int.right + Vector3Int.up);
                var orderedTrees = new List<TreeResource>(footprintTrees);
                orderedTrees.Sort((a, b) => CompareCell(baseMap.WorldToCell(a.transform.position),
                    baseMap.WorldToCell(b.transform.position)));
                var orderedDecorations = new List<Vector3Int>(decorationCells);
                orderedDecorations.Sort(CompareCell);
                plan = new Plan
                {
                    HouseWorldPosition = (lowerLeft + upperRight) * .5f,
                    EntranceCell = candidate.Entrance,
                    FootprintCells = candidate.Footprint,
                    PathCells = route,
                    TreeObstacles = orderedTrees,
                    DecorationCells = orderedDecorations
                };
            }
            return plan != null;
        }

        private static void BuildRouteField(Vector3Int campfire, Vector3Int trailhead, Vector3Int storage,
            InfiniteBiomeWorld world, Tilemap baseMap, Tilemap decorMap, Tilemap pathMap,
            Dictionary<Vector3Int, List<TreeResource>> trees, HashSet<Vector3Int> reserved,
            HashSet<Vector3Int> plannedPaths, Dictionary<Vector3Int, bool> terrainCache,
            out Dictionary<Vector3Int, float> costs, out Dictionary<Vector3Int, Vector3Int> nextToTrailhead)
        {
            costs = new Dictionary<Vector3Int, float> { { trailhead, 0f } };
            nextToTrailhead = new Dictionary<Vector3Int, Vector3Int>();
            var frontier = new List<QueueEntry> { new QueueEntry(trailhead, 0f, 0f) };
            while (frontier.Count > 0)
            {
                var current = PopCheapest(frontier);
                if (current.Cost > costs[current.Cell] + .0001f) continue;
                // In the reverse search, entering current from a neighbour
                // pays the same tile cost as the forward A* search.
                var step = pathMap.HasTile(current.Cell) || plannedPaths.Contains(current.Cell) ? .25f : 1f;
                if (decorMap != null && decorMap.HasTile(current.Cell)) step += 2.5f;
                if (trees.TryGetValue(current.Cell, out var occupants)) step += occupants.Count * 5f;
                foreach (var direction in Directions)
                {
                    var next = current.Cell + direction;
                    if (Mathf.Abs(next.x - campfire.x) > RouteRadius ||
                        Mathf.Abs(next.y - campfire.y) > RouteRadius || reserved.Contains(next) ||
                        IsInsideCampfireClearing(next, campfire) || IsStorageCore(next, storage) ||
                        !IsTerrainCached(next, world, baseMap, terrainCache) ||
                        IsPermanentDecoration(next, decorMap)) continue;
                    var cost = current.Cost + step;
                    if (costs.TryGetValue(next, out var old) && old <= cost + .0001f) continue;
                    costs[next] = cost;
                    nextToTrailhead[next] = current.Cell;
                    Push(frontier, new QueueEntry(next, cost, cost));
                }
            }
        }

        private static bool TryTraceFieldRoute(Candidate candidate, Vector3Int trailhead,
            Dictionary<Vector3Int, Vector3Int> nextToTrailhead, out List<Vector3Int> route)
        {
            route = new List<Vector3Int>();
            var cell = candidate.Entrance;
            while (true)
            {
                foreach (var blocked in candidate.Footprint)
                    if (cell == blocked) return false;
                route.Add(cell);
                if (cell == trailhead) return true;
                if (!nextToTrailhead.TryGetValue(cell, out var next)) return false;
                cell = next;
            }
        }

        private static bool IsTerrainCached(Vector3Int cell, InfiniteBiomeWorld world, Tilemap map,
            Dictionary<Vector3Int, bool> cache)
        {
            if (cache.TryGetValue(cell, out var valid)) return valid;
            valid = IsTerrain(cell, world, map);
            cache[cell] = valid;
            return valid;
        }

        private static bool TryRoute(Candidate candidate, Vector3Int campfire, Vector3Int trailhead,
            Vector3Int storage,
            InfiniteBiomeWorld world, Tilemap baseMap, Tilemap decorMap, Tilemap pathMap,
            Dictionary<Vector3Int, List<TreeResource>> trees, HashSet<Vector3Int> reserved,
            HashSet<Vector3Int> plannedPaths, Dictionary<Vector3Int, bool> terrainCache,
            out List<Vector3Int> route, out float routeCost)
        {
            route = null;
            routeCost = 0f;
            var blocked = new HashSet<Vector3Int>(reserved);
            blocked.UnionWith(candidate.Footprint);
            var frontier = new List<QueueEntry>
                { new QueueEntry(candidate.Entrance, 0f, Heuristic(candidate.Entrance, trailhead)) };
            var costs = new Dictionary<Vector3Int, float> { { candidate.Entrance, 0f } };
            var previous = new Dictionary<Vector3Int, Vector3Int>();
            while (frontier.Count > 0)
            {
                var current = PopCheapest(frontier);
                if (current.Cost > costs[current.Cell] + .0001f) continue;
                if (current.Cell == trailhead)
                {
                    routeCost = current.Cost;
                    route = new List<Vector3Int>();
                    var cursor = current.Cell;
                    route.Add(cursor);
                    while (previous.TryGetValue(cursor, out var parent))
                    {
                        cursor = parent;
                        route.Add(cursor);
                    }
                    route.Reverse();
                    return true;
                }
                foreach (var direction in Directions)
                {
                    var next = current.Cell + direction;
                    if (Mathf.Abs(next.x - campfire.x) > RouteRadius ||
                        Mathf.Abs(next.y - campfire.y) > RouteRadius || blocked.Contains(next) ||
                        IsInsideCampfireClearing(next, campfire) ||
                        IsStorageCore(next, storage) ||
                        !IsTerrainCached(next, world, baseMap, terrainCache) ||
                        IsPermanentDecoration(next, decorMap)) continue;
                    var step = pathMap.HasTile(next) || plannedPaths.Contains(next) ? .25f : 1f;
                    if (decorMap != null && decorMap.HasTile(next)) step += 2.5f;
                    if (trees.TryGetValue(next, out var occupants)) step += occupants.Count * 5f;
                    var cost = current.Cost + step;
                    if (costs.TryGetValue(next, out var old) && old <= cost + .0001f) continue;
                    costs[next] = cost;
                    previous[next] = current.Cell;
                    Push(frontier, new QueueEntry(next, cost, cost + Heuristic(next, trailhead)));
                }
            }
            return false;
        }

        private static bool TryFindTrailhead(Vector3Int campfire, Vector3Int storage,
            InfiniteBiomeWorld world, Tilemap baseMap, Tilemap decorMap,
            HashSet<Vector3Int> reserved, out Vector3Int trailhead)
        {
            // A single deterministic junction keeps every house on the same
            // network while leaving a full clear tile around the fire sprite.
            var accessible = new HashSet<Vector3Int> { campfire };
            var queue = new Queue<Vector3Int>();
            queue.Enqueue(campfire);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var direction in Directions)
                {
                    var next = current + direction;
                    if (Mathf.Abs(next.x - campfire.x) > 2 ||
                        Mathf.Abs(next.y - campfire.y) > 2 || accessible.Contains(next) ||
                        IsStorageCore(next, storage) || !IsTerrain(next, world, baseMap) ||
                        IsPermanentDecoration(next, decorMap)) continue;
                    accessible.Add(next);
                    queue.Enqueue(next);
                }
            }
            var offsets = new[]
            {
                new Vector3Int(0, 2, 0), new Vector3Int(-2, 0, 0),
                new Vector3Int(2, 0, 0), new Vector3Int(0, -2, 0),
                new Vector3Int(-1, 2, 0), new Vector3Int(1, 2, 0),
                new Vector3Int(-2, 1, 0), new Vector3Int(-2, -1, 0),
                new Vector3Int(2, 1, 0), new Vector3Int(2, -1, 0),
                new Vector3Int(-1, -2, 0), new Vector3Int(1, -2, 0),
                new Vector3Int(-2, 2, 0), new Vector3Int(2, 2, 0),
                new Vector3Int(-2, -2, 0), new Vector3Int(2, -2, 0)
            };
            foreach (var offset in offsets)
            {
                var cell = campfire + offset;
                if (!accessible.Contains(cell) || reserved.Contains(cell) || IsStorageCore(cell, storage) ||
                    !IsTerrain(cell, world, baseMap) || IsPermanentDecoration(cell, decorMap))
                    continue;
                trailhead = cell;
                return true;
            }
            trailhead = default;
            return false;
        }

        private static bool IsInsideCampfireClearing(Vector3Int cell, Vector3Int campfire)
        {
            return Mathf.Abs(cell.x - campfire.x) <= 1 &&
                Mathf.Abs(cell.y - campfire.y) <= 1;
        }

        private static Dictionary<Vector3Int, List<TreeResource>> IndexTreeCanopies(Tilemap map,
            IReadOnlyList<TreeResource> trees, Vector3Int campfire)
        {
            var index = new Dictionary<Vector3Int, List<TreeResource>>();
            if (trees == null) return index;
            foreach (var tree in trees)
            {
                if (tree == null) continue;
                var renderer = tree.GetComponent<SpriteRenderer>();
                var bounds = renderer != null && renderer.sprite != null
                    ? renderer.bounds : new Bounds(tree.transform.position, Vector3.one);
                var min = map.WorldToCell(bounds.min);
                var max = map.WorldToCell(bounds.max);
                if (max.x < campfire.x - RouteRadius || min.x > campfire.x + RouteRadius ||
                    max.y < campfire.y - RouteRadius || min.y > campfire.y + RouteRadius) continue;
                for (var y = min.y; y <= max.y; y++)
                for (var x = min.x; x <= max.x; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (!index.TryGetValue(cell, out var occupants))
                    {
                        occupants = new List<TreeResource>();
                        index.Add(cell, occupants);
                    }
                    occupants.Add(tree);
                }
            }
            return index;
        }

        private static void CollectObstacles(Vector3Int cell, Tilemap decorMap,
            Dictionary<Vector3Int, List<TreeResource>> trees, HashSet<TreeResource> treeSet,
            HashSet<Vector3Int> decorationSet)
        {
            if (decorMap != null && decorMap.HasTile(cell)) decorationSet.Add(cell);
            if (trees.TryGetValue(cell, out var occupants))
                foreach (var tree in occupants) treeSet.Add(tree);
        }

        private static bool IsTerrain(Vector3Int cell, InfiniteBiomeWorld world, Tilemap map)
        {
            return map.HasTile(cell) && world.IsVillageTerrainCell(cell);
        }

        private static bool IsPermanentDecoration(Vector3Int cell, Tilemap decorations)
        {
            var tile = decorations == null ? null : decorations.GetTile(cell);
            return tile != null && tile.name.StartsWith("buildings_", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsReservedCore(Vector3Int cell, Vector3Int campfire, Vector3Int storage)
        {
            return Mathf.Abs(cell.x - campfire.x) <= 1 && Mathf.Abs(cell.y - campfire.y) <= 1 ||
                IsStorageCore(cell, storage);
        }

        private static bool IsStorageCore(Vector3Int cell, Vector3Int storage)
        {
            return Mathf.Abs(cell.x - storage.x) <= 1 && Mathf.Abs(cell.y - storage.y) <= 1;
        }

        private static int CompareCell(Vector3Int a, Vector3Int b)
        {
            var y = a.y.CompareTo(b.y);
            return y != 0 ? y : a.x.CompareTo(b.x);
        }

        private static float Heuristic(Vector3Int cell, Vector3Int campfire)
        {
            // Every traversable step costs at least .25 on an existing path.
            return (Mathf.Abs(cell.x - campfire.x) + Mathf.Abs(cell.y - campfire.y)) * .25f;
        }

        private static void Push(List<QueueEntry> heap, QueueEntry entry)
        {
            heap.Add(entry);
            var child = heap.Count - 1;
            while (child > 0)
            {
                var parent = (child - 1) / 2;
                if (CompareEntry(heap[parent], entry) <= 0) break;
                heap[child] = heap[parent];
                child = parent;
            }
            heap[child] = entry;
        }

        private static QueueEntry PopCheapest(List<QueueEntry> heap)
        {
            var result = heap[0];
            var last = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            if (heap.Count == 0) return result;
            var parent = 0;
            while (true)
            {
                var child = parent * 2 + 1;
                if (child >= heap.Count) break;
                if (child + 1 < heap.Count && CompareEntry(heap[child + 1], heap[child]) < 0) child++;
                if (CompareEntry(last, heap[child]) <= 0) break;
                heap[parent] = heap[child];
                parent = child;
            }
            heap[parent] = last;
            return result;
        }

        private static int CompareEntry(QueueEntry a, QueueEntry b)
        {
            var priority = a.Priority.CompareTo(b.Priority);
            if (priority != 0) return priority;
            var cost = a.Cost.CompareTo(b.Cost);
            return cost != 0 ? cost : CompareCell(a.Cell, b.Cell);
        }
    }
}
