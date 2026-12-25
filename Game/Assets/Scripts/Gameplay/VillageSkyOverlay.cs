using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Daylight and local light sources share one layer behind the HUD.</summary>
    public sealed class VillageSkyOverlay : MonoBehaviour
    {
        private PrototypeBootstrap village;
        private Texture2D glow;
        private float pixel;
        private struct Household
        {
            public bool occupied, awake;
            public float light;
        }
        private Household[] homes = System.Array.Empty<Household>();

        public void Initialize(PrototypeBootstrap owner) => village = owner;

        private void LateUpdate() => UpdateHouseholds(Time.deltaTime);

        private void UpdateHouseholds(float seconds)
        {
            if (village == null || village.Life == null) return;
            var count = village.Houses.Count;
            var previous = homes.Length;
            if (count != previous) System.Array.Resize(ref homes, count);
            for (int i = 0; i < count; i++) homes[i].occupied = homes[i].awake = false;
            var residents = village.Residents;
            for (int i = 0; i < residents.Count; i++)
            {
                var person = residents[i].Routine;
                var index = person.HouseNumber - 1;
                if (index < 0 || index >= count) continue;
                homes[index].occupied = true;
                homes[index].awake |= !person.SleepingInside;
            }
            for (int i = 0; i < count; i++)
            {
                ref var home = ref homes[i];
                // A restored village can be paused on its first frame.
                if (!home.occupied || i >= previous) home.light = home.awake ? 1 : 0;
                else home.light = Mathf.MoveTowards(home.light, home.awake ? 1 : 0,
                    seconds / (home.awake ? 1.5f : 4f));
            }
        }

        private static float Ramp(float start, float end, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));

        private static Color Sky(float hour, out float lights)
        {
            var morning = hour < 12;
            var distance = Mathf.Abs(hour - 12);
            lights = Ramp(5.5f, 7.5f, distance);
            var horizon = morning ? new Color(1f, .62f, .37f, .15f) : new Color(.97f, .39f, .14f, .19f);
            var twilight = morning ? new Color(.47f, .37f, .65f, .25f) : new Color(.57f, .27f, .48f, .28f);
            var tint = Color.Lerp(horizon, twilight, Ramp(5.6f, 7.2f, distance));
            tint = Color.Lerp(tint, new Color(.035f, .065f, .22f, .48f), Ramp(7.2f, 9.5f, distance));
            tint.a *= Ramp(4, 5.5f, distance);
            return tint;
        }

        private void OnGUI()
        {
            GUI.depth = 100;
            if (Event.current.type != EventType.Repaint || village == null || village.Life == null) return;
            var cam = Camera.main;
            if (cam == null || (cam.TryGetComponent<WorldCameraController>(out var controller) && controller.IsMapView)) return;
            var tint = Sky(village.Life.Hour, out var lights);
            if (tint.a <= 0) return;

            var color = GUI.color;
            VillageUITheme.Fill(new Rect(0, 0, Screen.width, Screen.height), tint);
            if (lights > 0)
            {
                pixel = Screen.height / (2 * cam.orthographicSize * 16);
                // Wrap the effects clock at noon, when the overlay is hidden.
                var time = (float)((village.Life.Elapsed + .75 * VillageLife.DaySeconds) % VillageLife.DaySeconds);
                DrawLights(cam, time, lights);
            }
            GUI.color = color;
        }

        private bool Project(Camera cam, Vector2 position, out Vector2 point)
        {
            var screen = cam.WorldToViewportPoint(position);
            point = new Vector2(screen.x * Screen.width, (1 - screen.y) * Screen.height);
            var margin = 32 * pixel;
            return screen.z > 0 && point.x > -margin && point.x < Screen.width + margin &&
                   point.y > -margin && point.y < Screen.height + margin;
        }

        private void DrawLights(Camera cam, float time, float lights)
        {
            var flicker = .91f + .06f * Mathf.Sin(time * 5.2f) + .03f * Mathf.Sin(time * 11.3f);
            if (village.Campfire != null && Project(cam, village.VillageCenter, out var fire))
            {
                Glow(fire, 30, lights * flicker * .44f);
                Glow(fire + Vector2.down * (2 * pixel), 7, lights * flicker * .36f);
                for (int i = 0; i < 3; i++)
                {
                    var age = Mathf.Repeat(time * .65f + i / 3f, 1);
                    var drift = Mathf.Round(2 * Mathf.Sin(5 * age + 2 * i) + 3 * age);
                    Dot(fire, drift, -5 - Mathf.Floor(age * 12), 1, 1,
                        new Color(1, .73f, .28f, lights * (1 - age)));
                }
            }

            var oven = village.Development?.Production?.Bakery;
            if (oven != null && oven.Workshop != null && oven.Workshop.IsWorking &&
                Project(cam, oven.transform.position, out var bakery))
                Glow(bakery + new Vector2(-1.5f, 6.5f) * pixel, 14, lights * flicker * .62f);

            for (int i = 0; i < homes.Length; i++)
            {
                var house = village.Houses[i];
                var intensity = homes[i].light * lights;
                if (intensity <= 0 || house == null || !house.HasBaseHouse ||
                    !Project(cam, (Vector2)house.transform.position + house.VisualOffset, out var center)) continue;
                Window(center, -5, intensity);
                if (!house.IsStone) continue;
                Window(center, 3, intensity);
                // Only the masonry roof has a chimney. Offset the smoke cycles between houses.
                for (int puff = 0; puff < 2; puff++)
                {
                    var age = Mathf.Repeat(time * .35f + .37f * i + puff * .5f, 1);
                    var x = 5 + Mathf.Round(age * 4 + Mathf.Sin(age * 6));
                    Dot(center, x, -11 - Mathf.Floor(age * 9), age < .3f ? 1 : 2, 1,
                        new Color(.83f, .79f, .74f, intensity * .65f * (1 - age)));
                }
            }
        }

        private void Window(Vector2 center, int x, float intensity)
        {
            Glow(center + new Vector2(x + 1, 8) * pixel, 8, intensity * .31f);
            Dot(center, x, 7, 2, 2, new Color(1, .62f, .18f, intensity));
            Dot(center, x, 7, 2, 1, new Color(1, .87f, .52f, intensity));
        }

        private void Dot(Vector2 center, float x, float y, int width, int height, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(Mathf.Round(center.x + x * pixel), Mathf.Round(center.y + y * pixel),
                Mathf.Max(1, Mathf.Round(width * pixel)), Mathf.Max(1, Mathf.Round(height * pixel))), Texture2D.whiteTexture);
        }

        private void Glow(Vector2 center, float radius, float intensity)
        {
            if (glow == null)
            {
                // Discrete rings on the same pixel grid as the buildings.
                glow = new Texture2D(64, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var falloff = Mathf.Clamp01(1 - new Vector2(x - 31.5f, y - 31.5f).magnitude / 32);
                    glow.SetPixel(x, y, new Color(1, .56f, .16f, Mathf.Round(12 * falloff * falloff) / 12));
                }
                glow.Apply(false, true);
            }
            var r = radius * pixel;
            GUI.color = new Color(1, 1, 1, intensity);
            GUI.DrawTexture(new Rect(center.x - r, center.y - r, 2 * r, 2 * r), glow);
        }

        private void OnDestroy()
        {
            if (glow != null) Destroy(glow);
        }
    }
}
