using System.Collections;
using UnityEngine;

namespace SphereShotVR
{
    public enum SpectatorMode { StaticSpectator, BallFollow }

    public sealed class XRViewCoordinator : MonoBehaviour
    {
        [SerializeField] private Transform viewRoot = null;
        [SerializeField] private Camera viewCamera = null;
        [SerializeField] private Transform ball = null;
        [SerializeField] private Transform planningAnchor = null;
        [SerializeField] private Transform ballAimAnchor = null;
        [SerializeField] private Transform spectatorAnchor = null;
        [SerializeField] private CanvasGroup fade = null;
        [SerializeField] private GameObject courseXrRig = null;
        [SerializeField] private bool trackedHead = true;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.3f;
        [SerializeField] private SpectatorMode spectatorMode = SpectatorMode.StaticSpectator;
        [SerializeField] private bool usePlanningForSpectator = false;
        [SerializeField] private float eyeClearance = 0.02f;
        [SerializeField, Min(0f)] private float aimGuideDrop = 0.06f;
        [SerializeField, Min(0.1f)] private float xrPullbackSensitivity = 1f;

        private Coroutine transition;
        private bool following;
        private Vector3 followRootOffset;
        private SphereCollider ballCollider;
        private float? desktopAimYaw;
        private GolfAdvancedCourse advancedCourse;
        internal void UseAdvancedCourse(GolfAdvancedCourse course) => advancedCourse = course;
        internal void SetCourseAimHeading(float yaw) => ballAimAnchor.rotation = Quaternion.Euler(0f, yaw, 0f);

        private float AimYaw => desktopAimYaw ?? ballAimAnchor.eulerAngles.y;

        public SpectatorMode Mode => spectatorMode;
        public bool IsTransitioning => transition != null;
        public float FadeOpacity => fade.alpha;
        public bool BallViewActive { get; private set; }
        public Transform Head => viewCamera.transform;
        internal Camera ViewCamera => viewCamera;
        internal float AimGuideDrop => aimGuideDrop;
        internal void SetSpectatorMode(SpectatorMode mode) => spectatorMode = mode;
        public float BallRadius => ballCollider != null ? ballCollider.bounds.extents.y : 0.25f;
        private Vector3 BallEyePosition => ball.position + Vector3.up * (BallRadius + eyeClearance);

        private void Awake()
        {
            ballCollider = ball.GetComponent<SphereCollider>();
            if (trackedHead)
                ConfigureTrackedView();
        }

        internal bool TryUseCourseRig(TurnCoordinator turns, out XRShotInput input)
        {
            input = null;
            if (!GameSceneNavigation.PreferXr || courseXrRig == null)
                return false;

            GameObject desktopRoot = viewRoot.gameObject;
            desktopRoot.SetActive(false);
            GameObject rig = Instantiate(courseXrRig);
            var camera = rig.GetComponentInChildren<Camera>(true);
            var controller = rig.transform.Find("Camera Offset/Right Controller");
            if (camera == null || controller == null)
            {
                Destroy(rig);
                desktopRoot.SetActive(true);
                Debug.LogError("El prefab XR necesita Main Camera y Right Controller.", this);
                return false;
            }

            viewRoot = rig.transform;
            viewCamera = camera;
            fade.transform.SetParent(camera.transform, false);
            fade.transform.localPosition = Vector3.forward * (camera.nearClipPlane + 0.04f);
            fade.GetComponent<Canvas>().worldCamera = camera;
            trackedHead = true;
            ConfigureTrackedView();
            input = turns.gameObject.AddComponent<XRShotInput>();
            input.ConfigureRig(viewRoot, controller, xrPullbackSensitivity);
#if UNITY_EDITOR
            gameObject.AddComponent<XRSimulatedControllerPlacement>();
            turns.GetComponent<DesktopShotInput>()?.UseXrInput(input, camera);
#endif
            return true;
        }

        private void ConfigureTrackedView()
        {
            DisableRigLocomotion(viewRoot);
#if UNITY_EDITOR
            gameObject.AddComponent<XRSimulatorBallView>();
#endif
        }

        internal static void DisableRigLocomotion(Transform root)
        {
            var locomotion = root.Find("Locomotion");
            if (locomotion != null)
                locomotion.gameObject.SetActive(false);
            if (root.TryGetComponent<CharacterController>(out var characterController))
                characterController.enabled = false;
        }

        public void ToggleSpectatorMode()
        {
            if (!IsTransitioning && !following)
                spectatorMode = spectatorMode == SpectatorMode.StaticSpectator
                    ? SpectatorMode.BallFollow : SpectatorMode.StaticSpectator;
        }

        public void SetDesktopAimYaw(float yaw, bool applyNow)
        {
            if (trackedHead)
                return;

            desktopAimYaw = yaw;
            if (!applyNow || Mathf.Abs(Mathf.DeltaAngle(viewRoot.eulerAngles.y, yaw)) < 0.01f)
                return;

            Vector3 eyePosition = viewCamera.transform.position;
            viewRoot.rotation = Quaternion.AngleAxis(yaw, Vector3.up);
            viewRoot.position += eyePosition - viewCamera.transform.position;
        }

        internal void ScaleTableOverview(Vector3 origin, Vector3 scale)
        {
            planningAnchor.position = origin + Vector3.Scale(planningAnchor.position - origin, scale);
            spectatorAnchor.position = origin + Vector3.Scale(spectatorAnchor.position - origin, scale);
        }

        public void ShowPlanning() => ShowPlanning(ball.position, null);

        internal void ShowPlanning(Vector3 focus, System.Action placement)
        {
            Transform anchor = advancedCourse?.SectionAt(focus)?.PlanningAnchor ?? planningAnchor;
            Begin(anchor.position, anchor.eulerAngles.y, 72f, false, placement: placement);
        }

        public void ShowAiming() => Begin(Vector3.zero, AimYaw, 8f, false, true);

        public void ShowVictory()
        {
            Transform anchor = advancedCourse?.SectionAt(ball.position)?.SpectatorAnchor;
            if (anchor != null)
                Begin(anchor.position, anchor.eulerAngles.y, 65f, false);
            else
                Begin(spectatorAnchor.position, spectatorAnchor.eulerAngles.y, 30f, false);
        }

        public void ShowMotion()
        {
            if (spectatorMode == SpectatorMode.BallFollow)
                Begin(Vector3.zero, AimYaw, 8f, true, true);
            else if (usePlanningForSpectator && advancedCourse == null)
                ShowPlanning();
            else
                ShowVictory();
        }

        public void CancelTransition(bool clearFade = false)
        {
            if (transition != null)
                StopCoroutine(transition);
            transition = null;
            following = false;
            if (clearFade && fade != null)
                fade.alpha = 0f;
        }

        private void OnEnable() => Application.onBeforeRender += AnchorTrackedBallView;

        private void OnDisable()
        {
            Application.onBeforeRender -= AnchorTrackedBallView;
            CancelTransition(clearFade: true);
            BallViewActive = false;
        }

        private void LateUpdate()
        {
            if (trackedHead)
                AnchorTrackedBallView();
            else if (following)
                viewRoot.position = ball.position + followRootOffset;
        }

        private void AnchorTrackedBallView()
        {
            if (!trackedHead || !BallViewActive)
                return;

            // Keep the eye at the interpolated ball pose without writing to the tracked camera.
            viewRoot.position += BallEyePosition - viewCamera.transform.position;
        }

        private void Begin(Vector3 eyePosition, float yaw, float desktopPitch, bool follow, bool ballView = false,
            System.Action placement = null)
        {
            CancelTransition();
            transition = StartCoroutine(ChangeView(eyePosition, yaw, desktopPitch, follow, ballView, placement));
        }

        private IEnumerator ChangeView(Vector3 eyePosition, float yaw, float desktopPitch, bool follow, bool ballView,
            System.Action placement)
        {
            try
            {
                yield return FadeTo(1f);
                yield return null;

                placement?.Invoke();
                viewRoot.rotation = Quaternion.AngleAxis(yaw, Vector3.up);
                if (!trackedHead)
                    viewCamera.transform.localRotation = Quaternion.AngleAxis(desktopPitch, Vector3.right);
                if (ballView)
                    eyePosition = BallEyePosition;

                viewRoot.position += eyePosition - viewCamera.transform.position;
                BallViewActive = ballView;
                followRootOffset = viewRoot.position - ball.position;

                yield return null;
                yield return FadeTo(0f);
                // Allow a fully revealed frame before the turn coordinator may queue the impulse.
                yield return null;
                following = follow;
            }
            finally
            {
                if (fade != null)
                    fade.alpha = 0f;
                transition = null;
            }
        }

        private IEnumerator FadeTo(float target)
        {
            float initial = fade.alpha;
            if (Mathf.Approximately(initial, target))
                yield break;

            double startedAt = Time.realtimeSinceStartupAsDouble;
            double elapsed;
            while ((elapsed = Time.realtimeSinceStartupAsDouble - startedAt) < fadeSeconds)
            {
                fade.alpha = Mathf.Lerp(initial, target, (float)(elapsed / fadeSeconds));
                yield return null;
            }
            fade.alpha = target;
        }
    }
}
