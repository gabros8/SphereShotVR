using System;
using System.Collections.Generic;
using UnityEngine;

namespace SphereShotVR
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(BallShooter), typeof(SphereCollider), typeof(MeshRenderer))]
    public sealed class BilliardsRules : TurnRules
    {
        [SerializeField] private Rigidbody[] targets = Array.Empty<Rigidbody>();
        [SerializeField] private Vector2 respawnHalfExtents = new Vector2(1.2f, 2.25f);
        [SerializeField] private float recoveryDepth = -0.75f;

        [SerializeField] private Transform authoredPhysicsRoot;

        private readonly BilliardsSoloMatch match = new();
        private readonly Dictionary<Rigidbody, int> numbers = new();
        private readonly HashSet<Rigidbody> outside = new();
        private readonly List<Texture2D> skins = new();
        private BallShooter shooter;
        private BallRestDetector rest;
        private TurnCoordinator coordinator;
        private Rigidbody cue;
        private MeshRenderer cueRenderer;
        private Vector3 cueStart;
        private Vector3 footSpot;
        private Vector3[] rackPositions;
        private Quaternion[] rackRotations;
        private Bounds bed;
        private bool rackHeld;
        internal Vector3 TablePresentationScale { get; private set; } = Vector3.one;
        private float radius;
        private float headLine;
        private bool cueNeedsRespawn;
        private float elapsed;

        public int RemainingColoredBalls => match.RemainingColoredBalls;
        public int PocketedCount => 14 - match.RemainingColoredBalls;
        public int TargetCount => 14;
        public int TotalStrokes => shooter.ShotCount + Penalties;

        internal override string Title => "Billar individual";
        internal override string PenaltyLabel => "Faltas";
        internal string TimeLabel => $"{(int)elapsed / 60:00}:{(int)elapsed % 60:00}";
        internal override string Progress => $"Bolas de colores: {RemainingColoredBalls}/14 restantes";
        internal string PhaseLabel => match.Phase switch
        {
            BilliardsPhase.Break => "Saque",
            BilliardsPhase.BlackEligible => "Negra habilitada",
            BilliardsPhase.Victory => "Victoria",
            BilliardsPhase.Defeat => "Derrota",
            _ => "Emboca las bolas"
        };
        internal bool NeedsBlackSpot => match.Result == BilliardsShotResult.SpotBlackOrRerack;
        internal bool BreakScratch => match.Scratch;
        internal override bool ReadyForShot => rackPositions != null && rest.AllBodiesSlow(cue);
        internal override TurnState ResolvedState => match.AwaitingChoice ? TurnState.Decision
            : match.Phase == BilliardsPhase.Defeat ? TurnState.Defeat : TurnState.Planning;

        internal static event Action<Vector3> TargetPocketed;

        private void Start()
        {
            cue = GetComponent<Rigidbody>();
            shooter = GetComponent<BallShooter>();
            rest = GetComponent<BallRestDetector>();
            coordinator = GetComponent<TurnCoordinator>();
            cueRenderer = GetComponent<MeshRenderer>();
            radius = GetComponent<SphereCollider>().bounds.extents.x;
            cueStart = cue.position;
            bool authored = authoredPhysicsRoot != null;
            Transform physics = authored ? authoredPhysicsRoot : BilliardsRack.ArrangeTable(gameObject.scene.GetRootGameObjects());
            Transform center = physics != null ? physics.Find("Paño/Centro") : null;
            Physics.SyncTransforms();
            if (center == null || !center.TryGetComponent(out BoxCollider surface) || targets.Length == 0 ||
                !BilliardsRack.TryGetPlayingBounds(physics, surface.bounds.max.y, out Bounds previous))
            {
                Debug.LogError("Billar necesita el paño central, las bandas interiores y una bola objetivo de referencia.", this);
                return;
            }

            if (authored)
            {
                if (!ReadAuthoredRack(physics, previous))
                    return;
            }
            else
            {
                Calibrate(physics, surface, previous);
                Vector3 spot = new Vector3(bed.center.x, bed.max.y + radius, bed.max.z - bed.size.z * 0.25f);
                rackPositions = BilliardsRack.Positions(bed, radius, spot);
                targets = BilliardsRack.Build(targets, skins);
                HoldRack();
            }

            headLine = bed.min.z + bed.size.z * 0.25f;
            footSpot = new Vector3(bed.center.x, bed.max.y + radius, bed.max.z - bed.size.z * 0.25f);
            rest.UseAdditionalBodies(targets);
            numbers.Add(cue, 0);
            AddRailBounce(cue);
            for (int i = 0; i < targets.Length; i++)
            {
                numbers.Add(targets[i], i + 1);
                AddRailBounce(targets[i]);
            }
            match.Rack();
        }

        private bool ReadAuthoredRack(Transform physics, Bounds playingBounds)
        {
            if (targets.Length != 15 || Array.Exists(targets, target => target == null || target == cue || !target.isKinematic) ||
                new HashSet<Rigidbody>(targets).Count != 15)
            {
                Debug.LogError("La escena editable necesita 15 objetivos cinemáticos distintos ordenados del 1 al 15.", this);
                return false;
            }

            bed = playingBounds;
            Vector3 scale = physics.lossyScale;
            TablePresentationScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            respawnHalfExtents = Vector2.Scale(respawnHalfExtents, new Vector2(TablePresentationScale.x, TablePresentationScale.z));
            recoveryDepth = bed.max.y + recoveryDepth * TablePresentationScale.y;
            shooter.ScaleImpulseForSetup(TablePresentationScale.z);
            rackPositions = new Vector3[targets.Length];
            rackRotations = new Quaternion[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                rackPositions[i] = targets[i].position;
                rackRotations[i] = targets[i].rotation;
            }

            foreach (Rigidbody body in targets)
                body.GetComponent<SphereCollider>().contactOffset = BilliardsRack.BallContactOffset;
            cue.GetComponent<SphereCollider>().contactOffset = BilliardsRack.BallContactOffset;

            rackHeld = true;
            return true;
        }

        private void Calibrate(Transform physics, BoxCollider surface, Bounds previous)
        {
            float widthScale = BilliardsRack.PlayingWidth / previous.size.x;
            float lengthScale = BilliardsRack.PlayingLength / previous.size.z;
            float heightScale = BilliardsRack.BallDiameter / (radius * 2f);
            physics.localScale = Vector3.Scale(physics.localScale, new Vector3(widthScale, heightScale, lengthScale));
            foreach (BoxCollider collider in physics.GetComponentsInChildren<BoxCollider>())
                collider.contactOffset = Mathf.Min(collider.contactOffset, 0.001f);

            BilliardsRack.SetBallSize(cue);
            radius = BilliardsRack.BallDiameter * 0.5f;
            Physics.SyncTransforms();
            BilliardsRack.TryGetPlayingBounds(physics, surface.bounds.max.y, out bed);
            respawnHalfExtents = Vector2.Scale(respawnHalfExtents, new Vector2(widthScale, lengthScale));
            recoveryDepth = bed.max.y + (recoveryDepth - previous.max.y) * heightScale;
            cueStart = new Vector3(
                bed.center.x + (cueStart.x - previous.center.x) * widthScale,
                bed.max.y + radius, bed.center.z + (cueStart.z - previous.center.z) * lengthScale);
            shooter.ConfigureSetupPose(cueStart, lengthScale);

            TablePresentationScale = new Vector3(widthScale, lengthScale, lengthScale);
            if (coordinator != null && coordinator.Views != null)
                coordinator.Views.ScaleTableOverview(physics.position, TablePresentationScale);
        }

        private void OnEnable() => CourseRailBounce.RailContact += OnRailContact;
        private void OnDisable() => CourseRailBounce.RailContact -= OnRailContact;

        private void OnDestroy()
        {
            foreach (Texture2D skin in skins)
                Destroy(skin);
        }

        private void Update()
        {
            if (coordinator != null && !coordinator.IsPaused &&
                match.Phase is not (BilliardsPhase.Setup or BilliardsPhase.Victory or BilliardsPhase.Defeat))
                elapsed += Time.unscaledDeltaTime;
        }

        internal override void ShotStarted()
        {
            LastEvent = string.Empty;
            if (match.BeginShot() && rackHeld)
            {
                foreach (Rigidbody target in targets)
                {
                    target.isKinematic = false;
                    BallRestDetector.StopBody(target);
                }

                rackHeld = false;
            }
        }

        internal void Pocket(Rigidbody falling, Vector3 pocket)
        {
            if (!shooter.IsMoving || shooter.IsResetPending || falling.position.y >= bed.max.y ||
                !numbers.TryGetValue(falling, out int number))
                return;

            if (number == 0)
                ScratchCue();
            else if (falling.gameObject.activeSelf && match.Pocket(number))
            {
                falling.gameObject.SetActive(false);
                LastEvent = number == 8 ? "La bola 8 entró en la tronera." : Progress;
                TargetPocketed?.Invoke(pocket);
            }
        }

        private void OnRailContact(Rigidbody body)
        {
            if (shooter.IsMoving && !shooter.IsResetPending && numbers.TryGetValue(body, out int number))
                match.TouchRail(number);
        }

        private void FixedUpdate()
        {
            if (!shooter.IsMoving || shooter.IsResetPending)
                return;

            if (cue.position.y < recoveryDepth)
                ScratchCue();

            foreach (Rigidbody target in targets)
            {
                if (!target.gameObject.activeSelf || target.position.y >= recoveryDepth)
                    continue;
                outside.Add(target);
                target.gameObject.SetActive(false);
                if (numbers[target] == 8)
                    match.BlackLeavesTable();
                LastEvent = "Bola fuera de la mesa.";
            }
        }

        internal override bool TryResolveShot(out bool victory)
        {
            BilliardsShotResult result = match.EndShot();
            victory = result == BilliardsShotResult.Victory;
            if (match.Phase == BilliardsPhase.Defeat)
            {
                LastEvent = result switch
                {
                    BilliardsShotResult.BlackWithScratch => "La negra y la blanca cayeron en el mismo tiro.",
                    BilliardsShotResult.BlackOffTable => "La bola 8 salió de la mesa fuera del saque.",
                    _ => "La bola 8 entró antes de que empezara un tiro con las 14 de colores ya embocadas."
                };
                return true;
            }

            for (int i = 0; i < targets.Length; i++)
            {
                Rigidbody target = targets[i];
                if (!outside.Contains(target))
                    continue;
                if (!TryFindSpot(i == 7 ? footSpot : rackPositions[i], target, false, null, out Vector3 spot))
                    return false;
                PlaceTarget(target, spot);
                outside.Remove(target);
                LastEvent = $"Bola {i + 1} repuesta tras salir de la mesa.";
            }

            if (match.AwaitingChoice)
                return true;
            if (cueNeedsRespawn)
            {
                if (!TryFindSpot(cueStart, cue, match.IsBreakShot, null, out Vector3 spot))
                    return false;
                RestoreCue(spot);
            }

            return true;
        }

        internal override bool TryContinue(bool rerack)
        {
            if (!match.AwaitingChoice)
                return false;

            if (rerack)
            {
                RackBalls();
                LastEvent = "Triángulo listo para repetir el saque.";
                return true;
            }

            Vector3 black = default;
            Vector3 white = default;
            if (NeedsBlackSpot && !TryFindSpot(footSpot, targets[7], false, null, out black))
                return false;
            if (cueNeedsRespawn && !TryFindSpot(cueStart, cue, true, NeedsBlackSpot ? black : null, out white))
                return false;

            if (NeedsBlackSpot)
                PlaceTarget(targets[7], black);
            if (cueNeedsRespawn)
                RestoreCue(white);

            match.ContinueAfterBreak();
            LastEvent = "Se conservan las posiciones del saque.";
            return true;
        }

        internal override void RestartMatch()
        {
            RackBalls();
            Penalties = 0;
            elapsed = 0f;
            LastEvent = string.Empty;
        }

        private void RackBalls()
        {
            if (rackPositions == null)
                return;

            HoldRack();
            outside.Clear();
            RestoreCue(cueStart);
            match.Rack();
        }

        private void HoldRack()
        {
            for (int i = 0; i < targets.Length; i++)
            {
                Rigidbody target = targets[i];
                target.gameObject.SetActive(true);
                BallRestDetector.StopBody(target);
                RigidbodyInterpolation interpolation = target.interpolation;
                target.interpolation = RigidbodyInterpolation.None;
                target.isKinematic = true;
                target.position = rackPositions[i];
                Quaternion rotation = rackRotations != null ? rackRotations[i] : Quaternion.identity;
                target.rotation = rotation;
                target.transform.SetPositionAndRotation(rackPositions[i], rotation);
                target.interpolation = interpolation;
            }

            Physics.SyncTransforms();
            rackHeld = true;
        }

        private void ScratchCue()
        {
            if (!match.Pocket(0))
                return;

            cueNeedsRespawn = true;
            Penalties++;
            SetCueOnTable(false);
            BallRestDetector.StopBody(cue);
            LastEvent = "Falta: blanca fuera.";
        }

        private void RestoreCue(Vector3 spot)
        {
            shooter.RespawnAt(spot);
            cueNeedsRespawn = false;
            SetCueOnTable(true);
        }

        private void SetCueOnTable(bool onTable)
        {
            cue.detectCollisions = onTable;
            cue.useGravity = onTable;
            cueRenderer.enabled = onTable;
        }

        private static void PlaceTarget(Rigidbody target, Vector3 position)
        {
            target.gameObject.SetActive(true);
            BallShooter.PlaceAtRest(target, position, Quaternion.identity);
        }

        private bool TryFindSpot(Vector3 preferred, Rigidbody ignored, bool behindHead, Vector3? reserved, out Vector3 spot)
        {
            float margin = radius + 0.004f;
            float minX = Mathf.Max(bed.min.x + margin, bed.center.x - respawnHalfExtents.x);
            float maxX = Mathf.Min(bed.max.x - margin, bed.center.x + respawnHalfExtents.x);
            float minZ = Mathf.Max(bed.min.z + margin, bed.center.z - respawnHalfExtents.y);
            float maxZ = Mathf.Min(bed.max.z - margin, behindHead ? headLine - margin : bed.center.z + respawnHalfExtents.y);
            float spacing = radius * 0.30f;
            preferred.y = footSpot.y;
            preferred.x = Mathf.Clamp(preferred.x, minX, maxX);
            preferred.z = Mathf.Clamp(preferred.z, minZ, maxZ);
            spot = preferred;
            if (IsClear(spot, ignored, reserved))
                return true;

            for (float z = preferred.z + spacing; z <= maxZ; z += spacing)
            {
                spot = new Vector3(preferred.x, preferred.y, z);
                if (IsClear(spot, ignored, reserved))
                    return true;
            }
            for (float z = preferred.z - spacing; z >= minZ; z -= spacing)
            {
                spot = new Vector3(preferred.x, preferred.y, z);
                if (IsClear(spot, ignored, reserved))
                    return true;
            }
            for (float z = minZ; z <= maxZ; z += spacing)
                for (float x = minX; x <= maxX; x += spacing)
                {
                    spot = new Vector3(x, preferred.y, z);
                    if (IsClear(spot, ignored, reserved))
                        return true;
                }

            LastEvent = "No hay espacio de reposición. Puedes reiniciar.";
            return false;
        }

        private bool IsClear(Vector3 spot, Rigidbody ignored, Vector3? reserved)
        {
            if (reserved.HasValue && Overlaps(reserved.Value, spot))
                return false;
            if (cue != ignored && !cueNeedsRespawn && Overlaps(cue.position, spot))
                return false;
            foreach (Rigidbody target in targets)
                if (target != ignored && target.gameObject.activeSelf && Overlaps(target.position, spot))
                    return false;
            return true;
        }

        private bool Overlaps(Vector3 position, Vector3 spot)
        {
            Vector3 offset = position - spot;
            offset.y = 0f;
            float clearance = radius * 2f + BilliardsRack.RackGap;
            return offset.sqrMagnitude < clearance * clearance;
        }
    }
}
