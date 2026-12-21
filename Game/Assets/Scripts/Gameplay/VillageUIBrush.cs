using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Painted, nine-sliced frames: preserve the corners and vary the entire stroke.</summary>
    public static class VillageUIBrush
    {
        private static readonly Dictionary<(Color, Color, int), Texture2D> frames =
            new Dictionary<(Color, Color, int), Texture2D>();
        private static Texture2D horizontal, vertical;
        public const int Border = 8;

        public static Texture2D Frame(Color fill, Color edge, int thickness)
        {
            if (frames.TryGetValue((fill, edge, thickness), out var cached) && cached != null) return cached;
            const int width = 384, height = 192;
            var texture = NewTexture(width, height);
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                // Signed distance to a rounded frame, with small deviations of the brush path.
                var q = new Vector2(Mathf.Abs(x - (width - 1) * .5f) - (width * .5f - 9),
                    Mathf.Abs(y - (height - 1) * .5f) - (height * .5f - 9));
                var distance = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude +
                    Mathf.Min(Mathf.Max(q.x, q.y), 0) - 6;
                var horizontalEdge = Mathf.Min(y, height - 1 - y) < Mathf.Min(x, width - 1 - x);
                var along = horizontalEdge ? x : y;
                var phase = horizontalEdge ? y < height / 2 ? 1f : 4f : x < width / 2 ? 7f : 11f;
                var wobble = .42f * Mathf.Sin(along * .115f + phase) + .20f * Mathf.Sin(along * .43f + phase * 2);
                var path = distance - wobble;
                var grain = Grain(x, y);
                var inside = 1 - SoftRange(-.5f, .5f, path);
                var color = fill * (1 + (grain - .5f) * .018f);
                color.a = inside;
                var shadow = (1 - SoftRange(1.3f, 2.8f, Mathf.Abs(path))) * .65f;
                color = Color.Lerp(color, new Color(.09f, .075f, .11f, Mathf.Max(inside, shadow)), shadow);
                var radius = (thickness > 1 ? 1.15f : .8f) + .16f * Mathf.Sin(along * .19f + phase);
                var coverage = 1 - SoftRange(radius - .35f, radius + .6f, Mathf.Abs(path));
                var pigment = .68f + grain * .3f;
                var paint = Color.Lerp(edge, VillageUITheme.Gold, .16f + .08f * Mathf.Sin(along * .07f));
                color = Color.Lerp(color, paint, coverage * pigment);
                // A faint second bristle mark makes the rim feel brushed rather than bevelled.
                var bristle = (1 - SoftRange(.15f, .65f, Mathf.Abs(path + 1.8f))) * .22f * grain;
                color = Color.Lerp(color, edge, bristle);
                pixels[y * width + x] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            frames[(fill, edge, thickness)] = texture;
            return texture;
        }

        public static void Rule(Rect rect, Color color)
        {
            if (horizontal == null || vertical == null)
            {
                horizontal = Stroke(false);
                vertical = Stroke(true);
            }
            var upright = rect.height > rect.width;
            var breadth = Mathf.Max(upright ? rect.width : rect.height, 3 * VillageUILayout.Scale);
            var brushRect = upright ? new Rect(rect.center.x - breadth * .5f, rect.y, breadth, rect.height) :
                new Rect(rect.x, rect.center.y - breadth * .5f, rect.width, breadth);
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(brushRect, upright ? vertical : horizontal);
            GUI.color = previous;
        }

        private static Texture2D Stroke(bool upright)
        {
            var texture = NewTexture(upright ? 8 : 256, upright ? 256 : 8);
            var pixels = new Color[2048];
            for (var p = 0; p < 256; p++)
            for (var across = 0; across < 8; across++)
            {
                var center = 3.5f + .45f * Mathf.Sin(p * .13f) + .2f * Mathf.Sin(p * .53f);
                var alpha = (1 - SoftRange(.7f, 2f, Mathf.Abs(across - center))) * (.7f + .3f * Grain(p, across));
                alpha *= Mathf.Clamp01(Mathf.Min(p, 255 - p) / 5f);
                pixels[upright ? p * 8 + across : across * 256 + p] = new Color(1, 1, 1, alpha);
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D NewTexture(int width, int height) => new Texture2D(width, height, TextureFormat.RGBA32, false)
        { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };

        private static float SoftRange(float start, float end, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));

        private static float Grain(int x, int y)
        {
            // Stable texture; rendering the interface never consumes simulation randomness.
            var hash = unchecked((uint)(x * 374761393 + y * 668265263 + 127));
            hash = (hash ^ (hash >> 13)) * 1274126177u;
            return (hash & 65535) / 65535f;
        }
    }
}
