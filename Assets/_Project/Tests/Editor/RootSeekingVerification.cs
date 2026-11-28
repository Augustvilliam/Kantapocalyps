using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Kantarellworld.Editor;

namespace Kantarellworld.Tests
{
    public static class RootSeekingVerification
    {
        private const string Key = "Kantarellworld.RootSeekingVerification";
        private static int frames, checks;
        [InitializeOnLoadMethod] private static void Register() => EditorApplication.update += Watch;

        public static void RunAll()
        {
            try
            {
                ForestSceneBuilder.Verify(); PhaseCSceneSetup.UpgradeSavedScene();
                PlayerSettings.bundleVersion = "0.1.2"; AssetDatabase.SaveAssets();
                PhaseBVerification.RunEditChecks(); PhaseCVerification.RunHealthChecks();
                SessionState.SetInt(Key+".Failed",0); SessionState.SetInt(Key,1);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void Watch()
        {
            int phase = SessionState.GetInt(Key,0);
            if (phase == 1 && EditorApplication.isPlaying && !EditorApplication.isCompiling && ++frames > 10)
            {
                frames = 0; SessionState.SetInt(Key,2);
                try
                {
                    PhaseBVerification.RunPlayChecks(); PhaseCVerification.RunPlayChecks(); PhaseDVerification.RunInteractionChecks();
                    PassiveFruitingVerification.RunPassiveChecks(); RunSeekingChecks();
                }
                catch (Exception error) { Debug.LogException(error); SessionState.SetInt(Key+".Failed",1); }
                EditorApplication.ExitPlaymode();
            }
            if (phase == 2 && !EditorApplication.isPlayingOrWillChangePlaymode && ++frames > 10)
            {
                int code = SessionState.GetInt(Key+".Failed",1); SessionState.SetInt(Key,0);
                if (code == 0) Debug.Log("PATCH_012_ALL_CHECKS_PASSED");
                EditorApplication.Exit(code);
            }
        }

        private static void Reset(MyceliumGrowthController colony)
        {
            colony.AutomaticRootSeekingEnabled = false; colony.PassiveFruitingEnabled = false;
            colony.ResetColony();
        }

        private static int Grow(MyceliumGrowthController colony, Vector2 target)
        {
            Check(colony.TryGrow(target,false),"Build connected fixture node " + target);
            colony.AdvanceSimulation(5); return colony.SelectedNodeId;
        }

        private static MushroomEntity Spore(MyceliumGrowthController colony, float x)
        {
            Check(colony.TrySpore(new Vector2(x,0)),"Establish fixture mushroom with normal spore travel");
            colony.AdvanceSimulation(colony.Spores.TimeUntilArrival);
            return colony.InspectedMushroom;
        }

        private static MushroomEntity NearFixture(MyceliumGrowthController colony, bool secondTarget = false)
        {
            Reset(colony);
            Grow(colony,new Vector2(-8,-1.5f));
            if (secondTarget) Grow(colony,new Vector2(-7.5f,-1.6f));
            return Spore(colony,-8);
        }

        private static void RunSeekingChecks()
        {
            checks = 0;
            var colony = UnityEngine.Object.FindFirstObjectByType<MyceliumGrowthController>();
            colony.enabled = false;
            Check(colony.AutomaticRootSeekingEnabled,"Seeking enabled in delivered scene");
            var data = new SerializedObject(colony);
            Check(data.FindProperty("rootSeekingRange").floatValue == 2 && data.FindProperty("rootSeekingSpeed").floatValue == 0.7f
                && data.FindProperty("rootSeekingInterval").floatValue == 1,"Inspector defaults for local seeking");
            try
            {
                TestBasic(colony); TestRangeAndNewNodes(colony); TestTerrainAndCancellation(colony);
                TestManualInteraction(colony); TestDeath(colony); TestPassiveIntegration(colony); TestConcurrentRoots(colony); TestTiming(colony);
            }
            finally { Reset(colony); colony.PassiveFruitingEnabled = true; colony.AutomaticRootSeekingEnabled = true; }
            Debug.Log("PATCH_012_ROOT_CHECKS_PASSED: " + checks + " assertions.");
        }

        private static void TestBasic(MyceliumGrowthController colony)
        {
            var mushroom = NearFixture(colony,true);
            colony.AdvanceSimulation(3); // Make the isolated fruit body visible before the root comparison.
            int nodes = colony.Graph.Nodes.Count, oldEdges = colony.Graph.Edges.Count;
            int selection = colony.SelectedNodeId;
            var inspected = colony.InspectedMushroom;
            colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(0.6f);
            var root = colony.Graph.Edges.Last();
            Check(root.SourceId == mushroom.NodeId && root.TargetId == 1,"Root grows from isolated mushroom toward nearest connected node");
            Check(colony.SeekingRootCount == 1 && !root.IsComplete && !mushroom.IsConnected,"Nearby node triggers growth, not instant connectivity");
            Check(root.Progress > 0 && root.Progress < 1 && mushroom.Health.Current < 100,"Growth progresses while isolation damage continues");
            Check(colony.Graph.Nodes.Count == nodes && colony.Graph.Edges.Count == oldEdges+1,"Seeking creates exactly one edge between existing nodes");
            var line = GameObject.Find("Mycelium edge " + root.Id).GetComponent<LineRenderer>();
            Check(Vector2.Distance(line.GetPosition(0),colony.Graph.GetNode(mushroom.NodeId).Position) < 0.001f
                && Vector2.Distance(line.GetPosition(line.positionCount-1),colony.Graph.GetNode(1).Position) > 0.1f,
                "Rendered root starts at mushroom and reveals progressively toward target");
            Capture("Verification/root-seeking-growing.png");
            colony.AdvanceSimulation(4);
            Check(root.IsComplete && mushroom.IsConnected && colony.SeekingRootCount == 0,"Completed root grants actual graph reachability");
            float health = mushroom.Health.Current;
            colony.AdvanceSimulation(10);
            Check(mushroom.Health.Current == health && health > 0 && health < 100,"Reconnection stops damage without healing");
            Check(colony.Graph.Edges.Count == oldEdges+1,"Repeated searches add no duplicate connection");
            Check(colony.SelectedNodeId == selection && colony.InspectedMushroom == inspected,"Autonomous root does not change player selection");
            Capture("Verification/root-seeking-connected.png");
        }

        private static void TestRangeAndNewNodes(MyceliumGrowthController colony)
        {
            Reset(colony); Grow(colony,new Vector2(-8,-2.5f));
            var mushroom = Spore(colony,-8);
            colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(4);
            Check(!mushroom.IsConnected && colony.SeekingRootCount == 0 && colony.Graph.Edges.Count == 1,"Outside range stays disconnected and creates no wandering graph nodes");
            Check(colony.TryGrow(new Vector2(-8,-1.5f),false),"Player grows a closer target");
            int nodes = colony.Graph.Nodes.Count;
            colony.AdvanceSimulation(0.1f);
            Check(colony.SeekingRootCount == 0,"In-progress target node is not a valid root destination");
            colony.AdvanceSimulation(5);
            Check(mushroom.IsConnected && colony.Graph.Nodes.Count == nodes,"Later search finds newly completed nearby node without creating nodes");

            mushroom = NearFixture(colony);
            SetRange(colony,0.5f); colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(2);
            Check(colony.SeekingRootCount == 0 && !mushroom.IsConnected,"Configured shorter search range is respected");
            SetRange(colony,2); colony.AdvanceSimulation(1.1f);
            Check(colony.SeekingRootCount == 1,"Periodic search responds to changed Inspector range");
            colony.ResetColony(); colony.AdvanceSimulation(10);
            Check(colony.SeekingRootCount == 0 && colony.Graph.Nodes.Count == 1 && colony.Graph.Edges.Count == 0,"Reset clears all seeking state and visuals");
        }

        private static void TestTerrainAndCancellation(MyceliumGrowthController colony)
        {
            var mushroom = NearFixture(colony);
            var terrain = UnityEngine.Object.FindFirstObjectByType<ForestTerrain>();
            var terrainData = new SerializedObject(terrain);
            float saved = terrainData.FindProperty("soilSurfaceInset").floatValue;
            try
            {
                SetInset(terrainData,2);
                colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(2);
                Check(colony.SeekingRootCount == 0 && colony.Graph.Edges.Count == 1,"Invalid soil path prevents automatic connection");
                SetInset(terrainData,saved); colony.AdvanceSimulation(1.1f);
                Check(colony.SeekingRootCount == 1,"Root begins when terrain path becomes valid");
                var edge = colony.Graph.Edges.Last();
                SetInset(terrainData,2); colony.AdvanceSimulation(0.1f);
                Check(!edge.IsValid && !mushroom.IsConnected && colony.SeekingRootCount == 0,"Changed invalid terrain cancels growing root before connectivity");
            }
            finally { SetInset(terrainData,saved); }
            mushroom = NearFixture(colony);
            colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(0.1f);
            var seeking = colony.Graph.Edges.Last();
            colony.Graph.InvalidateEdge(0); colony.AdvanceSimulation(0.1f);
            Check(!seeking.IsValid && !mushroom.IsConnected && colony.SeekingRootCount == 0,"Target losing root reachability cancels the attempted connection");
            mushroom = NearFixture(colony);
            colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(0.1f);
            seeking = colony.Graph.Edges.Last();
            colony.AutomaticRootSeekingEnabled = false; colony.AdvanceSimulation(0.1f);
            Check(!seeking.IsValid && colony.SeekingRootCount == 0,"Disabling feature cancels pending roots");
        }

        private static void TestManualInteraction(MyceliumGrowthController colony)
        {
            var mushroom = NearFixture(colony,true);
            colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(0.1f);
            var automatic = colony.Graph.Edges.Last();
            colony.SelectNode(1);
            Check(!colony.TryGrow(colony.Graph.GetNode(mushroom.NodeId).Position,false),"Manual duplicate of a seeking root is rejected safely");
            Check(colony.Graph.Edges.Count == 3,"Duplicate rejection does not add another edge");
            colony.SelectNode(2);
            Check(colony.TryGrow(colony.Graph.GetNode(mushroom.NodeId).Position,false),"Manual rescue can grow concurrently from another connected node");
            colony.AdvanceSimulation(1);
            Check(mushroom.IsConnected && !automatic.IsValid && colony.SeekingRootCount == 0,"Earlier manual rescue cancels unnecessary incomplete automatic root");

            mushroom = NearFixture(colony);
            colony.SelectNode(1);
            Check(colony.TryGrow(colony.Graph.GetNode(mushroom.NodeId).Position,false),"Start manual rescue before first search");
            colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(0.1f);
            Check(colony.SeekingRootCount == 0 && colony.Graph.Edges.Count == 2,"Seeking respects pending manual root to same mushroom");
            colony.AdvanceSimulation(2);
            Check(mushroom.IsConnected,"Original manual rescue still completes normally");
        }

        private static void TestDeath(MyceliumGrowthController colony)
        {
            var mushroom = NearFixture(colony);
            mushroom.ConfigureIsolation(0.1f,2,0.55f,mushroom.VisualVariant);
            colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(5);
            Check(!mushroom.IsAlive && !mushroom.IsConnected && colony.SeekingRootCount == 0,"Death during seeking cancels root and cannot resurrect mushroom");
            Check(!colony.Graph.Edges.Last().IsValid,"Dead mushroom's incomplete edge is invalidated");
            int count = colony.Graph.Edges.Count; colony.AdvanceSimulation(5);
            Check(colony.Graph.Edges.Count == count,"Dead mushrooms never start new searches");
        }

        private static void TestPassiveIntegration(MyceliumGrowthController colony)
        {
            Reset(colony);
            Grow(colony,new Vector2(-7,-2));
            colony.SelectNode(colony.Graph.RootId); Grow(colony,new Vector2(-6,-2.2f));
            colony.PassiveFruitingEnabled = true; colony.AdvanceSimulation(20);
            var fruit = colony.Mushrooms.First(e => e.NodeId == 1);
            Check(fruit.IsPassive,"Integration fixture creates a real passive mushroom");
            colony.Graph.InvalidateEdge(0);
            colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(4);
            Check(fruit.IsConnected && fruit.IsAlive,"Disconnected passive mushrooms also seek a local connected node");
            Check(colony.Graph.Nodes.Count == 3,"Passive fruiting and seeking together never add nodes");
        }

        private static void TestTiming(MyceliumGrowthController colony)
        {
            float coarse = TimedRescue(colony,true);
            float fine = TimedRescue(colony,false);
            Check(Mathf.Abs(coarse-fine) < 0.02f,"Search, connection completion and damage are frame independent");
        }

        private static void TestConcurrentRoots(MyceliumGrowthController colony)
        {
            Reset(colony);
            Grow(colony,new Vector2(-8,-1.5f)); Grow(colony,new Vector2(-10,-1.5f));
            var first = Spore(colony,-8); var second = Spore(colony,-10);
            int nodes = colony.Graph.Nodes.Count;
            colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(0.2f);
            Check(colony.SeekingRootCount == 2 && colony.Graph.Nodes.Count == nodes,"Two disconnected mushrooms grow independent roots without new nodes");
            colony.SelectNode(colony.Graph.RootId);
            Check(colony.TryGrow(new Vector2(-3,-1),false),"Player can expand normally while multiple roots seek");
            colony.AdvanceSimulation(4);
            Check(first.IsConnected && second.IsConnected && colony.SeekingRootCount == 0,"Concurrent seeking roots both finish correctly");
            Reset(colony); Grow(colony,new Vector2(-8,-2.5f));
            first = Spore(colony,-8); second = Spore(colony,-9.7f);
            colony.AutomaticRootSeekingEnabled = true; colony.AdvanceSimulation(3);
            Check(!first.IsConnected && !second.IsConnected && colony.SeekingRootCount == 0 && colony.Graph.Edges.Count == 1,
                "Nearby isolated mushrooms do not connect to each other as a substitute for the rooted network");
        }

        private static float TimedRescue(MyceliumGrowthController colony, bool coarse)
        {
            var mushroom = NearFixture(colony);
            colony.AutomaticRootSeekingEnabled = true;
            if (coarse) colony.AdvanceSimulation(5); else for (int i = 0; i < 500; i++) colony.AdvanceSimulation(0.01f);
            return mushroom.Health.Current;
        }

        private static void SetRange(MyceliumGrowthController colony, float range)
        {
            var data = new SerializedObject(colony); data.FindProperty("rootSeekingRange").floatValue = range;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void SetInset(SerializedObject data, float value)
        {
            data.Update(); data.FindProperty("soilSurfaceInset").floatValue = value; data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Capture(string path)
        {
            var cameraController = UnityEngine.Object.FindFirstObjectByType<CameraController2D>(); cameraController.FocusOriginal();
            var camera = cameraController.GetComponent<UnityEngine.Camera>();
            var target = new RenderTexture(1280,720,24); var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
            var previous = RenderTexture.active; var previousTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
                Directory.CreateDirectory("Verification"); File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget; RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Root seeking check failed: " + message);
            checks++;
        }
    }
}
