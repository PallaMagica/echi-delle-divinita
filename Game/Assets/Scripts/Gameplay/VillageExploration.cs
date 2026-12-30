using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Echi.Gameplay
{
    // The regional chart never exposes the streamed terrain. Only people reveal detail.
    public sealed class VillageExploration : MonoBehaviour
    {
        private PrototypeBootstrap village;
        private InfiniteBiomeWorld world;
        private WorldCameraController controller;
        private Vector2? selection;
        private string notice;
        private GameObject settlers;
        private int candidate;
        private readonly HashSet<Vector2Int> known = new();
        private readonly HashSet<Vector2Int> visited = new();
        public VillageMining Mining { get; private set; }
        public VillageExpedition Expedition { get; private set; }
        internal VillageCommerce Commerce => village.Commerce;
        internal Vector3Int Origin => world.GroundTilemap.WorldToCell(village.VillageCenter);
        internal ExpeditionSites Sites { get; private set; }
        public int DiscoveryCount => Sites.Count;
        public int PendingDiscoveries => Sites.Pending;
        public int KnownCells => known.Count;
        internal int Survey(Vector3Int cell)
        {
            int before = known.Count;
            Reveal((Vector2Int)cell, 8);
            Sites.Survey(cell);
            return known.Count - before;
        }
        public bool Checking { get; private set; }
        public bool Arrived { get; private set; }
        public Vector2 Arrival { get; private set; }
        public bool CanFound(Vector2 point) => Arrived && !village.VillageStarted && (point - Arrival).sqrMagnitude <= 64;
        internal Rect ArrivalHint
        {
            get
            {
                float width = Mathf.Min(Screen.width - 16, 510 * VillageUILayout.Scale);
                return new Rect((Screen.width - width) / 2, Screen.height - 16 - 68 * VillageUILayout.Scale,
                    width, 68 * VillageUILayout.Scale);
            }
        }
        public bool Known(Vector3Int cell) => known.Contains((Vector2Int)cell);
        internal Vector2Int[] Capture() => known.ToArray();

        internal void Initialize(PrototypeBootstrap owner, InfiniteBiomeWorld terrain)
        {
            village = owner;
            world = terrain;
            Sites = new ExpeditionSites(owner, terrain);
            Mining = new VillageMining(owner, Sites);
            Expedition = new VillageExpedition(owner, this);
        }

        public bool ChooseRegion(Vector2 point)
        {
            if (Checking || Arrived || village.VillageStarted || Camera.main == null) return false;
            controller = Camera.main.GetComponent<WorldCameraController>();
            if (controller == null || !controller.IsMapView) return false;
            selection = point;
            candidate = 0;
            Checking = true;
            controller.transform.position = new Vector3(point.x, point.y, controller.transform.position.z);
            return true;
        }

        private void Update()
        {
            if (Checking && world.LandingAreaLoaded(selection.Value))
            {
                // Check concentric square rings, spreading costly house and resource checks over frames.
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    if (candidate >= 25 * 25)
                    {
                        Checking = false;
                        selection = null;
                        notice = "Nessuna radura adatta.\nScegli un'altra zona vicino a un bosco.";
                        return;
                    }
                    int i = candidate++;
                    int r = (Mathf.FloorToInt(Mathf.Sqrt(i)) + 1) / 2;
                    int side = 2 * r, t = i - (side - 1) * (side - 1);
                    Vector2 offset = i == 0 ? Vector2.zero :
                        t < side ? new Vector2(t - r, -r) :
                        t < 2 * side ? new Vector2(r, t - 3 * r) :
                        t < 3 * side ? new Vector2(5 * r - t, r) : new Vector2(-r, 7 * r - t);
                    if (!world.TryGetCampfireLocation(selection.Value + offset, out var spot)) continue;
                    Arrive(spot);
                    return;
                }
            }
            if (!village.VillageStarted) return;
            foreach (var resident in village.Residents)
            {
                if (resident == Expedition.Traveller) continue;
                var cell = Cell(resident.transform.position);
                if (visited.Add(cell)) Reveal(cell, 4);
            }
        }

        private Vector2Int Cell(Vector2 position) => (Vector2Int)world.GroundTilemap.WorldToCell(position);

        private void Arrive(Vector2 spot)
        {
            Arrival = spot;
            Checking = false;
            Arrived = true;
            Reveal(Cell(spot), 11);
            controller.FocusVillage(spot);
            settlers = new GameObject("Coloni in attesa");
            for (int i = 0; i < PrototypeBootstrap.InitialResidents; i++)
            {
                var person = new GameObject("Colono " + (i + 1));
                person.transform.SetParent(settlers.transform);
                person.transform.position = spot + new Vector2(i - 1, i == 1 ? -2 : -1.5f);
                person.transform.localScale = Vector3.one * .8f;
                person.AddComponent<SpriteRenderer>().sortingOrder = 35;
                person.AddComponent<VillagerVisual>().Initialize(i);
            }
        }

        internal void Found(Vector2 center, Vector2Int[] previous)
        {
            if (settlers != null) Destroy(settlers);
            Checking = false;
            Arrived = true;
            if (previous != null) foreach (var cell in previous) Discover(cell);
            Reveal(Cell(center), 26);
            controller = Camera.main.GetComponent<WorldCameraController>();
            controller?.FocusVillage(center);
        }

        internal void RevealDistrict(Vector2Int center, int radius) => Reveal(center, radius);

        private void Reveal(Vector2Int center, int radius)
        {
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
                if (x * x + y * y <= radius * radius) Discover(center + new Vector2Int(x, y), true);
        }

        private void OnGUI()
        {
            // Unity orders OnGUI callbacks by component depth across events.
            // Keep the terrain overlay behind the HUD on layout, input and repaint alike.
            GUI.depth = 900;
            if (Camera.main == null) return;
            if (controller == null) controller = Camera.main.GetComponent<WorldCameraController>();
            if (!Arrived && (controller == null || !controller.IsMapView))
            {
                VillageUITheme.Fill(new Rect(0, 0, Screen.width, Screen.height), VillageUITheme.Plum);
                return;
            }
            if (controller == null) return;
            if (!Arrived && controller.IsMapView) DrawChoice();
            if (Arrived && !controller.IsMapView && Event.current.type == EventType.Repaint)
                clouds.Draw(Camera.main, known, village.Life?.Hour ?? 6f);
            if (Arrived && !village.VillageStarted && !GetComponent<DebugToolsUI>().IsOpen)
            {
                VillageUITheme.Ensure();
                if (GUI.Button(ArrivalHint, "Clicca sul terreno quando il falò è verde.\nTorna al centro della radura", VillageUITheme.ScreenQuietButton))
                    controller.FocusVillage(Arrival);
            }
        }

        private void DrawChoice()
        {
            var e = Event.current;
            var debug = GetComponent<DebugToolsUI>();
            if (debug != null && debug.IsOpen) return;
            VillageUITheme.Ensure();
            float s = VillageUILayout.Scale;
            float width = Mathf.Min(460 * s, Screen.width - 16);
            var rect = new Rect((Screen.width - width) * .5f, Screen.height - 76 - 72 * s, width, 72 * s);
            if (selection.HasValue)
            {
                var delta = (selection.Value - controller.MapCenter) * (Screen.height / (2 * controller.MapSize));
                var marker = new Rect(Screen.width / 2f + delta.x - 12, Screen.height / 2f - delta.y - 12, 24, 24);
                VillageUITheme.Fill(marker, VillageUITheme.Plum);
                VillageUITheme.Fill(new Rect(marker.x + 3, marker.y + 10, 18, 4), VillageUITheme.Gold);
                VillageUITheme.Fill(new Rect(marker.x + 10, marker.y + 3, 4, 18), VillageUITheme.Gold);
                if (Checking) GUI.Box(rect, "Verifica della zona in corso…", VillageUITheme.ScreenQuietButton);
                else if (GUI.Button(rect, "Porta qui i tre coloni\nLa scelta della zona è definitiva", VillageUITheme.ScreenButton))
                    ChooseRegion(selection.Value);
            }
            else GUI.Box(rect, notice ?? "Scegli sulla carta una pianura o un bosco.", VillageUITheme.ScreenQuietButton);
            if (Checking || e.type != EventType.MouseDown || e.button != 0 || e.mousePosition.y < 92 ||
                e.mousePosition.y >= rect.y || GetComponent<VillageTutorial>().BlocksWorldInput(e.mousePosition) ||
                GetComponent<VillageSave>()?.BlocksPlacement(e.mousePosition) == true ||
                (debug != null && debug.BlocksWorldInput(e.mousePosition))) return;
            selection = controller.MapPosition(e.mousePosition);
            e.Use();
        }

        private readonly PixelCloudArt clouds = new();

        private void Discover(Vector2Int cell, bool animate = false)
        {
            if (known.Add(cell) && animate) clouds.Reveal(cell);
        }

        private void OnDestroy()
        {
            clouds.Dispose();
            if (settlers != null) Destroy(settlers);
        }
    }
}
