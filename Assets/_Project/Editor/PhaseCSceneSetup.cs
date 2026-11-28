using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kantarellworld.Editor
{
    public static class PhaseCSceneSetup
    {
        public static void UpgradeSavedScene()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/ForestPrototype.unity");
            AddToCurrentScene();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("PHASE_C_SCENE_READY: spores and two alternate sprite assets configured.");
        }

        [MenuItem("Kantarellworld/Add Phase C To Current Scene")]
        public static void AddToCurrentScene()
        {
            PhaseBSceneSetup.AddToCurrentScene();
            var growth = Object.FindFirstObjectByType<MyceliumGrowthController>();
            if (!growth.GetComponent<SporePropagationController>()) Undo.AddComponent<SporePropagationController>(growth.gameObject);
            Sprite[] sprites = MushroomSpriteAssets.EnsureSprites();
            var data = new SerializedObject(growth);
            var variants = data.FindProperty("alternateSprites");
            if (variants.arraySize == 0)
            {
                variants.arraySize = sprites.Length;
                for (int i = 0; i < sprites.Length; i++) variants.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(growth.gameObject.scene);
            AssetDatabase.SaveAssets();
        }
    }
}
