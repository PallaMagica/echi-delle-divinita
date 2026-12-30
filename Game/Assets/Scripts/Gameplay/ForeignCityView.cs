using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class ForeignCity
    {
        private readonly Dictionary<string, Texture2D> art = new Dictionary<string, Texture2D>();

        private static Texture2D peopleAtlas;

        private void DrawResident(Vector2 feet, bool walking, int phase, int size, bool left = false)
        {
            if (peopleAtlas == null) peopleAtlas = Resources.Load<Texture2D>("foreign_people");
            if (peopleAtlas == null) return;
            int frame = ((int)(s.time * (walking ? 5 : 2) % 4) + phase) % 4;
            int column = (walking ? 4 : 0) + frame;
            var uv = new Rect((column + (left ? 1 : 0)) / 8f, (2 - Id) / 3f, left ? -.125f : .125f, 1f / 3);
            var target = new Rect(Mathf.Round(feet.x - size / 2f), Mathf.Round(feet.y - size * 15f / 16), size, size);
            GUI.DrawTextureWithTexCoords(target, peopleAtlas, uv);
        }

        internal void DrawPeople()
        {
            GUILayout.BeginHorizontal();
            var icon = GUILayoutUtility.GetRect(48, 48, GUILayout.Width(48));
            if (Event.current.type == EventType.Repaint)
                DrawResident(new Vector2(icon.center.x, icon.yMax - 3), false, 0, 48);
            GUILayout.Label($"{PeopleName} · {Species} · {Character}\n{Culture}", VillageUITheme.Body);
            GUILayout.EndHorizontal();
        }

        public void DrawSummary()
        {
            GUILayout.Label($"{Name}  ·  {s.population}/{s.beds} posti occupati  ·  {s.cash / 100m:0.00} dracme");
            GUILayout.Label(Staples);
            GUILayout.Label($"Pasti {Food}  ·  Riserva {Reserve}  ·  Domanda inevasa da {s.shortage} giorni");
            GUILayout.Label(s.decision);
            if (s.project >= 0)
                GUILayout.Label($"{ProjectName(s.project)} in costruzione  ·  {s.construction}/{BuildTime} s di lavoro");
            if (Id == 0 && Count(TradeItem.Wool) < 2 && s.progress[1] == 0)
                GUILayout.Label("Manca lana al telaio. Le prossime forniture di tuniche sono a rischio.");
            string Surplus(TradeItem item) => $"{TradeCatalog.Name(item)} {Available(item)}";
            GUILayout.Label($"Per la partenza  ·  {Surplus(Primary[Id].output)}  ·  {Surplus(Secondary[Id].output)}");
        }

        public void DrawVisit()
        {
            Flush();
            DrawPeople();
            DrawSummary();
            Rect map = GUILayoutUtility.GetRect(1, 392, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint) DrawDistrict(map);
            GUILayout.Label("Botteghe  ·  un addetto per sede attiva  ·  6 s per tratta inclusi nel lotto");
            for (int i = 0; i < Lines; i++)
            {
                if (!s.built[i]) continue;
                Recipe r = Line(i);
                string input = r.cost == 0 ? "" : $"{r.cost} {TradeCatalog.Name(r.input)} → ";
                GUILayout.Label($"{r.name}  ·  {input}{r.quantity} {TradeCatalog.Name(r.output)}  ·  {Activity(i)}");
            }
            GUILayout.Label("Deposito locale  ·  carichi e materiali impegnati esclusi");
            var list = new List<string>();
            for (int i = 0; i < s.stock.Length; i++)
                if (s.stock[i] > 0) list.Add($"{TradeCatalog.Name((TradeItem)i)} {s.stock[i]}");
            for (int i = 0; i < list.Count; i += 4)
                GUILayout.Label(string.Join("   ·   ", list.GetRange(i, Mathf.Min(4, list.Count - i))));
        }

        private string Activity(int i)
        {
            Recipe r = Line(i);
            int p = s.progress[i];
            if (!s.staffed[i]) return p == 0 ? "Senza addetto" : $"Lotto sospeso a {p} s";
            if (p == 0 && Count(r.input) < r.cost) return "In attesa di " + TradeCatalog.Name(r.input);
            if (p == 0 && Count(r.output) >= Target(r.output)) return "Scorta completa";
            string phase = p < Trip ? "Verso la bottega" : p >= r.duration - Trip ? "In consegna" : "In lavorazione";
            return $"{phase}  ·  {p}/{r.duration} s";
        }

        private void Picture(string path, Vector2 foot, float size)
        {
            if (!art.TryGetValue(path, out Texture2D texture))
                art[path] = texture = Resources.Load<Texture2D>(path);
            if (texture != null)
                GUI.DrawTexture(new Rect(foot.x - size / 2, foot.y - size, size, size), texture, ScaleMode.ScaleToFit);
        }

        private void DrawBuilding(int column, Vector2 foot, float size)
        {
            GUI.DrawTextureWithTexCoords(new Rect(foot.x - size / 2, foot.y - size, size, size),
                Architecture, new Rect(column / 5f, (2 - Id) / 3f, .2f, 1f / 3));
        }

        private static void Fill(Rect area, Color tint)
        {
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DrawDistrict(Rect map)
        {
            GUI.BeginGroup(map);
            float w = map.width;
            int offset = (int)((uint)(Seed * 31 + Id * 17) % Lines);
            Vector2 Site(int i)
            {
                int slot = (i + offset) % Lines;
                return slot < 4 ? new Vector2((slot + .5f) * w / 4, 76)
                    : new Vector2((slot - 3) * w / 4, 255);
            }

            Color road = new Color(.71f, .56f, .36f);
            Fill(new Rect(0, 0, w, map.height), new Color(.22f, .32f, .23f));
            var market = new Vector2(w * .5f, 165);
            Fill(new Rect(0, market.y - 7, w, 14), road);
            for (int i = 0; i < Lines; i++)
            {
                if (!s.built[i] && s.project != i) continue;
                Vector2 site = Site(i);
                Fill(new Rect(site.x - 5, Mathf.Min(site.y, market.y), 10, Mathf.Abs(site.y - market.y)), road);
            }
            Fill(new Rect(0, 369, w, 12), road);
            DrawBuilding(MarketArt, market, 64);
            for (int i = 0; i < s.beds / 2 + (s.project == House ? 1 : 0); i++)
            {
                int plot = (Seed & 1) == 0 ? i : 6 - i;
                var home = new Vector2((plot + .5f) * w / 7, 365);
                if (i < s.beds / 2) DrawBuilding(0, home, 57);
                else Picture("Buildings/construction", home, 57);
            }
            int workers = 0;
            for (int i = 0; i < Lines; i++)
            {
                if (!s.built[i] && s.project != i) continue;
                Vector2 site = Site(i);
                Recipe r = Line(i);
                if (s.project == i) Picture("Buildings/construction", site, 64);
                else DrawBuilding(WorkshopArt(i), site, 64);
                GUI.Box(new Rect(site.x - 52, site.y + 2, 104, 22), s.project == i ? "Cantiere" : r.name);
                if (s.project == i || s.progress[i] > 0)
                {
                    float fraction = s.project == i ? s.construction / (float)BuildTime : s.progress[i] / (float)r.duration;
                    Fill(new Rect(site.x - 46, site.y + 24, 92 * fraction, 3), new Color(1, .77f, .35f));
                }
                if (!s.staffed[i] || s.progress[i] == 0) continue;
                float progress = s.progress[i] + (float)(s.time - s.tick);
                float travel = Mathf.Min(progress, r.duration - progress) / Trip;
                float across = Mathf.Abs(site.x - market.x);
                float distance = (across + Mathf.Abs(site.y - market.y)) * Mathf.Clamp01(travel);
                Vector2 bend = new Vector2(site.x, market.y);
                Vector2 worker = distance < across ? Vector2.MoveTowards(market, bend, distance)
                    : Vector2.MoveTowards(bend, site, distance - across);
                worker.x += 18;
                bool returning = progress >= r.duration - Trip;
                DrawResident(worker, travel < 1, i, 48, (site.x < market.x) != returning);
                workers++;
                if (progress >= r.duration - Trip || progress < Trip && r.cost > 0)
                    Fill(new Rect(worker.x + 6, worker.y - 15, 8, 8), new Color(1, .74f, .25f));
            }
            // The simulation tracks residents as a count. Show everyone outside
            // the active production lines in pairs along the residential lane.
            for (int i = 0; i < s.population - workers; i++)
            {
                int plot = (Seed & 1) == 0 ? i / 2 : 6 - i / 2;
                float x = (plot + (i % 2 == 0 ? .27f : .73f)) * w / 7;
                DrawResident(new Vector2(x, 377 + (i % 2) * 7), false, i, 32, i % 2 == 1);
            }
            GUI.EndGroup();
        }
    }
}
