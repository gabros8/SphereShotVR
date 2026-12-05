using UnityEngine;

namespace SphereShotVR
{
    internal sealed class CourseRailBounce : MonoBehaviour
    {
        internal static event System.Action<Vector3, float> Impact;
        internal static event System.Action<Rigidbody> RailContact;
        private Rigidbody body;
        private PhysicsMaterial rail;

        internal static void Install(Rigidbody ball, PhysicsMaterial railMaterial)
        {
            if (railMaterial == null)
                return;

            var bounce = ball.gameObject.AddComponent<CourseRailBounce>();
            bounce.body = ball;
            bounce.rail = railMaterial;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount == 0)
                return;

            ContactPoint contact = collision.GetContact(0);
            Vector3 normal = contact.normal;
            Rigidbody other = collision.rigidbody;
            bool hitRail = collision.collider.sharedMaterial == rail;
            bool hitBall = other != null && other.GetEntityId().CompareTo(body.GetEntityId()) < 0 &&
                other.TryGetComponent<CourseRailBounce>(out _);
            float impactSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal));
            if (Mathf.Abs(normal.y) > 0.45f)
                return;

            if (hitRail)
            {
                ApplyRailBounce(normal, collision.relativeVelocity);
                RailContact?.Invoke(body);
            }

            if ((hitRail || hitBall) && impactSpeed >= 0.8f)
                Impact?.Invoke(contact.point, impactSpeed);
        }

        private void ApplyRailBounce(Vector3 normal, Vector3 relativeVelocity)
        {
            normal.y = 0f;
            normal.Normalize();
            float approach = Mathf.Abs(Vector3.Dot(relativeVelocity, normal));
            if (approach < 0.16f || approach >= Physics.bounceThreshold)
                return;

            float desired = approach * rail.bounciness;
            float separation = Vector3.Dot(body.linearVelocity, normal);
            if (desired > separation)
                body.AddForce(normal * (desired - separation), ForceMode.VelocityChange);
        }
    }
}
