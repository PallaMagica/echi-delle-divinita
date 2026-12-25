using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    // One world-aligned image for the entire viewport. The camera only crops it.
    internal sealed class PixelCloudArt
    {
        private const int Scale = 6, Size = 64;
        // Hand-drawn outlines in local pixel coordinates, starting at the lower left.
        private static readonly byte[][] Sprites =
        {
            Sprite(0, 3,21, 9,17, 16,18, 19,11, 30,8, 41,11, 44,18, 54,18, 60,28, 57,36, 48,39, 49,47, 42,53, 28,54, 22,48, 21,44, 13,45, 7,39, 8,31, 3,29),
            Sprite(1, 5,28, 12,22, 19,23, 23,14, 33,12, 38,17, 47,15, 54,21, 53,29, 61,36, 56,45, 44,45, 41,52, 33,56, 20,52, 17,45, 8,42),
            Sprite(2, 4,21, 14,15, 23,17, 28,12, 38,13, 45,22, 55,24, 58,31, 54,38, 48,39, 51,47, 43,53, 31,52, 26,45, 15,47, 9,41, 10,33, 3,30),
            Sprite(3, 5,31, 12,25, 13,17, 22,12, 35,16, 44,14, 51,20, 50,25, 59,29, 60,38, 54,43, 42,43, 37,51, 22,54, 16,49, 16,42, 8,41),
            Sprite(4, 3,25, 11,20, 20,21, 23,15, 34,12, 42,16, 42,20, 55,18, 61,26, 58,35, 48,38, 46,46, 34,51, 22,48, 20,43, 11,43, 7,35, 8,31),
            Sprite(5, 6,32, 9,23, 17,21, 17,14, 25,9, 36,12, 40,20, 50,21, 57,31, 54,37, 45,40, 45,48, 37,55, 24,54, 20,46, 11,44),
            Sprite(6, 4,23, 9,18, 22,19, 26,13, 38,14, 44,23, 53,22, 60,30, 55,39, 48,41, 48,47, 39,52, 30,49, 24,43, 17,45, 10,41, 10,33, 5,31),
            Sprite(7, 4,26, 13,21, 20,22, 24,15, 35,15, 40,20, 51,20, 57,26, 56,34, 48,36, 52,44, 45,50, 36,49, 31,54, 21,51, 16,42, 8,40, 10,34)
        };

        private static byte[] Sprite(int variant, params int[] outline)
        {
            var result = new byte[Size * Size];
            bool Inside(int x, int y)
            {
                bool inside = false;
                for (int i = 0, j = outline.Length-2; i < outline.Length; j = i, i += 2)
                {
                    int ax = outline[i], ay = outline[i+1], bx = outline[j], by = outline[j+1];
                    if ((ay > y) != (by > y) && x < ax + (float)(bx-ax)*(y-ay)/(by-ay))
                        inside = !inside;
                }
                return inside;
            }

            // Broken ledges, lit from the upper left. No outline around individual lobes.
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float Noise(int a, int b) => Mathf.PerlinNoise(31 + variant*9 + a*.11f, 18 + b*.11f) - .5f;
                int u = Mathf.RoundToInt(32 + (x-32)*(.88f + (variant%3)*.10f) + Noise(x,y)*5);
                int v = Mathf.RoundToInt(32 + (y-32)*(1 + (variant%4)*.105f) + Noise(y,x+9)*6);
                if (!Inside(u,v)) continue;
                int rise = Mathf.RoundToInt(Noise(x+5,y+7)*9);
                result[y*Size+x] = Inside(u+8,v-15-rise-variant%4) ? (byte)5 :
                    Inside(u+5,v-8-rise/2) ? (byte)4 : Inside(u+3,v-4) ? (byte)3 :
                    Inside(u+1,v-2) ? (byte)2 : (byte)1;
            }
            return result;
        }

        // Reuse the silhouettes of the exploration clouds, feathered at ground level.
        internal static Texture2D Shadow(int variant)
        {
            var mask = Sprites[variant];
            var shadow = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int coverage = 0;
                for (int dy = -3; dy <= 3; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int u = x + dx, v = y + dy;
                    if (u >= 0 && u < Size && v >= 0 && v < Size && mask[v * Size + u] != 0) coverage++;
                }
                shadow.SetPixel(x, y, new Color(.13f, .14f, .29f, coverage / 49f));
            }
            shadow.Apply(false, true);
            return shadow;
        }

        private static readonly Color32[] Day = { new(130,123,166,255), new(153,146,189,255),
            new(184,177,208,255), new(212,205,224,255), new(239,224,208,255), new(255,250,231,255) };
        private static readonly Color32[] Night = { new(60,62,109,255), new(76,80,130,255),
            new(94,103,158,255), new(121,132,180,255), new(154,168,204,255), new(187,203,229,255) };
        private readonly Color32[] palette = new Color32[6];
        private readonly Dictionary<Vector2Int, float> opening = new();
        private readonly List<Vector2Int> finished = new();
        private Texture2D texture;
        private Color32[] pixels;
        private byte[] shades;
        private float[] cover;
        private Vector2Int origin;
        private int width, height, lastFrame = -1, lastCount = -1;

        internal void Reveal(Vector2Int cell) => opening[cell] = Time.time;

        internal void Draw(Camera cam, HashSet<Vector2Int> known, float hour)
        {
            float scale = Screen.height / (2 * cam.orthographicSize);
            Vector2 bottom = (Vector2)cam.transform.position - new Vector2(Screen.width, Screen.height) / (2 * scale);
            var extent = new Vector2(Screen.width, Screen.height) / scale;
            var corner = Vector2Int.FloorToInt(bottom / 4) * 4;
            int w = (Mathf.CeilToInt(extent.x / 8) * 8 + 4) * Scale;
            int h = (Mathf.CeilToInt(extent.y / 8) * 8 + 4) * Scale;
            float time = Time.time;
            int frame = Mathf.FloorToInt(time * (opening.Count > 0 ? 16 : 4));
            if (texture == null || width != w || height != h || corner != origin ||
                frame != lastFrame || known.Count != lastCount)
            {
                Render(corner, w, h, known, hour, time);
                lastFrame = frame;
                lastCount = known.Count;
            }
            var delta = ((Vector2)origin - bottom) * scale;
            GUI.DrawTexture(new Rect(delta.x, Screen.height - delta.y - h * scale / Scale,
                w * scale / Scale, h * scale / Scale), texture);
        }

        internal Texture2D Render(Vector2Int corner, int w, int h, HashSet<Vector2Int> known, float hour, float time)
        {
            origin = corner;
            if (texture == null || width != w || height != h)
            {
                Dispose();
                width = w;
                height = h;
                texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                pixels = new Color32[w*h];
                shades = new byte[w*h];
                cover = new float[(w/Scale+4)*(h/Scale+4)];
            }

            finished.Clear();
            foreach (var entry in opening)
                if (time - entry.Value >= .8f) finished.Add(entry.Key);
            foreach (var key in finished) opening.Remove(key);

            SetLight(hour);
            System.Array.Clear(shades, 0, shades.Length);
            StampLayer(31, 0, time);
            StampLayer(43, 1, time);
            CutOpening(known, time);
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        private void SetLight(float hour)
        {
            float night = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6, 9, Mathf.Abs(hour - 12)));
            float warmth = Mathf.Clamp01(1 - Mathf.Abs(hour - (hour < 12 ? 6 : 18)) / 2.5f);
            Color tint = hour < 12 ? new Color(1,.77f,.78f) : new Color(1,.63f,.45f);
            for (int i = 0; i < palette.Length; i++)
            {
                Color c = Color.Lerp(Day[i], Night[i], night);
                palette[i] = Color.Lerp(c, tint, warmth * (.08f + .055f * i));
            }
        }

        private void StampLayer(int step, int layer, float time)
        {
            int left = origin.x * Scale, bottom = origin.y * Scale;
            // Include centres outside the viewport so a camera move never cuts a sprite.
            for (int y = Mathf.FloorToInt((bottom - Size) / (float)step); y*step < bottom+height+Size; y++)
            for (int x = Mathf.FloorToInt((left - Size) / (float)step); x*step < left+width+Size; x++)
            {
                uint seed = unchecked((uint)(x * 73856093 ^ y * 19349663 ^ layer * 83492791));
                seed = unchecked((seed ^ (seed >> 16)) * 0x7feb352du);
                seed ^= seed >> 15;
                float phase = (seed & 255) * .025f + time * (.10f + layer * .05f);
                int ox = x*step - left - Size/2 + (int)(seed >> 8 & 31) - 15 + Mathf.RoundToInt(5*Mathf.Sin(phase));
                int oy = y*step - bottom - Size/2 + (int)(seed >> 16 & 31) - 15 + Mathf.RoundToInt(3*Mathf.Cos(phase));
                var sprite = Sprites[seed >> 29];
                for (int j = Mathf.Max(0,-oy); j < Size && oy+j < height; j++)
                for (int i = Mathf.Max(0,-ox); i < Size && ox+i < width; i++)
                {
                    byte value = sprite[j*Size+i];
                    if (value == 0) continue;
                    int index = (oy+j)*width+ox+i;
                    shades[index] = System.Math.Max(shades[index], (byte)(value - (1-layer)));
                }
            }
        }

        private void CutOpening(HashSet<Vector2Int> known, float time)
        {
            // Sample a halo around the view. Unknown cells are always opaque, even while drifting.
            int stride = width/Scale + 4;
            for (int i = 0; i < cover.Length; i++)
            {
                var cell = origin + new Vector2Int(i%stride-2, i/stride-2);
                cover[i] = !known.Contains(cell) ? 1 : opening.TryGetValue(cell, out float start)
                    ? Mathf.Clamp01(1 - (time-start)/.8f) : 0;
            }
            for (int cy = 0; cy < height/Scale; cy++)
            for (int cx = 0; cx < width/Scale; cx++)
            {
                int cell = (cy+2)*stride + cx+2;
                int count = 0;
                if (cover[cell] < 1)
                {
                    for (int j = -2; j <= 2; j++)
                    for (int i = -2; i <= 2; i++)
                    {
                        float weight = cover[cell+j*stride+i];
                        if (weight > 0) neighbours[count++] = new Vector3(i, j, weight);
                    }
                }
                for (int y = 0; y < Scale; y++)
                for (int x = 0; x < Scale; x++)
                {
                    int index = (cy*Scale+y)*width + cx*Scale+x;
                    int shade = shades[index];
                    if (cover[cell] == 1) { pixels[index] = palette[shade]; continue; }
                    if (count == 0) { pixels[index] = default; continue; }

                    // Recede in rounded steps. Bright crowns project farther than the valleys.
                    float u = (x+.5f)/Scale-.5f, v = (y+.5f)/Scale-.5f;
                    float radius = .82f + shade*.16f;
                    Color32 colour = default;
                    for (int i = 0; i < count; i++)
                    {
                        var n = neighbours[i];
                        float dx = u-n.x, dy = v-n.y;
                        float r = radius*n.z;
                        if (dx*dx + dy*dy < r*r)
                        {
                            colour = palette[shade];
                            break;
                        }
                        dx -= .38f; dy += .38f;
                        r += .34f*n.z;
                        if (dx*dx + dy*dy < r*r) colour = new Color32(45,37,76,72);
                    }
                    pixels[index] = colour;
                }
            }
        }

        private readonly Vector3[] neighbours = new Vector3[25];

        internal void Dispose()
        {
            if (texture != null) Object.Destroy(texture);
        }
    }
}
