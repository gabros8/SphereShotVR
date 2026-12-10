using UnityEngine;
using UnityEngine.Rendering;

namespace SphereShotVR
{
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(LineRenderer))]
    internal sealed class XrAimGuide : MonoBehaviour
    {
        private const string ShaderResource = "SphereShotUI/AimGuide";
        private readonly Vector3[] vertices = new Vector3[5];
        private TurnCoordinator turns;
        private XRShotInput input;
        private BilliardsRules billiards;
        private LineRenderer line;
        private Material material;

        internal static void Mount(TurnCoordinator turns, XRShotInput input)
        {
            Shader shader = Resources.Load<Shader>(ShaderResource);
            if (shader == null)
            {
                Debug.LogWarning("No se encontró el shader de la flecha de apuntado XR.", turns);
                return;
            }

            var guideObject = new GameObject("Flecha de apuntado XR", typeof(LineRenderer), typeof(XrAimGuide));
            guideObject.transform.SetParent(turns.Views.transform, false);
            var guide = guideObject.GetComponent<XrAimGuide>();
            guide.turns = turns;
            guide.input = input;
            guide.billiards = turns.GetComponent<BilliardsRules>();
            guide.material = new Material(shader);

            var line = guideObject.GetComponent<LineRenderer>();
            guide.line = line;
            line.enabled = false;
            line.sharedMaterial = guide.material;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            line.positionCount = guide.vertices.Length;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.lightProbeUsage = LightProbeUsage.Off;
            line.reflectionProbeUsage = ReflectionProbeUsage.Off;
            line.widthMultiplier = 0.018f;
            line.numCapVertices = 2;
        }

        private void LateUpdate()
        {
            XRViewCoordinator views = turns.Views;
            line.enabled = turns.CanAim && views.BallViewActive && input.isActiveAndEnabled;
            if (!line.enabled)
                return;

            Vector3 direction = input.AimDirection;
            float scale = billiards != null ? billiards.TablePresentationScale.z : 1f;
            float lead = Mathf.Max(views.BallRadius + 0.03f * scale, 0.32f);
            Vector3 start = turns.Shooter.transform.position + direction * lead;
            start.y = views.Head.position.y - views.AimGuideDrop;
            Vector3 tip = start + direction * (Mathf.Lerp(0.22f, 1.5f, input.AimPower) * scale);
            Vector3 wing = Vector3.Cross(Vector3.up, direction) * (0.09f * scale);
            Vector3 arrowBase = tip - direction * (0.15f * scale);

            vertices[0] = start;
            vertices[1] = tip;
            vertices[2] = arrowBase + wing;
            vertices[3] = arrowBase - wing;
            vertices[4] = tip;
            line.SetPositions(vertices);
        }

        private void OnDestroy() => Destroy(material);
    }
}
