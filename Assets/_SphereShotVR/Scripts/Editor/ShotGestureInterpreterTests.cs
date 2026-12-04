using NUnit.Framework;
using UnityEngine;

namespace SphereShotVR.Editor
{
    public sealed class ShotGestureInterpreterTests
    {
        [TestCase(1.5f, 0f)]
        [TestCase(25f, 25f)]
        [TestCase(60f, 45f)]
        [TestCase(-60f, -45f)]
        public void YawAppliesDeadzoneAndClamps(float degrees, float expected)
        {
            Assert.That(ShotGestureInterpreter.CalculateYaw(degrees), Is.EqualTo(expected).Within(0.001f));
        }

        [TestCase(1f, 45f)]
        [TestCase(-1f, -45f)]
        [TestCase(0f, 0f)]
        public void HeadingUsesTheHorizontalPlane(float side, float expected)
        {
            Assert.That(ShotGestureInterpreter.TryGetYaw(Vector3.forward, new Vector3(side, -2f, 1f), out var yaw), Is.True);
            Assert.That(yaw, Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void VerticalHeadingHasNoYaw()
        {
            Assert.That(ShotGestureInterpreter.TryGetYaw(Vector3.forward, Vector3.up, out _), Is.False);
        }

        [TestCase(-0.12f, 0f)]
        [TestCase(0.03f, 0f)]
        [TestCase(0.165f, 0.5f)]
        [TestCase(0.45f, 1f)]
        public void PowerUsesPullbackDeadzoneAndRange(float pullback, float expected)
        {
            Assert.That(ShotGestureInterpreter.CalculatePower(pullback), Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void GestureBelowMinimumPowerIsRejected()
        {
            Assert.That(ShotGestureInterpreter.TryCreateShot(Vector3.forward, 0.1f, 0.04f, out _), Is.False);
        }

        [Test]
        public void CommandNormalizesDirectionInHorizontalPlaneAndClampsPower()
        {
            Assert.That(ShotCommand.TryCreate(new Vector3(3f, 7f, 4f), 2f, out var command), Is.True);
            Assert.That(command.Direction, Is.EqualTo(new Vector3(0.6f, 0f, 0.8f)));
            Assert.That(command.Power, Is.EqualTo(1f));
        }

        [Test]
        public void CommandRejectsZeroPowerAndVerticalDirection()
        {
            Assert.That(ShotCommand.TryCreate(Vector3.forward, 0f, out _), Is.False);
            Assert.That(ShotCommand.TryCreate(Vector3.up, 1f, out _), Is.False);
        }
    }
}
