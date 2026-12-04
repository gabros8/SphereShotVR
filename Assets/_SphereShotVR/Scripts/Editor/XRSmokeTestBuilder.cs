using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SphereShotVR.Editor
{
    internal static class XRSmokeTestBuilder
    {
        private const string SceneFolder = "Assets/_SphereShotVR/Scenes";
        private const string ScenePath = SceneFolder + "/XR_SmokeTest.unity";
        private const string RigPath = "Assets/Samples/XR Interaction Toolkit/3.6.1/" +
                                       "Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        [MenuItem("SphereShot VR/Crear escena XR_SmokeTest")]
        private static void CreateScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (File.Exists(Path.Combine(Application.dataPath, "_SphereShotVR/Scenes/XR_SmokeTest.unity")))
            {
                EditorUtility.DisplayDialog("XR_SmokeTest", $"Abre la escena existente en {ScenePath}.", "Aceptar");
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            if (prefab == null)
            {
                Debug.LogError($"Falta el prefab de Starter Assets en {RigPath}.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!AssetDatabase.IsValidFolder("Assets/_SphereShotVR"))
                AssetDatabase.CreateFolder("Assets", "_SphereShotVR");
            if (!AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.CreateFolder("Assets/_SphereShotVR", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            Transform cameraOffset = rig.transform.Find("Camera Offset");
            AddControllerMarker(cameraOffset.Find("Left Controller"), PrimitiveType.Capsule);
            AddControllerMarker(cameraOffset.Find("Right Controller"), PrimitiveType.Cube);

            // Keep navigation entirely on the simulator's pose inputs.
            rig.transform.Find("Locomotion").gameObject.SetActive(false);

            CreatePrimitive("Suelo", PrimitiveType.Cube, new Vector3(0, -0.1f, 2), new Vector3(8, 0.2f, 8));
            CreatePrimitive("Esfera", PrimitiveType.Sphere, new Vector3(0, 1.1f, 2), Vector3.one * 0.5f);
            CreatePrimitive("Cubo cercano", PrimitiveType.Cube, new Vector3(-1, 0.45f, 2.5f), Vector3.one * 0.9f);
            CreatePrimitive("Cubo lejano", PrimitiveType.Cube, new Vector3(1.5f, 0.75f, 5), new Vector3(1, 1.5f, 1));

            var light = new GameObject("Luz direccional").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.LogError($"No se pudo guardar {ScenePath}.");
        }

        private static void AddControllerMarker(Transform controller, PrimitiveType type)
        {
            var marker = GameObject.CreatePrimitive(type);
            marker.name = "Marcador de seguimiento";
            marker.transform.SetParent(controller, false);
            marker.transform.localPosition = new Vector3(0, 0, 0.09f);
            marker.transform.localScale = new Vector3(0.06f, 0.06f, 0.18f);
            Object.DestroyImmediate(marker.GetComponent<Collider>());
        }

        private static void CreatePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale)
        {
            var primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;
            primitive.transform.position = position;
            primitive.transform.localScale = scale;
        }
    }
}
