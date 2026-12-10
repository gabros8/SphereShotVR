using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SphereShotVR.Editor
{
    internal sealed class StaticLightingWindow : EditorWindow
    {
        [SerializeField] private List<GameObject> exclusions = new();
        private readonly HashSet<string> unselectedScenes = new();
        private readonly List<string> errors = new();
        private List<StaticLightingPlan> preview;
        private Vector2 scroll;
        private bool showExcluded;
        private bool showReady;
        private string result;

        [MenuItem("Tools/SphereShot VR/Configurar iluminación estática")]
        private static void Open() =>
            GetWindow<StaticLightingWindow>("Iluminación estática").minSize = new Vector2(475, 400);

        private void OnGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null ||
                Lightmapping.isRunning)
            {
                preview = null;
                EditorGUILayout.HelpBox("Usa la ventana en Edit Mode, fuera de Prefab Mode y con el horneado detenido.",
                    MessageType.Info);
                return;
            }

            List<Scene> scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Where(StaticLightingPlan.Supports).ToList();
            EditorGUILayout.LabelField("Escenas abiertas", EditorStyles.boldLabel);
            if (scenes.Count == 0)
                EditorGUILayout.HelpBox("Abre una escena de Billar o Mini Golf desde Assets/_SphereShotVR/Scenes.",
                    MessageType.Info);

            EditorGUI.BeginChangeCheck();
            foreach (Scene scene in scenes)
            {
                if (EditorGUILayout.ToggleLeft(scene.name, !unselectedScenes.Contains(scene.path)))
                    unselectedScenes.Remove(scene.path);
                else
                    unselectedScenes.Add(scene.path);
            }
            DrawExclusions();
            if (EditorGUI.EndChangeCheck())
                preview = null;

            List<Scene> selected = scenes.Where(scene => !unselectedScenes.Contains(scene.path)).ToList();
            if (preview != null && !preview.Select(plan => plan.Scene).SequenceEqual(selected))
                preview = null;
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(selected.Count == 0))
                    if (GUILayout.Button("Analizar sin aplicar"))
                    {
                        preview = Analyze(selected);
                        result = null;
                        errors.Clear();
                    }
                using (new EditorGUI.DisabledScope(preview == null || preview.All(plan => plan.ChangeCount == 0)))
                    if (GUILayout.Button("Aplicar cambios revisados"))
                        Apply(selected);
            }

            if (result != null)
                EditorGUILayout.HelpBox(result, errors.Count == 0 ? MessageType.Info : MessageType.Warning);
            if (preview != null)
                DrawPreview();
        }

        private void DrawExclusions()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Exclusiones manuales (objeto y sus hijos)", EditorStyles.boldLabel);
            for (int i = 0; i < exclusions.Count; i++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var item = (GameObject)EditorGUILayout.ObjectField(exclusions[i], typeof(GameObject), true);
                    if (item == null || !EditorUtility.IsPersistent(item))
                        exclusions[i] = item;
                    if (!GUILayout.Button("Quitar", GUILayout.Width(58)))
                        continue;
                    exclusions.RemoveAt(i);
                    preview = null;
                    break;
                }
            }
            if (GUILayout.Button("Añadir exclusión"))
            {
                exclusions.Add(null);
                preview = null;
            }
        }

        private void DrawPreview()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                showExcluded = EditorGUILayout.ToggleLeft("Ver excluidos", showExcluded);
                showReady = EditorGUILayout.ToggleLeft("Ver ya configurados", showReady);
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (string error in errors)
                EditorGUILayout.HelpBox(error, MessageType.Warning);
            foreach (StaticLightingPlan plan in preview)
            {
                int ready = plan.Entries.Count - plan.ChangeCount - plan.ExcludedCount;
                EditorGUILayout.LabelField(plan.Scene.name, EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"{plan.ChangeCount} por cambiar · {plan.ExcludedCount} excluidos · {ready} listos");
                foreach (string warning in plan.Warnings)
                    EditorGUILayout.HelpBox(warning, MessageType.Warning);
                foreach (StaticLightingPlan.Entry entry in plan.Entries)
                {
                    if (!entry.Changed && !(entry.Excluded ? showExcluded || entry.HasExcludedGi : showReady))
                        continue;
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        if (GUILayout.Button(new GUIContent(entry.Path, "Localizar en la jerarquía"), EditorStyles.label))
                            EditorGUIUtility.PingObject(entry.Target);
                        string description = entry.Description;
                        if (entry.HasExcludedGi)
                            description += " Ya tiene Contribute GI. Revisa ese flag en el Inspector.";
                        EditorGUILayout.LabelField(description, EditorStyles.wordWrappedLabel);
                    }
                }
                EditorGUILayout.Space();
            }
            EditorGUILayout.EndScrollView();
        }

        private List<StaticLightingPlan> Analyze(IEnumerable<Scene> scenes) =>
            scenes.Select(scene => StaticLightingPlan.Analyze(scene, exclusions)).ToList();

        private void Apply(List<Scene> scenes)
        {
            List<StaticLightingPlan> current = Analyze(scenes);
            if (preview.Count != current.Count ||
                !preview.Zip(current, (before, after) => before.Matches(after)).All(match => match))
            {
                preview = current;
                result = "La escena cambió desde el último análisis. Revisa el nuevo resumen antes de aplicar.";
                return;
            }

            errors.Clear();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(StaticLightingPlan.UndoName);
            var counts = new List<string>();
            try
            {
                foreach (StaticLightingPlan plan in current)
                {
                    int count = plan.Apply(errors);
                    counts.Add($"{plan.Scene.name} — {count} objeto(s) actualizado(s), {plan.ExcludedCount} excluido(s)");
                }
            }
            finally
            {
                Undo.CollapseUndoOperations(group);
            }

            result = string.Join("\n", counts) + (errors.Count == 0
                ? "\nRevisa la escena y guárdala antes de generar iluminación."
                : "\nHay mallas pendientes. Revisa los errores del informe.");
            preview = Analyze(scenes);
        }
    }
}
