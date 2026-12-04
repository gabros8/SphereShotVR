using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace SphereShotVR
{
    internal static class SpatialUiInput
    {
        internal static void EnsureEventSystem()
        {
            var systems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude);
            if (systems.Length > 1)
            {
                Debug.LogError("La interfaz espacial necesita un único EventSystem activo.");
                return;
            }

            var system = systems.Length == 1 ? systems[0] : new GameObject("EventSystem").AddComponent<EventSystem>();
            var xr = system.GetComponent<XRUIInputModule>();
            foreach (var module in system.GetComponents<BaseInputModule>())
                if (module != xr)
                    module.enabled = false;

            if (xr == null)
                xr = system.gameObject.AddComponent<XRUIInputModule>();
            xr.enabled = true;
            xr.enableXRInput = true;
#if UNITY_EDITOR
            xr.enableMouseInput = true;
            // XRI point-and-click can disable the module's mouse path while it emulates a controller ray.
            var simulator = UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator.instance;
            if (simulator != null)
                simulator.usePointAndClick = false;
#else
            xr.enableMouseInput = false;
#endif
        }
    }
}
