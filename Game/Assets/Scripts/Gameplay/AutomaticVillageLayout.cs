using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Echi.Gameplay
{
    /// <summary>
    /// Chooses a compact house lot and connects its entrance to a shared
    /// campfire cell, preserving connected paths as the village expands.
    /// Planning is read only: callers clear obstacles before painting paths.
    /// </summary>
    public static class AutomaticVillageLayout
    {
        private static readonly int[] SearchRadii = { 12, 24, 32 };
        // Biomes are immutable within a world session. Keep their answers across house orders;
        // a weak key releases the cache when the scene's world is discarded.
        private static readonly ConditionalWeakTable<InfiniteBiomeWorld, Dictionary<Vector3Int, bool>> TerrainCaches =
            new ConditionalWeakTable<InfiniteBiomeWorld, Dictionary<Vector3Int, bool>>();
        private static readonly Vector3Int[] Directions =
        {
            new Vector3Int(0, -1, 0), new Vector3Int(-1, 0, 0),
            new Vector3Int(1, 0, 0), new Vector3Int(0, 1, 0)
        };

        /// <summary>The eight road cells bordering the fire's single cell, in perimeter order.</summary>
        public static List<Vector3Int> GetCampfireRing(Vector3Int campfire)
        {
            return new List<Vector3Int>
            {
                campfire + new Vector3Int(-1, -1, 0), campfire + Vector3Int.down,
                campfire + new Vector3Int(1, -1, 0), campfire + Vector3Int.right,
                campfire + new Vector3Int(1, 1, 0), campfire + Vector3Int.up,
                campfire + new Vector3Int(-1, 1, 0), campfire + Vector3Int.left
            };
        }

        // Keep four narrow exits available as the ring fills with single-cell homes.
        // These are future passage reservations, not prepainted roads through the map.
        public static bool IsExpansionCorridor(Vector3Int cell, Vector3Int campfire) =>
            cell.x == campfire.x || cell.y == campfire.y;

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

        /// <summary>Finds a one-cell footprint with an orthogonal route to the campfire ring.</summary>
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
            var terrainCache = new Dictionary<Vector3Int, bool>();
            foreach (var radius in SearchRadii)
                if (TryPlanHouseInRadius(campfireWorld, storageWorld, world, baseMap, decorMap, pathMap,
                        trees, reservedFootprintCells, reservedPathCells, radius, terrainCache, out plan)) return true;
            plan = null;
            return false;
        }

        private static bool TryPlanHouseInRadius(Vector3 campfireWorld, Vector3 storageWorld,
            InfiniteBiomeWorld world, Tilemap baseMap, Tilemap decorMap, Tilemap pathMap,
            IReadOnlyList<TreeResource> trees, IReadOnlyCollection<Vector3Int> reservedFootprintCells,
            IReadOnlyCollection<Vector3Int> reservedPathCells, int searchRadius,
            Dictionary<Vector3Int, bool> terrainCache, out Plan plan)
        {
            plan = null;
            if (world == null || baseMap == null || pathMap == null) return false;
            var routeRadius = searchRadius + 8;
            var campfire = baseMap.WorldToCell(campfireWorld);
            var storage = baseMap.WorldToCell(storageWorld);
            var reserved = reservedFootprintCells == null
                ? new HashSet<Vector3Int>() : new HashSet<Vector3Int>(reservedFootprintCells);
            var plannedPaths = reservedPathCells == null
                ? new HashSet<Vector3Int>() : new HashSet<Vector3Int>(reservedPathCells);
            var ring = GetCampfireRing(campfire);
            foreach (var cell in ring)
                if (reserved.Contains(cell) || IsStorageCore(cell, storage) ||
                    !IsTerrainCached(cell, world, baseMap, terrainCache) || IsPermanentDecoration(cell, decorMap))
                    return false;
            plannedPaths.UnionWith(ring);
            var treeCells = IndexTreeCanopies(baseMap, trees, campfire, routeRadius);
            // Routes reach the fire itself from any side. Only its own cell is reserved.
            var trailhead = campfire;
            BuildRouteField(campfire, trailhead, storage, world, baseMap, decorMap,
                pathMap, treeCells, reserved, plannedPaths, terrainCache, routeRadius,
                out var fieldCosts, out var nextToTrailhead);
            if (!TryFindStorageAccess(campfire, storage, fieldCosts, nextToTrailhead, out var serviceRoute))
                return false;
            var protectedAccess = new HashSet<Vector3Int>(serviceRoute);
            var candidates = new List<Candidate>();

            for (var radius = 1; radius <= searchRadius; radius++)
            for (var dy = -radius; dy <= radius; dy++)
            for (var dx = -radius; dx <= radius; dx++)
            {
                if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius) continue;
                var origin = new Vector3Int(campfire.x + dx, campfire.y + dy, 0);
                var footprint = new[] { origin };
                var eligible = true;
                var decorations = 0;
                var coveredTrees = new HashSet<TreeResource>();
                foreach (var cell in footprint)
                {
                    if (!IsTerrainCached(cell, world, baseMap, terrainCache) || IsReservedCore(cell, campfire, storage) ||
                        IsExpansionCorridor(cell, campfire) ||
                        reserved.Contains(cell) || plannedPaths.Contains(cell) || protectedAccess.Contains(cell) ||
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
                    origin + Vector3Int.down, origin + Vector3Int.left,
                    origin + Vector3Int.right, origin + Vector3Int.up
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
            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate.LowerBound >= bestScore) break;
                var routeCost = fieldCosts[candidate.Entrance];
                if (!TryTraceFieldRoute(candidate, trailhead, nextToTrailhead, out var route))
                {
                    // Each entrance can have a different detour around its own lot.
                    if (!TryRoute(candidate, campfire, trailhead, storage, world, baseMap, decorMap,
                            pathMap, treeCells, reserved, plannedPaths, terrainCache, routeRadius,
                            out route, out routeCost)) continue;
                }
                // Keep the fire visible: the connection ends beside it, without a road underneath.
                route.Remove(campfire);
                foreach (var cell in ring)
                    if (!route.Contains(cell)) route.Add(cell);
                foreach (var cell in serviceRoute)
                    if (!route.Contains(cell)) route.Add(cell);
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
                var orderedTrees = new List<TreeResource>(footprintTrees);
                orderedTrees.Sort((a, b) => CompareCell(baseMap.WorldToCell(a.transform.position),
                    baseMap.WorldToCell(b.transform.position)));
                var orderedDecorations = new List<Vector3Int>(decorationCells);
                orderedDecorations.Sort(CompareCell);
                plan = new Plan
                {
                    HouseWorldPosition = baseMap.GetCellCenterWorld(candidate.Origin),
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
            HashSet<Vector3Int> plannedPaths, Dictionary<Vector3Int, bool> terrainCache, int routeRadius,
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
                    var cost = current.Cost + step;
                    // Reject an already cheaper route before calling into Tilemaps.
                    if (costs.TryGetValue(next, out var old) && old <= cost + .0001f) continue;
                    if (Mathf.Abs(next.x - campfire.x) > routeRadius ||
                        Mathf.Abs(next.y - campfire.y) > routeRadius || reserved.Contains(next) ||
                        IsInsideCampfireClearing(next, campfire) || IsStorageCore(next, storage) ||
                        !IsTerrainCached(next, world, baseMap, terrainCache) ||
                        IsPermanentDecoration(next, decorMap)) continue;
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
            // Within one order, avoid repeated native Tilemap calls too. Only biome suitability
            // survives across orders: unloading must never leave a cached, buildable ghost tile.
            valid = false;
            if (map.HasTile(cell))
            {
                var remembered = TerrainCaches.GetOrCreateValue(world);
                if (!remembered.TryGetValue(cell, out valid))
                {
                    valid = world.IsVillageTerrainCell(cell);
                    remembered[cell] = valid;
                }
            }
            cache[cell] = valid;
            return valid;
        }

        private static bool TryRoute(Candidate candidate, Vector3Int campfire, Vector3Int trailhead,
            Vector3Int storage,
            InfiniteBiomeWorld world, Tilemap baseMap, Tilemap decorMap, Tilemap pathMap,
            Dictionary<Vector3Int, List<TreeResource>> trees, HashSet<Vector3Int> reserved,
            HashSet<Vector3Int> plannedPaths, Dictionary<Vector3Int, bool> terrainCache, int routeRadius,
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
                    if (Mathf.Abs(next.x - campfire.x) > routeRadius ||
                        Mathf.Abs(next.y - campfire.y) > routeRadius || blocked.Contains(next) ||
                        (next != trailhead && IsInsideCampfireClearing(next, campfire)) ||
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

        private static bool IsInsideCampfireClearing(Vector3Int cell, Vector3Int campfire)
        {
            return cell == campfire;
        }

        private static bool TryFindStorageAccess(Vector3Int campfire, Vector3Int storage,
            Dictionary<Vector3Int, float> costs, Dictionary<Vector3Int, Vector3Int> nextToFire,
            out List<Vector3Int> route)
        {
            var best = float.MaxValue;
            var entrance = default(Vector3Int);
            for (var offset = -1; offset <= 1; offset++)
            foreach (var cell in new[]
            {
                storage + new Vector3Int(-2, offset, 0), storage + new Vector3Int(2, offset, 0),
                storage + new Vector3Int(offset, -2, 0), storage + new Vector3Int(offset, 2, 0)
            })
            {
                if (!costs.TryGetValue(cell, out var cost) || cost >= best) continue;
                best = cost;
                entrance = cell;
            }
            route = null;
            if (best == float.MaxValue) return false;
            if (!TryTraceFieldRoute(new Candidate { Entrance = entrance, Footprint = Array.Empty<Vector3Int>() },
                    campfire, nextToFire, out route)) return false;
            route.Remove(campfire);
            return true;
        }

        private static Dictionary<Vector3Int, List<TreeResource>> IndexTreeCanopies(Tilemap map,
            IReadOnlyList<TreeResource> trees, Vector3Int campfire, int routeRadius)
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
                if (max.x < campfire.x - routeRadius || min.x > campfire.x + routeRadius ||
                    max.y < campfire.y - routeRadius || min.y > campfire.y + routeRadius) continue;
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

        private static bool IsPermanentDecoration(Vector3Int cell, Tilemap decorations)
        {
            var tile = decorations == null ? null : decorations.GetTile(cell);
            return tile != null && tile.name.StartsWith("buildings_", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsReservedCore(Vector3Int cell, Vector3Int campfire, Vector3Int storage)
        {
            return cell == campfire ||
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
