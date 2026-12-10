using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;
using XR = UnityEngine.XR;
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
        private float pullbackSensitivity = 1f;
        private IUIInteractor[] uiInteractors = Array.Empty<IUIInteractor>();
        private XRInputButtonReader uiTrigger;

        public event Action<ShotCommand> ShotRequested;
        internal event Action AimRecenterRequested;
        public bool IsGesturing => gesturing;
        public bool HasTrackedInput { get; private set; }
        public float AimYaw { get; private set; }
        public float AimPower { get; private set; }
        public Vector3 AimDirection => gesturing ? ShotGestureInterpreter.DirectionAtYaw(forward, AimYaw) : ReadAimHeading();

        internal void ConfigureRig(Transform origin, Transform controller, float sensitivity)
        {
            viewRoot = origin;
            rightController = controller;
            pullbackSensitivity = Mathf.Max(0.1f, sensitivity);
            BindControllerUi();
        }

        private void Awake()
        {
            turns = GetComponent<TurnCoordinator>();
            if (rightController != null)
                BindControllerUi();
        }

        private void BindControllerUi()
        {
            uiInteractors = rightController.GetComponentsInChildren<IUIInteractor>(true);
            uiTrigger = null;
            foreach (IUIInteractor interactor in uiInteractors)
            {
                uiTrigger = interactor switch
                {
                    NearFarInteractor { enableUIInteraction: true } nearFar => nearFar.uiPressInput,
                    XRRayInteractor { enableUIInteraction: true } ray => ray.uiPressInput,
                    _ => null
                };
                if (uiTrigger != null)
                    break;
            }
        }

        private bool IsPointingAtButton()
        {
            foreach (var interactor in uiInteractors)
            {
                if (interactor is not Behaviour behaviour || !behaviour.isActiveAndEnabled ||
                    !interactor.TryGetUIModel(out var model) || !model.currentRaycast.isValid)
                    continue;

                GameObject hit = model.currentRaycast.gameObject;
                Button button = hit != null ? hit.GetComponentInParent<Button>() : null;
                if (button != null && button.isActiveAndEnabled && button.IsInteractable() &&
                    button.GetComponentInParent<SpatialPanel>() != null)
                    return true;
            }
            return false;
        }

        private static bool IsTracked(InputAction action, XR.XRNode node)
        {
            if (action.IsPressed())
                return true;

            XR.InputDevice device = XR.InputDevices.GetDeviceAtXRNode(node);
            if (device.TryGetFeatureValue(XR.CommonUsages.isTracked, out bool tracked))
                return tracked;

            const XR.InputTrackingState pose = XR.InputTrackingState.Position | XR.InputTrackingState.Rotation;
            return device.TryGetFeatureValue(XR.CommonUsages.trackingState, out XR.InputTrackingState state) &&
                (state & pose) == pose;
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
            if (rightController == null || viewRoot == null)
                return;

            bool pressed = uiTrigger?.ReadIsPerformed() ?? trigger.IsPressed();
            bool tracked = IsTracked(headTracked, XR.XRNode.Head) && IsTracked(handTracked, XR.XRNode.RightHand);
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
            bool buttonTarget = justPressed && IsPointingAtButton();

#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            if (justPressed)
                Debug.Log($"[SphereShot XR] Gatillo: fase={turns.State}, puedeApuntar={turns.CanAim}, " +
                    $"seguimiento={tracked}, foco={Application.isFocused}, botonUI={buttonTarget}, lectorUI={uiTrigger != null}.", this);
#endif

            if (!Application.isFocused || !tracked || poseResetRequested)
            {
                ClearGesture();
                if (poseResetRequested && Application.isFocused && turns.CanAim)
                    AimRecenterRequested?.Invoke();
                return;
            }

            if (primary.WasPressedThisFrame())
                turns.SkipPlanning();

            if (!turns.CanAim || turns.BlocksUiShot || !controllerSelected || secondary.WasPressedThisFrame() || buttonTarget)
            {
                ClearGesture();
                return;
            }

            // The rig can move to compensate head translation during aiming.
            controllerPosition -= viewRoot.position;
            if (justPressed)
            {
                startPosition = controllerPosition;
                forward = ReadAimHeading();
                startControllerForward = controllerForward;
                gesturing = true;
                AimRecenterRequested?.Invoke();
            }

            if (!gesturing)
                return;

            Vector3 displacement = controllerPosition - startPosition;
            float pullback = -Vector3.Dot(displacement, forward) * pullbackSensitivity;
            if (ShotGestureInterpreter.TryGetYaw(startControllerForward, controllerForward, out float yaw))
                AimYaw = yaw;
            AimPower = ShotGestureInterpreter.CalculatePower(pullback);

            if (justReleased)
            {
                bool hasShot = ShotGestureInterpreter.TryCreateShot(forward, AimYaw, pullback, out ShotCommand command);
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
                Debug.Log($"[SphereShot XR] Soltó gatillo: recorrido={pullback:F2} m, potencia={AimPower:P0}, tiro={hasShot}.", this);
#endif
                if (hasShot)
                    ShotRequested?.Invoke(command);
                ClearGesture();
            }
        }

        private Vector3 ReadAimHeading()
        {
            Transform head = turns.Views != null ? turns.Views.Head : viewRoot;
            Vector3 heading = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (heading.sqrMagnitude < 0.0001f)
                heading = Vector3.Cross(head.right, Vector3.up);

            return heading.sqrMagnitude >= 0.0001f ? heading.normalized : viewRoot.forward;
        }

        private void ClearGesture()
        {
            gesturing = false;
            AimYaw = AimPower = 0f;
        }
    }
}
