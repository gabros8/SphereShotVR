using System.Collections.Generic;
using UnityEngine;

namespace SphereShotVR
{
    internal static class BilliardsRack
    {
        internal const float BallDiameter = 0.05715f;
        internal const float PlayingWidth = 1.27f;
        internal const float PlayingLength = 2.54f;
        internal const float BallContactOffset = 0.0005f;
        internal const float RackGap = 0.0015f;

        private static readonly int[] Order = { 1, 9, 2, 3, 8, 10, 11, 4, 12, 5, 6, 13, 7, 14, 15 };
        private static readonly Color32[] Colors =
        {
            new(242, 190, 45, 255), new(44, 102, 204, 255), new(218, 57, 46, 255),
            new(116, 64, 155, 255), new(244, 128, 39, 255), new(43, 142, 91, 255),
            new(129, 47, 50, 255), new(25, 26, 31, 255)
        };
        private static readonly string[] Digits =
        {
            "111101101101111", "010110010010111", "111001111100111", "111001111001111",
            "101101111001001", "111100111001111", "111100111101111", "111001010010010",
            "111101111101111", "111101111001111"
        };

        internal static Transform ArrangeTable(GameObject[] roots)
        {
            foreach (var root in roots)
            {
                if (root.name != "Mesa")
                    continue;

                Transform table = root.transform;
                Transform physics = FindOrCreate(table, "PhysicsRoot");
                Transform visual = FindOrCreate(table, "VisualRoot");
                foreach (string section in new[] { "Paño", "Bandas", "Troneras" })
                {
                    Transform part = table.Find(section);
                    if (part != null)
                        part.SetParent(physics, true);
                }

                if (visual.GetComponentInChildren<Renderer>() != null)
                    foreach (MeshRenderer renderer in physics.GetComponentsInChildren<MeshRenderer>())
                        renderer.enabled = false;

                return physics;
            }

            return null;
        }

        internal static bool TryGetPlayingBounds(Transform physics, float surfaceY, out Bounds bounds)
        {
            bounds = default;
            Transform rails = physics.Find("Bandas");
            if (rails == null)
                return false;

            Vector3 origin = physics.position;
            float left = float.NegativeInfinity, right = float.PositiveInfinity;
            float head = float.NegativeInfinity, foot = float.PositiveInfinity;
            foreach (BoxCollider rail in rails.GetComponentsInChildren<BoxCollider>())
            {
                Bounds railBounds = rail.bounds;
                if (rail.name == "Banda lateral")
                {
                    if (railBounds.center.x < origin.x)
                        left = Mathf.Max(left, railBounds.max.x);
                    else
                        right = Mathf.Min(right, railBounds.min.x);
                }
                else if (rail.name == "Banda corta")
                {
                    if (railBounds.center.z < origin.z)
                        head = Mathf.Max(head, railBounds.max.z);
                    else
                        foot = Mathf.Min(foot, railBounds.min.z);
                }
            }

            if (!float.IsFinite(left) || !float.IsFinite(right) || !float.IsFinite(head) || !float.IsFinite(foot) ||
                left >= right || head >= foot)
                return false;

            bounds.SetMinMax(new Vector3(left, surfaceY, head), new Vector3(right, surfaceY, foot));
            return true;
        }

        internal static void SetBallSize(Rigidbody body)
        {
            SphereCollider sphere = body.GetComponent<SphereCollider>();
            Vector3 scale = body.transform.lossyScale;
            float diameter = sphere.radius * 2f * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            body.transform.localScale *= BallDiameter / diameter;
            sphere.contactOffset = BallContactOffset;
        }

        private static Transform FindOrCreate(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
                return child;
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        internal static Vector3[] Positions(Bounds bed, float radius, Vector3 footSpot)
        {
            var positions = new Vector3[15];
            float spacing = radius * 2f + RackGap;
            int index = 0;
            for (int row = 0; row < 5; row++)
            {
                for (int column = 0; column <= row; column++)
                {
                    positions[Order[index++] - 1] = new Vector3(
                        bed.center.x + (column - row * 0.5f) * spacing,
                        footSpot.y, footSpot.z + row * spacing * Mathf.Sqrt(0.75f));
                }
            }
            return positions;
        }

        internal static Rigidbody[] Build(Rigidbody[] seeds, List<Texture2D> skins)
        {
            var balls = new Rigidbody[15];
            for (int i = 0; i < balls.Length; i++)
                balls[i] = i < seeds.Length ? seeds[i] : Object.Instantiate(seeds[0], seeds[0].transform.parent);

            for (int i = 0; i < balls.Length; i++)
            {
                Rigidbody ball = balls[i];
                int number = i + 1;
                ball.name = number == 8 ? "Bola 8 · Negra" : $"Bola {number} · {(number < 8 ? "Lisa" : "Rayada")}";
                SetBallSize(ball);

                Texture2D skin = MakeSkin(number);
                skins.Add(skin);
                var properties = new MaterialPropertyBlock();
                properties.SetColor("_BaseColor", Color.white);
                properties.SetTexture("_BaseMap", skin);
                ball.GetComponent<MeshRenderer>().SetPropertyBlock(properties);
            }

            return balls;
        }

        private static Texture2D MakeSkin(int number)
        {
            const int width = 192, height = 96;
            Color32 paper = new(248, 245, 232, 255);
            Color32 ink = new(20, 22, 25, 255);
            Color32 tint = Colors[number > 8 ? number - 9 : number - 1];
            var pixels = new Color32[width * height];
            string label = number.ToString();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int dx = x % 48 - 24;
                    int dy = y - 48;
                    Color32 color = number <= 8 || Mathf.Abs(dy) <= 19 ? tint : paper;
                    if (dx * dx + dy * dy <= 15 * 15)
                    {
                        color = paper;
                        int glyphX = dx + (label.Length == 1 ? 3 : 7);
                        int glyphY = (9 - dy) / 4;
                        if (glyphX >= 0 && glyphX < label.Length * 8 && dy <= 9 && glyphY < 5)
                        {
                            int glyphColumn = glyphX % 8 / 2;
                            if (glyphColumn < 3 && Digits[label[glyphX / 8] - '0'][glyphY * 3 + glyphColumn] == '1')
                                color = ink;
                        }
                    }
                    pixels[y * width + x] = color;
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true) { name = $"Bola {number}" };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
