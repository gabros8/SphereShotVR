#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace SphereShotVR
{
    [DefaultExecutionOrder(XRInteractionUpdateOrder.k_InteractionSimulator + 1)]
    internal sealed class XRSimulatedControllerPlacement : MonoBehaviour
    {
        private XRSimulatedController left;
        private XRSimulatedController right;
        private Vector3 leftOffset;
        private Vector3 rightOffset;
        private Quaternion previousHeading = Quaternion.identity;

        private void Update()
        {
            var simulator = XRInteractionSimulator.instance;
            if (simulator == null || !simulator.isActiveAndEnabled)
                return;

            var head = InputSystem.GetDevice<XRSimulatedHMD>();
            var activeLeft = InputSystem.GetDevice<XRSimulatedController>(CommonUsages.LeftHand);
            var activeRight = InputSystem.GetDevice<XRSimulatedController>(CommonUsages.RightHand);
            if (head == null || activeLeft == null || activeRight == null || !head.isTracked.isPressed ||
                !activeLeft.isTracked.isPressed || !activeRight.isTracked.isPressed)
            {
                left = right = null;
                return;
            }

            Quaternion headRotation = head.deviceRotation.ReadValue();
            Vector3 flat = Vector3.ProjectOnPlane(headRotation * Vector3.forward, Vector3.up);
            if (flat.sqrMagnitude < 0.0001f)
                flat = Vector3.Cross(headRotation * Vector3.right, Vector3.up);
            Quaternion heading = Quaternion.LookRotation(flat, Vector3.up);

            // Preserve displacement relative to the simulator's freshly published raw pose.
            if (left != activeLeft || right != activeRight || simulator.resetInput.ReadWasPerformedThisFrame())
            {
                left = activeLeft;
                right = activeRight;
                Vector3 eyes = head.devicePosition.ReadValue();
                leftOffset = eyes + heading * new Vector3(-0.16f, -0.13f, 0.17f) - left.devicePosition.ReadValue();
                rightOffset = eyes + heading * new Vector3(0.16f, -0.13f, 0.17f) - right.devicePosition.ReadValue();
            }
            else if (simulator.currentState.manipulatingFPS)
            {
                Quaternion delta = heading * Quaternion.Inverse(previousHeading);
                leftOffset = delta * leftOffset;
                rightOffset = delta * rightOffset;
            }

            previousHeading = heading;
            InputState.Change(left.devicePosition, left.devicePosition.ReadValue() + leftOffset);
            InputState.Change(right.devicePosition, right.devicePosition.ReadValue() + rightOffset);
        }
    }
}
#endif
