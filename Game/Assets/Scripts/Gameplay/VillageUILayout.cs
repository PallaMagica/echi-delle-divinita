using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Shared screen geometry, measured against the approved 1672 x 900 mockup.</summary>
    public static class VillageUILayout
    {
        public static float Scale => Mathf.Clamp(Screen.width / 1672f, .75f, 1.5f);
        public static bool Compact => Screen.width < 1254;
        public static bool VeryCompact => Screen.width < 720;
        public static float Top => (VeryCompact ? 160f : Compact ? 110f : 60f) * Scale;
        public static Rect Header => new Rect(0, 0, Screen.width, Top);
        public static Rect Menu => new Rect(16 * Scale, 7 * Scale, 60 * Scale, 43 * Scale);
        public static Rect Navigation => new Rect((Screen.width - NavigationWidth) * .5f,
            Screen.height - (Compact ? 100 : 83) * Scale, NavigationWidth, (Compact ? 88 : 74) * Scale);
        private static float NavigationWidth => Compact ? Screen.width - 20 * Scale : 1066 * Scale;
        public static Rect Chronicle => new Rect(10 * Scale,
            Compact ? Navigation.y - 60 * Scale : Screen.height - 83 * Scale, 181 * Scale, 50 * Scale);
        public static Rect Notice => new Rect(10 * Scale, Chronicle.y - 65 * Scale,
            Mathf.Min(426 * Scale, Screen.width - 20 * Scale), 47 * Scale);
        public static Rect Tutorial(bool expanded)
        {
            var top = Top + 20 * Scale;
            return new Rect(10 * Scale, top, Mathf.Min(390 * Scale, Screen.width - 20 * Scale),
                expanded ? Mathf.Max(50 * Scale, Mathf.Min(310 * Scale, Notice.y - top - 12 * Scale)) : 50 * Scale);
        }
        public static Rect Operation(bool work)
        {
            var bottom = Notice.y - 19 * Scale;
            var height = Mathf.Min((work ? 333 : 540) * Scale, bottom - Top - 82 * Scale);
            return new Rect(10 * Scale, bottom - Mathf.Max(80 * Scale, height),
                Compact ? Screen.width - 20 * Scale : 393 * Scale, Mathf.Max(80 * Scale, height));
        }
        public static Rect Inspector(float height)
        {
            var width = Compact ? Screen.width - 20 * Scale : 286 * Scale;
            var top = Compact ? Top + 82 * Scale : Mathf.Max(Top + 80 * Scale, Screen.height * 254f / 900f);
            return new Rect(Screen.width - width - 8 * Scale, top, width,
                Mathf.Max(70 * Scale, Mathf.Min(height * Scale, Notice.y - top - 12 * Scale)));
        }
    }
}
