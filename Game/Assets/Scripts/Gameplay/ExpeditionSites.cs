using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    internal enum SiteKind { Copper, Iron, Ruins, Temple, Monument = 5, City = 6 }

    [System.Serializable]
    internal sealed class ExpeditionSite
    {
        public Vector2Int cell;
        public SiteKind kind;
        public int cityId;
        public bool pending, open, selected;
        public float work;
        [System.NonSerialized] internal Transform marker;
        internal bool IsDeposit => kind == SiteKind.Copper || kind == SiteKind.Iron;
    }

    internal sealed class ExpeditionSites
    {
        private static (string title, string account) Description(SiteKind kind) => kind switch
        {
            SiteKind.Copper => ("Giacimento di rame", "Tra le rocce affiorano venature di rame verde e rossastro."),
            SiteKind.Iron => ("Giacimento di ferro", "La parete rocciosa è attraversata da una vena di ferro."),
            SiteKind.Ruins => ("Rovine antiche", "Fra le colonne spezzate si distinguono ancora alcune iscrizioni."),
            SiteKind.Temple => ("Tempio abbandonato", "Un sentiero conduce a un tempio deserto. Sotto il frontone si vede un antico emblema."),
            SiteKind.City => ("Città", "Un mercato permanente oltre le terre del villaggio."),
            SiteKind.Monument => ("Monumento leggendario", "Un arco dorato circonda una stele. Gli anziani ricordano un racconto su questo luogo."),
            _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
        };

        private readonly PrototypeBootstrap village;
        private readonly InfiniteBiomeWorld world;
        private readonly Dictionary<Vector2Int, ExpeditionSite> found = new();
        private readonly Dictionary<SiteKind, Sprite> art = new();
        private readonly List<ExpeditionSite> pending = new();
        internal bool Contains(Vector3Int cell) => found.ContainsKey((Vector2Int)cell);
        internal int Count => found.Count;
        internal int Pending => pending.Count;

        internal ExpeditionSites(PrototypeBootstrap village, InfiniteBiomeWorld world)
        {
            this.village = village;
            this.world = world;
        }

        internal (Vector3Int cell, SiteKind kind)[] PreviewRoute { get; set; }
        private const int SurveyRadius = 8;

        // One jittered candidate per sector, independent of travel order and chunk lifetime.
        internal void Survey(Vector3Int center)
        {
            const int size = 18;
            var origin = world.GroundTilemap.WorldToCell(village.VillageCenter);
            if (PreviewRoute != null)
            {
                foreach (var site in PreviewRoute)
                    TryDiscover(center, origin, site.cell, site.kind);
                return;
            }
            village.Commerce.Survey(center, SurveyRadius, this);
            int endY = InfiniteBiomeWorld.FloorDivide(center.y + SurveyRadius, size);
            int endX = InfiniteBiomeWorld.FloorDivide(center.x + SurveyRadius, size);
            for (int y = InfiniteBiomeWorld.FloorDivide(center.y - SurveyRadius, size); y <= endY; y++)
            for (int x = InfiniteBiomeWorld.FloorDivide(center.x - SurveyRadius, size); x <= endX; x++)
            {
                uint roll = InfiniteBiomeWorld.Hash(x, y, world.Seed + 37246);
                var cell = new Vector3Int(x * size + 3 + (int)(roll % 12), y * size + 3 + (int)(roll / 12 % 12), 0);
                uint rarity = roll / 144 % 100;
                if (rarity >= 88 && rarity < 98) continue;
                var kind = rarity < 40 ? SiteKind.Copper : rarity < 65 ? SiteKind.Iron :
                    rarity < 78 ? SiteKind.Ruins : rarity < 88 ? SiteKind.Temple : SiteKind.Monument;
                TryDiscover(center, origin, cell, kind);
            }
        }

        private void TryDiscover(Vector3Int center, Vector3Int origin, Vector3Int cell, SiteKind kind)
        {
            if ((cell - center).sqrMagnitude > SurveyRadius * SurveyRadius || (cell - origin).sqrMagnitude <= 26 * 26 ||
                found.ContainsKey((Vector2Int)cell) || village.Commerce.Planned((Vector2Int)cell) || !world.IsWalkableCell(cell) ||
                world.DecorationTilemap.HasTile(cell) || world.IsFarmlandCell(cell)) return;
            bool occupied = false;
            foreach (var tree in world.HarvestableTrees)
                if (tree != null && world.GroundTilemap.WorldToCell(tree.transform.position) == cell)
                {
                    occupied = true;
                    break;
                }
            if (occupied) return;
            if (!village.ReserveDiscovery(cell)) return;
            Add(new ExpeditionSite { cell = (Vector2Int)cell, kind = kind, pending = true });
        }

        internal IEnumerable<ExpeditionSite> Found => found.Values;
        internal ExpeditionSite At(Vector2Int cell) => found.TryGetValue(cell, out var site) ? site : null;
        internal Vector3 Position(ExpeditionSite site) => world.GroundTilemap.GetCellCenterWorld((Vector3Int)site.cell);

        internal void Add(ExpeditionSite site)
        {
            found.Add(site.cell, site);
            if (site.pending) pending.Add(site);
            if (!art.TryGetValue(site.kind, out var sprite))
                art[site.kind] = sprite = Resources.Load<Sprite>("Discoveries/" + site.kind);
            var marker = new GameObject(Description(site.kind).title);
            marker.transform.SetParent(village.transform, false);
            marker.transform.position = Position(site);
            var renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 29;
            site.marker = marker.transform;
            if (site.open) ShowMine(site);
        }

        internal static void ShowMine(ExpeditionSite site)
        {
            var entry = new GameObject("Ingresso miniera");
            entry.transform.SetParent(site.marker, false);
            var renderer = entry.AddComponent<SpriteRenderer>();
            renderer.sprite = Resources.Load<Sprite>("Buildings/mine_entry");
            renderer.sortingOrder = 30;
        }

        internal void DrawChart(Vector2 center, float scale)
        {
            foreach (var site in found.Values)
            {
                var offset = ((Vector2)Position(site) - center) * scale;
                var rect = new Rect(Mathf.Round(Screen.width * .5f + offset.x) - 12,
                    Mathf.Round(Screen.height * .5f - offset.y) - 12, 24, 24);
                if (site.kind == SiteKind.City)
                {
                    rect = new Rect(rect.center.x - 16, rect.center.y - 16, 32, 32);
                    if (GUI.Button(rect, new GUIContent(art[site.kind].texture, village.Commerce.Name(site.cityId)), GUIStyle.none))
                    {
                        village.GetComponent<PrototypeUI>().ShowContact(site.cityId);
                        GUIUtility.ExitGUI();
                    }
                }
                else if (Event.current.type == EventType.Repaint) GUI.DrawTexture(rect, art[site.kind].texture);
            }
        }

        internal void Report(string name)
        {
            foreach (var site in pending)
            {
                var (title, account) = Description(site.kind);
                if (site.kind == SiteKind.City)
                {
                    title = "Contatto · " + village.Commerce.Name(site.cityId);
                    account = village.Commerce.Staples(site.cityId) + " Apri la scheda dalla carta dei biomi.";
                }
                var position = (Vector2)Position(site);
                var delta = position - (Vector2)village.VillageCenter;
                var direction = Mathf.Abs(delta.y) < .42f * Mathf.Abs(delta.x) ? "" : delta.y > 0 ? "nord" : "sud";
                if (Mathf.Abs(delta.x) >= .42f * Mathf.Abs(delta.y))
                    direction += (direction.Length > 0 ? "-" : "") + (delta.x > 0 ? "est" : "ovest");
                village.GetComponent<VillageMessenger>().Report(title,
                    $"{name} ha segnalato un luogo a {Mathf.RoundToInt(delta.magnitude)} celle a {direction} del falò. " +
                    account, position, false, VillageMessenger.Kind.Expedition);
                site.pending = false;
            }
            pending.Clear();
        }

        internal ExpeditionSite[] Capture() => new List<ExpeditionSite>(found.Values).ToArray();

        internal void Restore(ExpeditionSite[] sites)
        {
            if (sites == null) return;
            foreach (var site in sites)
            {
                // Older saves used 4 for a retired site. Keep the original monument ID.
                if ((int)site.kind == 4) continue;
                village.ReserveDiscovery((Vector3Int)site.cell);
                Add(site);
            }
        }
    }
}
