using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static SphereShotVR.Editor.DesktopPrototypeBuilder;

namespace SphereShotVR.Editor
{
    internal static class GolfSceneBuilder
    {
        private const string Root = "Assets/_SphereShotVR";
        private const string MaterialsFolder = Root + "/Materials/Golf";
        private const float LaneWidth = 4f;
        private const float StartEdge = -4.7f;
        private const float LowerEdge = -1.6f;
        private const float UpperEdge = 1f;
        private const float FarEdge = 5.25f;
        private const float UpperHeight = 0.52f;
        private const float BallRadius = 0.14f;

        [MenuItem("SphereShot VR/Etapa 4/Preparar Golf_01 y MainMenu")]
        private static void PrepareScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            bool needsGolf = AssetDatabase.LoadAssetAtPath<SceneAsset>(GameSceneNavigation.Golf) == null;
            bool needsMenu = AssetDatabase.LoadAssetAtPath<SceneAsset>(GameSceneNavigation.Menu) == null;
            Shader shader = needsGolf ? Shader.Find("Universal Render Pipeline/Lit") : null;
            if (needsGolf && shader == null)
            {
                Debug.LogError("Falta el shader Lit de URP que necesita la pista.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(Root, "Scenes");
            if (needsGolf && !CreateGolf(shader))
            {
                Debug.LogError($"No se pudo guardar {GameSceneNavigation.Golf}.");
                return;
            }
            if (needsMenu)
            {
                if (!CreateMenu())
                    Debug.LogError($"No se pudo guardar {GameSceneNavigation.Menu}.");
            }
            else if (EditorSceneManager.GetActiveScene().path != GameSceneNavigation.Menu)
                EditorSceneManager.OpenScene(GameSceneNavigation.Menu);
        }

        private static bool CreateGolf(Shader shader)
        {
            EnsureFolder(Root, "Materials");
            EnsureFolder(Root + "/Materials", "Golf");
            var turf = MaterialAsset(shader, "Césped", new Color(0.07f, 0.36f, 0.16f));
            var rail = MaterialAsset(shader, "Borde", new Color(0.18f, 0.23f, 0.28f));
            var marker = MaterialAsset(shader, "Peligro", new Color(0.97f, 0.39f, 0.06f));
            var goal = MaterialAsset(shader, "Meta", new Color(0.21f, 0.87f, 0.83f));
            var white = MaterialAsset(shader, "Bola", Color.white);
            var grassPhysics = PhysicsAsset("Césped", 0.20f, 0f);
            var railPhysics = PhysicsAsset("Bordes", 0.035f, 0.70f);
            var ballPhysics = PhysicsAsset("Bola", 0.15f, 0.75f);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var track = new GameObject("Pista").transform;
            AddSegment(track, "Salida", 0f, StartEdge, LowerEdge, 0f, 0f, LaneWidth, 0.26f, 0f, turf, grassPhysics);
            AddSegment(track, "Rampa", 0f, LowerEdge, UpperEdge, 0f, UpperHeight, LaneWidth, 0.26f, 0f, turf, grassPhysics);
            AddSegment(track, "Plataforma alta", 0f, UpperEdge, FarEdge, UpperHeight, UpperHeight, LaneWidth, 0.26f, 0f, turf, grassPhysics);
            BuildRails(track, rail, railPhysics);
            AddBlock(track, "Obstáculo", new Vector3(0f, UpperHeight + 0.24f, 2.10f), new Vector3(0.88f, 0.48f, 0.52f), rail, railPhysics);

            var leftMarker = AddBlock(track, "Inicio del borde abierto", new Vector3(1.73f, 0.009f, -3.26f), new Vector3(0.54f, 0.015f, 0.19f), marker);
            var rightMarker = AddBlock(track, "Fin del borde abierto", new Vector3(1.73f, 0.009f, -1.77f), new Vector3(0.54f, 0.015f, 0.19f), marker);
            Object.DestroyImmediate(leftMarker.GetComponent<BoxCollider>());
            Object.DestroyImmediate(rightMarker.GetComponent<BoxCollider>());

            var anchors = new GameObject("Puntos de reposición").transform;
            var spawn = AddPoint(anchors, "BallSpawn", new Vector3(0f, BallRadius, -3.75f));
            var respawn = AddPoint(anchors, "SafeRespawn", new Vector3(-1.20f, UpperHeight + BallRadius, 1.55f));

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Bola";
            ball.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            ball.transform.localScale = Vector3.one * (BallRadius * 2f);
            ball.GetComponent<Renderer>().sharedMaterial = white;
            ball.GetComponent<SphereCollider>().sharedMaterial = ballPhysics;
            var body = ball.AddComponent<Rigidbody>();
            body.linearDamping = 0.36f;
            body.angularDamping = 0.65f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var turns = ball.AddComponent<TurnCoordinator>();
            var desktop = ball.AddComponent<DesktopShotInput>();
            var rules = ball.AddComponent<GolfRules>();

            AssignReference(turns, "inputSource", desktop);
            AssignReference(rules, "railMaterial", railPhysics);
            AssignReference(rules, "ballSpawn", spawn);
            AssignReference(rules, "safeRespawn", respawn);
            var shooterSettings = new SerializedObject(ball.GetComponent<BallShooter>());
            shooterSettings.FindProperty("maxImpulse").floatValue = 13f;
            shooterSettings.ApplyModifiedPropertiesWithoutUndo();

            var zones = new GameObject("Zonas").transform;
            var goalPad = AddBlock(track, "Marca de meta", new Vector3(0f, UpperHeight + 0.006f, 4.37f), new Vector3(1.55f, 0.01f, 1.25f), goal);
            Object.DestroyImmediate(goalPad.GetComponent<BoxCollider>());
            var goalArea = AddTrigger(zones, "Meta", new Vector3(0f, UpperHeight + 0.22f, 4.37f), new Vector3(1.55f, 0.44f, 1.25f));
            var fallArea = AddTrigger(zones, "Caída", new Vector3(0f, -0.81f, 0f), new Vector3(15f, 0.42f, 16f));
            var checkpoint = AddTrigger(zones, "Zona segura alta", new Vector3(0f, UpperHeight + 0.23f, 2.92f), new Vector3(3.52f, 0.46f, 3.34f));
            AddZoneLogic(fallArea, rules, true);
            AssignReference(rules, "goalArea", goalArea);
            AssignReference(rules, "checkpointArea", checkpoint);

            var camera = CreateDesktopCamera(true);
            camera.nearClipPlane = 0.03f;
            AssignReference(desktop, "previewCamera", camera);
            var views = ConfigureViews(turns, camera, camera.transform.parent, false);
            AssignReference(views, "courseXrRig", AssetDatabase.LoadAssetAtPath<GameObject>(XrRigPath));
            views.transform.Find("PlanningAnchor").position = new Vector3(0, 11.8f, -3.3f);
            views.transform.Find("SpectatorAnchor").position = new Vector3(0, 5.4f, -8.6f);
            var viewSettings = new SerializedObject(views);
            viewSettings.FindProperty("usePlanningForSpectator").boolValue = true;
            viewSettings.FindProperty("eyeClearance").floatValue = 0.035f;
            viewSettings.ApplyModifiedPropertiesWithoutUndo();

            var light = new GameObject("Luz direccional").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(52f, -30f, 0f);

            bool saved = EditorSceneManager.SaveScene(scene, GameSceneNavigation.Golf);
            AssetDatabase.SaveAssets();
            return saved;
        }

        private static bool CreateMenu()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = CreateDesktopCamera(false);
            camera.backgroundColor = new Color(0.07f, 0.14f, 0.18f);
            var menu = new GameObject("Menú").AddComponent<MainMenu>();
            AssignReference(menu, "xrRig", AssetDatabase.LoadAssetAtPath<GameObject>(XrRigPath));
            return EditorSceneManager.SaveScene(scene, GameSceneNavigation.Menu);
        }

        private static void BuildRails(Transform track, Material material, PhysicsMaterial physics)
        {
            const float railX = LaneWidth * 0.5f + 0.08f;
            const float width = 0.16f;
            const float height = 0.32f;
            AddSegment(track, "Borde izquierdo inferior", -railX, StartEdge, LowerEdge, 0f, 0f, width, height, height, material, physics);
            AddSegment(track, "Borde derecho de salida", railX, StartEdge, -3.38f, 0f, 0f, width, height, height, material, physics);
            AddSegment(track, "Borde derecho antes de rampa", railX, -1.68f, LowerEdge, 0f, 0f, width, height, height, material, physics);
            foreach (int side in new[] { -1, 1 })
            {
                AddSegment(track, "Borde de rampa", railX * side, LowerEdge, UpperEdge, 0f, UpperHeight, width, height, height, material, physics);
                AddSegment(track, "Borde alto", railX * side, UpperEdge, FarEdge, UpperHeight, UpperHeight, width, height, height, material, physics);
            }

            AddBlock(track, "Borde inicial", new Vector3(0f, height * 0.5f, StartEdge - 0.08f),
                new Vector3(LaneWidth + width * 2f, height, width), material, physics);
            AddBlock(track, "Borde final", new Vector3(0f, UpperHeight + height * 0.5f, FarEdge + 0.08f),
                new Vector3(LaneWidth + width * 2f, height, width), material, physics);
        }

        private static void AddSegment(Transform parent, string name, float x, float z0, float z1, float y0, float y1,
            float width, float depth, float heightAboveTrack, Material material, PhysicsMaterial physics)
        {
            Vector3 from = new Vector3(x, y0, z0);
            Vector3 to = new Vector3(x, y1, z1);
            Quaternion rotation = Quaternion.LookRotation(to - from, Vector3.up);
            Vector3 center = (from + to) * 0.5f + rotation * Vector3.up * (heightAboveTrack - depth * 0.5f);
            var block = AddBlock(parent, name, center, new Vector3(width, depth, Vector3.Distance(from, to)), material, physics);
            block.transform.rotation = rotation;
        }

        private static GameObject AddBlock(Transform parent, string name, Vector3 position, Vector3 scale,
            Material material, PhysicsMaterial physics = null)
        {
            var block = CreateBlock(name, position, scale);
            block.transform.SetParent(parent, true);
            block.GetComponent<Renderer>().sharedMaterial = material;
            block.GetComponent<BoxCollider>().sharedMaterial = physics;
            return block;
        }

        private static BoxCollider AddTrigger(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var trigger = AddPoint(parent, name, center).gameObject.AddComponent<BoxCollider>();
            trigger.size = size;
            trigger.isTrigger = true;
            return trigger;
        }

        private static void AddZoneLogic(BoxCollider trigger, GolfRules rules, bool isHazard)
        {
            var zone = trigger.gameObject.AddComponent<GolfZone>();
            AssignReference(zone, "rules", rules);
            var data = new SerializedObject(zone);
            data.FindProperty("isHazard").boolValue = isHazard;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform AddPoint(Transform parent, string name, Vector3 position)
        {
            var point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.localPosition = position;
            return point;
        }

        private static Material MaterialAsset(Shader shader, string name, Color color)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.23f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static PhysicsMaterial PhysicsAsset(string name, float friction, float bounce)
        {
            string path = $"{MaterialsFolder}/{name}.physicMaterial";
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (material != null)
                return material;
            material = new PhysicsMaterial(name)
            {
                staticFriction = friction,
                dynamicFriction = friction,
                bounciness = bounce,
                frictionCombine = name == "Bordes" ? PhysicsMaterialCombine.Minimum : PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
