using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Repair = SphereShotVR.Editor.StaticLightingMeshes.Repair;

namespace SphereShotVR.Editor
{
    internal sealed class StaticLightingPlan
    {
        internal const string UndoName = "Configurar iluminación estática";
        private const string SceneFolder = "Assets/_SphereShotVR/Scenes/";
        private const StaticEditorFlags Gi = StaticEditorFlags.ContributeGI;
        private const string CupMarkerMessage = "Ocultar la marca plana que el hoyo ya reemplaza en Play Mode.";

        internal sealed class Entry
        {
            internal GameObject Target;
            internal MeshRenderer Renderer;
            internal MeshFilter Filter;
            internal Mesh SourceMesh;
            internal Repair MeshRepair;
            internal GolfRules CupRules;
            internal MeshRenderer CupMarker;
            internal string CupKey;
            internal Material Turf, Lip;
            internal bool SetGi, SetLightmaps, PrepareCup, HideMarker;
            internal string Exclusion;
            internal string Path;
            internal bool Changed => Exclusion == null &&
                (SetGi || SetLightmaps || MeshRepair != Repair.None || PrepareCup || HideMarker);
            internal bool Excluded => Exclusion != null;
            internal string Description => Exclusion ?? (Changed ? string.Join(" · ", Actions()) :
                "Ya configurado.");
            internal bool HasExcludedGi => Excluded && (GameObjectUtility.GetStaticEditorFlags(Target) & Gi) != 0;

            private IEnumerable<string> Actions()
            {
                if (SetGi) yield return "Contribute GI";
                if (SetLightmaps) yield return "Recibir lightmaps";
                if ((MeshRepair & Repair.Normals) != 0) yield return "Normales";
                if ((MeshRepair & Repair.Uv0) != 0) yield return "UV0";
                if ((MeshRepair & Repair.LightmapUv) != 0) yield return "UV2";
                if ((MeshRepair & Repair.Persistence) != 0) yield return "Guardar malla";
                if (PrepareCup) yield return "Hoyo persistente con UV0/UV2 y materiales del hoyo";
                if (HideMarker) yield return CupMarkerMessage;
            }

            internal bool Matches(Entry other) =>
                Target == other.Target && Renderer == other.Renderer && Filter == other.Filter &&
                SourceMesh == other.SourceMesh && MeshRepair == other.MeshRepair && CupRules == other.CupRules &&
                CupMarker == other.CupMarker && CupKey == other.CupKey && Turf == other.Turf && Lip == other.Lip &&
                SetGi == other.SetGi && SetLightmaps == other.SetLightmaps && PrepareCup == other.PrepareCup &&
                HideMarker == other.HideMarker && Exclusion == other.Exclusion && Path == other.Path;
        }

        internal readonly Scene Scene;
        internal readonly List<Entry> Entries = new();
        internal readonly List<string> Warnings = new();
        internal int ChangeCount => Entries.Count(entry => entry.Changed);
        internal int ExcludedCount => Entries.Count(entry => entry.Excluded);

        private StaticLightingPlan(Scene scene) => Scene = scene;

        internal static bool Supports(Scene scene) => scene.isLoaded &&
            scene.path.StartsWith(SceneFolder, StringComparison.Ordinal) &&
            (scene.name.StartsWith("Billiards_", StringComparison.Ordinal) ||
                scene.name.StartsWith("Golf_", StringComparison.Ordinal)) &&
            !EditorSceneManager.IsPreviewScene(scene);

        internal static StaticLightingPlan Analyze(Scene scene, IReadOnlyList<GameObject> exclusions)
        {
            var plan = new StaticLightingPlan(scene);
            GameObject[] roots = scene.GetRootGameObjects();
            var transforms = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var rows = new Dictionary<GameObject, Entry>(transforms.Length);
            foreach (Transform transform in transforms)
            {
                var entry = new Entry
                {
                    Target = transform.gameObject,
                    Renderer = transform.GetComponent<MeshRenderer>(),
                    Path = HierarchyPath(transform)
                };
                rows.Add(entry.Target, entry);
                plan.Entries.Add(entry);
            }

            GolfRules rules = transforms.Select(transform => transform.GetComponent<GolfRules>())
                .FirstOrDefault(component => component != null);
            MeshFilter cupFilter = null;
            MeshRenderer marker = null;
            string cupKey = null;
            bool cupResolved = rules != null &&
                rules.TryPrepareBakedCup(false, out cupFilter, out marker, out cupKey, out _);
            if (rules != null && !cupResolved)
                plan.Warnings.Add("El hoyo aún se prepara en Play Mode. Revisa las referencias y el espacio de la meta antes de hornear su plataforma.");

            bool legacyBilliards = scene.name.StartsWith("Billiards_", StringComparison.Ordinal) &&
                transforms.Select(transform => transform.GetComponent<BilliardsRules>())
                    .Any(component => component != null && new SerializedObject(component)
                        .FindProperty("authoredPhysicsRoot").objectReferenceValue == null);

            foreach (Entry entry in plan.Entries)
            {
                if (cupFilter != null && entry.Target == cupFilter.gameObject)
                {
                    if (cupResolved)
                        AnalyzeCup(entry, rules, cupFilter, marker, cupKey, exclusions);
                    else
                        entry.Exclusion = "La meseta del hoyo se reemplaza en Play Mode.";
                }
                else if (marker != null && marker.gameObject == entry.Target)
                {
                    entry.Exclusion = "Marca auxiliar de la meta que se oculta en Play Mode.";
                }
                else
                {
                    AnalyzeRenderer(entry, exclusions, legacyBilliards, plan);
                }
            }

            if (cupResolved && cupFilter != null && rows.TryGetValue(cupFilter.gameObject, out Entry cup) &&
                !cup.Excluded && marker != null && marker.enabled && rows.TryGetValue(marker.gameObject, out Entry markerEntry))
            {
                markerEntry.Exclusion = null;
                markerEntry.HideMarker = true;
            }
            return plan;
        }

        private static void AnalyzeRenderer(Entry entry, IReadOnlyList<GameObject> exclusions, bool legacyBilliards,
            StaticLightingPlan plan)
        {
            entry.Exclusion = BaseExclusion(entry, exclusions, legacyBilliards);
            if (entry.Excluded)
                return;

            entry.Filter = entry.Target.GetComponent<MeshFilter>();
            entry.SourceMesh = entry.Filter != null ? entry.Filter.sharedMesh : null;
            if (entry.SourceMesh == null)
            {
                entry.Exclusion = "MeshFilter sin malla.";
                return;
            }

            if (!plan.meshInspections.TryGetValue(entry.SourceMesh, out var inspection))
            {
                string problem = StaticLightingMeshes.Inspect(entry.SourceMesh, out Repair repair);
                inspection = (problem, repair);
                plan.meshInspections.Add(entry.SourceMesh, inspection);
            }

            entry.Exclusion = inspection.Problem;
            if (entry.Excluded)
                return;
            if ((inspection.Repair & Repair.Uv0) != 0 &&
                entry.Renderer.sharedMaterials.Any(UsesTexture))
            {
                entry.Exclusion = "UV0 original incompatible en material con texturas. Revisar el UV en Blender.";
                return;
            }

            entry.MeshRepair = inspection.Repair;
            AddLightingActions(entry);
        }

        private readonly Dictionary<Mesh, (string Problem, Repair Repair)> meshInspections = new();

        private static void AnalyzeCup(Entry entry, GolfRules rules, MeshFilter filter, MeshRenderer marker,
            string key, IReadOnlyList<GameObject> exclusions)
        {
            entry.Exclusion = BaseExclusion(entry, exclusions, false);
            if (entry.Excluded)
                return;
            if (marker != null && IsManuallyExcluded(marker.transform, exclusions))
            {
                entry.Exclusion = "La marca de la meta está excluida manualmente.";
                return;
            }

            entry.CupRules = rules;
            entry.Filter = filter;
            entry.SourceMesh = filter.sharedMesh;
            entry.CupKey = key;
            entry.CupMarker = marker;
            Material[] materials = entry.Renderer.sharedMaterials;
            entry.Turf = materials[0];
            entry.Lip = marker != null ? marker.sharedMaterial : entry.Turf;
            bool generatedCup = GolfRules.IsBakedCupVisual(filter.sharedMesh);
            bool hasBakedMesh = GolfRules.IsBakedCupVisual(filter.sharedMesh, key);
            if (!generatedCup && !IsOriginalCupPlaceholder(filter.sharedMesh))
            {
                entry.Exclusion = "La meseta ya tiene una malla de autoría. Revisa cómo integrar el hoyo sin reemplazarla.";
                return;
            }
            if ((materials.Length != 1 && !(materials.Length == 3 && generatedCup)) ||
                MaterialProblem(entry.Lip) != null || !entry.Turf.HasProperty("_BaseColor") ||
                UsesTexture(entry.Turf) || UsesTexture(entry.Lip))
            {
                entry.Exclusion = "El hoyo requiere revisar los materiales actuales para conservar su aspecto.";
                return;
            }
            entry.PrepareCup = !hasBakedMesh || materials.Length != 3 ||
                materials[1] != entry.Lip || !materials[2].HasProperty("_BaseColor") ||
                materials[2].GetColor("_BaseColor") != GolfRules.BakedCupInteriorColor ||
                StaticLightingMeshes.Inspect(filter.sharedMesh, out Repair repair) != null || repair != Repair.None;
            AddLightingActions(entry);
        }

        private static bool IsOriginalCupPlaceholder(Mesh mesh)
        {
            if (mesh == null || mesh.name != "Cube" || mesh.vertexCount != 24)
                return false;
            string path = AssetDatabase.GetAssetPath(mesh);
            return path == "Library/unity default resources" || path == "Resources/unity_builtin_extra" ||
                (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long id) &&
                    guid == "0000000000000000e000000000000000" && id == 10202);
        }

        private static void AddLightingActions(Entry entry)
        {
            entry.SetGi = (GameObjectUtility.GetStaticEditorFlags(entry.Target) & Gi) == 0;
            entry.SetLightmaps = entry.Renderer.receiveGI != ReceiveGI.Lightmaps;
        }

        private static string BaseExclusion(Entry entry, IReadOnlyList<GameObject> exclusions, bool legacyBilliards)
        {
            GameObject obj = entry.Target;
            if (IsManuallyExcluded(obj.transform, exclusions))
                return "Exclusión manual.";

            for (Transform parent = obj.transform; parent != null; parent = parent.parent)
            {
                if (parent.TryGetComponent<Rigidbody>(out _) || parent.TryGetComponent<ArticulationBody>(out _))
                    return "Bola o jerarquía con cuerpo físico.";
                if (parent.TryGetComponent<Animator>(out _) || parent.TryGetComponent<Animation>(out _))
                    return "Jerarquía animada.";
                if (parent is RectTransform || parent.TryGetComponent<Canvas>(out _) ||
                    parent.TryGetComponent<Camera>(out _) || parent.TryGetComponent<ParticleSystem>(out _))
                    return "UI, cámara o efectos.";
                if (parent.name is "Bolas" or "Vistas" or "ViewAnchors" or "Logic" or "XR Origin")
                    return $"Rama de gameplay o XR ({parent.name}).";
                if (legacyBilliards && parent.parent != null && parent.parent.name == "Mesa" &&
                    parent.name is "PhysicsRoot" or "Paño" or "Bandas" or "Troneras")
                    return "La mesa del prototipo calibra su geometría física en Play Mode.";
                foreach (MonoBehaviour behaviour in parent.GetComponents<MonoBehaviour>())
                    return behaviour != null
                        ? $"Componente con comportamiento ({behaviour.GetType().Name})."
                        : "Hay un script faltante en la jerarquía.";
            }

            if (!obj.activeInHierarchy)
                return "Objeto o jerarquía inactiva.";
            if (entry.Renderer == null)
                return "Sin MeshRenderer. Incluye contenedores, luces, colliders y triggers.";
            if (!entry.Renderer.enabled)
                return "MeshRenderer desactivado.";
            if (entry.Renderer.scaleInLightmap <= 0f)
                return "Scale In Lightmap está a cero.";
            if (entry.Renderer.additionalVertexStreams != null)
                return "Tiene un flujo adicional de vértices que requiere revisión.";

            Material[] materials = entry.Renderer.sharedMaterials;
            if (materials.Length == 0)
                return "Sin materiales.";
            foreach (Material material in materials)
            {
                string problem = MaterialProblem(material);
                if (problem != null)
                    return problem;
            }
            return null;
        }

        private static string MaterialProblem(Material material)
        {
            if (material == null || material.shader == null)
                return "Falta un material o shader.";
            if (material.shader.name.IndexOf("Unlit", StringComparison.OrdinalIgnoreCase) >= 0)
                return $"Material Unlit ({material.name}).";
            if (material.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent)
                return $"Material transparente ({material.name}).";
            if (material.FindPass("META") < 0 && material.FindPass("Meta") < 0)
                return $"Shader sin pase Meta accesible ({material.name}).";
            return null;
        }

        private static bool UsesTexture(Material material) =>
            material.GetTexturePropertyNames().Any(property => material.GetTexture(property) != null);

        private static bool IsManuallyExcluded(Transform transform, IReadOnlyList<GameObject> exclusions) =>
            exclusions.Any(exclusion => exclusion != null &&
                (exclusion.transform == transform || transform.IsChildOf(exclusion.transform)));

        private static string HierarchyPath(Transform transform) =>
            transform.parent == null ? transform.name : $"{HierarchyPath(transform.parent)}/{transform.name}";

        internal bool Matches(StaticLightingPlan other) =>
            Scene == other.Scene && Warnings.SequenceEqual(other.Warnings) &&
            Entries.Count == other.Entries.Count && Entries.Zip(other.Entries, (a, b) => a.Matches(b)).All(match => match);

        internal int Apply(List<string> errors)
        {
            var changed = new HashSet<GameObject>();
            foreach (Entry entry in Entries.Where(item => !item.Excluded && !item.HideMarker &&
                (item.Changed || (item.CupMarker != null && item.CupMarker.enabled))))
            {
                Mesh newMesh = null;
                Material interior = null;
                try
                {
                    if (entry.PrepareCup)
                    {
                        newMesh = StaticLightingMeshes.BakeCup(entry.CupRules, entry.Filter, entry.CupKey);
                        interior = StaticLightingMeshes.CupInterior(entry.Turf);
                    }
                    else if (entry.MeshRepair != Repair.None)
                    {
                        newMesh = StaticLightingMeshes.RepairVisual(entry.SourceMesh, entry.MeshRepair, entry.Filter);
                    }
                }
                catch (Exception exception)
                {
                    errors.Add($"{Scene.name} / {entry.Path} — {exception.Message}");
                    continue;
                }

                if (newMesh != null)
                {
                    Undo.RecordObject(entry.Filter, UndoName);
                    entry.Filter.sharedMesh = newMesh;
                    RecordOverride(entry.Filter);
                }
                if (entry.PrepareCup)
                {
                    Undo.RecordObject(entry.Renderer, UndoName);
                    entry.Renderer.sharedMaterials = new[] { entry.Turf, entry.Lip, interior };
                    RecordOverride(entry.Renderer);
                }
                if (entry.CupMarker != null && entry.CupMarker.enabled)
                {
                    Undo.RecordObject(entry.CupMarker, UndoName);
                    entry.CupMarker.enabled = false;
                    RecordOverride(entry.CupMarker);
                    changed.Add(entry.CupMarker.gameObject);
                }
                if (entry.SetGi)
                {
                    Undo.RecordObject(entry.Target, UndoName);
                    GameObjectUtility.SetStaticEditorFlags(entry.Target,
                        GameObjectUtility.GetStaticEditorFlags(entry.Target) | Gi);
                    RecordOverride(entry.Target);
                }
                if (entry.SetLightmaps)
                {
                    Undo.RecordObject(entry.Renderer, UndoName);
                    entry.Renderer.receiveGI = ReceiveGI.Lightmaps;
                    RecordOverride(entry.Renderer);
                }
                if (entry.Changed)
                    changed.Add(entry.Target);
            }

            if (changed.Count != 0)
                EditorSceneManager.MarkSceneDirty(Scene);
            return changed.Count;
        }

        private static void RecordOverride(Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
