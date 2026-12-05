using UnityEngine;

namespace SphereShotVR
{
    public sealed class BallRestDetector : MonoBehaviour
    {
        [SerializeField] private Rigidbody[] additionalBodies = System.Array.Empty<Rigidbody>();
        [SerializeField, Min(0.001f)] private float linearThreshold = 0.06f;
        [SerializeField, Min(0.001f)] private float angularThreshold = 0.25f;
        [SerializeField, Min(0.75f)] private float stableSeconds = 0.75f;
        private float stableTime;

        public bool IsSettling => stableTime > 0f;

        public void ResetSample() => stableTime = 0f;

        public bool Sample(Rigidbody body, float step)
        {
            stableTime = AllBodiesSlow(body) ? stableTime + step : 0f;
            return stableTime >= stableSeconds;
        }

        internal void UseAdditionalBodies(Rigidbody[] bodies) => additionalBodies = bodies;

        internal bool AllBodiesSlow(Rigidbody primary)
        {
            if (!IsSlow(primary))
                return false;
            foreach (Rigidbody body in additionalBodies)
                if (!IsSlow(body))
                    return false;
            return true;
        }

        internal void StopAll(Rigidbody primary)
        {
            StopBody(primary);
            foreach (var other in additionalBodies)
                StopBody(other);
            ResetSample();
        }

        private bool IsSlow(Rigidbody body)
        {
            return !IsActive(body) || (body.linearVelocity.sqrMagnitude <= linearThreshold * linearThreshold &&
                                       body.angularVelocity.sqrMagnitude <= angularThreshold * angularThreshold);
        }

        internal static void StopBody(Rigidbody body)
        {
            if (!IsActive(body))
                return;

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
        }

        private static bool IsActive(Rigidbody body) => body != null && body.gameObject.activeInHierarchy && !body.isKinematic;
    }
}
