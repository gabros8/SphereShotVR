using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SphereShotVR.Editor
{
    internal static class DesktopPrototypeBuilder
    {
        private const string SceneFolder = "Assets/_SphereShotVR/Scenes";
        internal const string XrRigPath = "Assets/Samples/XR Interaction Toolkit/3.6.1/" +
                                         "Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        [MenuItem("SphereShot VR/Crear escena Desktop_Prototype")]
        private static void CreateScene() => Build("Desktop_Prototype", false, false);

        [MenuItem("SphereShot VR/Etapa 2/Crear prototipo de escritorio")]
        private static void CreateDesktopViews() => Build("Desktop_Turns", true, false);

        [MenuItem("SphereShot VR/Etapa 2/Crear prototipo XR")]
        private static void CreateXrViews() => Build("XR_Turns", true, true);

        private static void Build(string sceneName, bool useViews, bool useXr)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            string scenePath = $"{SceneFolder}/{sceneName}.unity";
            if (File.Exists(Path.Combine(Application.dataPath, $"_SphereShotVR/Scenes/{sceneName}.unity")))
            {
                EditorUtility.DisplayDialog(sceneName, $"Abre la escena existente en {scenePath}.", "Aceptar");
                return;
            }

            var rigPrefab = useXr ? AssetDatabase.LoadAssetAtPath<GameObject>(XrRigPath) : null;
            if (useXr && rigPrefab == null)
            {
                Debug.LogError($"Falta el prefab de Starter Assets en {XrRigPath}.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.CreateFolder("Assets/_SphereShotVR", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateBlock("Suelo", new Vector3(0, -0.1f, 0), new Vector3(7, 0.2f, 9));
            CreateBlock("Pared izquierda", new Vector3(-3.5f, 0.5f, 0), new Vector3(0.2f, 1, 9));
            CreateBlock("Pared derecha", new Vector3(3.5f, 0.5f, 0), new Vector3(0.2f, 1, 9));
            CreateBlock("Pared del fondo", new Vector3(0, 0.5f, 4.5f), new Vector3(7.2f, 1, 0.2f));
            CreateBlock("Pared frontal", new Vector3(0, 0.5f, -4.5f), new Vector3(7.2f, 1, 0.2f));

            Transform viewRoot;
            Camera camera;
            if (useXr)
            {
                viewRoot = ((GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, scene)).transform;
                viewRoot.Find("Locomotion").gameObject.SetActive(false);
                if (viewRoot.TryGetComponent<CharacterController>(out var characterController))
                    characterController.enabled = false;
                camera = viewRoot.GetComponentInChildren<Camera>();
            }
            else
            {
                camera = CreateDesktopCamera(useViews);
                viewRoot = useViews ? camera.transform.parent : camera.transform;
            }

            var light = new GameObject("Luz direccional").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(48, -35, 0);

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Bola";
            ball.transform.position = new Vector3(0, 0.25f, -2.8f);
            ball.transform.localScale = Vector3.one * 0.5f;
            var body = ball.AddComponent<Rigidbody>();
            body.linearDamping = 0.9f;
            body.angularDamping = 0.9f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var turns = ball.AddComponent<TurnCoordinator>();
            var desktop = ball.AddComponent<DesktopShotInput>();
            AssignReference(desktop, "previewCamera", camera);

            MonoBehaviour source = desktop;
            if (useXr)
            {
                var xrInput = ball.AddComponent<XRShotInput>();
                AssignReference(xrInput, "rightController", viewRoot.Find("Camera Offset/Right Controller"));
                AssignReference(xrInput, "viewRoot", viewRoot);
                AssignReference(desktop, "xrInput", xrInput);
                source = xrInput;
            }
            AssignReference(turns, "inputSource", source);

            if (useViews)
            {
                ConfigureViews(turns, camera, viewRoot, useXr);
                var goal = CreateBlock("Meta de prueba", new Vector3(0f, 0.09f, 0f), new Vector3(1.5f, 0.18f, 1.3f));
                goal.GetComponent<BoxCollider>().isTrigger = true;
                var green = AssetDatabase.LoadAssetAtPath<Material>("Assets/VRTemplateAssets/Materials/Primitive/Green.mat");
                if (green != null)
                    goal.GetComponent<Renderer>().sharedMaterial = green;
                AssignReference(goal.AddComponent<PrototypeGoal>(), "turns", turns);
            }

            if (!EditorSceneManager.SaveScene(scene, scenePath))
                Debug.LogError($"No se pudo guardar {scenePath}.");
        }

        internal static Camera CreateDesktopCamera(bool useViews)
        {
            var camera = new GameObject("Cámara de escritorio").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.orthographic = !useViews;
            camera.orthographicSize = 6.7f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.22f, 0.28f);
            camera.transform.SetPositionAndRotation(new Vector3(0, 10, -6), Quaternion.Euler(62, 0, 0));
            camera.gameObject.AddComponent<AudioListener>();

            if (useViews)
            {
                camera.transform.SetParent(new GameObject("Origen de escritorio").transform, false);
                camera.transform.localPosition = Vector3.zero;
            }
            return camera;
        }

        internal static XRViewCoordinator ConfigureViews(TurnCoordinator turns, Camera camera, Transform viewRoot, bool tracked)
        {
            var views = new GameObject("Vistas").AddComponent<XRViewCoordinator>();
            AssignReference(turns, "views", views);
            AssignReference(views, "viewRoot", viewRoot);
            AssignReference(views, "viewCamera", camera);
            AssignReference(views, "ball", turns.transform);
            AssignReference(views, "planningAnchor", CreateAnchor(views.transform, "PlanningAnchor", new Vector3(0, 9f, -2.8f)));
            AssignReference(views, "ballAimAnchor", CreateAnchor(views.transform, "BallAimAnchor", Vector3.zero));
            AssignReference(views, "spectatorAnchor", CreateAnchor(views.transform, "SpectatorAnchor", new Vector3(0, 4.5f, -8f)));
            AssignReference(views, "fade", CreateFade(camera));
            var settings = new SerializedObject(views);
            settings.FindProperty("trackedHead").boolValue = tracked;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return views;
        }

        private static Transform CreateAnchor(Transform parent, string name, Vector3 position)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(parent, false);
            anchor.localPosition = position;
            return anchor;
        }

        private static CanvasGroup CreateFade(Camera camera)
        {
            var canvas = new GameObject("Fundido", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            var rect = (RectTransform)canvas.transform;
            rect.SetParent(camera.transform, false);
            rect.localPosition = Vector3.forward * (camera.nearClipPlane + 0.04f);
            rect.sizeDelta = new Vector2(4f, 4f);

            var surface = canvas.GetComponent<Canvas>();
            surface.renderMode = RenderMode.WorldSpace;
            surface.worldCamera = camera;
            surface.sortingOrder = short.MaxValue;

            var cover = new GameObject("Negro", typeof(RectTransform), typeof(Image));
            var coverRect = (RectTransform)cover.transform;
            coverRect.SetParent(rect, false);
            coverRect.anchorMin = Vector2.zero;
            coverRect.anchorMax = Vector2.one;
            coverRect.offsetMin = coverRect.offsetMax = Vector2.zero;
            var image = cover.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;

            var group = canvas.GetComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = group.blocksRaycasts = false;
            return group;
        }

        internal static GameObject CreateBlock(string name, Vector3 position, Vector3 size)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.position = position;
            block.transform.localScale = size;
            return block;
        }

        internal static void AssignReference(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
