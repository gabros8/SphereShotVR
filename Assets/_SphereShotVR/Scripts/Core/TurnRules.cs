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

        internal virtual bool ReadyForShot => true;
        internal virtual TurnState ResolvedState => TurnState.Planning;
        internal virtual void ShotStarted() { }
        internal virtual bool TryContinue(bool rerack) => false;
        internal virtual bool TryTakePlanningPlacement(out Vector3 destination, out System.Action placement)
        {
            destination = default;
            placement = null;
            return false;
        }
        internal abstract void RestartMatch();
        internal abstract bool TryResolveShot(out bool victory);
    }
}
