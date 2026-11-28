using UnityEngine;

namespace Kantarellworld
{
    public sealed class SporePropagationController : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float maximumRange = 9;
        [SerializeField, Min(0.1f)] private float travelSpeed = 5;
        [SerializeField, Min(0)] private float arcHeight = 2;
        [SerializeField] private Color sporeColor = new Color(1,0.94f,0.58f);
        private MyceliumGrowthController colony;
        private ForestTerrain terrain;
        private Transform visualParent;
        private GameObject flight;
        private LineRenderer trail;
        private LineRenderer head;
        private Material material;
        private Vector2[] path;
        private float[] distances;
        private float elapsed;
        private float duration;
        public bool IsFlying => flight != null;
        public float TargetX { get; private set; }
        public float Progress => IsFlying ? Mathf.Clamp01(elapsed / duration) : 0;
        public float TimeUntilArrival => IsFlying ? Mathf.Max(0,duration-elapsed) : float.PositiveInfinity;
        public float MaximumRange => maximumRange;

        public void Initialize(MyceliumGrowthController host, ForestTerrain forest, Transform parent)
        {
            Cancel(); colony = host; terrain = forest; visualParent = parent;
            if (!material) material = new Material(Shader.Find("Sprites/Default"));
        }

        public bool ValidateTarget(Vector2 target, out Vector2[] preview, out string reason)
        {
            preview = null;
            reason = "Vänta tills sporen har landat.";
            if (IsFlying) return false;
            var source = colony.PropagationSource;
            if (!source || !source.CanPropagate) { reason = "Välj en levande ansluten svamp som källa."; return false; }
            Vector2 launch = (Vector2)source.transform.position + Vector2.up * (1.35f * source.transform.localScale.y);
            Vector2 landing = new Vector2(target.x,terrain.SurfaceHeight + 0.15f);
            preview = CreatePath(launch,landing);
            if (Mathf.Abs(target.y-terrain.SurfaceHeight) > 1.5f || float.IsNaN(target.y))
            { reason = "Sporen måste landa vid markytan."; return false; }
            if (Mathf.Abs(target.x-source.transform.position.x) > maximumRange)
            { reason = "Utanför sporernas räckvidd från vald svamp."; return false; }
            if (!colony.CanPlaceMushroom(target.x))
            { reason = "Sporen får inte plats: sten, befintlig svamp, nod eller reserverad yta."; return false; }
            if (colony.HasSurfaceNode(target.x))
            { reason = "Här finns redan en nod. Använd Ny svamp eller anslut noden med Mycel."; return false; }
            reason = "Klicka för att skicka en spor. Avkomman börjar frånkopplad.";
            return true;
        }

        public bool TryLaunch(Vector2 target, out string reason)
        {
            if (!ValidateTarget(target,out var validatedPath,out reason)) return false;
            path = validatedPath;
            TargetX = target.x;
            distances = new float[path.Length];
            for (int i = 1; i < path.Length; i++) distances[i] = distances[i-1] + Vector2.Distance(path[i-1],path[i]);
            duration = Mathf.Max(0.2f,distances[distances.Length-1] / travelSpeed);
            elapsed = 0;
            flight = new GameObject("Travelling spore");
            flight.transform.SetParent(visualParent,false);
            trail = CreateLine("Spore trail",0.035f);
            head = CreateLine("Spore",0.055f);
            Draw();
            reason = "Sporen är på väg. Anslut den nya svampen innan hälsan tar slut.";
            return true;
        }

        public void AdvanceFlight(float seconds)
        {
            if (!IsFlying) return;
            elapsed = Mathf.Min(duration,elapsed+seconds);
            Draw();
            if (elapsed < duration) return;
            float x = TargetX;
            Cancel(); // Release the reservation before validating the landing again.
            colony.EstablishSporeMushroom(x);
        }

        public void Cancel()
        {
            if (!flight) return;
            flight.SetActive(false);
            if (Application.isPlaying) Destroy(flight); else DestroyImmediate(flight);
            flight = null; path = null; distances = null;
        }

        private Vector2[] CreatePath(Vector2 start, Vector2 end)
        {
            var result = new Vector2[41];
            for (int i = 0; i < result.Length; i++)
            {
                float t = i / (float)(result.Length-1);
                result[i] = Vector2.Lerp(start,end,t) + Vector2.up * (4 * arcHeight * t * (1-t));
            }
            return result;
        }

        private void Draw()
        {
            float distance = distances[distances.Length-1] * Progress;
            int end = 1;
            while (end < path.Length-1 && distances[end] < distance) end++;
            float length = distances[end]-distances[end-1];
            Vector2 position = Vector2.Lerp(path[end-1],path[end],length > 0 ? (distance-distances[end-1]) / length : 1);
            trail.positionCount = end+1;
            for (int i = 0; i < end; i++) trail.SetPosition(i,new Vector3(path[i].x,path[i].y,-5));
            trail.SetPosition(end,new Vector3(position.x,position.y,-5));
            head.positionCount = 17;
            for (int i = 0; i <= 16; i++)
            {
                float angle = i * Mathf.PI / 8;
                head.SetPosition(i,new Vector3(position.x+Mathf.Cos(angle)*0.075f,position.y+Mathf.Sin(angle)*0.075f,-6));
            }
        }

        private LineRenderer CreateLine(string label, float width)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(flight.transform,false);
            line.sharedMaterial = material;
            line.startWidth = line.endWidth = width;
            line.startColor = label == "Spore trail" ? new Color(sporeColor.r,sporeColor.g,sporeColor.b,0.15f) : sporeColor;
            line.endColor = sporeColor;
            line.numCapVertices = line.numCornerVertices = 4;
            line.sortingOrder = 6;
            return line;
        }

        private void OnDestroy()
        {
            Cancel();
            if (!material) return;
            if (Application.isPlaying) Destroy(material); else DestroyImmediate(material);
        }
    }
}
