using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SphereShotVR.Editor
{
    public sealed class BilliardsRackPlayModeTests
    {
        [UnityTest]
        public IEnumerator ExistingSceneLoadsAPlayableRack()
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(GameSceneNavigation.BilliardsPrototype, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var rules = Object.FindAnyObjectByType<BilliardsRules>();
            Assert.That(rules, Is.Not.Null);
            Assert.That(rules.RemainingColoredBalls, Is.EqualTo(14));

            Rigidbody[] balls = rules.transform.parent.GetComponentsInChildren<Rigidbody>();
            Assert.That(balls.Length, Is.EqualTo(16));
            float diameter = rules.GetComponent<SphereCollider>().bounds.size.x;
            Assert.That(diameter, Is.EqualTo(0.05715f).Within(0.0001f));
            AssertCushionDimensions();
            Rigidbody black = null;
            float frontZ = float.PositiveInfinity;
            foreach (Rigidbody ball in balls)
            {
                if (ball.gameObject == rules.gameObject)
                    continue;
                frontZ = Mathf.Min(frontZ, ball.position.z);
                if (ball.name.StartsWith("Bola 8 "))
                    black = ball;
            }

            Assert.That(black, Is.Not.Null);
            Assert.That(black.position.x, Is.EqualTo(0f).Within(0.01f));
            Assert.That(black.position.z - frontZ, Is.EqualTo((diameter + 0.0015f) * Mathf.Sqrt(3f)).Within(0.002f));
            for (int i = 0; i < balls.Length; i++)
                for (int j = i + 1; j < balls.Length; j++)
                    Assert.That(Vector3.Distance(balls[i].position, balls[j].position), Is.GreaterThanOrEqualTo(diameter + 0.001f));

            var initialPositions = new Vector3[balls.Length];
            for (int i = 0; i < balls.Length; i++)
                initialPositions[i] = balls[i].position;

            for (int step = 0; step < 5; step++)
                yield return new WaitForFixedUpdate();

            for (int i = 0; i < balls.Length; i++)
            {
                Assert.That(Vector3.Distance(balls[i].position, initialPositions[i]), Is.LessThan(0.0005f));
                if (balls[i].gameObject != rules.gameObject)
                    Assert.That(balls[i].isKinematic, Is.True);
            }

        }

        private static void AssertCushionDimensions()
        {
            var rails = GameObject.Find("Mesa/PhysicsRoot/Bandas");
            Assert.That(rails, Is.Not.Null);
            float left = float.NegativeInfinity, right = float.PositiveInfinity;
            float head = float.NegativeInfinity, foot = float.PositiveInfinity;
            foreach (BoxCollider rail in rails.GetComponentsInChildren<BoxCollider>())
            {
                Bounds bounds = rail.bounds;
                if (rail.name == "Banda lateral")
                {
                    if (bounds.center.x < 0f)
                        left = Mathf.Max(left, bounds.max.x);
                    else
                        right = Mathf.Min(right, bounds.min.x);
                }
                else if (rail.name == "Banda corta")
                {
                    if (bounds.center.z < 0f)
                        head = Mathf.Max(head, bounds.max.z);
                    else
                        foot = Mathf.Min(foot, bounds.min.z);
                }
            }

            Assert.That(right - left, Is.EqualTo(1.27f).Within(0.001f));
            Assert.That(foot - head, Is.EqualTo(2.54f).Within(0.001f));
        }

        [UnityTearDown]
        public IEnumerator ReturnToEditMode()
        {
            if (Application.isPlaying)
                yield return new ExitPlayMode();
        }
    }
}
