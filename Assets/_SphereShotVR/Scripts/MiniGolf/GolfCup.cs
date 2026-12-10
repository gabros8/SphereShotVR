using System.Collections.Generic;
using UnityEngine;

namespace SphereShotVR
{
    internal sealed class GolfCup : MonoBehaviour
    {
        private const float Radius = 0.43f;
        private const float Depth = 0.42f;
        private const float LipWidth = 0.035f;
        private const int Sides = 32;

        private Mesh surfaceMesh;
        private Vector3 center;

        internal Vector3 Position => transform.TransformPoint(center);

        internal static readonly Color InteriorColor = new(0.025f, 0.085f, 0.065f);
        private const string BakedVisualPrefix = "Plataforma y copa de Mini Golf [GI] ";

        internal static bool IsBakedVisual(Mesh mesh, string key = null) =>
            mesh != null && (key == null
                ? mesh.name.StartsWith(BakedVisualPrefix, System.StringComparison.Ordinal)
                : mesh.name == BakedVisualPrefix + key);

        private struct Surface
        {
            internal Vector3 Origin;
            internal Quaternion Rotation;
            internal Vector2 Center;
            internal Vector2 Half;
            internal float Thickness;

            internal Matrix4x4 ToLocal(Transform visual) =>
                visual.worldToLocalMatrix * Matrix4x4.TRS(Origin, Rotation, Vector3.one);

            internal string Key(Transform visual)
            {
                var hash = Hash128.Compute("cup-v1");
                hash.Append(Quantize(Center.x));
                hash.Append(Quantize(Center.y));
                hash.Append(Quantize(Half.x));
                hash.Append(Quantize(Half.y));
                hash.Append(Quantize(Thickness));
                Matrix4x4 matrix = ToLocal(visual);
                for (int i = 0; i < 16; i++)
                    hash.Append(Quantize(matrix[i]));
                return hash.ToString();
            }

            private static int Quantize(float value) => Mathf.RoundToInt(value * 100000f);
        }

        internal static GolfCup Install(BoxCollider anchor, BoxCollider surfaceOverride = null,
            MeshRenderer surfaceArt = null, MeshRenderer markerArt = null, Transform artRoot = null)
        {
            if (anchor == null)
                return null;

            ResolvePlatform(anchor, surfaceOverride, surfaceArt, markerArt, out BoxCollider original,
                out MeshRenderer renderer, out MeshRenderer marker, out Transform track);
            if (original == null || renderer == null)
            {
                Debug.LogError("Golf necesita la plataforma alta para formar el hoyo.", anchor);
                return null;
            }

            if (!TryGetSurface(anchor, original, out Surface geometry))
            {
                Debug.LogError("La meta debe estar dentro de la plataforma, con espacio para el borde del hoyo.", anchor);
                return null;
            }

            var replacement = new GameObject("Plataforma con hoyo", typeof(MeshCollider), typeof(GolfCup));
            replacement.layer = original.gameObject.layer;
            replacement.transform.SetPositionAndRotation(geometry.Origin, geometry.Rotation);
            replacement.transform.SetParent(track, true);

            var cup = replacement.GetComponent<GolfCup>();
            cup.center = Point(geometry.Center);
            cup.surfaceMesh = BuildSurface(geometry.Center, geometry.Half, geometry.Thickness);
            bool useBakedVisual = renderer.enabled && renderer.TryGetComponent(out MeshFilter filter) &&
                IsBakedVisual(filter.sharedMesh) && IsBakedVisual(filter.sharedMesh, geometry.Key(renderer.transform));
            if (!useBakedVisual)
            {
                GameObject visual = replacement;
                if (artRoot != null)
                {
                    visual = new GameObject("Visual del hoyo");
                    visual.transform.SetParent(artRoot, false);
                    visual.transform.SetPositionAndRotation(geometry.Origin, geometry.Rotation);
                }

                visual.AddComponent<MeshFilter>().sharedMesh = cup.surfaceMesh;
                var cupRenderer = visual.AddComponent<MeshRenderer>();
                Material turf = renderer.sharedMaterial;
                Material lip = marker != null ? marker.sharedMaterial : turf;
                cupRenderer.sharedMaterials = new[] { turf, lip, turf };
                var inside = new MaterialPropertyBlock();
                inside.SetColor("_BaseColor", InteriorColor);
                cupRenderer.SetPropertyBlock(inside, 2);
                renderer.enabled = false;
            }

            var surfaceCollider = replacement.GetComponent<MeshCollider>();
            surfaceCollider.sharedMaterial = original.sharedMaterial;
            surfaceCollider.sharedMesh = cup.surfaceMesh;

            original.enabled = false;
            if (marker != null)
                marker.enabled = false;
            anchor.enabled = false;
            return cup;
        }

        private static void ResolvePlatform(BoxCollider anchor, BoxCollider surfaceOverride,
            MeshRenderer surfaceArt, MeshRenderer markerArt, out BoxCollider original,
            out MeshRenderer renderer, out MeshRenderer marker, out Transform track)
        {
            original = surfaceOverride;
            renderer = surfaceArt;
            marker = markerArt;
            track = original != null ? original.transform.parent : null;
            if (original != null)
                return;

            foreach (GameObject root in anchor.gameObject.scene.GetRootGameObjects())
                if (root.name == "Pista")
                {
                    track = root.transform;
                    break;
                }

            Transform oldSurface = track != null ? track.Find("Plataforma alta") : null;
            if (oldSurface == null)
                return;

            original = oldSurface.GetComponent<BoxCollider>();
            renderer = oldSurface.GetComponent<MeshRenderer>();
            marker = track.Find("Marca de meta")?.GetComponent<MeshRenderer>();
        }

        private static bool TryGetSurface(BoxCollider anchor, BoxCollider original, out Surface geometry)
        {
            Transform platform = original.transform;
            Vector3 scale = platform.lossyScale;
            Vector3 size = Vector3.Scale(original.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            Vector3 surface = platform.TransformPoint(original.center) + platform.up * (size.y * 0.5f);
            Vector3 localGoal = Quaternion.Inverse(platform.rotation) * (anchor.bounds.center - surface);
            geometry = new Surface
            {
                Origin = surface,
                Rotation = platform.rotation,
                Center = new Vector2(localGoal.x, localGoal.z),
                Half = new Vector2(size.x, size.z) * 0.5f,
                Thickness = size.y
            };
            return Mathf.Abs(geometry.Center.x) + Radius + LipWidth < geometry.Half.x &&
                Mathf.Abs(geometry.Center.y) + Radius + LipWidth < geometry.Half.y;
        }

#if UNITY_EDITOR
        internal static bool TryPrepareBakedVisual(BoxCollider anchor, BoxCollider surfaceOverride,
            MeshRenderer surfaceArt, MeshRenderer markerArt, bool createMesh, out MeshFilter filter,
            out MeshRenderer marker, out string key, out Mesh mesh)
        {
            filter = null;
            marker = null;
            key = null;
            mesh = null;
            if (anchor == null)
                return false;

            ResolvePlatform(anchor, surfaceOverride, surfaceArt, markerArt, out BoxCollider original,
                out MeshRenderer renderer, out marker, out _);
            if (renderer == null || !renderer.TryGetComponent(out filter) || original == null ||
                !anchor.enabled || !anchor.gameObject.activeInHierarchy ||
                !TryGetSurface(anchor, original, out Surface geometry))
                return false;

            Matrix4x4 toLocal = geometry.ToLocal(filter.transform);
            if (!(toLocal.determinant > 0f))
                return false;
            key = geometry.Key(filter.transform);
            if (!createMesh)
                return true;

            mesh = BuildSurface(geometry.Center, geometry.Half, geometry.Thickness);
            mesh.name = BakedVisualPrefix + key;
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 vertex = vertices[i];
                Vector3 normal = normals[i];
                uv[i] = Mathf.Abs(normal.y) > 0.5f
                    ? new Vector2(vertex.x, vertex.z)
                    : new Vector2(Mathf.Abs(normal.x) > Mathf.Abs(normal.z) ? vertex.z : vertex.x, vertex.y);
                vertices[i] = toLocal.MultiplyPoint3x4(vertex);
            }

            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return true;
        }
#endif

        internal bool ContainsBall(Vector3 ballPosition, float ballRadius)
        {
            Vector3 offset = transform.InverseTransformPoint(ballPosition) - center;
            float clearance = Radius - ballRadius * 0.8f;
            return clearance > 0f && offset.y <= -ballRadius && offset.y >= -Depth - 0.03f &&
                offset.x * offset.x + offset.z * offset.z <= clearance * clearance;
        }

        private void OnDestroy()
        {
            if (surfaceMesh != null)
                Destroy(surfaceMesh);
        }

        private static Mesh BuildSurface(Vector2 center, Vector2 half, float platformDepth)
        {
            var angles = new List<float>(Sides + 4);
            const float fullTurn = Mathf.PI * 2f;
            for (int i = 0; i < Sides; i++)
                angles.Add(fullTurn * i / Sides);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector2 direction = new Vector2(half.x * side, half.y * end) - center;
                    angles.Add(Mathf.Repeat(Mathf.Atan2(direction.y, direction.x), fullTurn));
                }
            }
            angles.Sort();

            var vertices = new List<Vector3>();
            var turf = new List<int>();
            var lip = new List<int>();
            var inside = new List<int>();
            for (int i = 0; i < angles.Count; i++)
            {
                float next = i + 1 < angles.Count ? angles[i + 1] : angles[0] + fullTurn;
                if (next - angles[i] < 0.0001f)
                    continue;

                Vector2 a = new Vector2(Mathf.Cos(angles[i]), Mathf.Sin(angles[i]));
                Vector2 b = new Vector2(Mathf.Cos(next), Mathf.Sin(next));
                Vector3 edgeA = OnRectangle(center, half, a);
                Vector3 edgeB = OnRectangle(center, half, b);
                Vector3 lipA = Point(center + a * (Radius + LipWidth));
                Vector3 lipB = Point(center + b * (Radius + LipWidth));
                Vector3 mouthA = Point(center + a * Radius);
                Vector3 mouthB = Point(center + b * Radius);
                Vector3 bottomA = mouthA + Vector3.down * Depth;
                Vector3 bottomB = mouthB + Vector3.down * Depth;

                AddQuad(vertices, turf, edgeA, lipA, lipB, edgeB);
                AddQuad(vertices, turf, edgeA, edgeB, edgeB + Vector3.down * platformDepth, edgeA + Vector3.down * platformDepth);
                AddQuad(vertices, lip, lipA, mouthA, mouthB, lipB);
                AddQuad(vertices, inside, mouthA, bottomA, bottomB, mouthB);
                int start = vertices.Count;
                vertices.Add(Point(center) + Vector3.down * Depth);
                vertices.Add(bottomB);
                vertices.Add(bottomA);
                inside.Add(start);
                inside.Add(start + 1);
                inside.Add(start + 2);
            }

            var mesh = new Mesh { name = "Plataforma y copa de Mini Golf", subMeshCount = 3 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(turf, 0);
            mesh.SetTriangles(lip, 1);
            mesh.SetTriangles(inside, 2);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 OnRectangle(Vector2 center, Vector2 half, Vector2 direction)
        {
            float dx = Mathf.Abs(direction.x) > 0.00001f
                ? ((direction.x > 0f ? half.x : -half.x) - center.x) / direction.x : float.PositiveInfinity;
            float dz = Mathf.Abs(direction.y) > 0.00001f
                ? ((direction.y > 0f ? half.y : -half.y) - center.y) / direction.y : float.PositiveInfinity;
            return Point(center + direction * Mathf.Min(dx, dz));
        }

        private static Vector3 Point(Vector2 flat) => new Vector3(flat.x, 0f, flat.y);

        private static void AddQuad(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }
    }
}
