using UnityEngine;

namespace SphereShotVR
{
    public enum TurnState { Planning, Aiming, ShotPreparing, Moving, Settling, Victory, Decision, Defeat }

    [RequireComponent(typeof(BallShooter))]
    public sealed class TurnCoordinator : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour inputSource = null;
        [SerializeField] private XRViewCoordinator views = null;
        [SerializeField, Min(0f)] private float planningSeconds = 10f;

        private IShotInputSource activeSource;
        private BallShooter shooter;
        private TurnRules rules;
        private ShotCommand preparedShot;
        private bool restarting;
        private bool victoryPending;
        private bool paused;
        private float previousTimeScale;
        private int uiInputFrame = -1;

        internal event System.Action<float> ShotAccepted;

        public bool IsPaused => paused;
        internal bool BlocksUiShot => uiInputFrame == Time.frameCount;
        internal void BlockShotForUiFrame() => uiInputFrame = Time.frameCount;

        public BallShooter Shooter => shooter;
        public XRViewCoordinator Views => views;
        public TurnState State { get; private set; }
        public float PlanningRemaining { get; private set; }
        public bool IsTransitioning => views != null && views.IsTransitioning;
        public bool CanSkipPlanning => !paused && State == TurnState.Planning && !IsTransitioning && !restarting;
        public bool CanAim => !paused && State == TurnState.Aiming && !IsTransitioning && !restarting && (rules == null || rules.ReadyForShot);

        private void Awake()
        {
            shooter = GetComponent<BallShooter>();
            rules = GetComponent<TurnRules>();
        }
        private void Start()
        {
            if (views != null && views.TryUseCourseRig(this, out XRShotInput xrInput))
            {
                if (activeSource != null)
                    activeSource.ShotRequested -= OnShotRequested;

                inputSource = xrInput;
                activeSource = xrInput;
                activeSource.ShotRequested += OnShotRequested;
            }

            if (views != null && inputSource is XRShotInput shotInput)
                XrAimGuide.Mount(this, shotInput);

            if (rules != null && views != null)
            {
                if (SpatialUiSettings.SessionMode.HasValue)
                    views.SetSpectatorMode(SpatialUiSettings.SessionMode.Value);
                gameObject.AddComponent<SpatialGameplayUi>();
            }

            BeginPlanning();
        }

        private void OnEnable()
        {
            activeSource = inputSource as IShotInputSource;
            if (activeSource != null)
                activeSource.ShotRequested += OnShotRequested;
        }

        internal void SetPaused(bool pause)
        {
            if (paused == pause)
                return;

            if (pause)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
                Time.timeScale = previousTimeScale;

            paused = pause;
        }

        private void OnDisable()
        {
            SetPaused(false);
            if (activeSource != null)
                activeSource.ShotRequested -= OnShotRequested;
            activeSource = null;
        }

        private void Update()
        {
            if (paused)
                return;

            if (restarting)
            {
                if (!shooter.IsResetPending)
                {
                    restarting = false;
                    BeginPlanning();
                }
                return;
            }

            switch (State)
            {
                case TurnState.Planning when !IsTransitioning:
                    PlanningRemaining = Mathf.Max(0f, PlanningRemaining - Time.unscaledDeltaTime);
                    if (PlanningRemaining <= 0f)
                        SkipPlanning();
                    break;
                case TurnState.ShotPreparing when !IsTransitioning:
                    if (shooter.IsMoving)
                        State = TurnState.Moving;
                    else if (preparedShot.Power > 0f && (rules == null || rules.ReadyForShot) &&
                        shooter.TryQueueShot(preparedShot))
                    {
                        rules?.ShotStarted();
                        preparedShot = default;
                    }
                    break;
                case TurnState.Moving:
                case TurnState.Settling:
                    ResolveMotion();
                    break;
            }
        }

        public void SkipPlanning()
        {
            if (!CanSkipPlanning)
                return;

            PlanningRemaining = 0f;
            State = TurnState.Aiming;
            if (views != null)
                views.ShowAiming();
        }

        public void Restart()
        {
            SetPaused(false);
            preparedShot = default;
            victoryPending = false;
            restarting = true;
            if (views != null)
                views.CancelTransition(clearFade: true);
            shooter.RequestReset(rules != null ? rules.RestartMatch : null);
        }

        public void MarkVictory()
        {
            if (shooter.IsMoving && !restarting)
                victoryPending = true;
        }

        private void BeginPlanning()
        {
            PlanningRemaining = planningSeconds;
            State = TurnState.Planning;
            if (rules != null && rules.TryTakePlanningPlacement(out Vector3 focus, out System.Action placement))
            {
                if (views != null)
                    views.ShowPlanning(focus, placement);
                else
                    placement();
            }
            else if (views != null)
                views.ShowPlanning();
        }

        private void ResolveMotion()
        {
            if (shooter.IsMoving)
            {
                State = shooter.IsSettling ? TurnState.Settling : TurnState.Moving;
                return;
            }

            bool rulesVictory = false;
            if (rules != null && !rules.TryResolveShot(out rulesVictory))
            {
                State = TurnState.Settling;
                return;
            }

            TurnState next = victoryPending || rulesVictory ? TurnState.Victory
                : rules != null ? rules.ResolvedState : TurnState.Planning;
            if (next == TurnState.Planning)
            {
                BeginPlanning();
                return;
            }

            State = next;
            if (views != null)
            {
                if (next == TurnState.Decision)
                    views.ShowPlanning();
                else
                    views.ShowVictory();
            }
        }

        internal void ContinueAfterDecision(bool rerack)
        {
            if (State != TurnState.Decision || restarting || IsTransitioning || rules == null)
                return;

            BlockShotForUiFrame();
            if (rules.TryContinue(rerack))
                BeginPlanning();
        }

        private void OnShotRequested(ShotCommand command)
        {
            if (!CanAim || BlocksUiShot || !inputSource.isActiveAndEnabled || command.Power <= 0f)
                return;

            preparedShot = command;
            State = TurnState.ShotPreparing;
            if (views != null)
                views.ShowMotion();
            ShotAccepted?.Invoke(command.Power);
        }
    }
}
