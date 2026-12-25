using UnityEngine;

namespace Echi.Gameplay
{
    // Transparent pixel tiles drift in world space. Two depths give flakes and
    // rain different speeds without spawning particles for every visible cell.
    internal sealed class VillagePrecipitation
    {
        private enum Pattern { Rain, Snow, Leaves, Dust }
        private readonly Texture2D[] tiles = new Texture2D[4];
        private const int Size = 256;

        private static Texture2D MakeTile(Pattern pattern)
        {
            var tile = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat,
                name = "Meteo " + pattern
            };
            var pixels = new Color32[Size * Size];
            var random = new System.Random(3181 + (int)pattern);
            bool rain = pattern == Pattern.Rain;
            int count = rain ? 85 : pattern == Pattern.Snow ? 64 : 14;
            for (int i = 0; i < count; i++)
            {
                int x = random.Next(Size - 5), y = random.Next(Size - 8);
                int start = y * Size + x;
                byte alpha = (byte)random.Next(125, 245);
                if (rain)
                {
                    int length = random.Next(4, 8);
                    for (int n = 0; n < length; n++)
                        pixels[start + n * Size + n / 3] = new Color32(190, 219, 244, (byte)(alpha * (length - n) / length));
                }
                else if (pattern == Pattern.Leaves)
                {
                    pixels[start] = new Color32(146, 70, 32, alpha);
                    pixels[start + 1] = pixels[start + 1 + Size] = new Color32(233, 142, 49, alpha);
                    pixels[start + 2 + Size] = new Color32(255, 197, 78, alpha);
                }
                else
                {
                    pixels[start] = pattern == Pattern.Snow ? new Color32(240, 249, 255, alpha) :
                        new Color32(255, 214, 126, alpha);
                    if (i % 3 == 0) pixels[start + 1] = pixels[start + Size] = pixels[start];
                }
            }
            tile.SetPixels32(pixels);
            tile.Apply(false, true);
            return tile;
        }

        internal void Draw(Camera camera, VillageClimate.Forecast sky, double time, float amount)
        {
            if (amount <= 0) return;
            var bounds = new Rect(0, 0, Screen.width, Screen.height);
            var tint = sky.Weather switch
            {
                Weather.Storm => new Color(.09f, .14f, .25f, .31f),
                Weather.Rain => new Color(.19f, .29f, .42f, .20f),
                Weather.Cloudy => new Color(.31f, .36f, .44f, .14f),
                Weather.Snow => new Color(.73f, .83f, .96f, .19f),
                Weather.Heat => new Color(1f, .60f, .19f, .14f),
                _ => Color.clear
            };
            var old = GUI.color;
            tint.a *= amount;
            if (tint.a > 0) VillageUITheme.Fill(bounds, tint);
            if (sky.Weather == Weather.Snow)
            {
                Layer(Pattern.Snow, 1, 1.1f, .3f, .84f);
                Layer(Pattern.Snow, .68f, .7f, .16f, .60f);
            }
            if (sky.Weather == Weather.Rain || sky.Weather == Weather.Storm)
            {
                Layer(Pattern.Rain, .84f, 9f, -3f, .70f);
                if (sky.Weather == Weather.Storm) Layer(Pattern.Rain, 1.18f, 13f, -4.3f, .9f);
            }
            if (sky.Weather == Weather.Heat) Layer(Pattern.Dust, 1, -.2f, .55f, .7f);
            if (sky.Season == Season.Autumn) Layer(Pattern.Leaves, .9f, .7f, -.75f, .84f);
            GUI.color = old;

            void Layer(Pattern pattern, float depth, float fall, float wind, float opacity)
            {
                int index = (int)pattern;
                if (tiles[index] == null) tiles[index] = MakeTile(pattern);
                float height = 2 * camera.orthographicSize;
                float width = height * camera.aspect;
                float span = Size / 16f / depth;
                float sway = pattern == Pattern.Rain ? 0 : .38f * Mathf.Sin((float)(time % (Mathf.PI * 2)) + depth * 9);
                Vector3 center = camera.transform.position;
                float u = (float)((center.x - width / 2 - wind * time - sway) % span);
                float v = (float)((center.y - height / 2 + fall * time) % span);
                GUI.color = new Color(1, 1, 1, opacity * amount);
                GUI.DrawTextureWithTexCoords(bounds, tiles[index], new Rect(u / span, v / span, width / span, height / span));
            }
        }

        internal void Release()
        {
            foreach (var tile in tiles) if (tile != null) Object.Destroy(tile);
        }
    }
}
