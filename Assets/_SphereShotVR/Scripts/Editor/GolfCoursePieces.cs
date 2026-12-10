using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SphereShotVR.Editor
{
    internal sealed class GolfCoursePieces
    {
        internal const string AssetFolder = "Assets/_SphereShotVR/Art/GolfAdvanced";
        private readonly Dictionary<string, GameObject> modules = new();
        private readonly float diameter;
        private readonly PhysicsMaterial grass;
        private readonly PhysicsMaterial rails;

        internal GolfCoursePieces(float diameter, PhysicsMaterial grass, PhysicsMaterial rails)
        {
            this.diameter = diameter;
            this.grass = grass;
            this.rails = rails;
            EnsureFolder("Assets/_SphereShotVR", "Art");
            EnsureFolder("Assets/_SphereShotVR/Art", "GolfAdvanced");
            EnsureFolder(AssetFolder, "Modules");
            EnsureFolder(AssetFolder, "Meshes");
            EnsureFolder(AssetFolder, "Materials");
            foreach (string module in new[] { "Suelo", "Muro", "Rampa", "Puente", "Bloque", "Checkpoint", "Vacio" })
                modules.Add(module, LoadModule(module));
        }

        internal Vector3 World(Vector3 position) => position * diameter;

        internal Material Material(string name, Color color)
        {
            string path = $"{AssetFolder}/Materials/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.12f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal BoxCollider Module(string kind, string name, Transform physicsRoot, Transform artRoot,
            Vector3 position, Vector3 size, Quaternion rotation, Material material, out MeshRenderer renderer)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(modules[kind], physicsRoot);
            piece.name = name;
            piece.transform.SetPositionAndRotation(World(position), rotation);
            piece.transform.localScale = World(size);

            var collider = piece.GetComponent<BoxCollider>();
            if (!collider.isTrigger)
                collider.sharedMaterial = kind is "Muro" or "Bloque" ? rails : grass;

            renderer = null;
            if (artRoot != null && material != null)
            {
                var art = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(art.GetComponent<Collider>());
                art.name = name;
                art.transform.SetParent(artRoot, false);
                art.transform.SetPositionAndRotation(World(position), rotation);
                art.transform.localScale = World(size);
                renderer = art.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return collider;
        }

        internal BoxCollider Platform(string name, Transform physics, Transform art, Vector3 position, float width,
            float depth, Material material)
        {
            return Module("Suelo", name, physics, art, position + Vector3.down * 0.34f,
                new Vector3(width, 0.68f, depth), Quaternion.identity, material, out _);
        }

        internal void Straight(string kind, string name, Transform physics, Transform art, Vector3 from, Vector3 to,
            float width, Material material)
        {
            Quaternion rotation = Quaternion.LookRotation(to - from, Vector3.up);
            Vector3 center = (from + to) * 0.5f - rotation * Vector3.up * 0.34f;
            Module(kind, name, physics, art, center, new Vector3(width, 0.68f, Vector3.Distance(from, to)),
                rotation, material, out _);
        }

        internal void Rail(string name, Transform physics, Transform art, Vector3 from, Vector3 to, Material material)
        {
            Quaternion rotation = Quaternion.LookRotation(to - from, Vector3.up);
            Module("Muro", name, physics, art, (from + to) * 0.5f + Vector3.up * 0.52f,
                new Vector3(0.45f, 1.1f, Vector3.Distance(from, to) + 0.10f), rotation, material, out _);
        }

        internal void Ribbon(string name, Transform physics, Transform art, Vector3[] path, float width,
            Material material, Material railMaterial, bool railFirst = true, bool railLast = true)
        {
            var left = new Vector3[path.Length];
            var right = new Vector3[path.Length];
            var vertices = new Vector3[path.Length * 2];
            var triangles = new int[(path.Length - 1) * 6];
            for (int i = 0; i < path.Length; i++)
            {
                Vector3 before = i == 0 ? path[1] - path[0] : path[i] - path[i - 1];
                Vector3 after = i == path.Length - 1 ? before : path[i + 1] - path[i];
                Vector3 a = Vector3.Cross(Vector3.up, before).normalized;
                Vector3 b = Vector3.Cross(Vector3.up, after).normalized;
                Vector3 bisector = (a + b).normalized;
                Vector3 offset = bisector * (width * 0.5f / Mathf.Max(0.5f, Vector3.Dot(a, bisector)));
                left[i] = path[i] - offset;
                right[i] = path[i] + offset;
                vertices[i * 2] = World(left[i]);
                vertices[i * 2 + 1] = World(right[i]);
                if (i == path.Length - 1)
                    continue;

                int v = i * 2;
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 2;
                triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.uv = StaticLightingMeshes.PlanarUvs(vertices, true);
            string pathName = $"{AssetFolder}/Meshes/{physics.name}_{name}.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(pathName);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, pathName);
                saved = mesh;
            }
            else
            {
                EditorUtility.CopySerialized(mesh, saved);
                EditorUtility.SetDirty(saved);
                Object.DestroyImmediate(mesh);
            }

            var surface = new GameObject(name, typeof(MeshCollider));
            surface.transform.SetParent(physics, false);
            var collider = surface.GetComponent<MeshCollider>();
            collider.sharedMaterial = grass;
            collider.sharedMesh = saved;

            var visible = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            visible.transform.SetParent(art, false);
            visible.GetComponent<MeshFilter>().sharedMesh = saved;
            var renderer = visible.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (railMaterial == null)
                return;
            for (int i = 0; i < path.Length - 1; i++)
            {
                if ((i == 0 && !railFirst) || (i == path.Length - 2 && !railLast))
                    continue;
                Rail("Borde izquierda " + i, physics, art, left[i], left[i + 1], railMaterial);
                Rail("Borde derecha " + i, physics, art, right[i], right[i + 1], railMaterial);
            }
        }

        private static GameObject LoadModule(string name)
        {
            string path = $"{AssetFolder}/Modules/{name}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                return prefab;

            var template = new GameObject(name, typeof(BoxCollider));
            var collider = template.GetComponent<BoxCollider>();
            collider.isTrigger = name is "Checkpoint" or "Vacio";
            prefab = PrefabUtility.SaveAsPrefabAsset(template, path);
            Object.DestroyImmediate(template);
            return prefab;
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
