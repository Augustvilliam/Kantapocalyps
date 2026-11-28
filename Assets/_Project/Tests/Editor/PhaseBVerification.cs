using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Kantarellworld.Editor;

namespace Kantarellworld.Tests
{
    // Uses the installed Editor directly; no test-package or input-system migration is needed.
    public static class PhaseBVerification
    {
        private const string RunKey = "Kantarellworld.PhaseBVerification";
        private const string FailKey = RunKey + ".Failed";
        private static int frames;
        private static int checks;

        [InitializeOnLoadMethod]
        private static void Register() => EditorApplication.update += WatchPlayMode;

        public static void RunAll()
        {
            try
            {
                PhaseBSceneSetup.UpgradeSavedScene();
                RunEditChecks();
                SessionState.SetInt(FailKey,0);
                SessionState.SetInt(RunKey,1);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void WatchPlayMode()
        {
            int phase = SessionState.GetInt(RunKey,0);
            if (phase == 1 && EditorApplication.isPlaying && !EditorApplication.isCompiling && ++frames > 10)
            {
                SessionState.SetInt(RunKey,2);
                try { RunPlayChecks(); }
                catch (Exception error) { SessionState.SetInt(FailKey,1); Debug.LogException(error); }
                EditorApplication.ExitPlaymode();
            }
            if (phase == 2 && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                int result = SessionState.GetInt(FailKey,1);
                SessionState.SetInt(RunKey,0);
                if (result == 0) Debug.Log("PHASE_B_ALL_CHECKS_PASSED");
                EditorApplication.Exit(result);
            }
        }

        [MenuItem("Kantarellworld/Verify Phase B Domain Rules")]
        public static void RunEditChecks()
        {
            checks = 0;
            var graph = new ColonyGraph(new Vector2(-5,-0.45f));
            var root = graph.GetNode(graph.RootId);
            var a = graph.AddNode(new Vector2(-7,-2));
            var b = graph.AddNode(new Vector2(-9,-3));
            var orphan = graph.AddNode(new Vector2(-5.01f,-0.45f));
            Check(graph.IsConnected(root.Id) && !graph.IsConnected(orphan.Id),"Proximity never connects nodes");
            var edgeA = graph.BeginEdge(root.Id,a.Id,new[] { root.Position,a.Position },2);
            var edgeB = graph.BeginEdge(a.Id,b.Id,new[] { a.Position,b.Position },1);
            graph.Advance(1);
            Check(!graph.IsConnected(a.Id) && !graph.IsConnected(b.Id) && edgeB.IsComplete,"Incomplete upstream edge blocks reachability");
            graph.Advance(1);
            Check(graph.IsConnected(a.Id) && graph.IsConnected(b.Id),"Multi-edge reachability");
            graph.InvalidateEdge(edgeA.Id);
            Check(!graph.IsConnected(a.Id) && !graph.IsConnected(b.Id),"Invalid completed edge disconnects descendants");
            graph.BeginEdge(root.Id,b.Id,new[] { root.Position,b.Position },1);
            graph.Advance(1);
            Check(graph.IsConnected(a.Id) && graph.IsConnected(b.Id),"Reconnection traverses edges in both directions");
            ExpectArgument(() => graph.BeginEdge(a.Id,b.Id,new[] { a.Position,b.Position },1),"Duplicate edges rejected");
            ExpectArgument(() => graph.BeginEdge(root.Id,999,new[] { root.Position,b.Position },1),"Missing node rejected");
            ExpectArgument(() => graph.BeginEdge(root.Id,orphan.Id,new[] { a.Position,orphan.Position },1),"Endpoint mismatch rejected");
            ExpectArgument(() => graph.AddNode(new Vector2(float.NaN,0)),"Non-finite positions rejected");
            var fine = TimedGraph(); var coarse = TimedGraph();
            for (int i = 0; i < 60; i++) fine.Advance(1f / 60);
            for (int i = 0; i < 10; i++) coarse.Advance(0.1f);
            Check(Mathf.Abs(fine.Edges[0].Progress-coarse.Edges[0].Progress) < 0.00001f,"Frame-independent elapsed growth");
            Check(!fine.IsConnected(1),"Half-grown edge remains disconnected");

            var terrainObject = new GameObject("Temporary terrain verification");
            try
            {
                var terrain = terrainObject.AddComponent<ForestTerrain>();
                Check(!terrain.IsSurfaceAvailable(1) && !terrain.IsSurfaceAvailable(-1,0.6f),"Stone and mushroom footprint block emergence");
                Check(terrain.IsSurfaceAvailable(-5) && terrain.IsSurfaceAvailable(6),"Original and decorative tree surface allowed");
                Check(!terrain.IsSoil(new Vector2(0,0)) && !terrain.IsSoil(new Vector2(49,-2)),"Surface and world edges reject underground growth");
                var curve = MyceliumPath.Create(new Vector2(-5,-0.45f),new Vector2(-7,-2),0.22f);
                Check(terrain.IsPathValid(curve,0.055f),"Organic polyline fits soil");
                Check(!terrain.IsPathValid(new[] { new Vector2(-5,-1),new Vector2(-4,0.3f),new Vector2(-3,-1) },0.055f),"Cosmetic path cannot leave soil");
                bool curved = false;
                for (int i = 1; i < curve.Length-1; i++)
                    curved |= Vector2.Distance(curve[i],Vector2.Lerp(curve[0],curve[curve.Length-1],i / (float)(curve.Length-1))) > 0.01f;
                Check(curved,"Rendered path has organic variation");
            }
            finally { UnityEngine.Object.DestroyImmediate(terrainObject); }
            Debug.Log("PHASE_B_EDIT_CHECKS_PASSED: " + checks + " assertions.");
        }

        private static ColonyGraph TimedGraph()
        {
            var graph = new ColonyGraph(Vector2.zero);
            var node = graph.AddNode(Vector2.right);
            graph.BeginEdge(graph.RootId,node.Id,new[] { Vector2.zero,Vector2.right },2);
            return graph;
        }

        public static void RunPlayChecks()
        {
            checks = 0;
            var controller = UnityEngine.Object.FindFirstObjectByType<MyceliumGrowthController>();
            Check(controller && controller.Graph != null,"Scene starts a colony in Play Mode");
            controller.enabled = false; // Advance the production simulation deterministically below.
            bool passiveWasEnabled = controller.PassiveFruitingEnabled;
            bool seekingWasEnabled = controller.AutomaticRootSeekingEnabled;
            controller.AutomaticRootSeekingEnabled = false;
            controller.PassiveFruitingEnabled = false; // Isolate the original 0.1 manual-growth assertions.
            var original = GameObject.Find("Original chanterelle — stationary").transform;
            Vector3 originalPosition = original.position;
            Check(controller.MushroomCount == 1 && controller.Graph.Nodes.Count == 1,"Scene starts with exactly one mushroom and root");
            Check(controller.TryGrow(new Vector2(-7,-2),false),"Start underground growth");
            int first = controller.Graph.Nodes[1].Id;
            Check(!controller.Graph.IsConnected(first) && !controller.SelectNode(first),"Growing destination cannot act as source");
            int count = controller.Graph.Nodes.Count;
            Check(!controller.TryGrow(new Vector2(-8,-2),false) && controller.Graph.Nodes.Count == count,"Repeated request while growing is rejected");
            controller.AdvanceSimulation(0.5f);
            var line = GameObject.Find("Mycelium edge 0").GetComponent<LineRenderer>();
            Vector3 tip = line.GetPosition(line.positionCount-1);
            Check(controller.GrowthProgress > 0 && controller.GrowthProgress < 1 && Vector2.Distance(tip,new Vector2(-7,-2)) > 0.1f,
                "Partial growth renders a moving tip before destination");
            Capture("Verification/mycelium-growing.png");
            controller.AdvanceSimulation(10);
            Check(controller.Graph.IsConnected(first) && controller.SelectedNodeId == first,"Completed edge connects and selects destination");
            count = controller.Graph.Nodes.Count;
            Check(!controller.TryGrow(new Vector2(-7.05f,-2),false) && controller.Graph.Nodes.Count == count,"Near-duplicate placement rejected");
            controller.SelectNode(controller.Graph.RootId);
            Check(controller.TryGrow(new Vector2(-2.7f,-2.2f),false),"Branch from original root");
            controller.AdvanceSimulation(10);
            int branch = controller.SelectedNodeId;
            controller.SelectNode(first);
            Check(controller.TryGrow(new Vector2(-9,-0.45f),false),"Extend through intermediate underground node");
            controller.AdvanceSimulation(10);
            count = controller.Graph.Edges.Count;
            Check(controller.TryGrow(new Vector2(-9,0),true),"Emerge from an existing connected surface node");
            Check(controller.Graph.Edges.Count == count && controller.MushroomCount == 2,"Existing surface node needs no duplicate edge");
            var offspring = GameObject.Find("Offspring — node " + controller.SelectedNodeId).GetComponent<MushroomEntity>();
            float smallScale = offspring.transform.localScale.x;
            controller.AdvanceSimulation(0.5f);
            Check(offspring.transform.localScale.x > smallScale && offspring.transform.localScale.x < 0.6f,"Mushroom grows progressively");
            controller.SelectNode(branch);
            Check(!controller.TryGrow(new Vector2(1,0),true),"Stone blocks mushroom request");
            Check(!controller.TryGrow(new Vector2(40,-2),false),"Range blocks distant target");
            Check(!controller.TryGrow(new Vector2(-3,3),false),"Air target rejected");
            Check(controller.TryGrow(new Vector2(-1.8f,0),true),"New surface target starts mycelium first");
            Check(controller.MushroomCount == 2,"No mushroom before connecting edge finishes");
            controller.AdvanceSimulation(10);
            Check(controller.MushroomCount == 3,"Connected edge completion creates offspring");
            var newest = GameObject.Find("Offspring — node " + controller.SelectedNodeId).GetComponent<MushroomEntity>();
            Check(Mathf.Abs(newest.transform.localScale.x-0.6f) < 0.001f,"Emergence uses leftover elapsed time in a long frame");
            controller.AdvanceSimulation(3);
            Check(offspring.IsConnected && Mathf.Abs(offspring.transform.localScale.x-0.6f) < 0.001f,"Offspring matures below original size");
            Check(original.position == originalPosition,"Simulation never moves original mushroom");
            Capture("Verification/colony-grown.png");
            controller.ResetColony();
            Check(controller.Graph.Nodes.Count == 1 && controller.Graph.Edges.Count == 0 && controller.MushroomCount == 1 && !controller.IsGrowing,
                "Reset removes old topology, growth and offspring");
            Check(controller.TryGrow(new Vector2(-6,-2),false),"Growth works again after reset");
            controller.ResetColony();
            Check(!controller.IsGrowing && controller.Graph.Nodes.Count == 1,"Reset cancels in-progress edge");
            controller.Initialize();
            Check(controller.MushroomCount == 1,"Repeated initialization is idempotent");
            Debug.Log("PHASE_B_PLAY_CHECKS_PASSED: " + checks + " assertions.");
            controller.PassiveFruitingEnabled = passiveWasEnabled;
            controller.AutomaticRootSeekingEnabled = seekingWasEnabled;
        }

        private static void Capture(string path)
        {
            var camera = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>();
            var texture = new RenderTexture(1280,720,24);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture = texture;
                camera.Render();
                RenderTexture.active = texture;
                image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
                Directory.CreateDirectory("Verification");
                File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget; RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Phase B check failed: " + message);
            checks++;
        }

        private static void ExpectArgument(Action action, string message)
        {
            try { action(); } catch (ArgumentException) { checks++; return; }
            throw new InvalidOperationException("Phase B check failed: " + message);
        }
    }
}
