using UnityEngine;
using UnityEngine.XR;

namespace SphereShotVR
{
    public interface IXrHapticService
    {
        bool TryPulse(XRNode hand, float amplitude, float duration);
    }

    public sealed class XrHapticService : IXrHapticService
    {
        public bool TryPulse(XRNode hand, float amplitude, float duration)
        {
            if ((hand != XRNode.LeftHand && hand != XRNode.RightHand) || amplitude <= 0f || duration <= 0f ||
                !float.IsFinite(amplitude) || !float.IsFinite(duration))
                return false;

            InputDevice device = InputDevices.GetDeviceAtXRNode(hand);
            return device.isValid &&
                device.TryGetHapticCapabilities(out HapticCapabilities capabilities) &&
                capabilities.supportsImpulse && capabilities.numChannels > 0 &&
                device.SendHapticImpulse(0, Mathf.Clamp01(amplitude), duration);
        }
    }
}
