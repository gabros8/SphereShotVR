using UnityEngine;
using UnityEngine.SceneManagement;

namespace SphereShotVR
{
    public static class GameSceneNavigation
    {
        private const string SceneFolder = "Assets/_SphereShotVR/Scenes/";
        public const string Menu = SceneFolder + "MainMenu.unity";
        public const string Billiards = SceneFolder + "Billiards_Editable.unity";
        public const string BilliardsPrototype = SceneFolder + "Billiards_01.unity";
        public const string Golf = SceneFolder + "Golf_01.unity";
        public const string AdvancedGolf = SceneFolder + "Golf_Advanced.unity";

        internal static string GolfDestination
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(AdvancedGolf) != null ? AdvancedGolf : Golf;
#else
                return FindBuildIndex(AdvancedGolf) < 0 && FindBuildIndex(Golf) >= 0 ? Golf : AdvancedGolf;
#endif
            }
        }

#if UNITY_EDITOR
        internal static bool PreferXr { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPlayMode() => PreferXr = false;

        internal static void SetSimulatorActive(bool active)
        {
            var simulator = UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator.instance;
            if (simulator != null && simulator.gameObject.activeSelf != active)
                simulator.gameObject.SetActive(active);
        }
#else
        internal static bool PreferXr => true;
#endif

        internal static bool TryOpen(string path)
        {
            if (SceneManager.GetActiveScene().path == path)
                return false;

#if UNITY_EDITOR
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path) == null)
            {
                Debug.LogWarning($"No se encontró {path}. Genera la escena desde el menú SphereShot VR.");
                return false;
            }

            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            return true;
#else
            int index = FindBuildIndex(path);
            if (index < 0)
            {
                var scenePaths = new string[SceneManager.sceneCountInBuildSettings];
                for (int i = 0; i < scenePaths.Length; i++)
                    scenePaths[i] = SceneUtility.GetScenePathByBuildIndex(i);

                Debug.LogError($"[SphereShot VR] No se encontró '{path}' en la compilación. " +
                    $"Escenas incluidas ({scenePaths.Length}): {string.Join(", ", scenePaths)}");
                return false;
            }

            SceneManager.LoadScene(index, LoadSceneMode.Single);
            return true;
#endif
        }

#if !UNITY_EDITOR
        private static int FindBuildIndex(string path)
        {
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                if (string.Equals(SceneUtility.GetScenePathByBuildIndex(i), path, System.StringComparison.OrdinalIgnoreCase))
                    return i;

            return -1;
        }
#endif
    }
}
