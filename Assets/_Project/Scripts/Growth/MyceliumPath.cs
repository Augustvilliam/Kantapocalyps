using UnityEngine;

namespace Kantarellworld
{
    public static class MyceliumPath
    {
        // The same validated polyline is stored in the graph and shown in the preview/rendering.
        public static Vector2[] Create(Vector2 source, Vector2 target, float variation, int segments = 24)
        {
            segments = Mathf.Max(2, segments);
            var points = new Vector2[segments + 1];
            Vector2 normal = Vector2.Perpendicular(target - source).normalized;
            float phase = source.x * 1.17f + target.y * 2.31f;
            float amplitude = Mathf.Min(variation, Vector2.Distance(source, target) * 0.12f);
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float wave = Mathf.Sin(t * Mathf.PI * 3 + phase) * 0.65f + Mathf.Sin(t * Mathf.PI * 7) * 0.35f;
                points[i] = Vector2.Lerp(source, target, t) + normal * (wave * Mathf.Sin(t * Mathf.PI) * amplitude);
            }
            points[0] = source; points[segments] = target;
            return points;
        }
    }
}
