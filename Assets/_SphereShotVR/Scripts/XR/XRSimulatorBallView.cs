#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using SimulatorSpace = UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.Space;

namespace SphereShotVR
{
    [DefaultExecutionOrder(XRInteractionUpdateOrder.k_InteractionSimulator - 1)]
    internal sealed class XRSimulatorBallView : MonoBehaviour
    {
        private XRViewCoordinator views;
        private XRInteractionSimulator simulator;
        private float originalMultiplier;
        private SimulatorSpace originalSpace;
        private bool originalPointAndClick;
        private XRInputButtonReader.InputSourceMode originalRightToggleMode;

        private void Awake() => views = GetComponent<XRViewCoordinator>();

        private void Update()
        {
            var activeSimulator = XRInteractionSimulator.instance;
            if (!views.BallViewActive || activeSimulator == null || activeSimulator != simulator)
                RestoreSimulator();
            if (!views.BallViewActive || activeSimulator == null)
                return;

            if (simulator == null)
            {
                simulator = activeSimulator;
                originalMultiplier = simulator.bodyTranslateMultiplier;
                originalSpace = simulator.translateSpace;
                originalPointAndClick = simulator.usePointAndClick;
                originalRightToggleMode = simulator.toggleManipulateRightInput.inputSourceMode;
                // Keyboard translation should move the selected controller, independently of its pointing ray.
                simulator.translateSpace = SimulatorSpace.Parent;
                simulator.usePointAndClick = false;
            }

            bool controllerOnly = IsRightControllerSelected(simulator);
            // In XRI the bracket also switches the selected controller to hand simulation.
            simulator.toggleManipulateRightInput.inputSourceMode = controllerOnly
                ? XRInputButtonReader.InputSourceMode.Unused : originalRightToggleMode;
            bool switchingTarget = simulator.toggleManipulateHeadInput.ReadWasPerformedThisFrame() ||
                simulator.cycleDevicesInput.ReadWasPerformedThisFrame() ||
                simulator.toggleManipulateLeftInput.ReadWasPerformedThisFrame() ||
                simulator.toggleManipulateLeftInput.ReadWasCompletedThisFrame() ||
                simulator.toggleManipulateRightInput.ReadWasPerformedThisFrame() ||
                simulator.toggleManipulateRightInput.ReadWasCompletedThisFrame();
            simulator.bodyTranslateMultiplier = controllerOnly && !switchingTarget ? originalMultiplier : 0f;
        }

        internal static bool IsRightControllerSelected(XRInteractionSimulator simulator)
        {
            var state = simulator.currentState;
            return state.manipulatingRightController && !state.manipulatingFPS && !state.manipulatingLeftDevice;
        }

        private void OnDisable() => RestoreSimulator();

        private void RestoreSimulator()
        {
            if (simulator != null)
            {
                simulator.bodyTranslateMultiplier = originalMultiplier;
                simulator.translateSpace = originalSpace;
                simulator.usePointAndClick = originalPointAndClick;
                simulator.toggleManipulateRightInput.inputSourceMode = originalRightToggleMode;
            }
            simulator = null;
        }
    }
}
#endif
