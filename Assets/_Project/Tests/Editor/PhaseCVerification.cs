using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Kantarellworld.Editor;

namespace Kantarellworld.Tests
{
    public static class PhaseCVerification
    {
        private const string Key = "Kantarellworld.PhaseCVerification";
        private static int frames;
        private static int checks;
        [InitializeOnLoadMethod] private static void Register() => EditorApplication.update += Watch;

        public static void RunAll()
        {
            try
            {
                PhaseCSceneSetup.UpgradeSavedScene();
                PhaseBVerification.RunEditChecks();
                RunHealthChecks();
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
                SessionState.SetInt(Key,2);
                try { PhaseBVerification.RunPlayChecks(); RunPlayChecks(); }
                catch (Exception error) { SessionState.SetInt(Key+".Failed",1); Debug.LogException(error); }
                EditorApplication.ExitPlaymode();
            }
            if (phase == 2 && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                int result = SessionState.GetInt(Key+".Failed",1);
                SessionState.SetInt(Key,0);
                if (result == 0) Debug.Log("PHASE_C_ALL_CHECKS_PASSED");
                EditorApplication.Exit(result);
            }
        }

        [MenuItem("Kantarellworld/Verify Phase C Health Rules")]
        public static void RunHealthChecks()
        {
            checks = 0;
            var health = new MushroomHealth(100,2);
            health.Advance(10,false,false);
            Check(Mathf.Abs(health.Current-80) < 0.001f,"Disconnected health decays with time");
            health.Advance(20,true,false);
            Check(health.Current == 80,"Reconnection stops damage without automatic healing");
            health.Advance(1000,false,true);
            Check(health.Current == 80,"Original is immune to disconnection damage");
            health.Advance(1000,false,false);
            Check(!health.IsAlive && health.Current == 0,"Death clamps at zero");
            health.Advance(1000,true,false);
            Check(!health.IsAlive,"Completed connection cannot resurrect dead mushroom");
            var coarse = new MushroomHealth(100,2); var fine = new MushroomHealth(100,2);
            coarse.Advance(15,false,false);
            for (int i = 0; i < 150; i++) fine.Advance(0.1f,false,false);
            Check(Mathf.Abs(coarse.Current-fine.Current) < 0.01f,"Health decay is frame independent");
            Debug.Log("PHASE_C_HEALTH_CHECKS_PASSED: " + checks + " assertions.");
        }

        public static void RunPlayChecks()
        {
            checks = 0;
            var colony = UnityEngine.Object.FindFirstObjectByType<MyceliumGrowthController>();
            Check(colony && colony.Graph != null && colony.Spores,"Scene initializes Phase C");
            colony.enabled = false;
            bool passiveWasEnabled = colony.PassiveFruitingEnabled;
            bool seekingWasEnabled = colony.AutomaticRootSeekingEnabled;
            colony.AutomaticRootSeekingEnabled = false;
            colony.PassiveFruitingEnabled = false;
            var camera = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>();
            var cameraController = camera.GetComponent<CameraController2D>();
            cameraController.FocusOriginal();
            Check(!colony.TrySpore(new Vector2(1,0)),"Stone blocks spores");
            Check(!colony.TrySpore(new Vector2(-5,0)),"Original footprint blocks spores");
            Check(!colony.TrySpore(new Vector2(20,0)),"Spore range is enforced");
            Check(!colony.TrySpore(new Vector2(-8,4)),"Spores require surface target");
            Check(colony.TrySpore(new Vector2(-8,0)),"Launch deterministic spore");
            Check(colony.Graph.Nodes.Count == 1 && colony.MushroomCount == 1,"No entity before arrival");
            Check(!colony.TrySpore(new Vector2(-11,0)),"Repeated launch is rejected without corrupting active flight");
            Check(!colony.TryGrow(new Vector2(-8,0),true),"Spore reserves landing surface against emergence");
            colony.AdvanceSimulation(0.3f);
            Check(colony.Spores.IsFlying && colony.Spores.Progress > 0 && colony.Spores.Progress < 1,"Visible timed spore travel");
            Capture("Verification/phase-c-spore-flight.png");
            colony.AdvanceSimulation(colony.Spores.TimeUntilArrival);
            var isolated = colony.InspectedMushroom;
            Check(isolated && !isolated.IsOriginal && !isolated.IsConnected && isolated.IsAlive,"Spore establishes a disconnected living mushroom");
            Check(colony.Graph.Edges.Count == 0,"Spore creates no automatic network connection");
            Check(isolated.VisualVariant == 1 && isolated.GetComponentInChildren<SpriteRenderer>(),"First alternate sprite used");
            colony.AdvanceSimulation(4);
            float damaged = isolated.Health.Current;
            Check(damaged < 100 && isolated.transform.localScale.x < 0.4f,"Isolated mushroom is smaller and loses health");
            Check(!colony.SelectNode(isolated.NodeId),"Disconnected mushroom cannot be a propagation source");
            Check(!colony.TrySpore(new Vector2(-8,0)),"Duplicate spore placement rejected");
            Check(colony.TryGrow(colony.Graph.GetNode(isolated.NodeId).Position,false),"Grow explicitly to existing disconnected node");
            Check(!isolated.IsConnected,"In-progress reconnection grants no connectivity");
            colony.AdvanceSimulation(0.2f);
            Check(isolated.Health.Current < damaged && !isolated.IsConnected,"Damage continues while reconnection grows");
            colony.AdvanceSimulation(10);
            Check(isolated.IsConnected && isolated.CanPropagate,"Completed path reconnects mushroom");
            float rescuedHealth = isolated.Health.Current;
            Check(rescuedHealth < damaged && rescuedHealth > 0,"Damage counted until connection completed");
            colony.AdvanceSimulation(5);
            Check(Mathf.Abs(isolated.Health.Current-rescuedHealth) < 0.001f && Mathf.Abs(isolated.transform.localScale.x-0.6f) < 0.001f,
                "Reconnected mushroom stops damage and resumes normal size");
            Check(colony.PropagationSource == isolated,"Selected connected offspring becomes spore source");
            Check(colony.TrySpore(new Vector2(-13,0)),"Connected offspring extends propagation range");
            colony.AdvanceSimulation(colony.Spores.TimeUntilArrival);
            var second = colony.InspectedMushroom;
            Check(second.VisualVariant == 2 && second.GetComponentInChildren<SpriteRenderer>(),"Second alternate sprite used");
            Check(!second.IsConnected,"Second spore starts isolated");
            colony.AdvanceSimulation(3);
            Capture("Verification/phase-c-colony.png");
            colony.AdvanceSimulation(60);
            Check(!second.IsAlive && !second.CanPropagate && colony.DeadCount == 1,"Isolated mushroom dies and cannot propagate");
            Check(colony.Graph.GetNode(second.NodeId) != null,"Death preserves node and edge references");
            Check(colony.TryGrow(new Vector2(-11,-1.5f),false),"Grow intermediate node toward dead mushroom");
            colony.AdvanceSimulation(4);
            Check(colony.TryGrow(colony.Graph.GetNode(second.NodeId).Position,false),"Dead mushroom node remains graph-consistent");
            colony.AdvanceSimulation(4);
            Check(second.IsConnected && !second.IsAlive && !second.CanPropagate,"Connecting dead node does not resurrect propagation source");
            colony.SelectNode(second.NodeId);
            Check(colony.PropagationSource.IsOriginal,"Dead selected mushroom is excluded as spore source");
            Check(colony.TrySpore(new Vector2(-2.5f,0)),"Original remains available after offspring death");
            colony.AdvanceSimulation(colony.Spores.TimeUntilArrival);
            Check(colony.InspectedMushroom.VisualVariant == 0 && !colony.InspectedMushroom.GetComponentInChildren<SpriteRenderer>(),
                "Original appearance cycles alongside both new sprite variants");
            Check(colony.TrySpore(new Vector2(-16,0)) == false,"Dead selected mushroom cannot extend spore range");
            colony.ResetColony();
            Check(colony.TrySpore(new Vector2(-8,0)),"Reset test starts flight");
            colony.ResetColony();
            Check(!colony.Spores.IsFlying && !colony.IsGrowing && colony.Graph.Nodes.Count == 1 && colony.MushroomCount == 1 && colony.DeadCount == 0,
                "Reset clears spores, health state, dead entities and topology");
            TestTimeSteps(colony);
            TestNearNode(colony);
            Debug.Log("PHASE_C_PLAY_CHECKS_PASSED: " + checks + " assertions.");
            colony.PassiveFruitingEnabled = passiveWasEnabled;
            colony.AutomaticRootSeekingEnabled = seekingWasEnabled;
        }

        private static void TestTimeSteps(MyceliumGrowthController colony)
        {
            float coarse = SimulateRescue(colony,true);
            float fine = SimulateRescue(colony,false);
            Check(Mathf.Abs(coarse-fine) < 0.02f,"Arrival and reconnection damage agree across time step sizes");
        }

        private static float SimulateRescue(MyceliumGrowthController colony, bool coarse)
        {
            colony.ResetColony();
            Check(colony.TrySpore(new Vector2(-8,0)),"Timing test launches spore");
            if (coarse) colony.AdvanceSimulation(5); else for (int i = 0; i < 50; i++) colony.AdvanceSimulation(0.1f);
            var entity = colony.InspectedMushroom;
            Check(colony.TryGrow(colony.Graph.GetNode(entity.NodeId).Position,false),"Timing test reconnects");
            if (coarse) colony.AdvanceSimulation(5); else for (int i = 0; i < 50; i++) colony.AdvanceSimulation(0.1f);
            return entity.Health.Current;
        }

        private static void TestNearNode(MyceliumGrowthController colony)
        {
            colony.ResetColony();
            Check(colony.TryGrow(new Vector2(-7.3f,-1),false),"Prepare nearby network node");
            colony.AdvanceSimulation(4);
            Check(colony.TrySpore(new Vector2(-8,0)),"Spore can land near connected network");
            colony.AdvanceSimulation(4);
            var nearby = colony.InspectedMushroom;
            Check(!nearby.IsConnected && !nearby.CanPropagate,"Nearby completed network never auto-connects spore");
            colony.ResetColony();
            Check(colony.TrySpore(new Vector2(-8,0)),"Launch while preparing growth");
            Check(colony.TryGrow(new Vector2(-6,-2),false),"Spore and mycelium can travel concurrently");
            colony.ResetColony();
            Check(!colony.IsGrowing && !colony.Spores.IsFlying,"Reset cancels concurrent operations");
        }

        private static void Capture(string path)
        {
            var camera = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>();
            var target = new RenderTexture(1280,720,24);
            var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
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
            if (!condition) throw new InvalidOperationException("Phase C check failed: " + message);
            checks++;
        }
    }
}
