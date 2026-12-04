using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.UI;
#if UNITY_EDITOR
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#endif

namespace SphereShotVR
{
    [RequireComponent(typeof(TurnCoordinator))]
    public sealed class XRShotInput : MonoBehaviour, IShotInputSource
    {
        [SerializeField] private Transform rightController = null;
        [SerializeField] private Transform viewRoot = null;
        [SerializeField] private InputAction trigger = new InputAction("Trigger", InputActionType.Button, "<XRController>{RightHand}/{TriggerButton}");
        [SerializeField] private InputAction primary = new InputAction("Skip Planning", InputActionType.Button, "<XRController>{RightHand}/primaryButton");
        [SerializeField] private InputAction secondary = new InputAction("Cancel Gesture", InputActionType.Button, "<XRController>{RightHand}/secondaryButton");
        [SerializeField] private InputAction handTracked = new InputAction("Controller Tracked", InputActionType.Button, "<XRController>{RightHand}/isTracked");
        [SerializeField] private InputAction headTracked = new InputAction("Head Tracked", InputActionType.Button, "<XRHMD>/isTracked");

        private TurnCoordinator turns;
        private bool gesturing;
        private Vector3 startPosition;
        private Vector3 forward;
        private Vector3 startControllerForward;
        private bool triggerHeld;
        private IUIInteractor[] uiInteractors = Array.Empty<IUIInteractor>();

        public event Action<ShotCommand> ShotRequested;
        internal event Action AimRecenterRequested;
        public bool IsGesturing => gesturing;
        public bool HasTrackedInput { get; private set; }
        public float AimYaw { get; private set; }
        public float AimPower { get; private set; }
        public Vector3 AimDirection => ShotGestureInterpreter.DirectionAtYaw(forward, AimYaw);

        internal void ConfigureRig(Transform origin, Transform controller)
        {
            viewRoot = origin;
            rightController = controller;
            uiInteractors = controller.GetComponentsInChildren<IUIInteractor>(true);
        }

        private void Awake()
        {
            turns = GetComponent<TurnCoordinator>();
            if (rightController != null)
                uiInteractors = rightController.GetComponentsInChildren<IUIInteractor>(true);
        }

        private bool IsPointingAtUi()
        {
            foreach (var interactor in uiInteractors)
                if (interactor is Behaviour behaviour && behaviour.isActiveAndEnabled &&
                    interactor.TryGetUIModel(out var model) && model.currentRaycast.isValid &&
                    model.currentRaycast.gameObject.GetComponentInParent<SpatialPanel>() != null)
                    return true;
            return false;
        }

        private void OnEnable()
        {
            trigger.Enable();
            primary.Enable();
            secondary.Enable();
            handTracked.Enable();
            headTracked.Enable();
        }

        private void OnDisable()
        {
            ClearGesture();
            trigger.Disable();
            primary.Disable();
            secondary.Disable();
            handTracked.Disable();
            headTracked.Disable();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                ClearGesture();
        }

        private void LateUpdate()
        {
            bool pressed = trigger.IsPressed();
            bool tracked = headTracked.ReadValue<float>() > 0.5f && handTracked.ReadValue<float>() > 0.5f;
            bool controllerSelected = true;
            bool poseResetRequested = false;
            Vector3 controllerPosition = rightController.position;
            Vector3 controllerForward = rightController.forward;

#if UNITY_EDITOR
            var simulator = XRInteractionSimulator.instance;
            if (simulator != null && simulator.isActiveAndEnabled)
            {
                var hand = InputSystem.GetDevice<XRSimulatedController>(CommonUsages.RightHand);
                var head = InputSystem.GetDevice<XRSimulatedHMD>();
                tracked = hand != null && hand.isTracked.isPressed && head != null && head.isTracked.isPressed;
                controllerSelected = XRSimulatorBallView.IsRightControllerSelected(simulator) &&
                                     !simulator.currentState.leftDeviceHotkeyModifierPressed;
                // Read the simulator's trigger source and the pose it has just written to its device.
                pressed = simulator.triggerInput.ReadIsPerformed();
                poseResetRequested = simulator.resetInput.ReadWasPerformedThisFrame();
                if (tracked)
                {
                    Transform trackingSpace = rightController.parent;
                    controllerPosition = trackingSpace.TransformPoint(hand.devicePosition.ReadValue());
                    controllerForward = trackingSpace.TransformDirection(hand.deviceRotation.ReadValue() * Vector3.forward);
                }
            }
#endif

            HasTrackedInput = tracked;
            bool justPressed = pressed && !triggerHeld;
            bool justReleased = !pressed && triggerHeld;
            triggerHeld = pressed;

            if (!Application.isFocused || !tracked || poseResetRequested)
            {
                ClearGesture();
                if (poseResetRequested && Application.isFocused && turns.CanAim)
                    AimRecenterRequested?.Invoke();
                return;
            }

            if (primary.WasPressedThisFrame())
                turns.SkipPlanning();

            if (!turns.CanAim || turns.BlocksUiShot || !controllerSelected || secondary.WasPressedThisFrame() || IsPointingAtUi())
            {
                ClearGesture();
                return;
            }


            if (justPressed)
            {
                startPosition = controllerPosition;
                var head = turns.Views != null ? turns.Views.Head : viewRoot;
                var heading = Vector3.ProjectOnPlane(head.forward, Vector3.up);
                if (heading.sqrMagnitude < 0.0001f)
                    heading = Vector3.Cross(head.right, Vector3.up);
                forward = heading.sqrMagnitude >= 0.0001f ? heading.normalized : viewRoot.forward;
                startControllerForward = controllerForward;
                gesturing = true;
                AimRecenterRequested?.Invoke();
            }

            if (!gesturing)
                return;

            Vector3 displacement = controllerPosition - startPosition;
            float pullback = -Vector3.Dot(displacement, forward);
            if (ShotGestureInterpreter.TryGetYaw(startControllerForward, controllerForward, out float yaw))
                AimYaw = yaw;
            AimPower = ShotGestureInterpreter.CalculatePower(pullback);

            if (justReleased)
            {
                if (ShotGestureInterpreter.TryCreateShot(forward, AimYaw, pullback, out ShotCommand command))
                    ShotRequested?.Invoke(command);
                ClearGesture();
            }
        }

        private void ClearGesture()
        {
            gesturing = false;
            AimYaw = AimPower = 0f;
        }
    }
}
