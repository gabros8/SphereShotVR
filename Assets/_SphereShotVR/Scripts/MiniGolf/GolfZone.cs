using UnityEngine;

namespace SphereShotVR
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class GolfZone : MonoBehaviour
    {
        [SerializeField] private GolfRules rules = null;
        [SerializeField] private bool isHazard = false;

        private void OnTriggerEnter(Collider other) => CheckBall(other);
        private void OnTriggerStay(Collider other) => CheckBall(other);

        private void CheckBall(Collider other)
        {
            var ball = other.attachedRigidbody;
            if (ball == null)
                return;

            if (isHazard)
                rules.RegisterFall(ball);
        }
    }
}
