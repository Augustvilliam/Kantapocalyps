using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kantarellworld.Editor
{
    public static class PhaseBSceneSetup
    {
        [MenuItem("Kantarellworld/Add Phase B To Current Scene")]
        public static void AddToCurrentScene()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before scene setup.");
            var terrain = UnityEngine.Object.FindFirstObjectByType<ForestTerrain>();
            var camera = UnityEngine.Object.FindFirstObjectByType<CameraController2D>();
            var ui = UnityEngine.Object.FindFirstObjectByType<PrototypeUI>();
            if (!terrain || !camera || !ui) throw new InvalidOperationException("Open the Phase A forest scene first.");
            var cameraData = new SerializedObject(camera);
            var original = cameraData.FindProperty("originalMushroom").objectReferenceValue as Transform;
            if (!original) throw new InvalidOperationException("The camera must reference the original mushroom.");
            var growth = UnityEngine.Object.FindFirstObjectByType<MyceliumGrowthController>();
            if (!growth)
            {
                var colony = new GameObject("Colony — mycelium growth");
                Undo.RegisterCreatedObjectUndo(colony,"Add mycelium colony");
                growth = Undo.AddComponent<MyceliumGrowthController>(colony);
                growth.Configure(terrain,original,camera.GetComponent<UnityEngine.Camera>());
                EditorUtility.SetDirty(growth);
            }
            Undo.RecordObject(ui,"Connect growth controls");
            ui.ConfigureGrowth(growth);
            EditorUtility.SetDirty(ui);
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        }

        public static void UpgradeSavedScene()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/ForestPrototype.unity");
            AddToCurrentScene();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("PHASE_B_SCENE_READY: existing forest preserved, colony and UI connected.");
        }
    }
}
