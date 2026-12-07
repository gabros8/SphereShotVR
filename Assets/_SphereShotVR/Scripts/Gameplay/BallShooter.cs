using UnityEngine;

namespace SphereShotVR
{
    [RequireComponent(typeof(Rigidbody), typeof(BallRestDetector))]
    public sealed class BallShooter : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float maxImpulse = 7f;
        [SerializeField, Min(1f)] private float motionTimeout = 15f;

        private Rigidbody body;
        private BallRestDetector restDetector;
        private SphereCollider ballCollider;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private ShotCommand pendingShot;
        private bool resetQueued;
        private System.Action resetMatch;
        private float motionTime;

        internal static event System.Action<Vector3> ShotFired;
        internal static event System.Action ShotReset;

        public bool IsMoving { get; private set; }
        public bool HasPendingShot => pendingShot.Power > 0f;
        public bool IsResetPending => resetQueued;
        public bool IsSettling => IsMoving && restDetector.IsSettling;
        public int ShotCount { get; private set; }
        public float Speed => body.linearVelocity.magnitude;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            restDetector = GetComponent<BallRestDetector>();
            ballCollider = GetComponent<SphereCollider>();
            startPosition = body.position;
            startRotation = body.rotation;
        }

        internal void ConfigureSetupPose(Vector3 position, float impulseScale)
        {
            startPosition = position;
            ScaleImpulseForSetup(impulseScale);
            RespawnAt(position);
        }

        internal void ScaleImpulseForSetup(float factor) => maxImpulse *= factor;

        internal bool TryQueueShot(ShotCommand command)
        {
            if (!isActiveAndEnabled || resetQueued || HasPendingShot || IsMoving || command.Power <= 0f)
                return false;

            pendingShot = command;
            return true;
        }

        internal void RequestReset(System.Action resetMatch = null)
        {
            pendingShot = default;
            this.resetMatch = resetMatch;
            resetQueued = true;
        }

        private void OnDisable() => pendingShot = default;

        private void FixedUpdate()
        {
            if (resetQueued)
            {
                resetMatch?.Invoke();
                resetMatch = null;
                PlaceAtRest(body, startPosition, startRotation);
                StopMotion();
                ShotCount = 0;
                resetQueued = false;
                ShotReset?.Invoke();
                return;
            }

            if (HasPendingShot)
            {
                Vector3 direction = pendingShot.Direction;
                body.AddForce(direction * (maxImpulse * pendingShot.Power), ForceMode.Impulse);
                pendingShot = default;
                ShotCount++;
                motionTime = 0f;
                restDetector.ResetSample();
                IsMoving = true;
                if (ShotFired != null)
                {
                    Vector3 contact = body.position;
                    if (ballCollider != null)
                    {
                        Bounds bounds = ballCollider.bounds;
                        contact = bounds.center - direction * bounds.extents.x;
                    }

                    ShotFired.Invoke(contact);
                }
                return;
            }

            if (!IsMoving)
                return;

            motionTime += Time.fixedDeltaTime;
            if (restDetector.Sample(body, Time.fixedDeltaTime))
                StopMotion();
            else if (motionTime >= motionTimeout)
            {
                Debug.LogWarning("Se alcanzó el límite de tiempo del tiro. Se detuvieron las bolas activas.", this);
                StopMotion();
            }
        }

        internal void RespawnAt(Vector3 position) => PlaceAtRest(body, position, startRotation);

        internal static void PlaceAtRest(Rigidbody target, Vector3 position, Quaternion rotation)
        {
            // Refresh the rendered pose and synchronize physics before putting the body to sleep.
            RigidbodyInterpolation interpolation = target.interpolation;
            target.interpolation = RigidbodyInterpolation.None;
            target.transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
            target.interpolation = interpolation;
            BallRestDetector.StopBody(target);
        }

        private void StopMotion()
        {
            restDetector.StopAll(body);
            IsMoving = false;
        }
    }
}
