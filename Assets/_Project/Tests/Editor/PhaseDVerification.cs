using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Kantarellworld.Editor;

namespace Kantarellworld.Tests
{
    public static class PhaseDVerification
    {
        private const string Key = "Kantarellworld.PhaseDVerification";
        private static int frames;
        private static int checks;
        private static double captureStarted;
        private static string CapturePath => Path.GetFullPath(SessionState.GetBool(Key+".DebugCapture",false)
            ? "Verification/phase-d-debug.png" : "Verification/phase-d-ui.png");
        [InitializeOnLoadMethod] private static void Register() => EditorApplication.update += Watch;

        public static void RunAll()
        {
            try
            {
                ForestSceneBuilder.Verify();
                PhaseCSceneSetup.UpgradeSavedScene();
                PhaseBVerification.RunEditChecks();
                PhaseCVerification.RunHealthChecks();
                SessionState.SetInt(Key+".Failed",0);
                SessionState.SetBool(Key+".DebugCapture",false);
                SessionState.SetInt(Key,1);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void Watch()
        {
            int phase = SessionState.GetInt(Key,0);
            if (phase == 1 && EditorApplication.isPlaying && !EditorApplication.isCompiling && ++frames > 10)
            {
                try
                {
                    PhaseBVerification.RunPlayChecks(); PhaseCVerification.RunPlayChecks(); RunInteractionChecks();
                    if (Application.isBatchMode)
                    {
                        Debug.Log("PHASE_D_UI_CAPTURE_SKIPPED: use a non-batch Editor run to capture OnGUI.");
                        frames = 0; SessionState.SetInt(Key,2); EditorApplication.ExitPlaymode();
                        return;
                    }
                    PrepareVisualFixture();
                    Directory.CreateDirectory("Verification");
                    if (File.Exists(CapturePath)) File.Delete(CapturePath);
                    var gameViewType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView",true);
                    EditorWindow.GetWindow(gameViewType).Focus();
                    frames = 0;
                    SessionState.SetInt(Key,4);
                }
                catch (Exception error) { Fail(error); }
            }
            if (phase == 4)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                if (++frames > 10)
                {
                    captureStarted = EditorApplication.timeSinceStartup;
                    SessionState.SetInt(Key,3);
                    ScreenCapture.CaptureScreenshot(CapturePath);
                }
            }
            if (phase == 3)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                if (File.Exists(CapturePath) && new FileInfo(CapturePath).Length > 1000)
                {
                    Debug.Log("PHASE_D_UI_CAPTURED: " + CapturePath);
                    frames = 0;
                    if (!SessionState.GetBool(Key+".DebugCapture",false))
                    {
                        SessionState.SetBool(Key+".DebugCapture",true);
                        UnityEngine.Object.FindFirstObjectByType<PrototypeUI>().ShowDebug = true;
                        if (File.Exists(CapturePath)) File.Delete(CapturePath);
                        SessionState.SetInt(Key,4);
                    }
                    else { SessionState.SetInt(Key,2); EditorApplication.ExitPlaymode(); }
                }
                else if (EditorApplication.timeSinceStartup-captureStarted > 20)
                    Fail(new InvalidOperationException("Game-view screenshot was not produced within 20 seconds."));
            }
            if (phase == 2 && !EditorApplication.isPlayingOrWillChangePlaymode && ++frames > 10)
            {
                int result = SessionState.GetInt(Key+".Failed",1);
                SessionState.SetInt(Key,0);
                if (result == 0) Debug.Log("PHASE_D_ALL_CHECKS_PASSED");
                EditorApplication.Exit(result);
            }
        }

        private static void Fail(Exception error)
        {
            Debug.LogException(error); SessionState.SetInt(Key+".Failed",1);
            SessionState.SetInt(Key,2); EditorApplication.ExitPlaymode();
        }

        public static void RunInteractionChecks()
        {
            checks = 0;
            var colony = UnityEngine.Object.FindFirstObjectByType<MyceliumGrowthController>();
            var cameraController = UnityEngine.Object.FindFirstObjectByType<CameraController2D>();
            var camera = cameraController.GetComponent<UnityEngine.Camera>();
            var ui = UnityEngine.Object.FindFirstObjectByType<PrototypeUI>();
            colony.enabled = false;
            bool passiveWasEnabled = colony.PassiveFruitingEnabled;
            bool seekingWasEnabled = colony.AutomaticRootSeekingEnabled;
            colony.AutomaticRootSeekingEnabled = false;
            colony.PassiveFruitingEnabled = false;
            colony.ResetColony();
            colony.SelectTool(GrowthTool.Spore);
            colony.HandleWorldPointer(new Vector2(-8,0),0.6f,true);
            Check(colony.Spores.IsFlying,"World-pointer interaction launches spore");
            colony.AdvanceSimulation(5);
            var isolated = colony.InspectedMushroom;
            colony.SelectTool(GrowthTool.Mycelium);
            int before = colony.Graph.Nodes.Count;
            Vector2 nearNode = colony.Graph.GetNode(isolated.NodeId).Position + Vector2.right * 0.5f;
            colony.HandleWorldPointer(nearNode,0.6f,false);
            Check(colony.Graph.Nodes.Count == before && !colony.IsGrowing,"Hover preview never mutates topology");
            Check(colony.TargetHint.Contains("ansluta nod"),"Zoomed-out hit preview describes reconnection");
            var preview = GameObject.Find("Target preview").GetComponent<LineRenderer>();
            Check(Vector2.Distance(preview.GetPosition(preview.positionCount-1),colony.Graph.GetNode(isolated.NodeId).Position) < 0.001f,
                "Preview snaps to actual disconnected node");
            colony.HandleWorldPointer(nearNode,0.6f,true);
            Check(colony.IsGrowing && colony.Graph.Nodes.Count == before,"Zoomed-out click connects existing node without duplicate");
            for (int i = 0; i < 10; i++) colony.HandleWorldPointer(nearNode,0.6f,true);
            Check(colony.Graph.Edges.Count == 1 && colony.Graph.Nodes.Count == before,"Repeated clicks preserve one edge and target");
            colony.AdvanceSimulation(5);
            Check(isolated.IsConnected,"Pointer-selected reconnection completes");
            float rescued = isolated.Health.Current;
            colony.AdvanceSimulation(5);
            Check(isolated.Health.Current == rescued,"Pointer reconnection stops isolation damage");
            colony.HandleWorldPointer(new Vector2(-4.7f,0.7f),0.6f,true);
            Check(colony.SelectedNodeId == colony.Graph.RootId,"Click on original mushroom selects root");
            colony.SelectTool(GrowthTool.Spore);
            colony.ResetColony();
            Check(colony.Tool == GrowthTool.Mycelium && colony.TargetHint == null && colony.InspectedMushroom.IsOriginal,
                "Reset restores tool, inspection and fresh targeting state");

            camera.aspect = 16f/9;
            cameraController.FocusOriginal();
            camera.orthographicSize = 3;
            float start = camera.transform.position.x;
            cameraController.PanInput(1,0.1f);
            float closeSpeed = (camera.transform.position.x-start) / camera.orthographicSize;
            cameraController.FocusOriginal();
            camera.orthographicSize = 14;
            start = camera.transform.position.x;
            cameraController.PanInput(1,0.1f);
            float farSpeed = (camera.transform.position.x-start) / camera.orthographicSize;
            Check(Mathf.Abs(closeSpeed-farSpeed) < 0.0001f,"Pan covers consistent fraction of view across zoom levels");
            cameraController.FocusOriginal(); cameraController.PanInput(1,0.2f);
            float oneStepX = camera.transform.position.x;
            cameraController.FocusOriginal();
            for (int i = 0; i < 20; i++) cameraController.PanInput(1,0.01f);
            Check(Mathf.Abs(camera.transform.position.x-oneStepX) < 0.0001f,"Camera input is frame independent");
            cameraController.FocusOriginal();
            Vector3 anchor = camera.ViewportToWorldPoint(new Vector3(0.75f,0.5f,10));
            float anchorX = camera.WorldToViewportPoint(anchor).x;
            float height = camera.transform.position.y;
            cameraController.ZoomAt(1,anchor);
            Check(Mathf.Abs(camera.WorldToViewportPoint(anchor).x-anchorX) < 0.0001f,"Zoom keeps cursor anchor at same horizontal screen position");
            Check(camera.transform.position.y == height,"Zoom preserves cross-section height");
            cameraController.ZoomAt(-1,anchor);
            Check(Mathf.Abs(camera.transform.position.x+5) < 0.001f && Mathf.Abs(camera.orthographicSize-7) < 0.001f,"Zoom in/out is reversible away from bounds");
            cameraController.Pan(10000); cameraController.ZoomAt(-100,new Vector2(48,0));
            Check(camera.transform.position.x+camera.orthographicSize*camera.aspect <= 48.001f,"Anchored zoom obeys right world bound");
            cameraController.Pan(-10000); cameraController.ZoomAt(-100,new Vector2(-48,0));
            Check(camera.transform.position.x-camera.orthographicSize*camera.aspect >= -48.001f,"Anchored zoom obeys left world bound");
            cameraController.FocusOriginal();
            ui.ShowDebug = false;
            Vector2 panelPoint = new Vector2(40,Screen.height-40);
            Check(PrototypeUI.ContainsScreenPoint(panelPoint),"Main UI blocks world interaction");
            float zoom = camera.orthographicSize;
            cameraController.ZoomInput(1,panelPoint);
            Check(camera.orthographicSize == zoom,"Scrolling over UI does not zoom world");
            cameraController.ZoomInput(1,new Vector2(Screen.width*0.75f,Screen.height*0.5f));
            Check(camera.orthographicSize < zoom,"Scrolling over world zooms normally");
            cameraController.ZoomInput(1,new Vector2(-1,Screen.height*0.5f));
            float after = camera.orthographicSize;
            cameraController.ZoomInput(1,new Vector2(-1,-1));
            Check(camera.orthographicSize == after,"Off-screen mouse position does not zoom");
            ui.enabled = false;
            Check(!PrototypeUI.ContainsScreenPoint(panelPoint),"Disabled UI leaves no invisible blocking region");
            ui.enabled = true;
            int nodes = colony.Graph.Nodes.Count;
            float health = colony.Mushrooms[0].Health.Current;
            cameraController.PanInput(1,0.1f); cameraController.ZoomAt(1,new Vector2(-2,0)); cameraController.FocusOriginal();
            Check(colony.Graph.Nodes.Count == nodes && colony.Mushrooms[0].Health.Current == health,"Camera controls do not affect colony simulation");
            Check(Mathf.Abs(camera.transform.position.x+5) < 0.001f && Mathf.Abs(camera.orthographicSize-7) < 0.001f,"Focus restores original and comfortable zoom");
            Debug.Log("PHASE_D_INTERACTION_CHECKS_PASSED: " + checks + " assertions.");
            colony.PassiveFruitingEnabled = passiveWasEnabled;
            colony.AutomaticRootSeekingEnabled = seekingWasEnabled;
        }

        private static void PrepareVisualFixture()
        {
            var colony = UnityEngine.Object.FindFirstObjectByType<MyceliumGrowthController>();
            colony.ResetColony();
            colony.TrySpore(new Vector2(-8,0)); colony.AdvanceSimulation(5);
            colony.TryGrow(colony.Graph.GetNode(colony.InspectedMushroom.NodeId).Position,false); colony.AdvanceSimulation(4);
            colony.TrySpore(new Vector2(-13,0)); colony.AdvanceSimulation(4);
            colony.SelectTool(GrowthTool.Mycelium);
            UnityEngine.Object.FindFirstObjectByType<CameraController2D>().FocusOriginal();
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Phase D check failed: " + message);
            checks++;
        }
    }
}
