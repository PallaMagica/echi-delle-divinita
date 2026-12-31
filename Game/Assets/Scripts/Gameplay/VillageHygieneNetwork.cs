using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;

namespace Echi.Gameplay
{
    // One flow per service. A fountain consumes both a local slot and a slot at its well.
    public sealed class VillageHygieneNetwork
    {
        public const int Reach = 12, WellCapacity = 24, FountainCapacity = 12, LatrineCapacity = 16;
        private static readonly Vector3Int[] Directions =
            { Vector3Int.down, Vector3Int.right, Vector3Int.up, Vector3Int.left };

        public struct Point
        {
            public int id, source;
            public B kind;
            public Vector3Int door;
        }

        public struct Resident
        {
            public int id, wait;
            public Vector3Int door;
        }

        private sealed class Edge
        {
            public Node next;
            public Edge back;
            public int free;
        }

        private sealed class Node
        {
            public readonly List<Edge> edges = new List<Edge>();
            public Edge incoming;
            public Node visitedFrom;
            public bool saturated;
            public Edge Connect(Node other, int seats)
            {
                var edge = new Edge { next = other, free = seats };
                edge.back = new Edge { next = this, back = edge };
                edges.Add(edge);
                other.edges.Add(edge.back);
                return edge;
            }
        }

        // Reassign a previous resident to an alternative if this frees a place.
        // Never remove service from someone with higher precedence.
        private static void Assign(Node start, Node end, List<Node> queue)
        {
            queue.Clear();
            queue.Add(start);
            start.visitedFrom = start;
            for (int i = 0; i < queue.Count; i++)
            {
                foreach (var edge in queue[i].edges)
                {
                    if (edge.free == 0 || edge.next.saturated || edge.next.visitedFrom == start) continue;
                    edge.next.visitedFrom = start;
                    edge.next.incoming = edge;
                    if (edge.next != end) { queue.Add(edge.next); continue; }
                    for (var n = end; n != start; n = n.incoming.back.next)
                    {
                        n.incoming.free--;
                        n.incoming.back.free++;
                    }
                    return;
                }
            }
            // No residual edge leaves this set. Future residents only add edges
            // into it, so no successful augmenting path can ever change it.
            foreach (var node in queue) node.saturated = true;
        }

        private static Dictionary<Vector3Int, int> Distances(Vector3Int door, Func<Vector3Int, bool> open)
        {
            var steps = new Dictionary<Vector3Int, int>();
            if (!open(door)) return steps;
            var queue = new Queue<Vector3Int>();
            steps.Add(door, 0);
            queue.Enqueue(door);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                if (steps[cell] == Reach) continue;
                foreach (var offset in Directions)
                {
                    var next = cell + offset;
                    if (steps.ContainsKey(next) || !open(next)) continue;
                    steps.Add(next, steps[cell] + 1);
                    queue.Enqueue(next);
                }
            }
            return steps;
        }

        private readonly Dictionary<int, int> assigned = new Dictionary<int, int>();
        private readonly Dictionary<int, int> steps = new Dictionary<int, int>();
        private readonly Dictionary<int, int> totals = new Dictionary<int, int>();
        public int Count => assigned.Count;
        public int Service(int person) => assigned.TryGetValue(person, out int id) ? id : 0;
        // A reachable service without a free place is distinct from an excessive walk.
        public int Steps(int person) => steps.TryGetValue(person, out int n) ? n : -1;
        public int Used(int point) => totals.TryGetValue(point, out int n) ? n : 0;

        public VillageHygieneNetwork(IEnumerable<Point> points, IEnumerable<Resident> residents,
            Func<Vector3Int, bool> open)
        {
            var active = points.ToArray();
            var end = new Node();
            var sources = active.Where(p => p.kind == B.Well).ToDictionary(p => p.id, p => new Node());
            var limits = sources.ToDictionary(p => p.Key, p => p.Value.Connect(end, WellCapacity));
            var nodes = new Dictionary<int, Node>();
            var distances = new Dictionary<int, Dictionary<Vector3Int, int>>();
            foreach (var p in active)
            {
                if (p.kind == B.Fountain && !sources.ContainsKey(p.source)) continue;
                var node = new Node();
                nodes.Add(p.id, node);
                distances.Add(p.id, Distances(p.door, open));
                if (p.kind == B.Well) node.Connect(sources[p.id], WellCapacity);
                else if (p.kind == B.Fountain) limits.Add(p.id, node.Connect(sources[p.source], FountainCapacity));
                else limits.Add(p.id, node.Connect(end, LatrineCapacity));
            }
            // People sharing an entrance have identical choices, but keep
            // separate priorities and capacities in the flow graph.
            var choices = new Dictionary<Vector3Int, int[]>();
            var nearby = new List<(int distance, int id)>();
            int[] Options(Vector3Int door)
            {
                if (choices.TryGetValue(door, out var cached)) return cached;
                nearby.Clear();
                foreach (var pair in distances)
                    if (pair.Value.TryGetValue(door, out int distance)) nearby.Add((distance, pair.Key));
                nearby.Sort();
                var options = new int[nearby.Count];
                for (int i = 0; i < options.Length; i++) options[i] = nearby[i].id;
                return choices[door] = options;
            }
            var requests = residents.Select(r => new
            {
                person = r,
                options = Options(r.door),
                node = new Node()
            }).OrderBy(r => r.options.Length).ThenByDescending(r => r.person.wait)
                .ThenBy(r => r.person.id).ToArray();
            var queue = new List<Node>();
            foreach (var request in requests)
            {
                if (request.options.Length == 0) continue;
                foreach (int i in request.options) request.node.Connect(nodes[i], 1);
                Assign(request.node, end, queue);
            }
            foreach (var request in requests)
            {
                if (request.options.Length == 0) continue;
                int id = request.person.id;
                steps[id] = distances[request.options[0]][request.person.door];
                for (int j = 0; j < request.options.Length; j++)
                {
                    if (request.node.edges[j].free != 0) continue;
                    int point = request.options[j];
                    assigned.Add(id, point);
                    steps[id] = distances[point][request.person.door];
                    break;
                }
            }
            foreach (var pair in limits) totals.Add(pair.Key, pair.Value.back.free);
        }
    }
}
