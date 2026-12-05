using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SphereShotVR.Editor
{
    public sealed class GolfAdvancedPlayModeTests
    {
        [UnityTest]
        public IEnumerator GeneratedSceneHasContinuousRoutesAndRealVoids()
        {
            Assume.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(GameSceneNavigation.AdvancedGolf) != null,
                "Genera Golf_Advanced antes de ejecutar la prueba.");
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(GameSceneNavigation.AdvancedGolf, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            var rules = Object.FindAnyObjectByType<GolfRules>();
            var course = Object.FindAnyObjectByType<GolfAdvancedCourse>();
            Assert.That(rules, Is.Not.Null);
            Assert.That(course, Is.Not.Null);
            Assert.That(course.CheckpointCount, Is.EqualTo(3));
            Assert.That(course.Reached, Is.Zero);
            Assert.That(Object.FindObjectsByType<Camera>().Length, Is.EqualTo(1));

            float d = rules.GetComponent<SphereCollider>().bounds.size.x;
            AssertSupport(-5.77f, 3f, d, true);
            AssertSupport(0f, 31.99f, d, true);
            AssertSupport(0f, 32.01f, d, true);
            AssertSupport(0f, 42f, d, true);
            AssertSupport(-16.4f, 56f, d, true);
            AssertSupport(0f, 56f, d, true);
            AssertSupport(0f, 48f, d, false);
            AssertSupport(2.36f, 48f, d, true);
            AssertSupport(-2.36f, 64f, d, true);
            AssertSupport(-8f, 56f, d, false);
            AssertSupport(0f, 69f, d, true);
            AssertSupport(-3.6f, 85f, d, true);
            AssertSupport(0f, 85f, d, false);
            AssertSupport(0f, 103.98f, d, true);
            AssertSupport(0f, 104.02f, d, true);
            AssertSupport(9f, 124f, d, true);
            AssertSupport(14f, 113f, d, true);
            AssertSupport(10f, 118f, d, false);
            AssertSupport(26f, 115f, d, true);
            AssertSupport(52f, 115f, d, true, cup: true);
            AssertHoleEndsMatchWithoutCheckpoints(rules, course, d);
        }

        private static void AssertHoleEndsMatchWithoutCheckpoints(GolfRules rules, GolfAdvancedCourse course, float d)
        {
            Assert.That(Physics.Raycast(new Vector3(52f * d, 100f, 115f * d), Vector3.down,
                out RaycastHit floor, 110f, ~0, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(floor.collider.name, Is.EqualTo("Plataforma con hoyo"));

            var ball = rules.GetComponent<Rigidbody>();
            MethodInfo resolve = typeof(GolfRules).GetMethod("TryResolveShot", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(resolve, Is.Not.Null);
            Assert.That(course.Reached, Is.Zero);

            ball.position = floor.point + Vector3.up * (d + 0.42f);
            object[] above = { false };
            Assert.That(resolve.Invoke(rules, above), Is.EqualTo(true));
            Assert.That(above[0], Is.EqualTo(false));

            ball.position = floor.point + Vector3.up * (d * 0.5f);
            object[] inside = { false };
            Assert.That(resolve.Invoke(rules, inside), Is.EqualTo(true));
            Assert.That(inside[0], Is.EqualTo(true));
            Assert.That(course.Reached, Is.Zero);
        }

        private static void AssertSupport(float x, float z, float d, bool expected, bool cup = false)
        {
            bool found = Physics.Raycast(new Vector3(x * d, 100f, z * d), Vector3.down, out RaycastHit hit,
                110f, ~0, QueryTriggerInteraction.Ignore);
            Assert.That(found, Is.EqualTo(expected), $"Soporte en ({x}, {z}) D");
            if (cup)
                Assert.That(hit.collider.name, Is.EqualTo("Plataforma con hoyo"));
        }

        [UnityTearDown]
        public IEnumerator ReturnToEditMode()
        {
            if (Application.isPlaying)
                yield return new ExitPlayMode();
        }
    }
}
