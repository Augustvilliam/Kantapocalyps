using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kantarellworld.Editor
{
    public static class ForestSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/ForestPrototype.unity";
        private const string ArtPath = "Assets/_Project/Art/Generated";
        private static Material material;
        private static int meshIndex;

        [MenuItem("Kantarellworld/Create Phase A Forest")]
        public static void Build()
        {
            // Do not replace a hand-edited scene when rerunning the setup command.
            if (System.IO.File.Exists(ScenePath))
                throw new InvalidOperationException("ForestPrototype already exists. Open it instead of regenerating.");
            System.IO.Directory.CreateDirectory("Assets/_Project/Scenes");
            System.IO.Directory.CreateDirectory(ArtPath);
            AssetDatabase.Refresh();
            material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material, ArtPath + "/ForestVertexColor.mat");
            meshIndex = 0;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var environment = new GameObject("Forest — surface and underground");
            environment.AddComponent<ForestTerrain>();
            Color soil = new Color(0.40f, 0.27f, 0.19f);
            Polygon("Soil cross-section", environment.transform, 0, 0, 10, soil,
                new Vector2(-48,-14), new Vector2(48,-14), new Vector2(48,0), new Vector2(-48,0));
            Polygon("Deep soil", environment.transform, 0, 0, 9, new Color(0.31f,0.21f,0.16f),
                new Vector2(-48,-14), new Vector2(48,-14), new Vector2(48,-7.5f), new Vector2(-48,-8.2f));

            // Contiguous little strips produce an irregular moss surface without gaps.
            for (int i = -96; i < 96; i++)
            {
                float x = i * 0.5f;
                float left = 0.15f + Mathf.Sin(x * 2.1f) * 0.045f;
                float right = 0.15f + Mathf.Sin((x + 0.5f) * 2.1f) * 0.045f;
                Polygon("Moss", environment.transform, x, 0, 1, new Color(0.34f,0.66f,0.12f),
                    new Vector2(0,-0.08f), new Vector2(0.5f,-0.08f), new Vector2(0.5f,right), new Vector2(0,left));
            }
            for (int i = 0; i < 100; i++)
            {
                float x = -47 + i * 0.94f;
                float y = -0.7f - (i * 1.73f % 11.8f);
                Polygon("Soil fleck", environment.transform, x, y, 8, new Color(0.48f,0.34f,0.24f),
                    new Vector2(-0.08f,0), new Vector2(0.13f,0), new Vector2(0.04f,0.035f));
            }

            Polygon("Surface stone — blocks emergence", environment.transform, 1, 0, 0,
                new Color(0.25f,0.27f,0.26f), new Vector2(-1.8f,0), new Vector2(-1.65f,0.9f),
                new Vector2(-0.85f,1.45f), new Vector2(0.7f,1.38f), new Vector2(1.65f,0.8f),
                new Vector2(1.8f,0.12f), new Vector2(0.9f,-0.12f));
            var tree = new GameObject("Tree — decorative roots").transform;
            tree.SetParent(environment.transform);
            tree.localPosition = new Vector3(-10, 0, 0);
            Color bark = new Color(0.33f,0.15f,0.055f);
            Polygon("Trunk", tree, 16, 0, 2, bark, new Vector2(-1.2f,0), new Vector2(1.25f,0),
                new Vector2(0.85f,22), new Vector2(-0.8f,22));
            Root(tree, bark, 0.65f, new Vector3(16,0), new Vector3(14,-1), new Vector3(10,-1.7f), new Vector3(8.5f,-1.6f));
            Root(tree, bark, 0.52f, new Vector3(16,0), new Vector3(14.8f,-2), new Vector3(12,-3), new Vector3(10,-3.2f));
            Root(tree, bark, 0.5f, new Vector3(16,0), new Vector3(17,-2.1f), new Vector3(20,-3.4f), new Vector3(24,-3.6f));
            Root(tree, bark, 0.45f, new Vector3(16,0), new Vector3(19,-0.6f), new Vector3(22,-0.7f), new Vector3(26,-1.5f));
            // Additional landmarks make movement beyond the opening view apparent.
            Polygon("Distant trunk left", environment.transform, -27, 0, 5, new Color(0.45f,0.39f,0.27f),
                new Vector2(-0.6f,0), new Vector2(0.65f,0), new Vector2(0.4f,22), new Vector2(-0.45f,22));
            Polygon("Distant trunk right", environment.transform, 36, 0, 5, new Color(0.45f,0.39f,0.27f),
                new Vector2(-0.7f,0), new Vector2(0.8f,0), new Vector2(0.55f,22), new Vector2(-0.4f,22));

            var original = new GameObject("Original chanterelle — stationary").transform;
            original.position = new Vector3(-5, 0.15f, 0);
            Polygon("Golden stem", original, 0, 0, -1, new Color(1,0.68f,0.09f),
                new Vector2(-0.2f,0), new Vector2(0.23f,0), new Vector2(0.15f,0.7f),
                new Vector2(0.35f,1.18f), new Vector2(-0.3f,1.18f), new Vector2(-0.13f,0.6f));
            Polygon("Chanterelle funnel cap", original, 0, 1, -2, new Color(1,0.77f,0.08f),
                new Vector2(-0.95f,0.5f), new Vector2(-0.65f,0.64f), new Vector2(-0.25f,0.3f),
                new Vector2(0.25f,0.3f), new Vector2(0.7f,0.68f), new Vector2(1,0.53f),
                new Vector2(0.55f,0.02f), new Vector2(0,-0.15f), new Vector2(-0.55f,0.04f));

            var cameraObject = new GameObject("Main Camera", typeof(UnityEngine.Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<UnityEngine.Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.88f,0.91f,0.81f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100;
            var controller = cameraObject.AddComponent<CameraController2D>();
            controller.Configure(original, new Rect(-48,-14,96,36));
            new GameObject("Prototype controls").AddComponent<PrototypeUI>().Configure(controller);
            SceneView.lastActiveSceneView?.LookAt(new Vector3(3,0,0), Quaternion.identity, 15, true);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            PlayerSettings.companyName = "Kantarellworld";
            PlayerSettings.productName = "Kantarellworld";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            AssetDatabase.SaveAssets();
            Debug.Log("PHASE_A_SCENE_CREATED: " + ScenePath);
            Verify();
        }

        [MenuItem("Kantarellworld/Verify Phase A")]
        public static void Verify()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var camera = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>();
            var controller = camera.GetComponent<CameraController2D>();
            var terrain = UnityEngine.Object.FindFirstObjectByType<ForestTerrain>();
            var original = GameObject.Find("Original chanterelle — stationary").transform;
            Vector3 start = original.position;
            camera.aspect = 16f / 9;
            controller.FocusOriginal();
            Require(camera.orthographic && Mathf.Abs(camera.orthographicSize - 7) < 0.01f, "Inspection zoom");
            Require(Mathf.Abs(camera.transform.position.x - start.x) < 0.01f, "Focus original");
            controller.Pan(10000);
            Require(camera.transform.position.x + camera.orthographicSize * camera.aspect <= 48.01f, "Right bound");
            controller.Pan(-20000);
            Require(camera.transform.position.x - camera.orthographicSize * camera.aspect >= -48.01f, "Left bound");
            controller.Zoom(10000);
            Require(Mathf.Abs(camera.orthographicSize - 3) < 0.01f, "Minimum zoom");
            controller.Zoom(-10000);
            Require(Mathf.Abs(camera.orthographicSize - 14) < 0.01f, "Maximum zoom");
            camera.aspect = 5;
            controller.Zoom(-10000);
            Require(camera.orthographicSize * camera.aspect <= 48.01f, "Ultrawide bounds");
            camera.aspect = 16f / 9;
            controller.FocusOriginal();
            Require(original.position == start, "Original is stationary");
            Require(!terrain.IsSurfaceAvailable(1) && !terrain.IsSurfaceAvailable(-0.8f)
                && !terrain.IsSurfaceAvailable(2.8f) && terrain.IsSurfaceAvailable(-5)
                && terrain.IsSurfaceAvailable(6) && !terrain.IsSurfaceAvailable(49), "Surface rock and decorative tree");
            Debug.Log("PHASE_A_VERIFIED: camera focus, pan bounds, zoom limits, ultrawide, stationary original, surface validation.");
        }

        private static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("Phase A verification failed: " + name);
        }

        private static void Root(Transform parent, Color color, float width, params Vector3[] points)
        {
            var root = new GameObject("Decorative root").AddComponent<LineRenderer>();
            root.transform.SetParent(parent);
            root.sharedMaterial = material;
            root.useWorldSpace = false;
            root.startColor = root.endColor = color;
            root.startWidth = width;
            root.endWidth = width * 0.3f;
            root.numCapVertices = 6;
            root.numCornerVertices = 5;
            root.sortingOrder = 3;
            root.positionCount = points.Length;
            root.SetPositions(points);
        }

        private static void Polygon(string name, Transform parent, float x, float y, float z, Color color, params Vector2[] outline)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x,y,z);
            // Ear clipping supports the concave funnel and irregular outlines.
            var vertices = new Vector3[outline.Length];
            var colors = new Color[outline.Length];
            var remaining = new System.Collections.Generic.List<int>();
            float area = 0;
            for (int i = 0; i < outline.Length; i++)
            {
                vertices[i] = outline[i];
                colors[i] = color;
                area += Cross(outline[i], outline[(i + 1) % outline.Length]);
            }
            for (int i = 0; i < outline.Length; i++) remaining.Add(area > 0 ? i : outline.Length - 1 - i);
            var triangles = new System.Collections.Generic.List<int>();
            while (remaining.Count > 2)
            {
                bool clipped = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count];
                    int b = remaining[i];
                    int c = remaining[(i + 1) % remaining.Count];
                    if (Cross(outline[b]-outline[a], outline[c]-outline[b]) <= 0) continue;
                    bool contains = false;
                    foreach (int p in remaining)
                    {
                        if (p == a || p == b || p == c) continue;
                        if (Cross(outline[b]-outline[a],outline[p]-outline[a]) >= 0 &&
                            Cross(outline[c]-outline[b],outline[p]-outline[b]) >= 0 &&
                            Cross(outline[a]-outline[c],outline[p]-outline[c]) >= 0) { contains = true; break; }
                    }
                    if (contains) continue;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    remaining.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) throw new InvalidOperationException("Cannot triangulate " + name);
            }
            var mesh = new Mesh { name = name, vertices = vertices, colors = colors, triangles = triangles.ToArray() };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, ArtPath + "/Shape_" + meshIndex++ + ".asset");
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        public static void CapturePreview()
        {
            Verify();
            var camera = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>();
            var target = new RenderTexture(1280,720,24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1280,720),0,0);
            image.Apply();
            System.IO.Directory.CreateDirectory("Verification");
            System.IO.File.WriteAllBytes("Verification/forest-phase-a.png",image.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(target);
            Debug.Log("PHASE_A_CAMERA_RENDERED: Verification/forest-phase-a.png");
        }
    }
}
