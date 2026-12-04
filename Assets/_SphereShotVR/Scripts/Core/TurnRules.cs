using UnityEngine;

namespace SphereShotVR
{
    public abstract class TurnRules : MonoBehaviour
    {
        [SerializeField] private PhysicsMaterial railMaterial = null;

        protected void AddRailBounce(Rigidbody ball) => CourseRailBounce.Install(ball, railMaterial);

        internal abstract string Title { get; }
        internal virtual string Progress => string.Empty;
        internal virtual string PenaltyLabel => "Penalizaciones";
        public int Penalties { get; protected set; }
        public string LastEvent { get; protected set; } = string.Empty;

        internal abstract void RestartMatch();
        internal abstract bool TryResolveShot(out bool victory);
    }
}
