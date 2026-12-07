using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Shared, session-local presentation for the village's IMGUI panels.</summary>
    public static class VillageUITheme
    {
        public static readonly Color Text = new Color(.94f, .91f, .81f);
        public static readonly Color MutedText = new Color(.65f, .73f, .67f);
        public static readonly Color Gold = new Color(.87f, .70f, .40f);
        public static readonly Color Success = new Color(.59f, .82f, .64f);
        public static readonly Color Warning = new Color(1f, .66f, .40f);
        private static Texture2D surface, card, button, hover, pressed;
        private static GUIStyle badgeStyle;
        public static GUIStyle Panel { get; private set; }
        public static GUIStyle Card { get; private set; }
        public static GUIStyle Title { get; private set; }
        public static GUIStyle Body { get; private set; }
        public static GUIStyle Muted { get; private set; }
        public static GUIStyle Eyebrow { get; private set; }
        public static GUIStyle Number { get; private set; }
        public static GUIStyle Button { get; private set; }
        public static GUIStyle QuietButton { get; private set; }

        public static void Ensure()
        {
            if (Panel != null) return;
            surface = Solid(new Color(.075f, .13f, .11f, .97f));
            card = Solid(new Color(.13f, .20f, .16f));
            button = Solid(new Color(.24f, .32f, .23f));
            hover = Solid(new Color(.34f, .42f, .28f));
            pressed = Solid(new Color(.18f, .25f, .18f));
            Body = Label(14, Text);
            Muted = Label(12, MutedText);
            Eyebrow = Label(11, Gold, FontStyle.Bold);
            badgeStyle = Label(11, Color.white, FontStyle.Bold);
            Title = Label(18, Text, FontStyle.Bold);
            Number = Label(18, Text, FontStyle.Bold);
            Number.alignment = TextAnchor.MiddleCenter;
            Panel = new GUIStyle { normal = { background = surface }, padding = new RectOffset(12, 12, 10, 10) };
            Card = new GUIStyle(Panel) { normal = { background = card }, margin = new RectOffset(0, 0, 4, 4) };
            Button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14, fontStyle = FontStyle.Bold, fixedHeight = 30,
                border = new RectOffset(), padding = new RectOffset(8, 8, 4, 4),
                normal = { background = button, textColor = Text },
                hover = { background = hover, textColor = Text },
                active = { background = pressed, textColor = Gold },
                focused = { background = hover, textColor = Gold }
            };
            QuietButton = new GUIStyle(Button) { normal = { background = surface, textColor = MutedText }, fontStyle = FontStyle.Normal };
        }

        private static GUIStyle Label(int size, Color color, FontStyle weight = FontStyle.Normal)
        {
            return new GUIStyle(GUI.skin.label)
            {
                fontSize = size, fontStyle = weight, wordWrap = true,
                normal = { textColor = color }, padding = new RectOffset(0, 0, 1, 1)
            };
        }

        private static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        public static void DrawPanel(Rect rect)
        {
            Ensure();
            Fill(rect, new Color(.48f, .40f, .25f));
            GUI.Box(new Rect(rect.x + 1, rect.y + 1, Mathf.Max(0, rect.width - 2), Mathf.Max(0, rect.height - 2)), GUIContent.none, Panel);
        }

        public static void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void Badge(string label, Color color)
        {
            var previous = GUI.contentColor;
            GUI.contentColor = color;
            GUILayout.Label(label, badgeStyle);
            GUI.contentColor = previous;
        }

        public static void ProgressBar(string label, int current, int required)
        {
            Ensure();
            var maximum = Mathf.Max(1, required);
            GUILayout.Label(label + "  " + Mathf.Clamp(current, 0, maximum) + " / " + required, Body);
            var rect = GUILayoutUtility.GetRect(1f, 6f, GUILayout.ExpandWidth(true));
            Fill(rect, new Color(.045f, .08f, .065f));
            Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01((float)current / maximum), rect.height), current >= required ? Success : Gold);
            GUILayout.Space(6);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach (var texture in new[] { surface, card, button, hover, pressed })
                if (texture != null) Object.DestroyImmediate(texture);
            Panel = null;
        }
    }
}
