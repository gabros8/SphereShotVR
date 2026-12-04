using UnityEditor;
using UnityEngine;

namespace SphereShotVR.Editor
{
    internal static class SpatialUiAssetBuilder
    {
        [MenuItem("SphereShot VR/UI/Crear prefab y temas provisionales")]
        private static void Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            const string root = "Assets/_SphereShotVR";
            const string resources = root + "/Resources";
            const string folder = resources + "/SphereShotUI";
            if (!AssetDatabase.IsValidFolder(resources))
                AssetDatabase.CreateFolder(root, "Resources");
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(resources, "SphereShotUI");

            string path = $"{folder}/Panel.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                var template = SpatialPanel.CreateTemplate().gameObject;
                try
                {
                    PrefabUtility.SaveAsPrefabAsset(template, path);
                }
                finally
                {
                    Object.DestroyImmediate(template);
                }
            }

            foreach (string theme in new[] { "Neutral", "Billiards", "Golf" })
            {
                string themePath = $"{folder}/{theme}.asset";
                if (AssetDatabase.LoadAssetAtPath<SpatialUiTheme>(themePath) == null)
                    AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SpatialUiTheme>(), themePath);
            }

            EditorUtility.FocusProjectWindow();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
    }
}
