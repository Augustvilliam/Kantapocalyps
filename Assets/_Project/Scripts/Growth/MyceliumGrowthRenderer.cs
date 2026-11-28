using System.Collections.Generic;
using UnityEngine;

namespace Kantarellworld
{
    public sealed class MyceliumGrowthRenderer : MonoBehaviour
    {
        private sealed class EdgeView
        {
            public LineRenderer Line;
            public Vector3[] Points;
            public float[] Distances;
        }

        private readonly Dictionary<int, EdgeView> edges = new Dictionary<int, EdgeView>();
        private readonly Dictionary<int, LineRenderer> nodes = new Dictionary<int, LineRenderer>();
        private Material material;
        private LineRenderer preview;
        private LineRenderer selected;
        private Color colonyColor;
        private float width;

        public void Initialize(Color color, float lineWidth)
        {
            colonyColor = color; width = lineWidth;
            material = new Material(Shader.Find("Sprites/Default"));
            preview = CreateLine("Target preview", color, width * 0.7f);
            selected = CreateLine("Selected source", Color.white, width * 0.65f);
            preview.enabled = selected.enabled = false;
        }

        public void AddNode(ColonyGraph.Node node)
        {
            var marker = CreateLine("Node " + node.Id, colonyColor, width * 0.9f);
            Circle(marker, node.Position, width * 1.9f);
            nodes.Add(node.Id, marker);
        }

        public void AddMushroomAnchor(ColonyGraph.Node node, float stemBaseHeight, bool passive = false)
        {
            // A mushroom's own underground stem, not an edge between colony nodes.
            var stalk = CreateLine("Mushroom anchor " + node.Id,colonyColor,passive ? width * 0.65f : width);
            if (passive)
            {
                var path = MyceliumPath.Create(node.Position,new Vector2(node.Position.x,stemBaseHeight),0.08f,16);
                stalk.positionCount = path.Length;
                for (int i = 0; i < path.Length; i++) stalk.SetPosition(i,new Vector3(path[i].x,path[i].y,-3));
                return;
            }
            stalk.positionCount = 2;
            stalk.SetPosition(0,new Vector3(node.Position.x,node.Position.y,-3));
            stalk.SetPosition(1,new Vector3(node.Position.x,stemBaseHeight,-3));
        }

        public void AddEdge(ColonyGraph.Edge edge)
        {
            var points = new Vector3[edge.Path.Count];
            var distances = new float[edge.Path.Count];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector3(edge.Path[i].x, edge.Path[i].y, -3);
                if (i > 0) distances[i] = distances[i - 1] + Vector3.Distance(points[i - 1], points[i]);
            }
            var view = new EdgeView { Line = CreateLine("Mycelium edge " + edge.Id, colonyColor, width),
                Points = points, Distances = distances };
            edges.Add(edge.Id, view);
            Reveal(view, edge.Progress);
        }

        public void Refresh(ColonyGraph graph, int selectedId)
        {
            foreach (var edge in graph.Edges)
            {
                var view = edges[edge.Id];
                view.Line.enabled = edge.IsValid;
                Reveal(view, edge.Progress);
            }
            foreach (var node in graph.Nodes)
            {
                var marker = nodes[node.Id];
                Color color = graph.IsConnected(node.Id) ? colonyColor : new Color(0.57f,0.48f,0.29f);
                marker.startColor = marker.endColor = color;
            }
            var source = graph.GetNode(selectedId);
            selected.enabled = source != null;
            if (source != null) Circle(selected, source.Position, width * 4.5f);
        }

        public void ShowPreview(Vector2[] path, bool valid)
        {
            preview.enabled = path != null;
            if (path == null) return;
            preview.positionCount = path.Length;
            Color tint = valid ? new Color(0.68f,1,0.45f,0.65f) : new Color(1,0.28f,0.18f,0.8f);
            preview.startColor = preview.endColor = tint;
            for (int i = 0; i < path.Length; i++) preview.SetPosition(i, new Vector3(path[i].x,path[i].y,-3));
        }

        private static void Reveal(EdgeView view, float progress)
        {
            float distance = view.Distances[view.Distances.Length - 1] * progress;
            int end = 1;
            while (end < view.Distances.Length - 1 && view.Distances[end] < distance) end++;
            view.Line.positionCount = end + 1;
            for (int i = 0; i < end; i++) view.Line.SetPosition(i, view.Points[i]);
            float length = view.Distances[end] - view.Distances[end - 1];
            float t = length > 0 ? (distance - view.Distances[end - 1]) / length : 1;
            view.Line.SetPosition(end, Vector3.Lerp(view.Points[end - 1],view.Points[end],t));
        }

        private LineRenderer CreateLine(string label, Color color, float lineWidth)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.startColor = line.endColor = color;
            line.startWidth = line.endWidth = lineWidth;
            line.numCapVertices = 5; line.numCornerVertices = 4;
            line.sortingOrder = 5;
            line.positionCount = 0;
            return line;
        }

        private static void Circle(LineRenderer line, Vector2 center, float radius)
        {
            const int segments = 20;
            line.positionCount = segments + 1;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                line.SetPosition(i, new Vector3(center.x + Mathf.Cos(angle) * radius, center.y + Mathf.Sin(angle) * radius, -4));
            }
        }

        private void OnDestroy()
        {
            if (!material) return;
            if (Application.isPlaying) Destroy(material); else DestroyImmediate(material);
        }
    }
}
