using System.Collections;
using UnityEngine;

namespace SphereShotVR
{
    public sealed class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameObject xrRig = null;
        [SerializeField, Min(0f)] private float menuHeight = 1.36f;

        private SpatialPanel panel;

        private IEnumerator Start()
        {
            var desktop = Camera.main;
            Camera camera = desktop;
            if (xrRig != null && desktop != null)
            {
                desktop.gameObject.SetActive(false);
                var rig = Instantiate(xrRig);
                camera = rig.GetComponentInChildren<Camera>();
                XRViewCoordinator.DisableRigLocomotion(rig.transform);
                if (camera == null)
                {
                    rig.SetActive(false);
                    Destroy(rig);
                    desktop.gameObject.SetActive(true);
                    camera = desktop;
                }
            }

            if (camera == null)
            {
                Debug.LogError("MainMenu necesita una cámara activa.", this);
                yield break;
            }

            SpatialUiInput.EnsureEventSystem();
#if UNITY_EDITOR
            GameSceneNavigation.SetSimulatorActive(camera != desktop);
#endif
            yield return null;
            panel = SpatialPanel.Mount(camera, "Neutral");
            if (camera != desktop)
                panel.SetFixedPlacement(transform, menuHeight);

            ShowMenu();
        }

        private void ShowMenu()
        {
#if UNITY_EDITOR
            panel.Show("SPHERESHOT VR", "Dos juegos. Una perspectiva diferente.", SpatialPanelLayout.Menu,
                ("Billar", () => Open(GameSceneNavigation.Billiards), "ball"),
                ("Mini Golf", () => Open(GameSceneNavigation.GolfDestination), "golf"), ("Ajustes", Settings, "settings"),
                (InputLabel(), ToggleInput, "settings"), ("Salir", Quit, "back"));
#else
            panel.Show("SPHERESHOT VR", "Dos juegos. Una perspectiva diferente.", SpatialPanelLayout.Menu,
                ("Billar", () => Open(GameSceneNavigation.Billiards), "ball"),
                ("Mini Golf", () => Open(GameSceneNavigation.GolfDestination), "golf"), ("Ajustes", Settings, "settings"),
                ("Salir", Quit, "back"));
#endif
        }

        private void Settings() => SpatialUiSettings.Show(panel, null, ShowMenu);

        private void Open(string path)
        {
            if (!GameSceneNavigation.TryOpen(path))
                panel.SetDetails("La escena todavía no está disponible.");
        }

#if UNITY_EDITOR
        private static string InputLabel() => GameSceneNavigation.PreferXr ? "Entrada: XR simulado" : "Entrada: ratón";

        private void ToggleInput()
        {
            GameSceneNavigation.PreferXr = !GameSceneNavigation.PreferXr;
            panel.SetButtonLabel(3, InputLabel());
        }
#endif

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }
    }
}
