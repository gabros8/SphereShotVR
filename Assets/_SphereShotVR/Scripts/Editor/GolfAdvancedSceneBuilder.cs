using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SphereShotVR.Editor
{
    internal sealed class GolfAdvancedSceneBuilder
    {
        private const string Generated = "Generado";
        private readonly GolfCoursePieces pieces;
        private readonly Transform physicsRoot;
        private readonly Transform artRoot;
        private readonly Transform viewsRoot;
        private readonly Material grass;
        private readonly Material books;
        private readonly Material edge;
        private readonly Material risk;
        private readonly Material goal;
        private float safeWidth;
        private readonly List<GolfAdvancedCourse.Section> sections = new();
        private readonly List<GolfAdvancedCourse.Checkpoint> checkpoints = new();

        private GolfAdvancedSceneBuilder(Scene scene, float diameter, PhysicsMaterial floor, PhysicsMaterial rails)
        {
            pieces = new GolfCoursePieces(diameter, floor, rails);
            physicsRoot = ReplaceGenerated(SceneRoot(scene, "GameplayGeometry"));
            artRoot = ReplaceGenerated(SceneRoot(scene, "ArtGeometry"));
            viewsRoot = ReplaceGenerated(SceneRoot(scene, "ViewAnchors"));
            grass = pieces.Material("Libros planos", new Color(0.29f, 0.66f, 0.63f));
            books = pieces.Material("Rampas de libros", new Color(0.49f, 0.57f, 0.78f));
            edge = pieces.Material("Bloques", new Color(0.27f, 0.30f, 0.45f));
            risk = pieces.Material("Reglas y riesgo", new Color(0.94f, 0.54f, 0.31f));
            goal = pieces.Material("Meta y puntos seguros", new Color(0.92f, 0.76f, 0.29f));
        }

        [MenuItem("SphereShot VR/Mini Golf/Generar o actualizar Golf_Advanced")]
        private static void BuildScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            string target = GameSceneNavigation.AdvancedGolf;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(target) == null)
            {
                if (!AssetDatabase.CopyAsset(GameSceneNavigation.Golf, target))
                {
                    Debug.LogError("No se pudo copiar Golf_01 para preparar Golf_Advanced.");
                    return;
                }
            }

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(target);
            bool openedForBuild = !scene.isLoaded;
            if (openedForBuild)
                scene = EditorSceneManager.OpenScene(target, OpenSceneMode.Additive);
            if (scene.isDirty)
            {
                Debug.LogWarning("Guarda primero los cambios pendientes de Golf_Advanced y vuelve a ejecutar el generador.");
                return;
            }

            GolfRules rules = FindRules(scene);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (rules == null || !rules.TryGetComponent(out SphereCollider sphere) || shader == null)
            {
                Debug.LogError("Golf_Advanced necesita GolfRules, el SphereCollider original y URP/Lit.");
                if (openedForBuild)
                    EditorSceneManager.CloseScene(scene, true);
                return;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Generar Golf_Advanced");
            SceneManager.SetActiveScene(scene);
            try
            {
                var source = new SerializedObject(rules);
                PhysicsMaterial rails = source.FindProperty("railMaterial").objectReferenceValue as PhysicsMaterial;
                Transform legacyTrack = ExistingRoot(scene, "Pista");
                PhysicsMaterial turf = legacyTrack != null
                    ? legacyTrack.Find("Salida")?.GetComponent<BoxCollider>()?.sharedMaterial : null;
                float diameter = sphere.radius * Mathf.Abs(sphere.transform.lossyScale.x) * 2f;
                var builder = new GolfAdvancedSceneBuilder(scene, diameter, turf, rails);
                builder.BuildCourse(scene, rules);
                Undo.CollapseUndoOperations(group);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    Debug.LogError("No se pudo guardar Golf_Advanced.");
                else
                    Debug.Log("Golf_Advanced preparado. Ya puedes seleccionarlo con Mini Golf desde MainMenu.");
                AssetDatabase.SaveAssets();
            }
            catch (Exception error)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogException(error);
            }
            finally
            {
                if (previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
                if (openedForBuild && !scene.isDirty)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private void BuildCourse(Scene scene, GolfRules rules)
        {
            Transform logic = SceneRoot(scene, "Logic");
            GolfAdvancedCourse course = logic.GetComponent<GolfAdvancedCourse>();
            if (course == null)
                course = Undo.AddComponent<GolfAdvancedCourse>(logic.gameObject);

            safeWidth = course.SafeWidth;
            float shortcutWidth = course.ShortcutWidth;
            float high = Mathf.Tan(course.AscentAngle * Mathf.Deg2Rad) * 12f;
            float low = high - Mathf.Tan(course.DescentAngle * Mathf.Deg2Rad) * 9f;
            float final = low + Mathf.Tan(8f * Mathf.Deg2Rad) * 5f;

            // S01 and S02 share their exact end cross-section. All elevated routes join flat pads.
            Vector3[] bends = { P(-5.77f, 0, 0), P(-5.77f, 0, 9), P(0, 0, 19), P(0, 0, 26) };
            var s01 = Stage("S01", bends);
            pieces.Ribbon("Codos de bloques", s01.physics, s01.art, bends, safeWidth, grass, edge);
            pieces.Rail("Contención inicial", s01.physics, s01.art, P(-5.77f - safeWidth * 0.5f, 0f, 0f), P(-5.77f + safeWidth * 0.5f, 0f, 0f), edge);
            Transform start = Anchor(s01.views, "BallSpawn", P(-5.77f, 0.5f, 2f), 0f);

            Vector3[] ascent = { P(0, 0, 26), P(0, high * 0.5f, 32), P(0, high, 38), P(0, high, 43) };
            var s02 = Stage("S02", ascent);
            Ramp(s02, "Subida de libros A", ascent[0], ascent[1]);
            Ramp(s02, "Subida de libros B", ascent[1], ascent[2]);
            AddCheckpoint(s02, 1, P(0, high, 42), 10, 8, 0);

            Vector3[] detour = {
                P(-2, high, 43), P(-9.02f, high, 44.5f), P(-14.76f, high, 49), P(-16.4f, high, 56),
                P(-14.76f, high, 63), P(-9.02f, high, 67.5f), P(-2, high, 69)
            };
            Vector3[] bridge = { P(3.25f, high, 45), P(-3.25f, high, 67) };
            var s03 = Stage("S03", detour, bridge);
            pieces.Ribbon("Rodeo ancho", s03.physics, s03.art, detour, safeWidth, books, edge, false, false);
            pieces.Straight("Puente", "Atajo 1 · Regla sin borde", s03.physics, s03.art, bridge[0], bridge[1], shortcutWidth, risk);
            AddCheckpoint(s03, 2, P(0, high, 69), 10, 8, 0);

            Vector3[] slalom = { P(0, high, 73), P(0, high, 80), P(-3.6f, high, 85), P(0, high, 95) };
            var s04 = Stage("S04", slalom,
                new[] { P(3.6f, high, 80), P(3.6f, high, 89), P(0, high, 95) });
            pieces.Platform("Entrada slalom", s04.physics, s04.art, P(0, high, 76.5f), 11.4f, 7, grass);
            pieces.Platform("Salida slalom", s04.physics, s04.art, P(0, high, 92), 11.4f, 6, grass);
            foreach (int side in new[] { -1, 1 })
            {
                pieces.Platform("Carril de borde " + side, s04.physics, s04.art, P(side * 3.6f, high, 84.5f), 4.2f, 9, books);
                VisualBlock(s04.art, "Borde de hueco", P(side * 1.58f, high + 0.006f, 84.5f),
                    new Vector3(0.12f, 0.012f, 9f), risk);
                pieces.Rail("Guía exterior", s04.physics, s04.art, P(side * 5.7f, high, 73), P(side * 5.7f, high, 95), edge);
            }
            Block(s04, "Bloque alterno A", P(-1.8f, high, 75.5f), new Vector3(2.3f, 1.1f, 1.6f), 18);
            Block(s04, "Bloque alterno B", P(4.25f, high, 85.5f), new Vector3(1.45f, 1.1f, 1.45f), -15);
            Block(s04, "Bloque alterno C", P(1.8f, high, 91.4f), new Vector3(2.3f, 1.1f, 1.6f), -20);

            Vector3[] descent = { P(0, high, 95), P(0, low, 104), P(0, low, 108) };
            Vector3[] longWay = {
                P(0, low, 107), P(0, low, 115), P(3, low, 121), P(9, low, 124),
                P(18, low, 124), P(24, low, 120), P(26, low, 115)
            };
            Vector3[] diagonal = { P(2, low, 108), P(8, low, 109.5f), P(14, low, 113), P(20, low, 114.5f), P(26, low, 115) };
            var s05 = Stage("S05", longWay, descent, diagonal);
            s05.views.Find("StartAnchor").SetPositionAndRotation(pieces.World(descent[0]), Quaternion.identity);
            Ramp(s05, "Bajada de libros", descent[0], descent[1]);
            pieces.Platform("Contención de bajada", s05.physics, s05.art, P(0, low, 108), 10, 8, grass);
            pieces.Rail("Contención lateral de bajada", s05.physics, s05.art, P(-5, low, 104), P(-5, low, 112), edge);
            pieces.Ribbon("Ruta segura en L", s05.physics, s05.art, longWay, safeWidth, books, edge, false, false);
            pieces.Ribbon("Atajo 2 · Diagonal expuesta", s05.physics, s05.art, diagonal, shortcutWidth, risk, null);
            AddCheckpoint(s05, 3, P(26, low, 115), 10, 10, 90);

            Vector3[] precision = { P(30, low, 115), P(31, low, 115), P(36, final, 115), P(56, final, 115) };
            var s06 = Stage("S06", precision);
            Ramp(s06, "Acceso a la meseta", precision[1], precision[2]);
            BoxCollider platform = pieces.Module("Suelo", "Meseta del hoyo", s06.physics, s06.art,
                P(46, final - 0.34f, 115), new Vector3(20, 0.68f, 12), Quaternion.identity, books, out MeshRenderer surfaceArt);
            pieces.Rail("Banda de rebote final", s06.physics, s06.art, P(56, final, 109), P(56, final, 121), edge);
            foreach (int side in new[] { -1, 1 })
                pieces.Rail("Contención meseta", s06.physics, s06.art, P(36, final, 115 + side * 6), P(56, final, 115 + side * 6), edge);
            Block(s06, "Bloque de rebote", P(44, final, 115.3f), new Vector3(2.4f, 1.2f, 4f), 18);
            var cupAnchor = pieces.Module("Checkpoint", "Meta física", s06.physics, s06.art, P(52, final + 0.35f, 115),
                new Vector3(3.2f, 0.04f, 3.2f), Quaternion.identity, goal, out MeshRenderer cupMarker);
            Flag(s06.art, P(52, final, 112.5f));

            BoxCollider kill = pieces.Module("Vacio", "KillVolume", physicsRoot, null, P(4, -9, 63),
                new Vector3(155, 5, 210), Quaternion.identity, null, out _);
            GolfZone hazard = kill.gameObject.AddComponent<GolfZone>();
            var zoneSettings = new SerializedObject(hazard);
            zoneSettings.FindProperty("rules").objectReferenceValue = rules;
            zoneSettings.FindProperty("isHazard").boolValue = true;
            zoneSettings.ApplyModifiedPropertiesWithoutUndo();

            Undo.SetTransformParent(rules.transform, logic, "Conservar bola y controladores");
            Undo.RecordObject(rules.transform, "Alinear bola de salida");
            rules.transform.SetPositionAndRotation(start.position, start.rotation);
            Undo.RecordObject(course, "Conectar tramos y checkpoints");
            course.Configure(sections.ToArray(), checkpoints.ToArray(), platform, surfaceArt, cupMarker, s06.art);

            var settings = new SerializedObject(rules);
            settings.FindProperty("advancedCourse").objectReferenceValue = course;
            settings.FindProperty("ballSpawn").objectReferenceValue = start;
            settings.FindProperty("goalArea").objectReferenceValue = cupAnchor;
            settings.FindProperty("recoveryDepth").floatValue = pieces.World(P(0, -13, 0)).y;
            settings.ApplyModifiedProperties();

            foreach (string name in new[] { "Pista", "Zonas", "Puntos de reposición" })
            {
                Transform legacy = ExistingRoot(scene, name);
                if (legacy != null && legacy.gameObject.activeSelf)
                {
                    Undo.RecordObject(legacy.gameObject, "Archivar prototipo de Golf");
                    legacy.gameObject.SetActive(false);
                }
            }
        }

        private static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        private (Transform physics, Transform art, Transform views) Stage(string name, Vector3[] primary, params Vector3[][] branches)
        {
            Transform physics = Child(physicsRoot, name);
            Transform art = Child(artRoot, name);
            Transform views = Child(viewsRoot, name);
            Vector3 end = primary[primary.Length - 1];
            Vector3 axis = end - primary[0];
            float yaw = Mathf.Atan2(axis.x, axis.z) * Mathf.Rad2Deg;
            var section = new GolfAdvancedCourse.Section
            {
                StartAnchor = Anchor(views, "StartAnchor", primary[0], yaw),
                EndAnchor = Anchor(views, "EndAnchor", end, yaw)
            };

            var occupied = new Bounds(primary[0], Vector3.zero);
            var pairs = new List<Vector3>();
            Record(primary, ref occupied, pairs);
            foreach (Vector3[] branch in branches)
                Record(branch, ref occupied, pairs);
            float span = Mathf.Max(occupied.size.x, occupied.size.z) + 12f;
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 focus = occupied.center;
            focus.y = occupied.max.y;
            section.PlanningAnchor = Anchor(views, "PlanningAnchor", focus - forward * span * 0.24f + Vector3.up * span * 0.78f, yaw);
            section.SpectatorAnchor = Anchor(views, "SpectatorAnchor", focus - forward * span * 0.32f + Vector3.up * span * 0.70f, yaw);
            section.SelectionSegments = pairs.ToArray();
            sections.Add(section);
            return (physics, art, views);
        }

        private void Record(Vector3[] path, ref Bounds bounds, List<Vector3> pairs)
        {
            for (int i = 0; i < path.Length; i++)
            {
                bounds.Encapsulate(path[i]);
                if (i == 0)
                    continue;
                pairs.Add(pieces.World(path[i - 1]));
                pairs.Add(pieces.World(path[i]));
            }
        }

        private void Ramp((Transform physics, Transform art, Transform views) stage, string name, Vector3 from, Vector3 to)
        {
            pieces.Straight("Rampa", name, stage.physics, stage.art, from, to, safeWidth, books);
            Vector3 side = Vector3.Cross(Vector3.up, to - from).normalized * (safeWidth * 0.5f);
            pieces.Rail("Rampa · guía izquierda", stage.physics, stage.art, from - side, to - side, edge);
            pieces.Rail("Rampa · guía derecha", stage.physics, stage.art, from + side, to + side, edge);
        }

        private void AddCheckpoint((Transform physics, Transform art, Transform views) stage, int number,
            Vector3 center, float width, float depth, float yaw)
        {
            string name = "CP" + number;
            BoxCollider support = pieces.Platform(name + " · Plataforma", stage.physics, stage.art, center, width, depth, grass);
            BoxCollider trigger = pieces.Module("Checkpoint", name, stage.physics, null, center + Vector3.up * 0.58f,
                new Vector3(width - 1.6f, 1.12f, depth - 1.6f), Quaternion.identity, null, out _);
            Vector3 rim = center + new Vector3(-width * 0.5f + 0.36f, 0.006f, 0f);
            VisualBlock(stage.art, name + " · Marca", rim, new Vector3(0.28f, 0.012f, depth - 0.6f), goal);
            checkpoints.Add(new GolfAdvancedCourse.Checkpoint
            {
                Trigger = trigger,
                Support = support,
                RespawnAnchor = Anchor(stage.views, name + "_RespawnAnchor", center + Vector3.up * 0.5f, yaw)
            });
        }

        private void Block((Transform physics, Transform art, Transform views) stage, string name,
            Vector3 basePosition, Vector3 size, float yaw)
        {
            pieces.Module("Bloque", name, stage.physics, stage.art, basePosition + Vector3.up * size.y * 0.5f,
                size, Quaternion.Euler(0f, yaw, 0f), risk, out _);
        }

        private void Flag(Transform art, Vector3 position)
        {
            VisualBlock(art, "Banderín · Mástil", position + Vector3.up * 1.42f, new Vector3(0.08f, 2.84f, 0.08f), edge);
            VisualBlock(art, "Banderín · Tela", position + new Vector3(0, 2.52f, -0.53f), new Vector3(0.075f, 0.57f, 1.10f), goal);
        }

        private void VisualBlock(Transform art, string name, Vector3 position, Vector3 size, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.transform.SetParent(art, false);
            block.transform.position = pieces.World(position);
            block.transform.localScale = pieces.World(size);
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private Transform Anchor(Transform parent, string name, Vector3 position, float yaw)
        {
            Transform anchor = Child(parent, name);
            anchor.SetPositionAndRotation(pieces.World(position), Quaternion.Euler(0, yaw, 0));
            return anchor;
        }

        private static Transform Child(Transform parent, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            return root.transform;
        }

        private static Transform ExistingRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name)
                    return root.transform;
            return null;
        }

        private static Transform SceneRoot(Scene scene, string name)
        {
            Transform existing = ExistingRoot(scene, name);
            if (existing != null)
                return existing;
            var root = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(root, "Crear capas de Golf");
            return root.transform;
        }

        private static Transform ReplaceGenerated(Transform parent)
        {
            Transform existing = parent.Find(Generated);
            if (existing != null)
                Undo.DestroyObjectImmediate(existing.gameObject);
            Transform generated = Child(parent, Generated);
            Undo.RegisterCreatedObjectUndo(generated.gameObject, "Actualizar geometría generada");
            return generated;
        }

        private static GolfRules FindRules(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                GolfRules rules = root.GetComponentInChildren<GolfRules>(true);
                if (rules != null)
                    return rules;
            }
            return null;
        }
    }
}
