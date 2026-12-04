using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SphereShotVR
{
    internal static class SpatialUiArt
    {
        internal static readonly Color32 Deep = new Color32(22, 35, 44, 255);
        internal static readonly Color32 Surface = new Color32(34, 52, 64, 255);
        internal static readonly Color32 Raised = new Color32(45, 67, 81, 255);
        internal static readonly Color32 Stroke = new Color32(82, 103, 119, 255);
        internal static readonly Color32 Ink = new Color32(247, 244, 236, 255);
        internal static readonly Color32 Secondary = new Color32(199, 211, 218, 255);
        internal static readonly Color32 Emerald = new Color32(73, 196, 160, 255);
        internal static readonly Color32 Gold = new Color32(216, 181, 108, 255);
        internal static readonly Color32 Mint = new Color32(121, 218, 206, 255);
        internal static readonly Color32 Coral = new Color32(255, 170, 144, 255);
        internal static readonly Color32 Yellow = new Color32(244, 207, 120, 255);
        internal static readonly Color32 Wood = new Color32(98, 62, 40, 255);

        private static readonly Dictionary<string, Sprite> glyphs = new Dictionary<string, Sprite>();
        private static Sprite panel;
        private static Sprite button;

        internal static void Round(Image image, bool large)
        {
            if (large && panel == null)
                panel = RoundedSprite(22);
            if (!large && button == null)
                button = RoundedSprite(14);

            image.sprite = large ? panel : button;
            image.type = Image.Type.Sliced;
        }

        internal static void Rect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        internal static Image AddImage(Transform parent, string name)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.raycastTarget = false;
            return image;
        }

        private static Sprite RoundedSprite(int radius)
        {
            const int size = 64;
            float center = size * 0.5f;
            float inset = center - radius;
            return MakeSprite(size, radius + 2, (x, y) =>
            {
                var outside = new Vector2(Mathf.Max(0f, Mathf.Abs(x - center) - inset),
                    Mathf.Max(0f, Mathf.Abs(y - center) - inset));
                return Mathf.Clamp01(radius + 0.5f - outside.magnitude);
            });
        }

        internal static Sprite Glyph(string name)
        {
            if (glyphs.TryGetValue(name, out Sprite sprite) && sprite != null)
                return sprite;

            Vector4[] strokes = name switch
            {
                "golf" => new[] { new Vector4(16, 5, 16, 30), new Vector4(16, 30, 28, 25), new Vector4(28, 25, 16, 20), new Vector4(9, 5, 23, 5) },
                "pause" => new[] { new Vector4(12, 7, 12, 25), new Vector4(20, 7, 20, 25) },
                "back" => new[] { new Vector4(8, 16, 25, 16), new Vector4(8, 16, 16, 24), new Vector4(8, 16, 16, 8) },
                "settings" => new[] { new Vector4(6, 8, 26, 8), new Vector4(6, 16, 26, 16), new Vector4(6, 24, 26, 24), new Vector4(13, 5, 13, 11), new Vector4(21, 13, 21, 19), new Vector4(11, 21, 11, 27) },
                "restart" => new[] { new Vector4(9, 25, 23, 25), new Vector4(23, 25, 27, 20), new Vector4(27, 20, 27, 12), new Vector4(27, 12, 23, 7), new Vector4(23, 7, 11, 7), new Vector4(9, 25, 15, 30), new Vector4(9, 25, 15, 20) },
                "plus" => new[] { new Vector4(7, 16, 25, 16), new Vector4(16, 7, 16, 25) },
                "minus" => new[] { new Vector4(7, 16, 25, 16) },
                "play" => new[] { new Vector4(10, 25, 25, 16), new Vector4(25, 16, 10, 7), new Vector4(10, 7, 10, 25) },
                _ => System.Array.Empty<Vector4>()
            };

            sprite = MakeSprite(32, 0, (x, y) =>
            {
                var point = new Vector2(x, y);
                if (name == "ball")
                {
                    float radius = (point - new Vector2(16, 16)).magnitude;
                    return Mathf.Max(Mathf.Clamp01(2f - Mathf.Abs(radius - 12f)), Mathf.Clamp01(4f - radius));
                }

                float alpha = 0f;
                foreach (var line in strokes)
                {
                    var start = new Vector2(line.x, line.y);
                    var segment = new Vector2(line.z, line.w) - start;
                    var closest = start + segment * Mathf.Clamp01(Vector2.Dot(point - start, segment) / segment.sqrMagnitude);
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(2f - (point - closest).magnitude));
                }
                return alpha;
            });
            glyphs[name] = sprite;
            return sprite;
        }

        private static Sprite MakeSprite(int size, int border, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha(x + 0.5f, y + 0.5f) * 255f));

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f, 0,
                SpriteMeshType.FullRect, Vector4.one * border);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
