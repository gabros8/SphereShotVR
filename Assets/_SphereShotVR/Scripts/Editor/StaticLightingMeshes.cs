using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereShotVR.Editor
{
    internal static class StaticLightingMeshes
    {
        private const string ArtFolder = "Assets/_SphereShotVR/Art";
        private const string OutputFolder = ArtFolder + "/Lightmapping";

        [Flags]
        internal enum Repair
        {
            None = 0,
            Normals = 1,
            Uv0 = 2,
            LightmapUv = 4,
            Persistence = 8
        }

        internal static string Inspect(Mesh mesh, out Repair repair)
        {
            repair = Repair.None;
            try
            {
                if (mesh == null || mesh.vertexCount < 3)
                    return "Falta una malla con vértices.";

                Vector3[] vertices = mesh.vertices;
                if (vertices.Length != mesh.vertexCount || Array.Exists(vertices, vertex => !Finite(vertex)))
                    return "Vértices inaccesibles o inválidos.";

                var indices = new List<int>();
                for (int i = 0; i < mesh.subMeshCount; i++)
                {
                    if (mesh.GetTopology(i) != MeshTopology.Triangles)
                        return "La malla contiene topología distinta de triángulos.";
                    int[] submesh = mesh.GetIndices(i);
                    if (submesh.Length % 3 != 0 ||
                        Array.Exists(submesh, index => index < 0 || index >= vertices.Length))
                        return "Índices de triángulos inválidos.";
                    indices.AddRange(submesh);
                }

                Vector2[] uv0 = mesh.uv;
                // When UV2 is absent, Unity can already use a valid UV0 as a fallback.
                // An explicit unwrap gives editable assets a dedicated non-overlapping layout.
                Vector2[] uv2 = mesh.uv2;
                bool uv0Valid = ValidChannel(uv0, vertices.Length, false);
                bool uv2Valid = ValidChannel(uv2, vertices.Length, true);
                bool hasSurface = false;
                for (int i = 0; i < indices.Count; i += 3)
                {
                    int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                    if (Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).sqrMagnitude <= 1e-24f)
                        continue;
                    hasSurface = true;
                    uv0Valid = uv0Valid && HasUvArea(uv0[a], uv0[b], uv0[c]);
                    uv2Valid = uv2Valid && HasUvArea(uv2[a], uv2[b], uv2[c]);
                }
                if (!hasSurface)
                    return "La malla no contiene triángulos con superficie.";

                Vector3[] normals = mesh.normals;
                if (normals.Length != vertices.Length ||
                    Array.Exists(normals, normal => !Finite(normal) || normal.sqrMagnitude < 1e-10f))
                    repair |= Repair.Normals;
                if (!uv0Valid)
                    repair |= Repair.Uv0;
                if (!uv2Valid)
                    repair |= Repair.LightmapUv;
                if (!EditorUtility.IsPersistent(mesh))
                    repair |= Repair.Persistence;
                return null;
            }
            catch (Exception exception)
            {
                return $"Unity no pudo leer la malla ({exception.Message}).";
            }
        }

        private static bool SetLightmapUvs(Mesh mesh) => Unwrapping.GenerateSecondaryUVSet(mesh);

        internal static Vector2[] PlanarUvs(Vector3[] vertices, bool xz)
        {
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
                uv[i] = xz ? new Vector2(vertices[i].x, vertices[i].z) :
                    new Vector2(vertices[i].x + vertices[i].y * 0.71f, vertices[i].z + vertices[i].y * 0.41f);
            return uv;
        }

        internal static bool IsGolfRibbon(Mesh mesh) =>
            AssetDatabase.GetAssetPath(mesh).StartsWith(GolfCoursePieces.AssetFolder + "/Meshes/",
                StringComparison.Ordinal);

        internal static Mesh RepairVisual(Mesh source, Repair repair, MeshFilter filter)
        {
            string key = AssetKey(source, filter);
            string path = $"{OutputFolder}/Malla_{key}.asset";
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null)
                return CheckedMesh(saved, path);

            Mesh copy = Object.Instantiate(source);
            try
            {
                copy.name = source.name;
                if ((repair & Repair.Normals) != 0)
                    copy.RecalculateNormals();
                if ((repair & Repair.Uv0) != 0)
                    copy.uv = PlanarUvs(copy.vertices, IsGolfRibbon(source));
                if ((repair & Repair.LightmapUv) != 0 && !SetLightmapUvs(copy))
                    throw new InvalidOperationException("Unity no pudo generar UV2.");
                return SaveMesh(copy, path);
            }
            finally
            {
                if (!EditorUtility.IsPersistent(copy))
                    Object.DestroyImmediate(copy);
            }
        }

        internal static Mesh BakeCup(GolfRules rules, MeshFilter filter, string key)
        {
            string assetKey = Hash128.Compute(GlobalObjectId.GetGlobalObjectIdSlow(filter) + "|" + key).ToString();
            string path = $"{OutputFolder}/Hoyo_{assetKey}.asset";
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null)
                return CheckedMesh(saved, path);

            if (!rules.TryPrepareBakedCup(true, out MeshFilter currentFilter, out _, out string currentKey, out Mesh mesh))
                throw new InvalidOperationException("No se pudo preparar la geometría visual del hoyo.");
            try
            {
                if (currentFilter != filter || currentKey != key || !SetLightmapUvs(mesh))
                    throw new InvalidOperationException("El hoyo cambió o no se pudieron generar sus UV2.");
                return SaveMesh(mesh, path);
            }
            finally
            {
                if (!EditorUtility.IsPersistent(mesh))
                    Object.DestroyImmediate(mesh);
            }
        }

        internal static Material CupInterior(Material source)
        {
            string path = $"{OutputFolder}/Interior_{AssetKey(source, null)}.mat";
            Material saved = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (saved != null)
                return saved;

            CheckAvailable(path);
            EnsureOutputFolder();
            var material = new Material(source) { name = source.name + " · Interior del hoyo" };
            material.SetColor("_BaseColor", GolfRules.BakedCupInteriorColor);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            string problem = Inspect(mesh, out Repair remaining);
            if (problem != null || (remaining & ~Repair.Persistence) != 0)
                throw new InvalidOperationException(problem ?? $"Atributos pendientes tras generar la malla ({remaining}).");

            CheckAvailable(path);
            EnsureOutputFolder();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh CheckedMesh(Mesh mesh, string path)
        {
            if (Inspect(mesh, out Repair remaining) != null || remaining != Repair.None)
                throw new InvalidOperationException($"La copia existente necesita revisión ({path}).");
            return mesh;
        }

        private static string AssetKey(Object asset, MeshFilter filter)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            string identity = string.IsNullOrEmpty(path)
                ? $"{GlobalObjectId.GetGlobalObjectIdSlow(filter)}|{Hash128.Compute(EditorJsonUtility.ToJson(asset))}"
                : $"{GlobalObjectId.GetGlobalObjectIdSlow(asset)}|{AssetDatabase.GetAssetDependencyHash(path)}";
            return Hash128.Compute($"v1|{identity}|{asset.name}").ToString();
        }

        private static void CheckAvailable(string path)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new InvalidOperationException($"Ya existe otro asset en {path}.");
        }

        private static void EnsureOutputFolder()
        {
            if (!AssetDatabase.IsValidFolder(OutputFolder))
                AssetDatabase.CreateFolder(ArtFolder, "Lightmapping");
        }

        private static bool ValidChannel(Vector2[] channel, int vertexCount, bool lightmap) =>
            channel.Length == vertexCount && !Array.Exists(channel, uv =>
                !float.IsFinite(uv.x) || !float.IsFinite(uv.y) ||
                (lightmap && (uv.x < -0.001f || uv.y < -0.001f || uv.x > 1.001f || uv.y > 1.001f)));

        private static bool HasUvArea(Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 ab = b - a;
            Vector2 ac = c - a;
            return Mathf.Abs(ab.x * ac.y - ab.y * ac.x) > 1e-14f;
        }

        private static bool Finite(Vector3 value) =>
            float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
    }
}
