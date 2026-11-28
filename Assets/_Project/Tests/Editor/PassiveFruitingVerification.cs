using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Kantarellworld.Editor;

namespace Kantarellworld.Tests
{
    public static class PassiveFruitingVerification
    {
        private const string Key = "Kantarellworld.PassiveFruitingVerification";
        private static int frames;
        private static int checks;
        private static Vector2 sizeRange, durationRange, retryRange;
        private static float tolerance;
        [InitializeOnLoadMethod] private static void Register() => EditorApplication.update += Watch;

        public static void RunAll()
        {
            try
            {
                ForestSceneBuilder.Verify();
                PhaseCSceneSetup.UpgradeSavedScene(); // Serialize new fields without replacing the forest.
                AssetDatabase.SaveAssets();
                PhaseBVerification.RunEditChecks();
                PhaseCVerification.RunHealthChecks();
                SessionState.SetInt(Key+".Failed",0);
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
                SessionState.SetInt(Key,2); frames = 0;
                try
                {
                    PhaseBVerification.RunPlayChecks(); PhaseCVerification.RunPlayChecks(); PhaseDVerification.RunInteractionChecks();
                    RunPassiveChecks();
                }
                catch (Exception error) { Debug.LogException(error); SessionState.SetInt(Key+".Failed",1); }
                EditorApplication.ExitPlaymode();
            }
            if (phase == 2 && !EditorApplication.isPlayingOrWillChangePlaymode && ++frames > 10)
            {
                int code = SessionState.GetInt(Key+".Failed",1);
                SessionState.SetInt(Key,0);
                if (code == 0) Debug.Log("PATCH_011_ALL_CHECKS_PASSED");
                EditorApplication.Exit(code);
            }
        }

        public static void RunPassiveChecks()
        {
            checks = 0;
            var colony = UnityEngine.Object.FindFirstObjectByType<MyceliumGrowthController>();
            colony.enabled = false;
            bool seekingWasEnabled = colony.AutomaticRootSeekingEnabled;
            colony.AutomaticRootSeekingEnabled = false;
            var data = new SerializedObject(colony);
            sizeRange = data.FindProperty("passiveSizeRange").vector2Value;
            durationRange = data.FindProperty("passiveGrowthDurationRange").vector2Value;
            retryRange = data.FindProperty("passiveRecheckIntervalRange").vector2Value;
            tolerance = data.FindProperty("passivePlacementTolerance").floatValue;
            Check(colony.PassiveFruitingEnabled,"Passive fruiting is enabled in the delivered scene");
            Check(sizeRange == new Vector2(0.4f,0.6f) && durationRange == new Vector2(90,180),"Requested size and duration defaults");
            try
            {
                TestDefaultGrowth(colony);
                TestVariation(colony);
                TestPlacement(colony);
                TestConnectivity(colony);
                TestReservations(colony);
                TestTimeSteps(colony);
                CaptureOrganicFixture(colony);
            }
            finally
            {
                RestoreSettings(colony); colony.ResetColony(); colony.PassiveFruitingEnabled = true;
                colony.AutomaticRootSeekingEnabled = seekingWasEnabled;
            }
            Debug.Log("PATCH_011_PASSIVE_CHECKS_PASSED: " + checks + " assertions.");
        }

        private static void Reset(MyceliumGrowthController colony)
        {
            colony.PassiveFruitingEnabled = false;
            colony.ResetColony();
            RestoreSettings(colony);
        }

        private static int Grow(MyceliumGrowthController colony, Vector2 position)
        {
            Check(colony.TryGrow(position,false),"Build fixture through real growth controller: " + position);
            colony.AdvanceSimulation(10);
            return colony.SelectedNodeId;
        }

        private static MushroomEntity Fruit(MyceliumGrowthController colony, int nodeId) => colony.Mushrooms.FirstOrDefault(e => e.NodeId == nodeId);
        private static MushroomEntity[] Passive(MyceliumGrowthController colony) => colony.Mushrooms.Where(e => e.IsPassive).ToArray();

        private static void TestDefaultGrowth(MyceliumGrowthController colony)
        {
            Reset(colony);
            int node = Grow(colony,new Vector2(-7,-2));
            int nodes = colony.Graph.Nodes.Count, edges = colony.Graph.Edges.Count;
            int source = colony.SelectedNodeId;
            var inspection = colony.InspectedMushroom;
            colony.PassiveFruitingEnabled = true;
            colony.AdvanceSimulation(1);
            Check(Fruit(colony,node) == null,"Initial staggering avoids immediate synchronized buds");
            colony.AdvanceSimulation(12);
            var fruit = Fruit(colony,node);
            Check(fruit && fruit.IsPassive && fruit.IsConnected && fruit.NodeId == node,"Empty completed node fruits without another player request");
            Check(colony.Graph.Nodes.Count == nodes && colony.Graph.Edges.Count == edges,"Passive creation adds neither nodes nor edges");
            Check(colony.SelectedNodeId == source && colony.InspectedMushroom == inspection,"Passive growth never steals selection or inspection");
            float normalScale = 0.6f;
            float ratio = fruit.MatureScale.x / normalScale;
            Check(ratio >= 0.4f && ratio <= 0.6f && fruit.GrowthDuration >= 90 && fruit.GrowthDuration <= 180,
                "Final passive size and growth duration match balancing ranges");
            float first = fruit.transform.localScale.x;
            Check(first < fruit.MatureScale.x * 0.1f,"New passive mushroom starts as a small bud");
            colony.AdvanceSimulation(35);
            Check(fruit.transform.localScale.x > first && fruit.transform.localScale.x < fruit.MatureScale.x,
                "Passive growth is progressive and substantially slower than manual growth");
            Capture("Verification/passive-fruiting-growing.png");
            colony.AdvanceSimulation(180);
            Check(Mathf.Abs(fruit.transform.localScale.x-fruit.MatureScale.x) < 0.0001f,"Passive mushroom reaches its sampled mature size");
            colony.AdvanceSimulation(600);
            Check(colony.Mushrooms.Count(e => e.NodeId == node) == 1,"A node supports at most one mushroom after repeated reevaluations");
            Check(colony.Graph.Nodes.Count == nodes && colony.Graph.Edges.Count == edges,"Long idle time never expands network topology");
            Check(!colony.TryGrow(new Vector2(-7,0),true),"Occupied passive node cannot acquire a second manually planted mushroom");
            Check(!colony.TrySpore(new Vector2(-8.2f,0)),"Original spore spacing remains strict around passive mushrooms");
            colony.ResetColony(); colony.AdvanceSimulation(600);
            Check(Passive(colony).Length == 0 && colony.Graph.Nodes.Count == 1 && colony.MushroomCount == 1,"Reset clears fruiting schedules and old node associations");
        }

        private static void TestVariation(MyceliumGrowthController colony)
        {
            Reset(colony);
            var positions = new[] { new Vector2(-7,-2),new Vector2(-8,-2.2f),new Vector2(-9,-1.7f),
                new Vector2(-10,-2.3f),new Vector2(-11,-1.4f),new Vector2(-12,-3),new Vector2(-13,-1.8f) };
            foreach (var position in positions) Grow(colony,position);
            int nodes = colony.Graph.Nodes.Count, edges = colony.Graph.Edges.Count;
            colony.PassiveFruitingEnabled = true; colony.AdvanceSimulation(13);
            var fruit = Passive(colony);
            Check(fruit.Length == positions.Length,"Multiple connected underground nodes can fruit above their own positions");
            Check(fruit.Select(e => e.MatureScale.x).Distinct().Count() > 1,"Final sizes vary across nodes");
            Check(fruit.Select(e => e.GrowthDuration).Distinct().Count() > 1,"Growth durations vary across nodes");
            Check(fruit.Select(e => Mathf.RoundToInt(e.transform.localScale.x / e.MatureScale.x * 100000)).Distinct().Count() > 1,
                "Independent delays and rates avoid synchronized visual growth");
            Check(fruit.All(e => Mathf.Abs(e.transform.position.x-colony.Graph.GetNode(e.NodeId).Position.x) < 0.0001f),
                "Each fruit body remains above its originating node");
            colony.AdvanceSimulation(60);
            Capture("Verification/passive-fruiting-colony.png");
            colony.AdvanceSimulation(180);
            Check(fruit.All(e => Mathf.Abs(e.transform.localScale.x-e.MatureScale.x) < 0.0001f),"Different passive durations all finish normally");
            Capture("Verification/passive-fruiting-mature.png");
            Check(colony.Graph.Nodes.Count == nodes && colony.Graph.Edges.Count == edges,"A whole passive colony adds no graph topology");
        }

        private static void TestPlacement(MyceliumGrowthController colony)
        {
            Reset(colony); FixedSettings(colony,0);
            int a = Grow(colony,new Vector2(-7,-2));
            int b = Grow(colony,new Vector2(-7.5f,-2.5f));
            colony.PassiveFruitingEnabled = true; colony.AdvanceSimulation(1);
            Check(Passive(colony).Length == 1,"Full mature footprint is reserved even while the first bud is tiny");
            SetSettings(colony,new Vector2(0.4f,0.4f),new Vector2(120,120),new Vector2(0.5f,0.5f),0.1f);
            colony.AdvanceSimulation(1.1f);
            Check(Fruit(colony,a) && Fruit(colony,b),"Blocked empty node periodically retries and accepts configured minor overlap");
            var left = Fruit(colony,a); var right = Fruit(colony,b);
            Check(Mathf.Abs(left.MatureScale.x-0.3f) < 0.0001f && Mathf.Abs(right.MatureScale.x-0.24f) < 0.0001f,
                "Blocked node samples updated size settings without changing an existing mushroom's mature size");
            float distance = Mathf.Abs(left.transform.position.x-right.transform.position.x);
            Check(distance < left.MatureSurfaceRadius+right.MatureSurfaceRadius,"Accepted neighbour mushrooms genuinely overlap slightly");

            Reset(colony); FixedSettings(colony,1); // Out-of-range scripting must still respect the hard cap.
            Grow(colony,new Vector2(-7,-2)); Grow(colony,new Vector2(-7.1f,-3));
            colony.PassiveFruitingEnabled = true; colony.AdvanceSimulation(180);
            Check(Passive(colony).Length == 1,"Excessive clustering is rejected even with oversized tolerance configuration");

            Reset(colony);
            Grow(colony,new Vector2(-2.5f,-2));
            int blocked = Grow(colony,new Vector2(1,-2));
            colony.PassiveFruitingEnabled = true; colony.AdvanceSimulation(200);
            Check(Fruit(colony,blocked) == null,"Surface stone blocks fruiting from a deep node below it");
            var terrain = UnityEngine.Object.FindFirstObjectByType<ForestTerrain>();
            var terrainData = new SerializedObject(terrain);
            var obstacles = terrainData.FindProperty("blockedSurfaceIntervals");
            var saved = Enumerable.Range(0,obstacles.arraySize).Select(i => obstacles.GetArrayElementAtIndex(i).vector2Value).ToArray();
            try
            {
                obstacles.arraySize = 0; terrainData.ApplyModifiedPropertiesWithoutUndo();
                colony.AdvanceSimulation(13);
                Check(Fruit(colony,blocked),"A previously blocked node fruits after surface space becomes available");
            }
            finally
            {
                terrainData.Update(); obstacles = terrainData.FindProperty("blockedSurfaceIntervals");
                obstacles.arraySize = saved.Length;
                for (int i = 0; i < saved.Length; i++) obstacles.GetArrayElementAtIndex(i).vector2Value = saved[i];
                terrainData.ApplyModifiedPropertiesWithoutUndo();
            }
            Reset(colony);
            int edge = Grow(colony,new Vector2(-1,-1));
            colony.PassiveFruitingEnabled = true; colony.AdvanceSimulation(200);
            Check(Fruit(colony,edge) == null,"Stone clearance includes the entire final passive cap, not only its centre");
            Reset(colony);
            int crowded = Grow(colony,new Vector2(-5.3f,-2));
            colony.PassiveFruitingEnabled = true; colony.AdvanceSimulation(200);
            Check(Fruit(colony,crowded) == null,"Mature original mushroom prevents excessive overlap near its stem");
        }

        private static void TestConnectivity(MyceliumGrowthController colony)
        {
            Reset(colony); FixedSettings(colony,0.15f);
            colony.PassiveFruitingEnabled = true;
            Check(colony.TryGrow(new Vector2(-7,-2),false),"Begin a growing edge with passive fruiting enabled");
            float duration = colony.Graph.Edges[0].Duration;
            colony.AdvanceSimulation(duration*0.5f);
            Check(Passive(colony).Length == 0,"Incomplete connection never grants passive eligibility");
            colony.AdvanceSimulation(duration*0.5f);
            Check(Passive(colony).Length == 0,"Newly completed node does not receive retroactive fruiting time");
            colony.AdvanceSimulation(0.49f);
            Check(Passive(colony).Length == 0,"Independent initial delay starts after completion");
            colony.AdvanceSimulation(0.02f);
            var fruit = Passive(colony).Single();
            Check(fruit.IsConnected && fruit.CanPropagate,"Passive mushrooms use existing connectivity and propagation eligibility");
            colony.Graph.InvalidateEdge(0);
            colony.AdvanceSimulation(3);
            Check(!fruit.IsConnected && !fruit.CanPropagate && fruit.Health.Current < 100,"Disconnected passive mushroom follows isolation health and source rules");
            colony.SelectNode(colony.Graph.RootId);
            Check(colony.TryGrow(colony.Graph.GetNode(fruit.NodeId).Position,false),"Player can reconnect passive mushroom's existing node");
            colony.AdvanceSimulation(4);
            float health = fruit.Health.Current;
            colony.AdvanceSimulation(10);
            Check(fruit.IsConnected && fruit.Health.Current == health,"Reconnection stops passive mushroom isolation damage");
            colony.Graph.InvalidateEdge(colony.Graph.Edges.Last().Id);
            colony.AdvanceSimulation(70);
            Check(!fruit.IsAlive && !fruit.CanPropagate,"Passive mushroom death reuses existing lifecycle");
            colony.AdvanceSimulation(200);
            Check(colony.Mushrooms.Count(e => e.NodeId == fruit.NodeId) == 1,"Dead associated mushroom preserves occupied node without duplicate regrowth");

            Reset(colony);
            int disconnected = Grow(colony,new Vector2(-7,-2));
            colony.Graph.InvalidateEdge(0); colony.PassiveFruitingEnabled = true; colony.AdvanceSimulation(200);
            Check(Fruit(colony,disconnected) == null,"Unreachable empty node cannot fruit");
            colony.SelectNode(colony.Graph.RootId);
            Check(colony.TryGrow(colony.Graph.GetNode(disconnected).Position,false),"Reconnect an empty unreachable node");
            colony.AdvanceSimulation(20);
            Check(Fruit(colony,disconnected),"Reconnected empty node becomes eligible for passive fruiting");
        }

        private static void TestReservations(MyceliumGrowthController colony)
        {
            Reset(colony); FixedSettings(colony,0.15f);
            int node = Grow(colony,new Vector2(-7,-2));
            Check(colony.TrySpore(new Vector2(-8,0)),"Accept spore landing near empty passive node");
            colony.PassiveFruitingEnabled = true; colony.AdvanceSimulation(0.6f);
            Check(colony.Spores.IsFlying && Fruit(colony,node) == null,"Passive candidate respects in-flight spore's original spacing reservation");
            colony.AdvanceSimulation(3);
            Check(colony.Mushrooms.Any(e => !e.IsPassive && !e.IsOriginal && Mathf.Abs(e.transform.position.x+8) < 0.001f),
                "Accepted spore arrives successfully with passive fruiting enabled");

            Reset(colony); FixedSettings(colony,0.15f);
            node = Grow(colony,new Vector2(-7,-2));
            colony.SelectNode(colony.Graph.RootId);
            Check(colony.TryGrow(new Vector2(-8,0),true),"Accept manual emergence near empty passive node");
            colony.PassiveFruitingEnabled = true; colony.AdvanceSimulation(0.6f);
            Check(Fruit(colony,node) == null,"Passive candidate respects pending manual planting reservation");
            colony.AdvanceSimulation(4);
            Check(colony.Mushrooms.Any(e => !e.IsPassive && !e.IsOriginal && Mathf.Abs(e.transform.position.x+8) < 0.001f),
                "Accepted manual emergence retains its normal mushroom with passive fruiting enabled");
        }

        private static void TestTimeSteps(MyceliumGrowthController colony)
        {
            float coarse = TimedGrowth(colony,true);
            float fine = TimedGrowth(colony,false);
            Check(Mathf.Abs(coarse-fine) < 0.0001f,"Passive animation and initial eligibility agree across large and small time steps");
        }

        private static float TimedGrowth(MyceliumGrowthController colony, bool coarse)
        {
            Reset(colony); FixedSettings(colony,0.15f);
            int node = Grow(colony,new Vector2(-7,-2));
            colony.PassiveFruitingEnabled = true;
            if (coarse) colony.AdvanceSimulation(60); else for (int i = 0; i < 600; i++) colony.AdvanceSimulation(0.1f);
            var fruit = Fruit(colony,node);
            float midwayScale = fruit.transform.localScale.x;
            colony.AdvanceSimulation(60.5f);
            Check(Mathf.Abs(fruit.transform.localScale.x-fruit.MatureScale.x) < 0.0001f,"Passive animation finishes at its actual sampled duration");
            return midwayScale;
        }

        private static void CaptureOrganicFixture(MyceliumGrowthController colony)
        {
            Reset(colony);
            Check(colony.TryGrow(new Vector2(-3.3f,0),true),"Place a normal manual mushroom for visual size comparison");
            colony.AdvanceSimulation(5);
            var manual = colony.InspectedMushroom;
            colony.SelectNode(colony.Graph.RootId);
            foreach (var position in new[] { new Vector2(-6.8f,-1.3f),new Vector2(-7.35f,-2.2f),new Vector2(-8.5f,-1.8f),
                new Vector2(-9.1f,-2.6f),new Vector2(-10.6f,-2),new Vector2(-11.1f,-3.2f),new Vector2(-12.7f,-2.4f) })
                Grow(colony,position);
            int nodes = colony.Graph.Nodes.Count, edges = colony.Graph.Edges.Count;
            colony.PassiveFruitingEnabled = true;
            colony.AdvanceSimulation(60);
            Capture("Verification/passive-fruiting-comparison-growing.png");
            colony.AdvanceSimulation(150);
            Check(Passive(colony).All(fruit => fruit.MatureScale.x < manual.MatureScale.x),"Rendered passive colony is smaller than the actual manual mushroom");
            Check(colony.Graph.Nodes.Count == nodes && colony.Graph.Edges.Count == edges,"Organic visual fixture retains exactly its hand-built network");
            Capture("Verification/passive-fruiting-comparison-mature.png");
        }

        private static void RestoreSettings(MyceliumGrowthController colony) => SetSettings(colony,sizeRange,durationRange,retryRange,tolerance);
        private static void FixedSettings(MyceliumGrowthController colony, float overlap) => SetSettings(colony,new Vector2(0.5f,0.5f),new Vector2(120,120),new Vector2(0.5f,0.5f),overlap);
        private static void SetSettings(MyceliumGrowthController colony, Vector2 size, Vector2 duration, Vector2 interval, float overlap)
        {
            var data = new SerializedObject(colony);
            data.FindProperty("passiveSizeRange").vector2Value = size;
            data.FindProperty("passiveGrowthDurationRange").vector2Value = duration;
            data.FindProperty("passiveRecheckIntervalRange").vector2Value = interval;
            data.FindProperty("passivePlacementTolerance").floatValue = overlap;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Capture(string path)
        {
            var cameraController = UnityEngine.Object.FindFirstObjectByType<CameraController2D>();
            cameraController.FocusOriginal();
            var camera = cameraController.GetComponent<UnityEngine.Camera>();
            var target = new RenderTexture(1280,720,24);
            var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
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
            if (!condition) throw new InvalidOperationException("Patch 0.1.1 check failed: " + message);
            checks++;
        }
    }
}
