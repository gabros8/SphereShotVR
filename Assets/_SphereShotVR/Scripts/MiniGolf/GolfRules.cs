using UnityEngine;

namespace SphereShotVR
{
    [RequireComponent(typeof(BallShooter), typeof(MeshRenderer))]
    public sealed class GolfRules : TurnRules
    {
        [SerializeField] private Transform ballSpawn = null;
        [SerializeField] private Transform safeRespawn = null;
        [SerializeField] private BoxCollider checkpointArea = null;
        [SerializeField] private BoxCollider goalArea = null;
        [SerializeField] private float recoveryDepth = -1.2f;
        [SerializeField] private GolfAdvancedCourse advancedCourse;

#if UNITY_EDITOR
        public bool TryPrepareBakedCup(bool createMesh, out MeshFilter filter, out MeshRenderer marker,
            out string key, out Mesh mesh) =>
            IsAdvanced
                ? advancedCourse.TryPrepareBakedCup(goalArea, createMesh, out filter, out marker, out key, out mesh)
                : GolfCup.TryPrepareBakedVisual(goalArea, null, null, null, createMesh,
                    out filter, out marker, out key, out mesh);

        public static bool IsBakedCupVisual(Mesh visual, string key = null) => GolfCup.IsBakedVisual(visual, key);

        public static Color BakedCupInteriorColor => GolfCup.InteriorColor;
#endif

        internal Vector3 GoalFeedbackPosition => cup != null ? cup.Position : goalArea.transform.position;

        private GolfCup cup;
        private SphereCollider ballCollider;
        private BallShooter shooter;
        private Rigidbody ball;
        private MeshRenderer ballRenderer;
        private Vector3 lastSafePosition;
        private bool fell;
        private bool checkpointReached;
        private Vector3 recoveryPosition;
        private Quaternion recoveryRotation;
        internal bool IsAdvanced => advancedCourse != null;
        internal string CheckpointLabel => IsAdvanced ? $"CP {advancedCourse.Reached}/{advancedCourse.CheckpointCount}" : string.Empty;

        internal override string Title => "Mini Golf";
        internal override string Progress => IsAdvanced ? CheckpointLabel : checkpointReached ? "Punto seguro: plataforma alta" : "Punto seguro: salida";

        private void Awake()
        {
            shooter = GetComponent<BallShooter>();
            ball = GetComponent<Rigidbody>();
            ballCollider = GetComponent<SphereCollider>();
            cup = IsAdvanced ? advancedCourse.InstallCup(goalArea) : GolfCup.Install(goalArea);
            if (IsAdvanced)
            {
                advancedCourse.ResetCourse(ballSpawn);
                var views = GetComponent<TurnCoordinator>()?.Views;
                if (views != null)
                    views.UseAdvancedCourse(advancedCourse);
                ApplyHeading(ballSpawn.rotation);
            }
            AddRailBounce(ball);
            ballRenderer = GetComponent<MeshRenderer>();
            lastSafePosition = ballSpawn.position;
        }

        private void FixedUpdate()
        {
            if (ball.position.y < recoveryDepth)
                RegisterFall(ball);

            if (IsAdvanced)
            {
                if (!IsLiveBall(ball))
                    advancedCourse.EndCheckpointContact();
                else if (advancedCourse.SampleCheckpoint(ball, ballCollider.bounds.extents.y))
                {
                    LastEvent = $"{CheckpointLabel} guardado.";
                    GameFeedbackAdapter.ConfirmGolfCheckpoint(advancedCourse.RespawnPosition);
                }
                return;
            }

            if (!checkpointReached && IsLiveBall(ball) && HasCrossedCheckpoint())
            {
                checkpointReached = true;
                lastSafePosition = safeRespawn.position;
                LastEvent = "Punto seguro guardado.";
            }
        }

        private bool HasCrossedCheckpoint()
        {
            Bounds area = checkpointArea.bounds;
            Vector3 position = ball.position;
            return position.y >= area.min.y &&
                   position.x >= area.min.x && position.x <= area.max.x &&
                   position.z >= area.min.z && position.z <= area.max.z;
        }

        internal void RegisterFall(Rigidbody enteringBall)
        {
            if (!IsLiveBall(enteringBall))
                return;

            fell = true;
            Penalties++;
            LastEvent = "Caída: +1 golpe.";
            SetBallOnCourse(false);
            BallRestDetector.StopBody(ball);
            if (IsAdvanced)
                GameFeedbackAdapter.ConfirmGolfFall();
        }

        internal override bool TryResolveShot(out bool victory)
        {
            victory = false;
            if (fell)
            {
                if (IsAdvanced)
                {
                    float radius = ballCollider.radius * Mathf.Abs(ballCollider.transform.lossyScale.y);
                    if (advancedCourse.TryGetRecovery(ball, radius, ballSpawn, out recoveryPosition, out recoveryRotation))
                        return true;

                    LastEvent = "Reposición bloqueada. Reinicia la pista.";
                    return false;
                }

                shooter.RespawnAt(lastSafePosition);
                SetBallOnCourse(true);
                fell = false;
                LastEvent = "Bola repuesta (+1 golpe).";
                return true;
            }

            victory = cup != null && ballCollider != null &&
                cup.ContainsBall(ball.position, ballCollider.bounds.extents.y);

            return true;
        }

        internal override bool TryTakePlanningPlacement(out Vector3 destination, out System.Action placement)
        {
            destination = recoveryPosition;
            placement = IsAdvanced && fell ? RestoreAdvancedBall : null;
            return placement != null;
        }

        private void RestoreAdvancedBall()
        {
            BallShooter.PlaceAtRest(ball, recoveryPosition, recoveryRotation);
            SetBallOnCourse(true);
            fell = false;
            ApplyHeading(recoveryRotation);
            LastEvent = "Bola repuesta (+1 golpe).";
        }

        private void ApplyHeading(Quaternion rotation)
        {
            var views = GetComponent<TurnCoordinator>()?.Views;
            if (views != null)
                views.SetCourseAimHeading(rotation.eulerAngles.y);
#if UNITY_EDITOR
            GetComponent<DesktopShotInput>()?.SetCourseHeading(rotation.eulerAngles.y);
#endif
        }

        internal override void ShotStarted()
        {
            if (IsAdvanced)
                LastEvent = string.Empty;
        }

        internal override void RestartMatch()
        {
            fell = checkpointReached = false;
            Penalties = 0;
            LastEvent = string.Empty;
            lastSafePosition = ballSpawn.position;
            if (IsAdvanced)
            {
                advancedCourse.ResetCourse(ballSpawn);
                ApplyHeading(ballSpawn.rotation);
            }
            SetBallOnCourse(true);
        }

        private bool IsLiveBall(Rigidbody enteringBall)
        {
            return enteringBall == ball && shooter.IsMoving && !shooter.IsResetPending && !fell;
        }

        private void SetBallOnCourse(bool onCourse)
        {
            ball.detectCollisions = onCourse;
            ball.useGravity = onCourse;
            ballRenderer.enabled = onCourse;
        }
    }
}
