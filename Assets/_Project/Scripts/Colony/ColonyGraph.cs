using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kantarellworld
{
    // Simulation only. Neither rendering nor proximity can grant connectivity.
    public sealed class ColonyGraph
    {
        public sealed class Node
        {
            public int Id { get; }
            public Vector2 Position { get; }
            internal Node(int id, Vector2 position) { Id = id; Position = position; }
        }

        public sealed class Edge
        {
            public int Id { get; }
            public int SourceId { get; }
            public int TargetId { get; }
            public IReadOnlyList<Vector2> Path { get; }
            public float Length { get; }
            public float Duration { get; }
            public float Progress { get; internal set; }
            public bool IsValid { get; internal set; } = true;
            public bool IsComplete => Progress >= 1 && IsValid;

            internal Edge(int id, int source, int target, Vector2[] path, float duration)
            {
                Id = id; SourceId = source; TargetId = target;
                Path = Array.AsReadOnly((Vector2[])path.Clone());
                Duration = duration;
                for (int i = 1; i < path.Length; i++) Length += Vector2.Distance(path[i - 1], path[i]);
            }
        }

        private readonly List<Node> nodes = new List<Node>();
        private readonly List<Edge> edges = new List<Edge>();
        private readonly Dictionary<int, Node> byId = new Dictionary<int, Node>();
        private readonly HashSet<int> connected = new HashSet<int>();
        private int nextNodeId;
        private int nextEdgeId;
        public int RootId { get; }
        public IReadOnlyList<Node> Nodes { get; }
        public IReadOnlyList<Edge> Edges { get; }

        public ColonyGraph(Vector2 rootPosition)
        {
            Nodes = nodes.AsReadOnly(); Edges = edges.AsReadOnly();
            RootId = AddNode(rootPosition).Id;
            connected.Add(RootId);
        }

        public Node AddNode(Vector2 position)
        {
            if (!IsFinite(position.x) || !IsFinite(position.y)) throw new ArgumentException("Non-finite node position.");
            var node = new Node(nextNodeId++, position);
            nodes.Add(node); byId.Add(node.Id, node);
            return node;
        }

        public Node GetNode(int id) => byId.TryGetValue(id, out Node node) ? node : null;
        public bool IsConnected(int id) => connected.Contains(id);
        public bool HasValidConnection(int a, int b) => edges.Exists(edge => edge.IsValid &&
            ((edge.SourceId == a && edge.TargetId == b) || (edge.SourceId == b && edge.TargetId == a)));

        public Edge BeginEdge(int source, int target, Vector2[] validatedPath, float duration)
        {
            if (!byId.ContainsKey(source) || !byId.ContainsKey(target) || source == target)
                throw new ArgumentException("Edges must join two existing, distinct nodes.");
            if (validatedPath == null || validatedPath.Length < 2 || !IsFinite(duration) || duration <= 0)
                throw new ArgumentException("A path and a positive duration are required.");
            foreach (var point in validatedPath)
                if (!IsFinite(point.x) || !IsFinite(point.y)) throw new ArgumentException("Invalid path position.");
            if (Vector2.Distance(validatedPath[0], byId[source].Position) > 0.001f ||
                Vector2.Distance(validatedPath[validatedPath.Length - 1], byId[target].Position) > 0.001f)
                throw new ArgumentException("Path endpoints must match the graph nodes.");
            if (HasValidConnection(source,target)) throw new ArgumentException("Duplicate connection.");
            var edge = new Edge(nextEdgeId++, source, target, validatedPath, duration);
            edges.Add(edge);
            return edge;
        }

        public void Advance(float seconds)
        {
            if (!IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            bool topologyChanged = false;
            foreach (var edge in edges)
            {
                if (!edge.IsValid || edge.IsComplete) continue;
                edge.Progress = Mathf.Min(1, edge.Progress + seconds / edge.Duration);
                if (edge.IsComplete) topologyChanged = true;
            }
            if (topologyChanged) RecalculateConnectivity();
        }

        public void InvalidateEdge(int edgeId)
        {
            var edge = edges.Find(candidate => candidate.Id == edgeId);
            if (edge == null) throw new ArgumentException("Unknown edge.");
            edge.IsValid = false;
            RecalculateConnectivity();
        }

        private void RecalculateConnectivity()
        {
            var adjacency = new Dictionary<int, List<int>>();
            foreach (var edge in edges)
            {
                if (!edge.IsComplete) continue;
                if (!adjacency.ContainsKey(edge.SourceId)) adjacency[edge.SourceId] = new List<int>();
                if (!adjacency.ContainsKey(edge.TargetId)) adjacency[edge.TargetId] = new List<int>();
                adjacency[edge.SourceId].Add(edge.TargetId);
                adjacency[edge.TargetId].Add(edge.SourceId);
            }
            connected.Clear(); connected.Add(RootId);
            var queue = new Queue<int>(); queue.Enqueue(RootId);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                if (!adjacency.TryGetValue(current, out var neighbours)) continue;
                foreach (int next in neighbours) if (connected.Add(next)) queue.Enqueue(next);
            }
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
