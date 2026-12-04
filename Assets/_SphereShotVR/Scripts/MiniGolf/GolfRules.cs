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

        internal Vector3 GoalFeedbackPosition => cup != null ? cup.Position : goalArea.transform.position;

        private GolfCup cup;
        private SphereCollider ballCollider;
        private BallShooter shooter;
        private Rigidbody ball;
        private MeshRenderer ballRenderer;
        private Vector3 lastSafePosition;
        private bool fell;
        private bool checkpointReached;

        internal override string Title => "Mini Golf";
        internal override string Progress => checkpointReached ? "Punto seguro: plataforma alta" : "Punto seguro: salida";

        private void Awake()
        {
            shooter = GetComponent<BallShooter>();
            ball = GetComponent<Rigidbody>();
            ballCollider = GetComponent<SphereCollider>();
            cup = GolfCup.Install(goalArea);
            AddRailBounce(ball);
            ballRenderer = GetComponent<MeshRenderer>();
            lastSafePosition = ballSpawn.position;
        }

        private void FixedUpdate()
        {
            if (ball.position.y < recoveryDepth)
                RegisterFall(ball);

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
        }

        internal override bool TryResolveShot(out bool victory)
        {
            victory = false;
            if (fell)
            {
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

        internal override void RestartMatch()
        {
            fell = checkpointReached = false;
            Penalties = 0;
            LastEvent = string.Empty;
            lastSafePosition = ballSpawn.position;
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
