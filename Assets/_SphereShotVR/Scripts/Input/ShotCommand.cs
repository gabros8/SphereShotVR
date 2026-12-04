using UnityEngine;

namespace SphereShotVR
{
    public readonly struct ShotCommand
    {
        public Vector3 Direction { get; }
        public float Power { get; }

        private ShotCommand(Vector3 direction, float power)
        {
            Direction = direction;
            Power = power;
        }

        public static bool TryCreate(Vector3 direction, float power, out ShotCommand command)
        {
            command = default;
            direction.y = 0f;
            float lengthSquared = direction.sqrMagnitude;
            if (!float.IsFinite(lengthSquared) || lengthSquared < 0.000001f || !float.IsFinite(power) || power <= 0f)
                return false;

            command = new ShotCommand(direction / Mathf.Sqrt(lengthSquared), Mathf.Clamp01(power));
            return true;
        }
    }
}
