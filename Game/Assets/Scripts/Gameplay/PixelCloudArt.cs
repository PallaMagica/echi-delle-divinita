using UnityEngine;

namespace Echi.Gameplay
{
    // A tileable, four-colour cloud bank. Sample at native resolution without interpolation.
    internal static class PixelCloudArt
    {
        private static readonly Color32 Shadow = new(174, 162, 181, 255);
        private static readonly Color32 Lavender = new(205, 190, 201, 255);
        private static readonly Color32 Cream = new(235, 217, 204, 255);
        private static readonly Color32 Ivory = new(255, 240, 212, 255);
        private static readonly Vector4[] Lobes = MakeLobes();

        private static Vector4[] MakeLobes()
        {
            var random = new System.Random(731);
            var lobes = new Vector4[27];
            for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
            {
                float cx = (x + .5f) / 3 + (float)(random.NextDouble() - .5) * .14f;
                float cy = (y + .5f) / 3 + x * .12f + (float)(random.NextDouble() - .5) * .14f;
                int i = (y * 3 + x) * 3;
                lobes[i] = new Vector4(cx, cy, .19f, .18f);
                lobes[i + 1] = new Vector4(cx - .10f, cy - .055f, .135f, .14f);
                lobes[i + 2] = new Vector4(cx + .10f, cy + .065f, .145f, .15f);
            }
            return lobes;
        }

        private static float Height(float u, float v)
        {
            float height = -10;
            foreach (var lobe in Lobes)
            {
                float dx = Mathf.Abs(Mathf.Repeat(u - lobe.x + .5f, 1) - .5f) / lobe.z;
                float dy = Mathf.Abs(Mathf.Repeat(v - lobe.y + .5f, 1) - .5f) / lobe.w;
                height = Mathf.Max(height, 1 - dx * dx - dy * dy);
            }
            return height;
        }

        private static float Noise(float u, float v)
        {
            float Layer(float a, float b) => Mathf.PerlinNoise(20 + a * 5, 20 + b * 5) * .8f +
                Mathf.PerlinNoise(47 + a * 12, 47 + b * 12) * .2f;
            return Mathf.Lerp(Mathf.Lerp(Layer(u, v), Layer(u - 1, v), u),
                Mathf.Lerp(Layer(u, v - 1), Layer(u - 1, v - 1), u), v);
        }

        internal static Color32 Sample(int x, int y, int resolution)
        {
            float u = (x + .5f) / resolution, v = (y + .5f) / resolution;
            float ripple = (Noise(u, v) - .5f) * .075f;
            float body = Height(u + ripple, v + ripple);
            // Overlapping lobes and an offset highlight give cloud volume and a consistent light direction.
            if (body < .08f) return Shadow;
            if (body < .40f) return Lavender;
            return Height(u + .035f + ripple, v - .035f + ripple) > .67f ? Ivory : Cream;
        }

        internal static float Fringe(int x, int y, int resolution) =>
            .8f + Noise((x + .5f) / resolution, (y + .5f) / resolution) * .85f;
    }
}
