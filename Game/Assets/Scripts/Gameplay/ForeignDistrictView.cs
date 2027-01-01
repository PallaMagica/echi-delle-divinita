using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class ForeignCity
    {
        private const int MarketArt = 1;
        private static readonly Sprite[,] buildings = new Sprite[3, 5];
        private static readonly Sprite[,] residents = new Sprite[3, 8];
        private static readonly Sprite[,] roads = new Sprite[3, 16];
        private static readonly Vector2Int[] directions =
            { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private Sprite Road(int mask)
        {
            if (roads[Id, mask] == null)
            {
                var sheet = Resources.Load<Texture2D>("village_roads");
                int row = Id == 0 ? 3 : Id == 1 ? 6 : 0;
                roads[Id, mask] = Sprite.Create(sheet, new Rect(mask * 16, sheet.height - (row+1)*16, 16, 16),
                    Vector2.one * .5f, 16, 0, SpriteMeshType.FullRect);
            }
            return roads[Id, mask];
        }

        private static Texture2D architecture;
        private static Texture2D Architecture => architecture != null ? architecture :
            architecture = Resources.Load<Texture2D>("foreign_architecture");

        private static int WorkshopArt(int line) => line switch
        {
            0 or 4 => 4, 1 or 5 => 2, _ => 3
        };

        private Sprite Building(int column)
        {
            if (buildings[Id, column] == null)
                buildings[Id, column] = Sprite.Create(Architecture, new Rect(column * 32, (2 - Id) * 32, 32, 32),
                    new Vector2(.5f, .28f), 16, 0, SpriteMeshType.FullRect);
            return buildings[Id, column];
        }

        internal Sprite Person(int column)
        {
            if (residents[Id, column] == null)
            {
                if (peopleAtlas == null) peopleAtlas = Resources.Load<Texture2D>("foreign_people");
                residents[Id, column] = Sprite.Create(peopleAtlas, new Rect(column * 16, (2 - Id) * 16, 16, 16),
                    new Vector2(.5f, 1f / 16), 16, 0, SpriteMeshType.FullRect);
            }
            return residents[Id, column];
        }

        private Transform district;
        private SpriteRenderer[] plots, people;
        private Vector3[][] routes;
        private int lastPose = -1;
        private int lastLayout = -1;
        private Vector2Int center;
        private readonly HashSet<Vector2Int> connected = new();
        private readonly Dictionary<Vector2Int, SpriteRenderer> lanes = new();
        private VillageCommerce.Lot[] lots;
        // Interleave homes and workplaces, so even a narrow coast gets both.
        private static readonly int[] Order = { 7, 0, 8, 1, 9, 2, 10, 4, 11, 3, 12, 5, 13, 6 };

        private SpriteRenderer Piece(string title, Vector3 position, int layer)
        {
            var obj = new GameObject(title);
            obj.transform.SetParent(district, false);
            obj.transform.localPosition = position;
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = layer;
            return renderer;
        }

        internal void PlaceDistrict(Transform marker, Vector2Int origin, VillageCommerce.Lot[] plan)
        {
            marker.name = Name;
            marker.GetComponent<SpriteRenderer>().sprite = Building(MarketArt);
            district = new GameObject("Quartiere di " + Name).transform;
            district.SetParent(marker, false);
            lots = plan;
            center = origin;
            district.gameObject.SetActive(false);
        }

        private void CreateDistrict()
        {
            plots = new SpriteRenderer[lots.Length];
            people = new SpriteRenderer[14];
            routes = new Vector3[lots.Length][];
            for (int i = 0; i < lots.Length; i++)
            {
                var cells = lots[i].route;
                var path = routes[i] = new Vector3[cells.Length + 1];
                for (int j = 0; j < cells.Length; j++)
                {
                    var cell = cells[j];
                    var p = path[j+1] = (Vector3Int)(cell - center);
                    if (j == cells.Length - 1 || lanes.ContainsKey(cell)) continue;
                    lanes[cell] = Piece("Via", p, 12);
                }
                plots[i] = Piece(Order[i] >= House ? "Casa" : Line(Order[i]).name, path[cells.Length], 28);
            }
            for (int i = 0; i < people.Length; i++) people[i] = Piece(PeopleName, Vector3.zero, 33);
        }

        private void RefreshDistrict()
        {
            connected.Clear();
            connected.Add(center);
            for (int i = 0; i < lots.Length; i++)
            {
                int slot = Order[i];
                bool home = slot >= House;
                bool built = home ? slot - House < s.beds / 2 : s.built[slot];
                bool building = home ? s.project == House && slot == House + s.beds / 2 : s.project == slot;
                plots[i].enabled = built || building;
                if (!plots[i].enabled) continue;
                plots[i].sprite = building ? Resources.Load<Sprite>("Buildings/construction") :
                    Building(home ? 0 : WorkshopArt(slot));
                connected.UnionWith(lots[i].route);
            }
            foreach (var pair in lanes)
            {
                pair.Value.enabled = connected.Contains(pair.Key);
                if (!pair.Value.enabled) continue;
                int mask = 0;
                for (int i = 0; i < directions.Length; i++)
                    if (connected.Contains(pair.Key + directions[i])) mask |= 1 << i;
                pair.Value.sprite = Road(mask);
            }
        }

        internal void DisplayDistrict(bool visible, int mobilized)
        {
            if (district.gameObject.activeSelf != visible) district.gameObject.SetActive(visible);
            if (!visible) return;
            if (plots == null) CreateDistrict();
            Flush();
            int pose = (int)(s.time * 10 % 100000);
            if (pose == lastPose) return;
            lastPose = pose;
            int layout = (s.beds << 4) + s.project + 1;
            for (int i = 0; i < Lines; i++) layout = (layout << 1) | (s.built[i] ? 1 : 0);
            if (lastLayout != layout)
            {
                RefreshDistrict();
                lastLayout = layout;
            }
            int present = s.population - mobilized;
            int count = 0;
            for (int i = 0; i < plots.Length && count < present; i++)
            {
                int line = Order[i];
                if (line >= House || !s.staffed[line] || s.progress[line] == 0) continue;
                float progress = s.progress[line] + (float)(s.time - s.tick);
                float left = Line(line).duration - progress;
                float fraction = Mathf.Clamp01(Mathf.Min(progress, left) / Trip);
                var path = routes[i];
                float distance = fraction * (path.Length - 1.5f);
                int step = (int)distance;
                var delta = path[step + 1] - path[step];
                var position = path[step] + delta * (distance - step);
                ShowPerson(count++, position, fraction < 1, (delta.x < 0) != (left < Trip));
            }
            for (; count < present; count++)
            {
                int home = (count / 2) * 2;
                Vector3 pos = home < plots.Length ? plots[home].transform.localPosition : Vector3.zero;
                pos += new Vector3(count % 2 == 0 ? -.38f : .38f, -.55f);
                ShowPerson(count, pos, false, count % 2 == 1);
            }
            for (; count < people.Length; count++) people[count].enabled = false;
        }

        private void ShowPerson(int index, Vector3 point, bool moving, bool left)
        {
            var person = people[index];
            person.enabled = true;
            person.transform.localPosition = point;
            person.flipX = left;
            person.sprite = Person((moving ? 4 : 0) + ((int)(s.time * (moving ? 5 : 2) % 4) + index) % 4);
        }
    }
}
