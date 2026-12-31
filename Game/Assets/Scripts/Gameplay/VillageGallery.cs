using System.Collections.Generic;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;

namespace Echi.Gameplay
{
    // The approved artwork is laid out at 1440 × 904. Scale the hit areas and
    // textures together, but rasterize Alegreya at the final screen size.
    internal sealed class VillageGallery
    {
        public static readonly Color Cream = new Color32(248, 223, 175, 255);
        public static readonly Color CardText = new Color32(240, 215, 180, 255);
        private static readonly Color Muted = new Color32(201, 185, 172, 255);
        private readonly Texture2D items = Resources.Load<Texture2D>("VillageUI/gallery_items");
        private readonly Texture2D atlas = Resources.Load<Texture2D>("VillageUI/construction_menu");
        private readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        private readonly Texture2D field = Resources.Load<Texture2D>("Farming/field_ready");
        private readonly GUIStyle label = new GUIStyle();
        private readonly GUIContent content = new GUIContent();
        private float scale, left, top;
        private const string SizeKey = "ConstructionMenu.Size";
        private const float DefaultSize = .76f;
        private float size = PlayerPrefs.GetFloat(SizeKey, DefaultSize);
        private const string PositionXKey = "ConstructionMenu.PositionX";
        private const string PositionYKey = "ConstructionMenu.PositionY";
        // Fractions of the available travel keep the whole frame visible at any resolution.
        private Vector2 position = new Vector2(
            Mathf.Clamp01(PlayerPrefs.GetFloat(PositionXKey, .5f)),
            Mathf.Clamp01(PlayerPrefs.GetFloat(PositionYKey, .5f)));
        private Vector2 dragStart, initialPosition;
        private bool moving;
        private float initialSize;
        private int dragControl;

        public void FinishDrag()
        {
            if (dragControl == 0) return;
            if (GUIUtility.hotControl == dragControl) GUIUtility.hotControl = 0;
            dragControl = 0;
            SaveLayout();
        }

        internal sealed class Selection
        {
            public int category, entry;
            public Vector2 scroll;

            public Selection(int category = 0, int entry = 0)
            {
                this.category = category;
                this.entry = entry;
            }
        }

        private Selection current;
        private System.Action changed;

        public bool Begin(string title, Selection selection, (string title, string icon)[] tabs,
            System.Action onChange = null, int preferredCategory = -1, int preferredEntry = 0)
        {
            current = selection;
            changed = onChange;
            DrawFrame(title);
            if (Click(1322, 40, 66, 60)) return false;
            for (int j = 0; j < tabs.Length; j++)
            {
                int y = tabs.Length == 8 ? 211 + j * 76 : 217 + j * 78;
                bool active = current.category == j;
                if (active) Patch(640, 912, 329, 76, 43, y - 38);
                if (tabs[j].icon != null) PaintSprite(tabs[j].icon, 90, y, true);
                Text(tabs[j].title, 135, y - 2, 195, 30, active, false);
                if (Click(43, y - 38, 329, 76) && !active)
                {
                    current.category = j;
                    Select(j == preferredCategory ? preferredEntry : 0);
                }
            }
            return true;
        }

        public void Select(int index)
        {
            current.entry = index;
            current.scroll = Vector2.zero;
            changed?.Invoke();
            GUIUtility.ExitGUI();
        }

        public void Grid(int count, System.Action<int, int, int> draw)
        {
            if (count == 0) return;
            current.entry = Mathf.Clamp(current.entry, 0, count - 1);
            int first = current.entry / 6 * 6;
            for (int j = 0; j < 6 && j + first < count; j++)
            {
                int x = 425 + j % 3 * 328, y = 128 + j / 3 * 312;
                Patch(first + j == current.entry ? 320 : 0, 912, 306, 290, x, y);
                draw(first + j, x, y);
                if (Click(x, y, 306, 290)) Select(first + j);
            }
            PageControls(first, count, 6);
        }

        public void PageControls(int first, int count, int pageSize)
        {
            if (first > 0 && Arrow(396, 428, false)) Select(first - pageSize);
            if (first + pageSize < count && Arrow(1387, 428, true)) Select(first + pageSize);
            var e = Event.current;
            if (count > pageSize && e.type == EventType.ScrollWheel && e.delta.y != 0 && Area(0, 0, 1440, 904).Contains(e.mousePosition))
            {
                int start = e.delta.y > 0 ? first + pageSize : first - pageSize;
                e.Use();
                if (start >= 0 && start < count) Select(start);
            }
        }

        public void StripIcon(Texture2D strip, int index, int x, int y, int size)
        {
            if (Event.current.type != EventType.Repaint) return;
            float width = (float)strip.height / strip.width;
            GUI.DrawTextureWithTexCoords(Area(x, y, size, size), strip, new Rect(index * width, 0, width, 1));
        }

        public bool PortraitCard(Texture2D strip, int index, int x, int y, string name, string subtitle, bool selected)
        {
            int u = selected ? 320 : 0;
            Patch(u, 912, 306, 290, x, y);
            TwoLineCaption(x, y, selected, name, subtitle);
            StripIcon(strip, index, x + 69, y - 1, 168);
            return Click(x, y, 306, 290);
        }

        public void TwoLineCaption(int x, int y, bool selected, string title, string subtitle, Color? stateColor = null)
        {
            int u = selected ? 320 : 0;
            // Move the divider up to make room for the second line.
            Patch(u + 33, 970, 240, 76, x + 33, y + 150);
            Patch(u + 40, 1129, 227, 2, x + 40, y + 168);
            Text(title, x + 12, y + 201, 282, 39, true, true, selected ? Cream : CardText);
            Text(subtitle, x + 12, y + 248, 282, 30, false, true, stateColor);
        }

        public void Tile(Texture2D sheet, int column, int row, int columns, int rows, int x, int y, int width, int height)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTextureWithTexCoords(Area(x, y, width, height), sheet,
                new Rect((float)column / columns, (float)(rows - row - 1) / rows, 1f / columns, 1f / rows));
        }

        public void Caption(int index, int x, int y, string name, string amount = null)
        {
            var color = current.entry == index ? Cream : CardText;
            if (amount == null) Text(name, x + 10, y + 250, 286, 37, true, true, color);
            else
            {
                Text(name, x + 23, y + 250, 200, 33, true, false, color);
                Text(amount, x + 225, y + 249, 57, 39, true, true, VillageUITheme.Gold);
            }
        }

        // Export-GalleryItems.py packs six illustrations per row, each 224 × 192.
        public void Illustration(int row, int column, int x, int y)
        {
            Tile(items, column, row, 6, 4, x + 41, y + 15, 224, 192);
        }

        public void Share(int index, int x, int y, float fraction)
        {
            VillageUITheme.Fill(Area(x + 40, y + 213, 226, 9), new Color32(38, 36, 51, 255));
            if (fraction > 0)
                VillageUITheme.Fill(Area(x + 40, y + 213, 226 * Mathf.Clamp01(fraction), 9),
                    index == current.entry ? VillageUITheme.Gold : new Color32(178, 154, 121, 255));
        }

        public bool Button(string title, int x, int y, int width, bool enabled = true)
        {
            var previous = GUI.color;
            if (!enabled) GUI.color = new Color(1, 1, 1, .4f);
            Patch(980, 912, 66, 60, x, y, width);
            Text(title, x + 5, y + 28, width - 10, title.Length == 1 ? 42 : 31);
            GUI.color = previous;
            return enabled && Click(x, y, width, 60);
        }

        public void Panel(int x, int y, int width, int height) =>
            GUI.Box(Area(x, y, width, height), GUIContent.none, VillageUITheme.Card);

        // Original 16px UI frames have seven-pixel corners and a stretchable 2px centre.
        public void Frame(Texture2D texture, int x, int y, int width, int height, int pixelSize = 3)
        {
            if (Event.current.type != EventType.Repaint) return;
            // Round shared boundaries once to avoid hairline gaps at fractional window scales.
            Rect panel = Area(x, y, width, height);
            float edge = 7 * pixelSize * scale;
            float Boundary(float start, float end, int i) => Mathf.Round(i switch
            {
                0 => start, 1 => start + edge, 2 => end - edge, _ => end
            });
            float UV(int i) => i switch { 0 => 0, 1 => 7f / 16, 2 => 9f / 16, _ => 1 };
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                var area = Rect.MinMaxRect(Boundary(panel.xMin, panel.xMax, col), Boundary(panel.yMin, panel.yMax, row),
                    Boundary(panel.xMin, panel.xMax, col + 1), Boundary(panel.yMin, panel.yMax, row + 1));
                var uv = Rect.MinMaxRect(UV(col), UV(2 - row), UV(col + 1), UV(3 - row));
                GUI.DrawTextureWithTexCoords(area, texture, uv);
            }
        }

        public void Paragraph(string value, int x, int y, int width, int height, int size)
        {
            var rect = Area(x, y, width, height);
            label.font = VillageUITheme.Body.font;
            label.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * scale));
            label.alignment = TextAnchor.MiddleLeft;
            label.normal.textColor = CardText;
            label.wordWrap = true;
            content.text = value;
            float needed = label.CalcHeight(content, rect.width);
            if (needed <= rect.height)
            {
                GUI.Label(rect, content, label);
                return;
            }
            float inner = rect.width - GUI.skin.verticalScrollbar.fixedWidth - 6;
            var bounds = new Rect(0, 0, inner, label.CalcHeight(content, inner));
            current.scroll = GUI.BeginScrollView(rect, current.scroll, bounds);
            GUI.Label(bounds, content, label);
            GUI.EndScrollView();
        }

        public void Meter(int x, int y, int width, float fraction)
        {
            VillageUITheme.Fill(Area(x, y, width, 20), VillageUITheme.Plum);
            VillageUITheme.Fill(Area(x + 4, y + 4, (width - 8) * Mathf.Clamp01(fraction), 12), VillageUITheme.Gold);
        }

        public void Details(System.Action draw)
        {
            GUILayout.BeginArea(Area(433, 130, 942, 600));
            current.scroll = GUILayout.BeginScrollView(current.scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            draw();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawFrame(string title)
        {
            float start = VillageUILayout.Top + 8;
            float height = VillageUILayout.Navigation.y - start - 8;
            float fit = Mathf.Max(.01f, Mathf.Min((Screen.width - 24) / 1440f, height / 904f));
            float minimum = Mathf.Clamp(.47f / fit, .55f, .68f);
            scale = fit * Mathf.Clamp(size, minimum, 1f);
            var travel = new Vector2(Mathf.Max(0, Screen.width - 24 - 1440 * scale),
                Mathf.Max(0, height - 904 * scale));
            left = Mathf.Round(12 + travel.x * position.x);
            top = Mathf.Round(start + travel.y * position.y);
            Patch(0, 0, 1440, 904, 0, 0);
            HandleDrag(fit, minimum, travel);
            Text(title, 520, 66, 400, 64);
            Text("C A T E G O R I E", 66, 145, 300, 22, true, false, VillageUITheme.Gold);
        }

        private void HandleDrag(float fit, float minimum, Vector2 travel)
        {
            var titleBar = Area(40, 24, 1282, 88);
            var grip = Area(1386, 850, 54, 54);
            int id = GUIUtility.GetControlID("GalleryDrag".GetHashCode(), FocusType.Passive, grip);
            var e = Event.current;
            bool hover = grip.Contains(e.mousePosition);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when e.button == 0 && (hover || titleBar.Contains(e.mousePosition)):
                    moving = !hover;
                    if (e.clickCount == 2)
                    {
                        if (moving) position = new Vector2(.5f, .5f);
                        else size = DefaultSize;
                        SaveLayout();
                    }
                    else
                    {
                        dragControl = GUIUtility.hotControl = id;
                        dragStart = e.mousePosition;
                        initialPosition = position;
                        initialSize = scale / fit;
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    var delta = e.mousePosition - dragStart;
                    if (moving)
                    {
                        if (travel.x > 0) position.x = Mathf.Clamp01(initialPosition.x + delta.x / travel.x);
                        if (travel.y > 0) position.y = Mathf.Clamp01(initialPosition.y + delta.y / travel.y);
                    }
                    else
                    {
                        var corner = new Vector2(720, 452) * fit;
                        float change = Vector2.Dot(delta, corner) / corner.sqrMagnitude;
                        size = Mathf.Clamp(initialSize + change, minimum, 1f);
                    }
                    e.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    FinishDrag();
                    e.Use();
                    break;
                case EventType.Repaint:
                    var tint = hover || (!moving && GUIUtility.hotControl == id) ? Cream : VillageUITheme.Gold;
                    for (int row = 0; row < 3; row++)
                    for (int col = 0; col <= row; col++)
                        VillageUITheme.Fill(Area(1410 - col * 9, 854 + row * 9, 6, 6), tint);
                    break;
            }
        }

        private void SaveLayout()
        {
            PlayerPrefs.SetFloat(PositionXKey, position.x);
            PlayerPrefs.SetFloat(PositionYKey, position.y);
            PlayerPrefs.SetFloat(SizeKey, size);
            PlayerPrefs.Save();
        }

        private Rect Area(float x, float y, float w, float h) =>
            new Rect(left + x * scale, top + y * scale, w * scale, h * scale);

        public void Patch(int u, int v, int width, int height, int x, int y, int targetWidth = 0)
        {
            if (Event.current.type != EventType.Repaint) return;
            var uv = new Rect(u / 1440f, 1 - (v + height) / 1216f, width / 1440f, height / 1216f);
            GUI.DrawTextureWithTexCoords(Area(x, y, targetWidth == 0 ? width : targetWidth, height), atlas, uv);
        }

        public void Picture(B? kind, int x, int y, bool small)
        {
            if (Event.current.type != EventType.Repaint) return;
            string path = kind == B.House ? "stone_house" : kind == B.ResearchHall ? "research_hall" :
                kind?.ToString().ToLowerInvariant();
            PaintSprite(path, x, y, small, kind);
        }

        public void Workplace(string path, int x, int y, int pixelSize = 5) => PaintSprite(path, x, y, false, pixelSize: pixelSize);

        private void PaintSprite(string path, int x, int y, bool small, B? kind = null, int pixelSize = 0)
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture2D image = field;
            if (path != null && !pictures.TryGetValue(path, out image))
                pictures[path] = image = Resources.Load<Texture2D>("Buildings/" + path);
            // Centre the painted pixels, excluding transparent sprite padding.
            int pixel = pixelSize > 0 ? pixelSize : small ? 2 : kind switch
            {
                null => 10,
                B.Granary or B.Mill or B.Bakery or B.Coop or B.Apiary or B.House or
                B.ResearchHall or B.Kiln or B.Foundry or B.OliveGrove or B.Vineyard or
                B.Forge or B.HerbGarden or B.Sheepfold or B.ClayPit => 8,
                _ => 7
            };
            if (kind == B.Coop || kind == B.Carpenter) y -= pixel;
            if (kind == B.Dairy || kind == B.Fountain || kind == B.Apiary) y -= pixel / 2;
            if (kind == B.Apiary) x -= pixel / 2;
            if (kind == B.Forge) x += 3 * pixel / 2;
            int width = image.width * pixel, height = image.height * pixel;
            GUI.DrawTexture(Area(x - width / 2, y - height / 2, width, height), image);
        }

        public void Text(string value, int x, int y, int width, int size, bool bold = true,
            bool centered = true, Color? color = null, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            label.font = bold ? VillageUITheme.Title.font : VillageUITheme.Body.font;
            label.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * scale));
            label.alignment = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            label.normal.textColor = color ?? (bold ? Cream : Muted);
            label.wordWrap = wrap;
            content.text = value;
            var rect = Area(x, y - 50, width, 100);
            if (!wrap)
            {
                float needed = label.CalcSize(content).x;
                if (needed > rect.width) label.fontSize = Mathf.Max(1, Mathf.FloorToInt(label.fontSize * rect.width / needed));
            }
            GUI.Label(rect, content, label);
        }

        public bool Click(int x, int y, int w, int h) =>
            GUI.Button(Area(x, y, w, h), GUIContent.none, GUIStyle.none);

        public bool Arrow(int x, int y, bool forward)
        {
            Text(forward ? "›" : "‹", x, y, 44, 58);
            return Click(x, y - 55, 44, 110);
        }

        public bool Action(string title, int x = 1091, int y = 781, int width = 293)
        {
            Patch(640, 1000, 293, 82, x, y, width);
            Text(title, x + 12, y + 38, width - 24, 40);
            return Click(x, y, width, 82);
        }

        public void Cost()
        {
            Patch(640, 1100, 201, 40, 803, 802);
            Text("6", 863, 820, 50, 38);
            Text("4", 1000, 820, 50, 38);
        }

        public void Footer(string name, string detail, bool cost = false)
        {
            int end = cost ? 780 : 1070;
            int start = name.Length <= 7 ? 229 : 385;
            Text(name, 65, 818, start - 85, 45, true, false);
            Text(detail, start, 822, end - start, detail.Length > 46 ? 25 : 31, false, false, null, true);
        }
    }
}
