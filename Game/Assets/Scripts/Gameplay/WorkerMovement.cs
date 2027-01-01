using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Pool;

namespace Echi.Gameplay
{
    /// <summary>Moves workers on loaded land, replanning when a destination or obstacle changes.</summary>
    public sealed class WorkerMovement : MonoBehaviour
    {
        private const int MaxPathLength = 96;
        private const int MaxVisitedCells = 6000;
        private static readonly Vector3Int[] Neighbors =
        {
            Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left
        };
        private readonly List<Vector3Int> route = new List<Vector3Int>();
        private InfiniteBiomeWorld world;
        private Tilemap ground;
        private VillageJobCoordinator jobs;

        internal void Bind(InfiniteBiomeWorld terrain, VillageJobCoordinator coordinator)
        {
            world = terrain;
            ground = terrain == null ? null : terrain.GroundTilemap;
            jobs = coordinator;
        }

        // Spread simultaneous failed gathering trips across half a simulation
        // second. Keep the minimum cooldown and leave active trips untouched.
        internal float GatheringRetryDelay()
        {
            if (jobs == null || jobs.WorkforceCount < 64) return 5f;
            int slot = jobs.SlotOf(GetComponent<WorkerController>());
            return slot < 0 ? 5f : 5f + (slot % 16) / 32f;
        }

        private Vector2 destination;
        private Vector3Int targetCell;
        private int routeIndex;
        private readonly HashSet<Vector3Int> blockedStructures = new HashSet<Vector3Int>();
        private bool hasRoute;
        public bool Unreachable { get; private set; }
        public int RoutesPlanned { get; private set; }
        internal int RoutesReused { get; private set; }

        // Only consecutive requests in the same frame can share a path. Copy
        // the cells so each mover retains its own cursor and can reroute alone.
        internal sealed class GroupRoute
        {
            private int frame = -1;
            private Vector3Int origin, destination;
            private readonly List<Vector3Int> cells = new();

            internal bool Copy(WorkerMovement mover, Vector3Int start, Vector3Int goal)
            {
                if (frame != Time.frameCount || start != origin || goal != destination) return false;
                foreach (var cell in cells)
                    if (!mover.IsPassable(cell, goal)) return false;
                mover.route.Clear();
                mover.route.AddRange(cells);
                return true;
            }

            internal void Remember(Vector3Int start, Vector3Int goal, List<Vector3Int> path)
            {
                frame = Time.frameCount;
                origin = start;
                destination = goal;
                cells.Clear();
                cells.AddRange(path);
            }
        }

        public Vector3Int CurrentGroundCell
        {
            get
            {
                if (world == null) world = FindFirstObjectByType<InfiniteBiomeWorld>();
                return world != null && world.GroundTilemap != null
                    ? world.GroundTilemap.WorldToCell(transform.position) : Vector3Int.FloorToInt(transform.position);
            }
        }

        /// <summary>Checks an individual field cell without disturbing the current route.</summary>
        public bool CanReachFieldCell(Vector3Int cell)
        {
            if (world == null) world = FindFirstObjectByType<InfiniteBiomeWorld>();
            if (world == null) return true;
            ground = world.GroundTilemap;
            if (ground == null) return false;
            RefreshStructures();
            var start = ground.WorldToCell(transform.position);
            if (!world.IsWalkableCell(start) || Blocked(cell)) return false;
            var candidatePath = new List<Vector3Int>();
            return TryFindPath(start, cell, next => next == start || IsPassable(next, cell), candidatePath);
        }

        internal bool CanStand(Vector3Int cell) => world != null && world.IsWalkableCell(cell) &&
            (world.DecorationTilemap == null || !world.DecorationTilemap.HasTile(cell)) && !Blocked(cell);

        internal bool ClearLane(Vector2 end)
        {
            Vector2 start = transform.position;
            var previous = CurrentGroundCell;
            int samples = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end) * 5));
            bool Open(Vector3Int cell) => CanStand(cell) && jobs?.Forts?.At(cell) is not { health: > 0 };
            for (int i = 1; i <= samples; i++)
            {
                var cell = ground.WorldToCell(Vector2.Lerp(start, end, (float)i / samples));
                if (cell == previous) continue;
                if (!Open(cell)) return false;
                if (cell.x != previous.x && cell.y != previous.y &&
                    (!Open(new Vector3Int(previous.x, cell.y)) || !Open(new Vector3Int(cell.x, previous.y)))) return false;
                previous = cell;
            }
            return true;
        }

        internal bool CanMarch(Vector3Int start, Vector3Int end)
        {
            using var lease = ListPool<Vector3Int>.Get(out var path);
            return TryFindPath(start, end, cell => cell == start || IsPassable(cell, end), path);
        }

        public Vector2 FieldCellCenter(Vector3Int cell)
        {
            if (world == null) world = FindFirstObjectByType<InfiniteBiomeWorld>();
            return world != null && world.GroundTilemap != null
                ? (Vector2)world.GroundTilemap.GetCellCenterWorld(cell)
                : new Vector2(cell.x + .5f, cell.y + .5f);
        }

        /// <summary>Finds a walkable approach directly south of a building's entrance.</summary>
        public bool TryGetSouthEntranceApproach(Vector2 center, out Vector2 approach)
        {
            approach = center + Vector2.down;
            if (world == null) world = FindFirstObjectByType<InfiniteBiomeWorld>();
            if (world == null) return true;
            ground = world.GroundTilemap;
            if (ground == null) return false;
            RefreshStructures();
            var entrance = ground.WorldToCell(center) + Vector3Int.down;
            if (!world.IsWalkableCell(entrance) || Blocked(entrance) ||
                (world.DecorationTilemap != null && world.DecorationTilemap.HasTile(entrance))) return false;
            var start = ground.WorldToCell(transform.position);
            var path = new List<Vector3Int>();
            if (!TryFindPath(start, entrance, next => next == start || IsPassable(next, entrance), path)) return false;
            approach = ground.GetCellCenterWorld(entrance);
            return true;
        }

        /// <summary>Finds a reachable work tile beside the house's single occupied cell.</summary>
        public bool TryGetConstructionApproach(Vector2 center, out Vector2 approach)
        {
            approach = center + Vector2.down * 1.15f;
            if (world == null) world = FindFirstObjectByType<InfiniteBiomeWorld>();
            if (world == null) return true;
            ground = world.GroundTilemap;
            if (ground == null) return false;
            RefreshStructures();
            var houseCell = ground.WorldToCell(center);
            var candidates = new List<Vector3Int>();
            foreach (var offset in Neighbors) candidates.Add(houseCell + offset);
            var position = transform.position;
            candidates.Sort((a, b) => (ground.GetCellCenterWorld(a) - position).sqrMagnitude.CompareTo(
                (ground.GetCellCenterWorld(b) - position).sqrMagnitude));
            var start = ground.WorldToCell(position);
            var path = new List<Vector3Int>();
            foreach (var cell in candidates)
            {
                // A work tile must be genuinely free, unlike a gatherable destination prop.
                if (!world.IsWalkableCell(cell) || Blocked(cell) ||
                    (world.DecorationTilemap != null && world.DecorationTilemap.HasTile(cell))) continue;
                if (!TryFindPath(start, cell, next => next == start || IsPassable(next, cell), path)) continue;
                approach = ground.GetCellCenterWorld(cell);
                return true;
            }
            return false;
        }

        internal bool Attacker { get; set; }
        internal Fortifications.Section Barrier { get; private set; }

        public bool MoveTo(Vector2 target, float speed, bool marching = false)
        {
            Barrier = null;
            if (world == null) world = FindFirstObjectByType<InfiniteBiomeWorld>();
            if (world == null)
            {
                Unreachable = false;
                transform.position = Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime);
                return Vector2.Distance(transform.position, target) <= .04f;
            }
            ground = world.GroundTilemap;
            if (ground == null) { Unreachable = true; return false; }
            var cell = ground.WorldToCell(target);
            if (!hasRoute || cell != targetCell || (target - destination).sqrMagnitude > .01f ||
                (routeIndex < route.Count && !IsPassable(route[routeIndex], cell)))
            {
                var start = ground.WorldToCell(transform.position);
                if (marching && start != cell && jobs != null && !jobs.TryPlanMarch())
                {
                    // A deferred route is still pending. Never report a failed path
                    // or continue along a route belonging to the previous order.
                    ClearRoute();
                    return false;
                }
                destination = target;
                targetCell = cell;
                hasRoute = true;
                RefreshStructures();
                RoutesPlanned++;
                Unreachable = !TryFindRoute(start, cell);
            }
            if (Unreachable) return false;
            if (routeIndex < route.Count)
            {
                // Attackers follow the route up to its first intact defense, never through it.
                if (Attacker && jobs.Forts.At(route[routeIndex]) is { health: > 0 } fort)
                {
                    Barrier = fort;
                    return false;
                }
                var waypoint = (Vector2)ground.GetCellCenterWorld(route[routeIndex]);
                transform.position = Vector2.MoveTowards(transform.position, waypoint, speed * Time.deltaTime);
                if (Vector2.Distance(transform.position, waypoint) <= .04f) routeIndex++;
                return false;
            }
            transform.position = Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime);
            return Vector2.Distance(transform.position, target) <= .04f;
        }

        public void ClearRoute()
        {
            hasRoute = false;
            Unreachable = false;
            route.Clear();
            routeIndex = 0;
        }

        // Search from the depot using the same obstacles as movement. Stay in the
        // village's streamed neighbourhood even when the camera is elsewhere.
        internal bool TrySurveyTarget(VillageExploration exploration, Vector3Int direction, out Vector2 target)
        {
            var start = CurrentGroundCell;
            target = default;
            if (world == null || world.GroundTilemap == null) return false;
            ground = world.GroundTilemap;
            RefreshStructures();
            var seen = new HashSet<Vector3Int> { start };
            var frontier = new Queue<Vector3Int>();
            frontier.Enqueue(start);
            var commerce = exploration.Sites.PreviewRoute == null ? exploration.Commerce : null;
            var land = commerce?.NeedsSites == true ? new List<(Vector3Int cell, int distance)>() : null;
            var reachable = new HashSet<Vector3Int>();
            var origin = exploration.Origin;
            int best = 0;
            for (int steps = 0; steps <= 56 && frontier.Count > 0; steps++)
            {
                for (int left = frontier.Count; left > 0; left--)
                {
                    var cell = frontier.Dequeue();
                    var offset = cell - start;
                    if (commerce != null && (cell - origin).sqrMagnitude > 26 * 26 &&
                        !world.IsFarmlandCell(cell) && !exploration.Sites.Contains(cell))
                    {
                        reachable.Add(cell);
                        land?.Add((cell, steps));
                    }
                    int forward = offset.x * direction.x + offset.y * direction.y;
                    int lateral = Mathf.Abs(offset.x * direction.y - offset.y * direction.x);
                    int score = offset.sqrMagnitude + forward * 16;
                    if (score > best && forward >= lateral && !exploration.Known(cell))
                    {
                        best = score;
                        target = ground.GetCellCenterWorld(cell);
                    }
                    if (steps == 56) continue;
                    foreach (var delta in Neighbors)
                    {
                        var next = cell + delta;
                        if (seen.Add(next) && IsPassable(next, start)) frontier.Enqueue(next);
                    }
                }
            }
            if (land != null) commerce.Plan(land);
            if (commerce?.NextTarget(reachable, start, direction) is Vector3Int city)
            {
                target = ground.GetCellCenterWorld(city);
                return true;
            }
            return best > 0;
        }

        private bool TryFindRoute(Vector3Int start, Vector3Int goal)
        {
            routeIndex = 0;
            if (!world.IsWalkableCell(start)) { route.Clear(); return false; }
            if (jobs != null && jobs.LastRoute.Copy(this, start, goal))
            {
                RoutesReused++;
                return true;
            }
            if (!TryFindPath(start, goal, cell => cell == start || IsPassable(cell, goal), route)) return false;
            if (jobs != null) jobs.LastRoute.Remember(start, goal, route);
            return true;
        }

        // Kept independent of Tilemaps so blocked water and detours can be tested.
        public static bool TryFindPath(Vector3Int start, Vector3Int goal,
            System.Func<Vector3Int, bool> passable, List<Vector3Int> result)
        {
            result.Clear();
            if (passable == null || !passable(start) || !passable(goal) ||
                Distance(start, goal) > MaxPathLength) return false;
            if (start == goal) return true;

            // A resource surrounded by obstacles cannot be approached from
            // any direction. Avoid flooding the entire reachable region.
            bool entrance = false;
            foreach (var offset in Neighbors)
            {
                var cell = goal + offset;
                if (Distance(start, cell) >= MaxPathLength || !passable(cell)) continue;
                entrance = true;
                break;
            }
            if (!entrance) return false;

            using var heapLease = ListPool<Node>.Get(out var open);
            using var costLease = DictionaryPool<Vector3Int, int>.Get(out var cost);
            using var previousLease = DictionaryPool<Vector3Int, Vector3Int>.Get(out var previous);
            using var closedLease = HashSetPool<Vector3Int>.Get(out var closed);
            open.Add(new Node(start, 0, Distance(start, goal)));
            cost[start] = 0;
            while (open.Count > 0 && closed.Count < MaxVisitedCells)
            {
                var current = Pop(open);
                if (!closed.Add(current.Cell)) continue;
                if (current.Cell == goal)
                {
                    var step = goal;
                    while (step != start)
                    {
                        result.Add(step);
                        step = previous[step];
                    }
                    result.Reverse();
                    return true;
                }
                foreach (var offset in Neighbors)
                {
                    var next = current.Cell + offset;
                    var nextCost = current.Cost + 1;
                    // Even an unobstructed return toward the goal must fit the path limit.
                    int estimate = nextCost + Distance(next, goal);
                    if (estimate > MaxPathLength || closed.Contains(next) ||
                        (cost.TryGetValue(next, out var old) && old <= nextCost) || !passable(next)) continue;
                    cost[next] = nextCost;
                    previous[next] = current.Cell;
                    Push(open, new Node(next, nextCost, estimate));
                }
            }
            return false;
        }

        private bool IsPassable(Vector3Int cell, Vector3Int goal)
        {
            if (!world.IsWalkableCell(cell)) return false;
            if (!Attacker && cell == goal && jobs?.Forts?.Blocks(cell) == true) return false;
            // The destination prop or the work site itself is approachable.
            if (cell == goal) return true;
            return (world.DecorationTilemap == null || !world.DecorationTilemap.HasTile(cell)) && !Blocked(cell);
        }

        private bool Blocked(Vector3Int cell) =>
            (!Attacker && jobs?.Forts?.Blocks(cell) == true) ||
            (jobs != null ? jobs.BlocksMovement(cell, ground) : blockedStructures.Contains(cell)) ||
            world.DistrictPlots.Contains(cell) || world.HasTreeAt(cell);

        private void RefreshStructures()
        {
            if (jobs != null) return;
            // Standalone movement probes have no village coordinator.
            blockedStructures.Clear();
            foreach (var house in FindObjectsByType<ConstructionSite>(FindObjectsSortMode.None))
            {
                if (house == null || !house.gameObject.activeInHierarchy || !house.IsPrepared) continue;
                blockedStructures.Add(ground.WorldToCell(house.transform.position));
            }
        }

        private static int Distance(Vector3Int a, Vector3Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        private struct Node
        {
            public Vector3Int Cell;
            public int Cost;
            public int Priority;
            public Node(Vector3Int cell, int cost, int priority)
            { Cell = cell; Cost = cost; Priority = priority; }
        }
        private static void Push(List<Node> heap, Node item)
        {
            heap.Add(item);
            var i = heap.Count - 1;
            while (i > 0)
            {
                var parent = (i - 1) / 2;
                if (heap[parent].Priority <= item.Priority) break;
                heap[i] = heap[parent];
                i = parent;
            }
            heap[i] = item;
        }
        private static Node Pop(List<Node> heap)
        {
            var result = heap[0];
            var last = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            if (heap.Count == 0) return result;
            var i = 0;
            while (i * 2 + 1 < heap.Count)
            {
                var child = i * 2 + 1;
                if (child + 1 < heap.Count && heap[child + 1].Priority < heap[child].Priority) child++;
                if (last.Priority <= heap[child].Priority) break;
                heap[i] = heap[child];
                i = child;
            }
            heap[i] = last;
            return result;
        }
    }
}
