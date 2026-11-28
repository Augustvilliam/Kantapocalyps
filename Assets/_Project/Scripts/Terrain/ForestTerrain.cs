using UnityEngine;

namespace Kantarellworld
{
    // Explicit surface data, independent of decorative roots and background art.
    public sealed class ForestTerrain : MonoBehaviour
    {
        [SerializeField] private Rect soilBounds = new Rect(-48, -14, 96, 14);
        [SerializeField] private Vector2[] blockedSurfaceIntervals = { new Vector2(-0.8f, 2.8f) };
        [SerializeField, Min(0)] private float soilSurfaceInset = 0.18f;
        public Rect SoilBounds => soilBounds;
        public float SurfaceHeight => soilBounds.yMax;

        public bool IsSurfaceAvailable(float x, float clearance = 0)
        {
            if (float.IsNaN(x) || float.IsInfinity(x) || clearance < 0) return false;
            if (x - clearance < soilBounds.xMin || x + clearance > soilBounds.xMax) return false;
            foreach (Vector2 interval in blockedSurfaceIntervals)
                if (x + clearance >= interval.x && x - clearance <= interval.y) return false;
            return true;
        }

        public bool IsSoil(Vector2 point, float clearance = 0)
        {
            return point.x >= soilBounds.xMin + clearance && point.x <= soilBounds.xMax - clearance
                && point.y >= soilBounds.yMin + clearance && point.y <= soilBounds.yMax - soilSurfaceInset - clearance;
        }

        public bool IsPathValid(System.Collections.Generic.IReadOnlyList<Vector2> path, float clearance)
        {
            if (path == null || path.Count < 2) return false;
            // Soil is a convex rectangle; valid endpoints imply valid full segments.
            // Roots are decorative and the surface stone does not extend into this soil volume.
            foreach (Vector2 point in path) if (!IsSoil(point, clearance)) return false;
            return true;
        }
    }
}
