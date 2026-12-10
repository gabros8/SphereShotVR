using System;
using UnityEngine;

namespace SphereShotVR
{
    public sealed class GolfAdvancedCourse : MonoBehaviour
    {
        [Serializable]
        public sealed class Section
        {
            public Transform StartAnchor;
            public Transform EndAnchor;
            public Transform PlanningAnchor;
            public Transform SpectatorAnchor;
            public Vector3[] SelectionSegments = Array.Empty<Vector3>();
        }

        [Serializable]
        public sealed class Checkpoint
        {
            public BoxCollider Trigger;
            public BoxCollider Support;
            public Transform RespawnAnchor;

            internal bool IsGrounded(Rigidbody ball, float radius)
            {
                if (Trigger == null || Support == null || !Trigger.bounds.Contains(ball.position))
                    return false;

                float clearance = radius * 0.18f;
                return Mathf.Abs(ball.linearVelocity.y) <= radius * 2f &&
                    Support.Raycast(new Ray(ball.position, Vector3.down), out RaycastHit hit, radius + clearance) &&
                    hit.distance >= radius - clearance && hit.normal.y >= 0.98f;
            }
        }

        [Header("Trazado al reconstruir (D y grados)")]
        [SerializeField, Range(7f, 9f)] private float safeWidth = 8f;
        [SerializeField, Range(3.5f, 5f)] private float shortcutWidth = 4f;
        [SerializeField, Range(8f, 12f)] private float ascentAngle = 10f;
        [SerializeField, Range(6f, 10f)] private float descentAngle = 9f;
        [Header("Checkpoints y referencias de la escena")]
        [SerializeField, Min(0.04f)] private float checkpointContactSeconds = 0.12f;
        [SerializeField] private Section[] sections = Array.Empty<Section>();
        [SerializeField] private Checkpoint[] checkpoints = Array.Empty<Checkpoint>();
        [SerializeField] private BoxCollider cupPlatform;
        [SerializeField] private MeshRenderer cupPlatformArt;
        [SerializeField] private MeshRenderer cupMarker;
        [SerializeField] private Transform cupArtRoot;

        private CheckpointState checkpoint;
        private float contactSeconds;

        // These values describe the last confirmed checkpoint, not the last overlap.
        private struct CheckpointState
        {
            public int Count;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        public float SafeWidth => safeWidth;
        public float ShortcutWidth => shortcutWidth;
        public float AscentAngle => ascentAngle;
        public float DescentAngle => descentAngle;
        public int CheckpointCount => checkpoints.Length;
        public int Reached => checkpoint.Count;
        internal Vector3 RespawnPosition => checkpoint.Position;
        internal Quaternion RespawnRotation => checkpoint.Rotation;

        public void Configure(Section[] views, Checkpoint[] stops, BoxCollider platform, MeshRenderer surfaceArt,
            MeshRenderer marker, Transform artRoot)
        {
            sections = views;
            checkpoints = stops;
            cupPlatform = platform;
            cupPlatformArt = surfaceArt;
            cupMarker = marker;
            cupArtRoot = artRoot;
        }

        internal GolfCup InstallCup(BoxCollider goal) =>
            GolfCup.Install(goal, cupPlatform, cupPlatformArt, cupMarker, cupArtRoot);

#if UNITY_EDITOR
        internal bool TryPrepareBakedCup(BoxCollider goal, bool createMesh, out MeshFilter filter,
            out MeshRenderer marker, out string key, out Mesh mesh) =>
            GolfCup.TryPrepareBakedVisual(goal, cupPlatform, cupPlatformArt, cupMarker, createMesh,
                out filter, out marker, out key, out mesh);
#endif

        internal void ResetCourse(Transform start)
        {
            checkpoint = new CheckpointState { Position = start.position, Rotation = start.rotation };
            contactSeconds = 0f;
        }

        internal bool SampleCheckpoint(Rigidbody ball, float radius)
        {
            if (checkpoint.Count >= checkpoints.Length)
                return false;

            Checkpoint next = checkpoints[checkpoint.Count];
            if (!next.IsGrounded(ball, radius) || next.RespawnAnchor == null ||
                !IsSafe(next.RespawnAnchor.position, radius, ball, next.Support))
            {
                contactSeconds = 0f;
                return false;
            }

            contactSeconds += Time.fixedDeltaTime;
            if (contactSeconds < checkpointContactSeconds)
                return false;

            checkpoint = new CheckpointState
            {
                Count = checkpoint.Count + 1,
                Position = next.RespawnAnchor.position,
                Rotation = next.RespawnAnchor.rotation
            };
            contactSeconds = 0f;
            return true;
        }

        internal void EndCheckpointContact() => contactSeconds = 0f;

        internal bool TryGetRecovery(Rigidbody ball, float radius, Transform start, out Vector3 position, out Quaternion rotation)
        {
            position = checkpoint.Position;
            rotation = checkpoint.Rotation;
            if (IsSafe(position, radius, ball))
                return true;

            if (checkpoint.Count > 0)
            {
                BoxCollider support = checkpoints[checkpoint.Count - 1].Support;
                Bounds area = support.bounds;
                for (int z = -1; z <= 1; z++)
                    for (int x = -1; x <= 1; x++)
                    {
                        Vector3 candidate = new Vector3(area.center.x + x * radius * 2.5f, area.max.y + radius,
                            area.center.z + z * radius * 2.5f);
                        if (IsSafe(candidate, radius, ball, support))
                        {
                            position = candidate;
                            return true;
                        }
                    }
            }

            position = start.position;
            rotation = start.rotation;
            return IsSafe(position, radius, ball);
        }

        private static bool IsSafe(Vector3 position, float radius, Rigidbody ball, Collider expected = null)
        {
            if (!Physics.Raycast(position, Vector3.down, out RaycastHit hit, radius * 1.15f, ~0,
                    QueryTriggerInteraction.Ignore) || hit.normal.y < 0.98f ||
                (expected != null && hit.collider != expected))
                return false;

            foreach (Collider collider in Physics.OverlapSphere(position, radius * 0.94f, ~0,
                         QueryTriggerInteraction.Ignore))
                if (collider.attachedRigidbody != ball)
                    return false;

            return true;
        }

        public Section SectionAt(Vector3 position)
        {
            Section best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (Section section in sections)
            {
                Vector3[] pairs = section.SelectionSegments;
                for (int i = 0; i + 1 < pairs.Length; i += 2)
                {
                    Vector3 delta = pairs[i + 1] - pairs[i];
                    float progress = Mathf.Clamp01(Vector3.Dot(position - pairs[i], delta) / Mathf.Max(0.001f, delta.sqrMagnitude));
                    float distance = (position - (pairs[i] + delta * progress)).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        best = section;
                        bestDistance = distance;
                    }
                }
            }
            return best;
        }
    }
}
