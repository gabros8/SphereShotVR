using System;
using System.Collections.Generic;
using UnityEngine;

namespace SphereShotVR
{
    [RequireComponent(typeof(BallShooter), typeof(SphereCollider), typeof(MeshRenderer))]
    public sealed class BilliardsRules : TurnRules
    {
        [SerializeField] private Rigidbody[] targets = Array.Empty<Rigidbody>();
        [SerializeField] private Vector2 respawnHalfExtents = new Vector2(1.2f, 2.25f);
        [SerializeField] private float recoveryDepth = -0.75f;

        private readonly HashSet<Rigidbody> pocketed = new HashSet<Rigidbody>();
        private readonly HashSet<Rigidbody> outside = new HashSet<Rigidbody>();
        private BallShooter shooter;
        private Rigidbody cue;
        private MeshRenderer cueRenderer;
        private Vector3 cueStart;
        private Vector3[] targetStarts;
        private Quaternion[] targetRotations;
        private float radius;
        private bool cueNeedsRespawn;

        public int PocketedCount => pocketed.Count;
        public int TargetCount => targets.Length;
        internal override string Title => "Billar";
        internal override string PenaltyLabel => "Faltas";
        internal override string Progress => $"Embolsadas: {PocketedCount}/{TargetCount}";
        public int TotalStrokes => shooter.ShotCount + Penalties;

        private void Awake()
        {
            cue = GetComponent<Rigidbody>();
            AddRailBounce(cue);
            shooter = GetComponent<BallShooter>();
            cueRenderer = GetComponent<MeshRenderer>();
            radius = Mathf.Max(0.01f, GetComponent<SphereCollider>().bounds.extents.x);
            cueStart = cue.position;
            targetStarts = new Vector3[targets.Length];
            targetRotations = new Quaternion[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                AddRailBounce(targets[i]);
                targetStarts[i] = targets[i].position;
                targetRotations[i] = targets[i].rotation;
            }
        }

        internal static event System.Action<Vector3> TargetPocketed;

        internal void Pocket(Rigidbody falling, Vector3 pocket)
        {
            if (!shooter.IsMoving || shooter.IsResetPending || falling.position.y >= 0f)
                return;

            if (falling == cue)
                Scratch();
            else if (Array.IndexOf(targets, falling) >= 0 && falling.gameObject.activeSelf && pocketed.Add(falling))
            {
                falling.gameObject.SetActive(false);
                LastEvent = $"Embolsadas: {PocketedCount}/{TargetCount}";
                TargetPocketed?.Invoke(pocket);
            }
        }

        private void FixedUpdate()
        {
            if (!shooter.IsMoving || shooter.IsResetPending)
                return;

            if (cue.position.y < recoveryDepth)
                Scratch();

            foreach (var target in targets)
            {
                if (target.gameObject.activeSelf && target.position.y < recoveryDepth)
                {
                    outside.Add(target);
                    target.gameObject.SetActive(false);
                    LastEvent = "Bola fuera. Se repondrá.";
                }
            }
        }

        internal override bool TryResolveShot(out bool victory)
        {
            victory = false;
            for (int i = 0; i < targets.Length; i++)
            {
                var target = targets[i];
                if (!outside.Contains(target))
                    continue;
                if (!TryFindSpot(targetStarts[i], target, out Vector3 spot))
                    return false;

                PlaceTarget(target, spot, targetRotations[i]);
                outside.Remove(target);
            }

            if (cueNeedsRespawn)
            {
                if (!TryFindSpot(cueStart, cue, out Vector3 spot))
                    return false;

                shooter.RespawnAt(spot);
                cueNeedsRespawn = false;
                SetCueOnTable(true);
                LastEvent = "Falta: blanca repuesta (+1 golpe).";
            }

            victory = PocketedCount == TargetCount;
            return true;
        }

        internal override void RestartMatch()
        {
            for (int i = 0; i < targets.Length; i++)
                PlaceTarget(targets[i], targetStarts[i], targetRotations[i]);

            cueNeedsRespawn = false;
            SetCueOnTable(true);
            pocketed.Clear();
            outside.Clear();
            Penalties = 0;
            LastEvent = string.Empty;
        }

        private void Scratch()
        {
            if (cueNeedsRespawn)
                return;

            cueNeedsRespawn = true;
            Penalties++;
            SetCueOnTable(false);
            BallRestDetector.StopBody(cue);
            LastEvent = "Falta: blanca fuera (+1 golpe).";
        }

        private void SetCueOnTable(bool onTable)
        {
            cue.detectCollisions = onTable;
            cue.useGravity = onTable;
            cueRenderer.enabled = onTable;
        }

        private static void PlaceTarget(Rigidbody target, Vector3 position, Quaternion rotation)
        {
            target.gameObject.SetActive(true);
            BallShooter.PlaceAtRest(target, position, rotation);
        }

        private bool TryFindSpot(Vector3 preferred, Rigidbody ignored, out Vector3 spot)
        {
            spot = preferred;
            if (IsClear(spot, ignored))
                return true;

            float spacing = radius * 2.25f;
            for (float z = -respawnHalfExtents.y; z <= respawnHalfExtents.y; z += spacing)
            {
                for (float x = -respawnHalfExtents.x; x <= respawnHalfExtents.x; x += spacing)
                {
                    spot = new Vector3(x, preferred.y, z);
                    if (IsClear(spot, ignored))
                        return true;
                }
            }

            LastEvent = "No hay espacio de reposición. Pulsa Reiniciar.";
            return false;
        }

        private bool IsClear(Vector3 spot, Rigidbody ignored)
        {
            float clearance = radius * 2.15f;
            float minDistance = clearance * clearance;
            if (cue != ignored && !cueNeedsRespawn && Overlaps(cue.position, spot, minDistance))
                return false;

            foreach (var target in targets)
                if (target != ignored && target.gameObject.activeSelf && Overlaps(target.position, spot, minDistance))
                    return false;

            return true;
        }

        private static bool Overlaps(Vector3 ballPosition, Vector3 spot, float minDistance)
        {
            Vector3 delta = ballPosition - spot;
            delta.y = 0f;
            return delta.sqrMagnitude < minDistance;
        }
    }
}
