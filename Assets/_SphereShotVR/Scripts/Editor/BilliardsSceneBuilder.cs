using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static SphereShotVR.Editor.DesktopPrototypeBuilder;

namespace SphereShotVR.Editor
{
    internal static class BilliardsSceneBuilder
    {
        private const string Root = "Assets/_SphereShotVR";
        private const string ScenePath = Root + "/Scenes/Billiards_01.unity";
        private const string MaterialsPath = Root + "/Materials/Billiards";
        private const float Radius = 0.13f;

        [MenuItem("SphereShot VR/Etapa 3/Crear Billiards_01")]
        private static void CreateScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (File.Exists(Path.Combine(Application.dataPath, "_SphereShotVR/Scenes/Billiards_01.unity")))
            {
                EditorUtility.DisplayDialog("Billiards_01", $"Abre la escena existente en {ScenePath}.", "Aceptar");
                return;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("Falta el shader Lit de URP que necesita la mesa.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Materials");
            EnsureFolder(Root + "/Materials", "Billiards");
            var felt = GetMaterial(shader, "Paño", new Color(0.055f, 0.34f, 0.27f));
            var wood = GetMaterial(shader, "Banda", new Color(0.31f, 0.15f, 0.08f));
            var pocket = GetMaterial(shader, "Tronera", new Color(0.018f, 0.022f, 0.025f));
            var ballPhysics = GetPhysics("Bolas", 0.12f, 0.92f);
            var feltPhysics = GetPhysics("Paño", 0.13f, 0f);
            var railPhysics = GetPhysics("Bandas", 0.035f, 0.87f);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var balls = new GameObject("Bolas").transform;
            var cue = CreateBall(balls, "Blanca", new Vector2(0f, -1.95f), GetMaterial(shader, "Blanca", Color.white), ballPhysics);
            var targets = new[]
            {
                CreateBall(balls, "Objetivo rojo", new Vector2(1.32f, -0.63f), GetMaterial(shader, "Roja", new Color(0.83f, 0.13f, 0.11f)), ballPhysics),
                CreateBall(balls, "Objetivo amarillo", new Vector2(-1.55f, 1.89f), GetMaterial(shader, "Amarilla", new Color(1f, 0.68f, 0.05f)), ballPhysics),
                CreateBall(balls, "Objetivo azul", new Vector2(1.55f, 1.89f), GetMaterial(shader, "Azul", new Color(0.12f, 0.38f, 0.94f)), ballPhysics)
            };

            var turns = cue.gameObject.AddComponent<TurnCoordinator>();
            var input = cue.gameObject.AddComponent<DesktopShotInput>();
            var rules = cue.gameObject.AddComponent<BilliardsRules>();
            AssignReference(turns, "inputSource", input);
            AssignReference(rules, "railMaterial", railPhysics);
            AssignArray(rules, "targets", targets);
            AssignArray(cue.GetComponent<BallRestDetector>(), "additionalBodies", targets);
            var shooter = new SerializedObject(cue.GetComponent<BallShooter>());
            shooter.FindProperty("maxImpulse").floatValue = 9f;
            shooter.ApplyModifiedPropertiesWithoutUndo();

            BuildTable(felt, wood, pocket, feltPhysics, railPhysics, rules);
            var camera = CreateDesktopCamera(true);
            camera.nearClipPlane = 0.03f;
            AssignReference(input, "previewCamera", camera);
            var views = ConfigureViews(turns, camera, camera.transform.parent, false);
            AssignReference(views, "courseXrRig", AssetDatabase.LoadAssetAtPath<GameObject>(XrRigPath));
            views.transform.Find("PlanningAnchor").position = new Vector3(0f, 8.8f, -2.5f);
            views.transform.Find("SpectatorAnchor").position = new Vector3(0f, 4.2f, -7.2f);
            var viewSettings = new SerializedObject(views);
            viewSettings.FindProperty("usePlanningForSpectator").boolValue = true;
            viewSettings.FindProperty("eyeClearance").floatValue = 0.035f;
            viewSettings.ApplyModifiedPropertiesWithoutUndo();

            var light = new GameObject("Luz direccional").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(52f, -30f, 0f);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.LogError($"No se pudo guardar {ScenePath}.");
            AssetDatabase.SaveAssets();
        }

        private static void BuildTable(Material felt, Material wood, Material pocket, PhysicsMaterial feltPhysics,
            PhysicsMaterial railPhysics, BilliardsRules rules)
        {
            var table = new GameObject("Mesa").transform;
            var surface = new GameObject("Paño").transform;
            var rails = new GameObject("Bandas").transform;
            var pockets = new GameObject("Troneras").transform;
            surface.SetParent(table, false);
            rails.SetParent(table, false);
            pockets.SetParent(table, false);

            AddBlock(surface, "Centro", new Vector3(0f, -0.11f, 0f), new Vector3(2.96f, 0.22f, 6.2f), felt, feltPhysics);
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int end in new[] { -1, 1 })
                {
                    AddBlock(surface, "Ala", new Vector3(side * 1.74f, -0.11f, end * 1.5f),
                        new Vector3(0.52f, 0.22f, 1.94f), felt, feltPhysics);
                    AddBlock(rails, "Banda lateral", new Vector3(side * 2.08f, 0.12f, end * 1.5f),
                        new Vector3(0.16f, 0.26f, 1.94f), wood, railPhysics);
                    AddBlock(rails, "Tope de esquina", new Vector3(side * 1.96f, 0.03f, end * 3.27f),
                        new Vector3(0.95f, 0.28f, 0.12f), wood, railPhysics);
                }

                AddBlock(rails, "Banda corta", new Vector3(0f, 0.12f, side * 3.18f),
                    new Vector3(2.96f, 0.26f, 0.16f), wood, railPhysics);
                for (int pocketIndex = -1; pocketIndex <= 1; pocketIndex++)
                {
                    float z = pocketIndex * 2.86f;
                    float depth = pocketIndex == 0 ? 1.06f : 0.80f;
                    var mouth = AddBlock(pockets, $"Tronera {(side < 0 ? "izquierda" : "derecha")} {pocketIndex + 2}",
                        new Vector3(side * 1.96f, -0.38f, z), new Vector3(1.02f, 0.36f, depth), pocket);
                    mouth.GetComponent<BoxCollider>().isTrigger = true;
                    AssignReference(mouth.AddComponent<BilliardsPocket>(), "rules", rules);
                    AddBlock(rails, "Tope de tronera", new Vector3(side * 2.44f, 0.03f, z),
                        new Vector3(0.12f, 0.28f, depth), wood, railPhysics);
                }
            }
        }

        private static Rigidbody CreateBall(Transform parent, string name, Vector2 position, Material material, PhysicsMaterial physics)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = name;
            ball.transform.SetParent(parent, false);
            ball.transform.position = new Vector3(position.x, Radius, position.y);
            ball.transform.localScale = Vector3.one * (2f * Radius);
            ball.GetComponent<Renderer>().sharedMaterial = material;
            ball.GetComponent<SphereCollider>().sharedMaterial = physics;

            var body = ball.AddComponent<Rigidbody>();
            body.linearDamping = 0.44f;
            body.angularDamping = 0.48f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return body;
        }

        private static GameObject AddBlock(Transform parent, string name, Vector3 position, Vector3 size,
            Material material, PhysicsMaterial physics = null)
        {
            var block = CreateBlock(name, position, size);
            block.transform.SetParent(parent, true);
            block.GetComponent<Renderer>().sharedMaterial = material;
            block.GetComponent<BoxCollider>().sharedMaterial = physics;
            return block;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static Material GetMaterial(Shader shader, string name, Color color)
        {
            string path = $"{MaterialsPath}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.32f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static PhysicsMaterial GetPhysics(string name, float friction, float bounce)
        {
            string path = $"{MaterialsPath}/{name}.physicMaterial";
            var existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (existing != null)
                return existing;

            var material = new PhysicsMaterial(name)
            {
                staticFriction = friction,
                dynamicFriction = friction,
                bounciness = bounce,
                frictionCombine = name == "Bandas" ? PhysicsMaterialCombine.Minimum : PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void AssignArray(Object target, string propertyName, Rigidbody[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
