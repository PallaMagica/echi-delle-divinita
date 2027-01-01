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

        // A deterministic shortest-path tree gives each entrance one route to the square.
        // Sum from the leaves so a shared segment counts all the buildings beyond it.
        public static Dictionary<Vector3Int, int> RoadDemand(Vector3Int center,
            IEnumerable<Vector3Int> streets, IEnumerable<Vector3Int> entrances)
        {
            var unseen = new HashSet<Vector3Int>(streets);
            var order = new List<Vector3Int>();
            var parent = new Dictionary<Vector3Int, Vector3Int>();
            foreach (var cell in GetCampfireRing(center))
                if (unseen.Remove(cell)) order.Add(cell);
            for (int i = 0; i < order.Count; i++)
            foreach (var step in Directions)
            {
                var next = order[i] + step;
                if (!unseen.Remove(next)) continue;
                parent.Add(next, order[i]);
                order.Add(next);
            }
            var demand = new Dictionary<Vector3Int, int>();
            foreach (var cell in order) demand.Add(cell, 0);
            foreach (var door in entrances)
                if (demand.ContainsKey(door)) demand[door]++;
            for (int i = order.Count - 1; i >= 0; i--)
                if (parent.TryGetValue(order[i], out var previous)) demand[previous] += demand[order[i]];
            return demand;
        }

        public static bool HasHouseSpacing(Vector3Int cell, IReadOnlyCollection<Vector3Int> houses,
            InfiniteBiomeWorld fieldWorld = null)
        {
            var occupied = houses == null ? null : houses as HashSet<Vector3Int> ?? new HashSet<Vector3Int>(houses);
            for (var y = -1; y <= 1; y++)
            for (var x = -1; x <= 1; x++)
            {
                var neighbor = cell + new Vector3Int(x, y, 0);
                if (occupied?.Contains(neighbor) == true || fieldWorld?.IsFarmlandCell(neighbor) == true) return false;
            }
            return true;
        }

        /// <summary>Visual-only jitter on the existing 16 PPU grid; never move the logical lot.</summary>
        public static Vector2 GetHouseVisualOffset(Vector3Int cell, int seed)
        {
            var hash = Hash(cell.x, cell.y, seed);
            var x = (int)(hash % 5) - 2;
            var y = (int)((hash >> 8) % 5) - 2;
            if (x == 0 && y == 0) x = 1;
            return new Vector2(x / 16f, y / 16f);
        }

        private static uint Hash(int x, int y, int seed)
        {
            unchecked
            {
                var value = (uint)x * 0x9E3779B9u ^ (uint)y * 0x85EBCA6Bu ^ (uint)seed;
                value ^= value >> 16; value *= 0x7FEB352Du;
                value ^= value >> 15; value *= 0x846CA68Bu;
                return value ^ (value >> 16);
            }
        }

        public sealed class Plan
        {
            public Vector3 HouseWorldPosition { get; internal set; }
            public Vector2 VisualOffset { get; internal set; }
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
            public int Heading;
            public QueueEntry(Vector3Int cell, float cost, float priority, int heading = -1)
            {
                Cell = cell;
                Cost = cost;
                Priority = priority;
                Heading = heading;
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
            IReadOnlyCollection<Vector3Int> reservedPathCells, out Plan plan, bool southEntranceOnly = false, bool residential = true, Vector3? district = null,
            VillagePlanning planning = null)
        {
            var terrainCache = new Dictionary<Vector3Int, bool>();
            var minimum = district.HasValue ? int.MaxValue :
                planning != null && baseMap != null ? planning.MinimumRadius(baseMap.WorldToCell(campfireWorld)) : 0;
            foreach (var radius in SearchRadii)
                if ((radius >= minimum || radius == SearchRadii[SearchRadii.Length - 1]) &&
                    TryPlanHouseInRadius(campfireWorld, storageWorld, world, baseMap, decorMap, pathMap,
                        trees, reservedFootprintCells, reservedPathCells, radius, terrainCache, out plan, southEntranceOnly, residential, district, planning)) return true;
            plan = null;
            return false;
        }

        private static bool TryPlanHouseInRadius(Vector3 campfireWorld, Vector3 storageWorld,
            InfiniteBiomeWorld world, Tilemap baseMap, Tilemap decorMap, Tilemap pathMap,
            IReadOnlyList<TreeResource> trees, IReadOnlyCollection<Vector3Int> reservedFootprintCells,
            IReadOnlyCollection<Vector3Int> reservedPathCells, int searchRadius,
            Dictionary<Vector3Int, bool> terrainCache, out Plan plan, bool southEntranceOnly, bool residential, Vector3? district,
            VillagePlanning planning)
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
            var network = ConnectedRoads(ring, reserved, plannedPaths, pathMap, world, baseMap,
                decorMap, terrainCache, campfire, routeRadius);
            var stepCosts = new Dictionary<Vector3Int, float>();
            BuildRouteField(campfire, network, storage, world, baseMap, decorMap,
                pathMap, treeCells, reserved, plannedPaths, terrainCache, routeRadius,
                stepCosts, out var fieldCosts, out var nextToTrailhead);
            if (!TryFindStorageAccess(network, storage, fieldCosts, nextToTrailhead, out var serviceRoute))
                return false;
            var protectedAccess = new HashSet<Vector3Int>(serviceRoute);
            planning?.Prepare(fieldCosts, campfire);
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
                        !HasHouseSpacing(cell, reserved, residential ? world : null) ||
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
                var interest = SettlementInterest(origin, campfire, reserved, world.Seed) +
                    decorations * 2f + coveredTrees.Count * 5f + (planning?.LotCost(origin) ?? 0f);
                if (district.HasValue) interest += 16f * Vector3.Distance(baseMap.GetCellCenterWorld(origin), district.Value);
                foreach (var entrance in entrances)
                {
                    if (southEntranceOnly && entrance != origin + Vector3Int.down) continue;
                    if (!IsTerrainCached(entrance, world, baseMap, terrainCache) ||
                        IsReservedCore(entrance, campfire, storage) ||
                        reserved.Contains(entrance) ||
                        IsPermanentDecoration(entrance, decorMap)) continue;
                    candidates.Add(new Candidate
                    {
                        Origin = origin, Footprint = footprint, Entrance = entrance,
                        PreliminaryScore = interest + (planning?.EntranceCost(entrance) ?? 0f)
                    });
                }
            }

            // The terrain and path costs are shared by every lot. Solve the
            // route network once instead of running A* for every entrance.
            candidates.RemoveAll(candidate => !fieldCosts.TryGetValue(candidate.Entrance, out _));
            if (planning != null)
            {
                var frontage = new HashSet<Vector3Int>();
                foreach (var candidate in candidates)
                    if (network.Contains(candidate.Entrance)) frontage.Add(candidate.Origin);
                planning.ReserveServices(frontage, fieldCosts);
                foreach (var candidate in candidates)
                    candidate.PreliminaryScore += planning.StreetCost(candidate.Origin, candidate.Entrance, network);
            }
            foreach (var candidate in candidates)
                candidate.LowerBound = candidate.PreliminaryScore + fieldCosts[candidate.Entrance];
            candidates.Sort((a, b) =>
            {
                var score = a.LowerBound.CompareTo(b.LowerBound);
                return score != 0 ? score : CompareCell(a.Origin, b.Origin) != 0
                    ? CompareCell(a.Origin, b.Origin) : CompareCell(a.Entrance, b.Entrance);
            });

            var bestScore = float.MaxValue;
            var accessChecks = new Dictionary<Vector3Int, bool>();
            var routeAttempts = 0;
            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate.LowerBound >= bestScore) break;
                if (!accessChecks.TryGetValue(candidate.Origin, out var access))
                {
                    if (accessChecks.Count >= 64) break;
                    access = PreservesAccess(candidate.Origin, fieldCosts);
                    accessChecks.Add(candidate.Origin, access);
                }
                if (!access) continue;
                if (++routeAttempts > 32) break;
                if (!TryRoute(candidate, network, fieldCosts, stepCosts, out var route, out var routeCost)) continue;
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
                if (planning?.CrossesServiceLot(route) == true) totalScore += 32f;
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
                    VisualOffset = GetHouseVisualOffset(candidate.Origin, world.Seed),
                    EntranceCell = candidate.Entrance,
                    FootprintCells = candidate.Footprint,
                    PathCells = route,
                    TreeObstacles = orderedTrees,
                    DecorationCells = orderedDecorations
                };
            }
            return plan != null;
        }

        private static void BuildRouteField(Vector3Int campfire, HashSet<Vector3Int> network, Vector3Int storage,
            InfiniteBiomeWorld world, Tilemap baseMap, Tilemap decorMap, Tilemap pathMap,
            Dictionary<Vector3Int, List<TreeResource>> trees, HashSet<Vector3Int> reserved,
            HashSet<Vector3Int> plannedPaths, Dictionary<Vector3Int, bool> terrainCache, int routeRadius,
            Dictionary<Vector3Int, float> stepCosts, out Dictionary<Vector3Int, float> costs,
            out Dictionary<Vector3Int, Vector3Int> nextToTrailhead)
        {
            costs = new Dictionary<Vector3Int, float>();
            nextToTrailhead = new Dictionary<Vector3Int, Vector3Int>();
            var frontier = new List<QueueEntry>();
            var orderedNetwork = new List<Vector3Int>(network);
            orderedNetwork.Sort(CompareCell);
            foreach (var cell in orderedNetwork)
            {
                costs[cell] = 0f;
                Push(frontier, new QueueEntry(cell, 0f, 0f));
            }
            while (frontier.Count > 0)
            {
                var current = PopCheapest(frontier);
                if (current.Cost > costs[current.Cell] + .0001f) continue;
                // In the reverse search, entering current from a neighbour
                // pays the same tile cost as the forward A* search.
                var step = pathMap.HasTile(current.Cell) || plannedPaths.Contains(current.Cell) ? .25f : 1f;
                if (decorMap != null && decorMap.HasTile(current.Cell)) step += 2.5f;
                if (trees.TryGetValue(current.Cell, out var occupants)) step += occupants.Count * 5f;
                stepCosts[current.Cell] = step;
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

        private static bool TryTraceFieldRoute(Candidate candidate, HashSet<Vector3Int> network,
            Dictionary<Vector3Int, Vector3Int> nextToTrailhead, out List<Vector3Int> route)
        {
            route = new List<Vector3Int>();
            var cell = candidate.Entrance;
            while (true)
            {
                foreach (var blocked in candidate.Footprint)
                    if (cell == blocked) return false;
                route.Add(cell);
                if (network.Contains(cell)) return true;
                if (!nextToTrailhead.TryGetValue(cell, out var next)) return false;
                cell = next;
            }
        }

        private static bool IsTerrainCached(Vector3Int cell, InfiniteBiomeWorld world, Tilemap map,
            Dictionary<Vector3Int, bool> cache)
        {
            if (world.IsFarmlandCell(cell)) return false;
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

        private readonly struct RouteState : IEquatable<RouteState>
        {
            public readonly Vector3Int Cell;
            public readonly int Heading;
            public RouteState(Vector3Int cell, int heading) { Cell = cell; Heading = heading; }
            public bool Equals(RouteState other) => Cell == other.Cell && Heading == other.Heading;
            public override bool Equals(object other) => other is RouteState state && Equals(state);
            public override int GetHashCode() => unchecked(Cell.GetHashCode() * 31 + Heading);
        }

        // The shared field is an admissible lower bound. Only shortlisted entrances need
        // direction-aware A*: a small turn cost avoids gratuitous stair-step zigzags.
        private static bool TryRoute(Candidate candidate, HashSet<Vector3Int> network,
            Dictionary<Vector3Int, float> field, Dictionary<Vector3Int, float> stepCosts,
            out List<Vector3Int> route, out float routeCost)
        {
            route = null;
            routeCost = 0f;
            var start = new RouteState(candidate.Entrance, -1);
            var costs = new Dictionary<RouteState, float> { [start] = 0f };
            var previous = new Dictionary<RouteState, RouteState>();
            var frontier = new List<QueueEntry>();
            Push(frontier, new QueueEntry(start.Cell, 0f, field[start.Cell], start.Heading));
            var visited = 0;
            while (frontier.Count > 0 && visited++ < 2048)
            {
                var entry = PopCheapest(frontier);
                var current = new RouteState(entry.Cell, entry.Heading);
                if (entry.Cost > costs[current] + .0001f) continue;
                if (network.Contains(current.Cell))
                {
                    routeCost = entry.Cost;
                    route = new List<Vector3Int> { current.Cell };
                    while (previous.TryGetValue(current, out var parent))
                    {
                        current = parent;
                        route.Add(current.Cell);
                    }
                    route.Reverse();
                    return route.Count <= 80;
                }
                for (var heading = 0; heading < Directions.Length; heading++)
                {
                    var cell = current.Cell + Directions[heading];
                    if (cell == candidate.Origin || !field.TryGetValue(cell, out var remaining)) continue;
                    var next = new RouteState(cell, heading);
                    var step = stepCosts[cell] + (current.Heading >= 0 && current.Heading != heading ? .2f : 0f);
                    var cost = entry.Cost + step;
                    if (costs.TryGetValue(next, out var old) && old <= cost + .0001f) continue;
                    costs[next] = cost;
                    previous[next] = current;
                    Push(frontier, new QueueEntry(cell, cost, cost + remaining, heading));
                }
            }
            return false;
        }

        private static HashSet<Vector3Int> ConnectedRoads(List<Vector3Int> ring, HashSet<Vector3Int> houses,
            HashSet<Vector3Int> planned, Tilemap paths, InfiniteBiomeWorld world, Tilemap ground,
            Tilemap decorations, Dictionary<Vector3Int, bool> terrain, Vector3Int fire, int radius)
        {
            var connected = new HashSet<Vector3Int>(ring);
            var queue = new Queue<Vector3Int>(ring);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var direction in Directions)
                {
                    var next = cell + direction;
                    if (next == fire || connected.Contains(next) || houses.Contains(next) ||
                        Mathf.Abs(next.x - fire.x) > radius || Mathf.Abs(next.y - fire.y) > radius ||
                        (!planned.Contains(next) && !paths.HasTile(next)) ||
                        !IsTerrainCached(next, world, ground, terrain) || IsPermanentDecoration(next, decorations)) continue;
                    connected.Add(next);
                    queue.Enqueue(next);
                }
            }
            return connected;
        }

        private static float SettlementInterest(Vector3Int cell, Vector3Int fire, HashSet<Vector3Int> houses, int seed)
        {
            var neighbours = 0;
            var nearestSquared = 100;
            // Fixed local window: the cost does not grow with the total number of homes.
            for (var y = -4; y <= 4; y++)
            for (var x = -4; x <= 4; x++)
            {
                if (!houses.Contains(cell + new Vector3Int(x, y, 0))) continue;
                neighbours++;
                nearestSquared = Mathf.Min(nearestSquared, x * x + y * y);
            }
            var patch = Hash(Mathf.FloorToInt(cell.x / 6f), Mathf.FloorToInt(cell.y / 6f), seed);
            var preferredDistance = 2.5f + (patch % 101) / 100f;
            var sociability = neighbours == 0 ? (houses.Count == 0 ? 0f : 2f) :
                Mathf.Abs(Mathf.Sqrt(nearestSquared) - preferredDistance) * .75f;
            var crowding = Mathf.Max(0, neighbours - 3);
            var variation = (Hash(cell.x, cell.y, seed ^ houses.Count * 7919) % 1001) / 1000f;
            var centreDistance = Mathf.Abs(cell.x - fire.x) + Mathf.Abs(cell.y - fire.y);
            return sociability + crowding * crowding * .25f + centreDistance * .04f +
                (patch % 1001) / 1000f * 1.5f + variation * 1.25f;
        }

        /// <summary>Removing a lot must not disconnect any previously reachable land or street.</summary>
        public static bool PreservesAccess(Vector3Int lot, IReadOnlyDictionary<Vector3Int, float> reachable)
        {
            var neighbours = new HashSet<Vector3Int>();
            foreach (var direction in Directions)
                if (reachable.ContainsKey(lot + direction)) neighbours.Add(lot + direction);
            if (neighbours.Count < 2) return true;
            var queue = new Queue<Vector3Int>();
            foreach (var cell in neighbours) { queue.Enqueue(cell); break; }
            var visited = new HashSet<Vector3Int>();
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                if (!visited.Add(cell)) continue;
                neighbours.Remove(cell);
                if (neighbours.Count == 0) return true;
                foreach (var direction in Directions)
                {
                    var next = cell + direction;
                    if (next != lot && reachable.ContainsKey(next) && !visited.Contains(next)) queue.Enqueue(next);
                }
            }
            return false;
        }

        private static bool IsInsideCampfireClearing(Vector3Int cell, Vector3Int campfire)
        {
            return cell == campfire;
        }

        private static bool TryFindStorageAccess(HashSet<Vector3Int> network, Vector3Int storage,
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
                    network, nextToFire, out route)) return false;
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
            if (cost != 0) return cost;
            var cell = CompareCell(a.Cell, b.Cell);
            return cell != 0 ? cell : a.Heading.CompareTo(b.Heading);
        }
    }
}
