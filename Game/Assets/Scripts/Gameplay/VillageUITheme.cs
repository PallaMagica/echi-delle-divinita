using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Shared, session-local presentation for the village's IMGUI panels.</summary>
    public static class VillageUITheme
    {
        public static readonly Color Text = new Color(.97f, .86f, .64f);
        public static readonly Color MutedText = new Color(.77f, .70f, .62f);
        public static readonly Color Gold = new Color(.89f, .75f, .53f);
        public static readonly Color Bronze = new Color(.63f, .54f, .45f);
        public static readonly Color Plum = new Color(.157f, .145f, .212f);
        public static readonly Color Success = new Color(.59f, .82f, .64f);
        public static readonly Color Warning = new Color(1f, .66f, .40f);
        // Update reads keyboard input before IMGUI draws the current frame.
        private static int numberFocusFrame = -2;
        internal static bool EditingNumber => numberFocusFrame == Time.frameCount - 1;

        internal static string NumberField(string label, string value, int length, GUILayoutOption option)
        {
            GUI.SetNextControlName(label);
            string result = GUILayout.TextField(value, length, option);
            if (Event.current.type == EventType.Repaint && GUI.GetNameOfFocusedControl() == label)
                numberFocusFrame = Time.frameCount;
            return result;
        }

        private static GUIStyle badgeStyle;
        private static Font serif;
        private static Font heading;
        private static GUIStyle meterBorder;
        private static float currentScale;
        private static Texture2D[] icons;
        private static readonly string[] IconPixels = {
            "0000000000222000/0000000022111200/0000002211111120/0000221111311120/0022111131111200/0211113111122000/2111311112200000/2111111220000000/0211122000000000/0022200000000000",
            "0000002222000000/0000221111220000/0022111111112200/0211111331111120/2111133333111112/2111333333311112/2111133333311120/0211113333112200/0022111111220000/0000222222000000",
            "0000002222200000/0000221111122000/0022111313111200/0211131113111120/2113111311111112/2111111111111112/0211111111111120/0022111111112200/0000222222220000/0000000000000000",
            "0000220000220000/0002112002112000/0002112002112000/0000220000220000/0022112222112200/0211112112111120/0211112112111120/0211112112111120/0022222002222200/0000000000000000",
            "0000002200000000/0000021120000000/0000021120000000/0000002200220000/0002200002112000/0021120002112000/0021120000220000/0002200220000000/0000002112000000/0000000220000000",
            "0000000000222000/0000000222111200/0000002111111120/0000000211111200/0000000021122000/0000000212200000/0000002112000000/0000021120000000/0000211200000000/0002112000000000",
            "0000000000220000/0000000002112000/0000000021120000/0000000211200000/0000022112000000/0002211120000000/0021111120000000/0211111200000000/0211112000000000/0022220000000000"
        };
        public static GUIStyle Panel { get; private set; }
        public static GUIStyle Card { get; private set; }
        public static GUIStyle Title { get; private set; }
        public static GUIStyle Body { get; private set; }
        public static GUIStyle Muted { get; private set; }
        public static GUIStyle Eyebrow { get; private set; }
        public static GUIStyle Number { get; private set; }
        public static GUIStyle Button { get; private set; }
        public static GUIStyle QuietButton { get; private set; }
        public static GUIStyle Inline { get; private set; }
        public static GUIStyle ScreenButton { get; private set; }
        public static GUIStyle ScreenQuietButton { get; private set; }
        public static GUIStyle Toggle { get; private set; }

        public static void Ensure()
        {
            var scale = VillageUILayout.Scale;
            if (Panel != null && Mathf.Approximately(currentScale, scale)) return;
            currentScale = scale;
            if (serif == null) serif = Resources.Load<Font>("VillageUI/Fonts/Alegreya-Regular");
            if (serif == null) serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Liberation Serif", "Times New Roman" }, 24);
            if (heading == null) heading = Resources.Load<Font>("VillageUI/Fonts/Alegreya-SemiBold") ?? serif;
            var hover = Frame(new Color(.255f, .25f, .32f), Gold);
            Body = Label(20, Text);
            Muted = Label(16, MutedText);
            Eyebrow = Label(14, Gold, FontStyle.Bold);
            badgeStyle = Label(14, Color.white, FontStyle.Bold);
            Title = Label(28, Text);
            Title.font = heading;
            Number = Label(24, Text);
            Number.alignment = TextAnchor.MiddleCenter;
            Inline = Label(24, Text);
            Inline.wordWrap = false;
            Inline.alignment = TextAnchor.MiddleLeft;
            // Preserve painted corners; the long stroke retains its irregular texture.
            Panel = new GUIStyle
            {
                normal = { background = Frame(Plum, Bronze, 2) },
                border = new RectOffset(VillageUIBrush.Border, VillageUIBrush.Border, VillageUIBrush.Border, VillageUIBrush.Border), padding = new RectOffset(Px(20), Px(20), Px(14), Px(14))
            };
            Panel.onNormal.background = Panel.normal.background; // Focused GUI.Window.
            meterBorder = new GUIStyle(Panel) { normal = { background = Frame(Plum, Bronze) } };
            Card = new GUIStyle(Panel)
            {
                normal = { background = Frame(new Color(.20f, .18f, .24f), Bronze) },
                margin = new RectOffset(0, 0, 4, 4)
            };
            Button = new GUIStyle(GUI.skin.button)
            {
                font = serif, fontSize = Px(22), fontStyle = FontStyle.Normal, fixedHeight = Px(38),
                margin = new RectOffset(Px(2), Px(2), 0, 0),
                border = new RectOffset(VillageUIBrush.Border, VillageUIBrush.Border, VillageUIBrush.Border, VillageUIBrush.Border), padding = new RectOffset(8, 8, 4, 4),
                normal = { background = Frame(new Color(.255f, .25f, .32f), Gold), textColor = Text },
                hover = { background = hover, textColor = Text },
                active = { background = Frame(Plum, Gold), textColor = Gold },
                focused = { background = hover, textColor = Text }
            };
            QuietButton = new GUIStyle(Button)
            {
                normal = { background = Frame(Plum, Bronze), textColor = Text },
                fontStyle = FontStyle.Normal
            };
            ScreenButton = new GUIStyle(Button) { fixedHeight = 0 };
            ScreenQuietButton = new GUIStyle(QuietButton) { fixedHeight = 0 };
            Toggle = new GUIStyle(GUI.skin.toggle)
            {
                font = serif, fontSize = Px(18), wordWrap = true,
                padding = new RectOffset(Px(24), Px(4), Px(2), Px(2)),
                normal = { textColor = Text }, onNormal = { textColor = Gold },
                hover = { textColor = Gold }, onHover = { textColor = Gold }
            };
        }

        private static Texture2D Frame(Color fill, Color edge, int thickness = 1) => VillageUIBrush.Frame(fill, edge, thickness);

        private static GUIStyle Label(int size, Color color, FontStyle weight = FontStyle.Normal)
        {
            return new GUIStyle(GUI.skin.label)
            {
                font = serif, fontSize = Px(size), fontStyle = weight, wordWrap = true,
                normal = { textColor = color }, padding = new RectOffset(0, 0, 1, 1)
            };
        }

        public static int Px(float value) => Mathf.RoundToInt(value * VillageUILayout.Scale);

        public static void Rule(Rect rect) => VillageUIBrush.Rule(rect, Bronze);

        public static void Meter(Rect rect, float progress)
        {
            Ensure();
            GUI.Box(rect, GUIContent.none, meterBorder);
            var inner = new Rect(rect.x + 4, rect.y + 4, rect.width - 8, rect.height - 8);
            Fill(new Rect(inner.x + 1, inner.y + 1, Mathf.Max(0, (inner.width - 2) * Mathf.Clamp01(progress)), inner.height - 2), Gold);
        }

        public static void Icon(Rect rect, int kind)
        {
            if (icons == null)
            {
                icons = new Texture2D[IconPixels.Length];
                for (var i = 0; i < icons.Length; i++)
                {
                    var texture = new Texture2D(16, 10, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
                    var rows = IconPixels[i].Split('/');
                    var pixels = new Color[160];
                    for (var y = 0; y < 10; y++)
                    for (var x = 0; x < 16; x++)
                    {
                        var c = rows[y][x];
                        pixels[(9 - y) * 16 + x] = c == '0' ? Color.clear :
                            c == '1' ? Gold : c == '2' ? Bronze : new Color(.48f, .38f, .29f);
                    }
                    texture.SetPixels(pixels); texture.Apply(); icons[i] = texture;
                }
            }
            GUI.DrawTexture(rect, icons[Mathf.Clamp(kind, 0, icons.Length - 1)], ScaleMode.StretchToFill);
        }

        public static void DrawPanel(Rect rect)
        {
            Ensure();
            GUI.Box(rect, GUIContent.none, Panel);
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

        public static void ProgressBar(string label, int current, int required, bool warning = false)
        {
            Ensure();
            var maximum = Mathf.Max(1, required);
            GUILayout.Label(label + "  " + Mathf.Clamp(current, 0, maximum) + " / " + required, Body);
            var rect = GUILayoutUtility.GetRect(1f, 6f, GUILayout.ExpandWidth(true));
            Fill(rect, new Color(.045f, .08f, .065f));
            Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01((float)current / maximum), rect.height),
                warning ? Warning : current >= required ? Success : Gold);
            GUILayout.Space(6);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Panel = null;
        }
    }
}
