using UnityEngine;

namespace Kantarellworld
{
    public sealed class MushroomEntity : MonoBehaviour
    {
        private ColonyGraph graph;
        private Vector3 matureScale;
        private float elapsed;
        private float growthDuration;
        private float sizeFraction;
        private float isolatedSize = 0.55f;
        private Renderer[] visuals;
        private MaterialPropertyBlock tint;
        public MushroomHealth Health { get; private set; }
        public int NodeId { get; private set; }
        public bool IsOriginal { get; private set; }
        public bool IsConnected => graph != null && graph.IsConnected(NodeId);
        public bool IsAlive => Health != null && Health.IsAlive;
        public bool CanPropagate => IsAlive && IsConnected;
        public int VisualVariant { get; private set; }
        public bool IsPassive { get; private set; }
        public Vector3 MatureScale => matureScale;
        public float GrowthDuration => growthDuration;
        // All three placeholder caps fit within one unit of their local centre.
        public float MatureSurfaceRadius => Mathf.Abs(matureScale.x);

        public void Initialize(ColonyGraph colony, int nodeId, bool original, Vector3 size, float duration, bool passive = false)
        {
            graph = colony; NodeId = nodeId; IsOriginal = original;
            IsPassive = passive;
            matureScale = size; growthDuration = Mathf.Max(0.01f, duration); elapsed = 0;
            sizeFraction = original ? 1 : 0.05f;
            Health = new MushroomHealth(100,2);
            visuals = GetComponentsInChildren<Renderer>();
            tint = new MaterialPropertyBlock();
            transform.localScale = original ? size : size * 0.05f;
        }

        public void ConfigureIsolation(float health, float decay, float scale, int visualVariant)
        {
            Health = new MushroomHealth(health,decay);
            isolatedSize = Mathf.Clamp01(scale);
            VisualVariant = visualVariant;
            RefreshAppearance();
        }

        public void AdvanceGrowth(float seconds)
        {
            if (IsOriginal) return;
            Health.Advance(seconds,IsConnected,IsOriginal);
            if (!IsAlive) { RefreshAppearance(); return; }
            elapsed += seconds;
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / growthDuration));
            float target = Mathf.Lerp(0.05f, IsConnected ? 1 : isolatedSize, t);
            // SmoothStep's maximum slope is 1.5. Passive fruit bodies reach their
            // sampled size by the sampled duration while reconnection still eases in.
            sizeFraction = Mathf.MoveTowards(sizeFraction,target,seconds * (IsPassive ? 1.5f : 1) / growthDuration);
            transform.localScale = matureScale * sizeFraction;
            RefreshAppearance();
        }

        public void RefreshAppearance()
        {
            if (IsOriginal) return;
            Color color = !IsAlive ? new Color(0.4f,0.38f,0.32f) : IsConnected ? Color.white : new Color(1,0.72f,0.55f);
            tint.SetColor("_Color",color);
            foreach (var visual in visuals) if (visual) visual.SetPropertyBlock(tint);
            if (!IsAlive) transform.localScale = new Vector3(matureScale.x * 0.38f,matureScale.y * 0.16f,matureScale.z);
        }
    }
}
