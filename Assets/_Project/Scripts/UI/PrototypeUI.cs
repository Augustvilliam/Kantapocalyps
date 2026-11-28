using UnityEngine;

namespace Kantarellworld
{
    public sealed class PrototypeUI : MonoBehaviour
    {
        [SerializeField] private CameraController2D cameraController;
        [SerializeField] private MyceliumGrowthController growthController;
        [SerializeField] private bool showDebug;
        private static PrototypeUI instance;
        private GUIStyle wrapStyle;
        public bool ShowDebug { get => showDebug; set => showDebug = value; }
        private void OnEnable() => instance = this;
        private void OnDisable() { if (instance == this) instance = null; }
        public void Configure(CameraController2D controller) => cameraController = controller;
        public void ConfigureGrowth(MyceliumGrowthController controller) => growthController = controller;
        private static float Scale => Mathf.Max(0.4f,Mathf.Min(Mathf.Clamp(Screen.width / 1280f,0.75f,1.5f),
            (Screen.height-30f) / (instance && instance.showDebug ? 400f : 300f)));
        private static Rect Panel => new Rect(16,16,350,270);
        private static Rect DebugPanel => new Rect(16,294,350,74);

        public static bool ContainsScreenPoint(Vector2 position)
        {
            if (!instance || !instance.isActiveAndEnabled) return false;
            Vector2 guiPoint = new Vector2(position.x / Scale,(Screen.height-position.y) / Scale);
            return Panel.Contains(guiPoint) || (instance.showDebug && DebugPanel.Contains(guiPoint));
        }

        private void OnGUI()
        {
            float scale = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUILayout.BeginArea(Panel, GUI.skin.box);
            GUILayout.Label("KANTARELLWORLD  /  0.1.2");
            GUILayout.Label("A/D: panorera · Mushjul: zoom · Space: fokus");
            if (growthController && growthController.Graph != null)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Toggle(growthController.Tool == GrowthTool.Mycelium,"1 · Mycel",GUI.skin.button))
                {
                    if (growthController.Tool != GrowthTool.Mycelium) growthController.SelectTool(GrowthTool.Mycelium);
                }
                if (GUILayout.Toggle(growthController.Tool == GrowthTool.Mushroom,"2 · Ny svamp",GUI.skin.button))
                {
                    if (growthController.Tool != GrowthTool.Mushroom) growthController.SelectTool(GrowthTool.Mushroom);
                }
                if (GUILayout.Toggle(growthController.Tool == GrowthTool.Spore,"3 · Sporer",GUI.skin.button))
                {
                    if (growthController.Tool != GrowthTool.Spore) growthController.SelectTool(GrowthTool.Spore);
                }
                GUILayout.EndHorizontal();
                GUILayout.Label(growthController.TargetHint ?? growthController.Status,WrapStyle(),GUILayout.Height(42));
                string progress = growthController.IsGrowing ? "Mycel " + Mathf.RoundToInt(growthController.GrowthProgress * 100) + " %   " : "";
                if (growthController.Spores.IsFlying) progress += "Spor " + Mathf.RoundToInt(growthController.Spores.Progress * 100) + " %";
                GUILayout.Label(progress.Length > 0 ? progress : "Högerklick: välj originalets rot");
                var inspected = growthController.InspectedMushroom;
                if (inspected)
                    GUILayout.Label((!inspected.IsAlive ? "Vissnad" : inspected.IsConnected ? "Ansluten" : "Frånkopplad")
                        + " · hälsa " + Mathf.CeilToInt(inspected.Health.Current) + "/" + inspected.Health.Maximum);
                GUILayout.Label(growthController.Tool == GrowthTool.Spore ? "Sporkälla: " + (growthController.PropagationSource.IsOriginal
                    ? "originalkantarellen" : "ansluten svamp, nod " + growthController.PropagationSource.NodeId) : "Mycelkälla: nod " + growthController.SelectedNodeId);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Fokusera (Space)") && cameraController) cameraController.FocusOriginal();
                if (GUILayout.Button("Återställ kolonin")) growthController.ResetColony();
                GUILayout.EndHorizontal();
                showDebug = GUILayout.Toggle(showDebug,"Visa testdata");
            }
            GUILayout.EndArea();
            if (showDebug && growthController && growthController.Graph != null)
            {
                GUILayout.BeginArea(DebugPanel,GUI.skin.box);
                GUILayout.Label("Testdata — prototyp");
                GUILayout.Label(growthController.Graph.Nodes.Count + " noder · " + growthController.MushroomCount
                    + " levande svampar · källa " + growthController.SelectedNodeId);
                GUILayout.Label(growthController.DisconnectedCount + " frånkopplade · " + growthController.DeadCount + " vissnade");
                GUILayout.EndArea();
            }
            GUI.matrix = Matrix4x4.identity;
            DrawIsolationLabels();
        }

        private void DrawIsolationLabels()
        {
            if (!growthController || growthController.Graph == null) return;
            var camera = UnityEngine.Camera.main;
            if (!camera) return;
            foreach (var entity in growthController.Mushrooms)
            {
                if (entity.IsOriginal || (entity.IsAlive && entity.IsConnected)) continue;
                Vector3 point = camera.WorldToScreenPoint(entity.transform.position + Vector3.up * (1.8f * entity.transform.localScale.y + 0.2f));
                if (point.z <= 0 || point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height
                    || ContainsScreenPoint(point)) continue;
                GUI.color = entity.IsAlive ? new Color(1,0.72f,0.35f) : Color.gray;
                GUI.Label(new Rect(point.x-65,Screen.height-point.y-20,150,22),entity.IsAlive
                    ? "Frånkopplad " + Mathf.CeilToInt(entity.Health.Current / entity.Health.Maximum * 100) + " %" : "Vissnad");
            }
            GUI.color = Color.white;
        }

        private GUIStyle WrapStyle() => wrapStyle ?? (wrapStyle = new GUIStyle(GUI.skin.label) { wordWrap = true });
    }
}
