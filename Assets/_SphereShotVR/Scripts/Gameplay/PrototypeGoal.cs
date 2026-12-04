using UnityEngine;

namespace SphereShotVR
{
    [RequireComponent(typeof(Collider))]
    public sealed class PrototypeGoal : MonoBehaviour
    {
        [SerializeField] private TurnCoordinator turns = null;

        private void OnTriggerEnter(Collider other)
        {
            if (other.attachedRigidbody != null && other.attachedRigidbody.gameObject == turns.gameObject)
                turns.MarkVictory();
        }
    }
}
