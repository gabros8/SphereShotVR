using UnityEngine;

namespace SphereShotVR
{
    public static class ShotGestureInterpreter
    {
        public const float MaxYaw = 45f;
        public const float MinGesturePower = 0.08f;
        private const float YawDeadzone = 2f;
        private const float MaxPullback = 0.30f;
        private const float PullbackDeadzone = 0.03f;

        public static float CalculateYaw(float degrees)
        {
            return Mathf.Abs(degrees) <= YawDeadzone ? 0f : Mathf.Clamp(degrees, -MaxYaw, MaxYaw);
        }

        public static bool TryGetYaw(Vector3 startForward, Vector3 currentForward, out float yaw)
        {
            yaw = 0f;
            startForward.y = currentForward.y = 0f;
            if (startForward.sqrMagnitude < 0.0001f || currentForward.sqrMagnitude < 0.0001f)
                return false;

            float crossY = startForward.z * currentForward.x - startForward.x * currentForward.z;
            float dot = Vector3.Dot(startForward, currentForward);
            yaw = CalculateYaw(Mathf.Atan2(crossY, dot) * Mathf.Rad2Deg);
            return true;
        }

        public static float CalculatePower(float pullback)
        {
            return Mathf.InverseLerp(PullbackDeadzone, MaxPullback, pullback);
        }

        public static bool TryCreateShot(Vector3 forward, float yaw, float pullback, out ShotCommand command)
        {
            command = default;
            if (!float.IsFinite(yaw) || !float.IsFinite(pullback))
                return false;

            float power = CalculatePower(pullback);
            return power >= MinGesturePower &&
                ShotCommand.TryCreate(DirectionAtYaw(forward, CalculateYaw(yaw)), power, out command);
        }

        public static Vector3 DirectionAtYaw(Vector3 forward, float yaw)
        {
            return Quaternion.AngleAxis(yaw, Vector3.up) * forward;
        }
    }
}
