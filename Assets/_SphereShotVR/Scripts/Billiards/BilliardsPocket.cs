using UnityEngine;

namespace SphereShotVR
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class BilliardsPocket : MonoBehaviour
    {
        [SerializeField] private BilliardsRules rules = null;

        private void OnTriggerEnter(Collider other) => CheckBall(other);
        private void OnTriggerStay(Collider other) => CheckBall(other);

        private void CheckBall(Collider other)
        {
            if (other.attachedRigidbody != null)
                rules.Pocket(other.attachedRigidbody, transform.position);
        }
    }
}
