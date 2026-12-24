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
        public VillageExpedition Expedition { get; private set; }
        public int KnownCells => known.Count;
        internal int Survey(Vector3Int cell)
        {
            int before = known.Count;
            Reveal((Vector2Int)cell, 8);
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

        private void Reveal(Vector2Int center, int radius)
        {
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
                if (x * x + y * y <= radius * radius) Discover(center + new Vector2Int(x, y));
        }

        private void OnGUI()
        {
            if (Camera.main == null) return;
            if (controller == null) controller = Camera.main.GetComponent<WorldCameraController>();
            if (!Arrived && (controller == null || !controller.IsMapView))
            {
                int depth = GUI.depth;
                GUI.depth = 1000;
                VillageUITheme.Fill(new Rect(0, 0, Screen.width, Screen.height), VillageUITheme.Plum);
                GUI.depth = depth;
                return;
            }
            if (controller == null) return;
            if (!Arrived && controller.IsMapView) DrawChoice();
            if (Arrived && !village.VillageStarted && !GetComponent<DebugToolsUI>().IsOpen)
            {
                VillageUITheme.Ensure();
                if (GUI.Button(ArrivalHint, "Clicca sul terreno quando il falò è verde.\nTorna al centro della radura", VillageUITheme.ScreenQuietButton))
                    controller.FocusVillage(Arrival);
            }
            if (Arrived && !controller.IsMapView && Event.current.type == EventType.Repaint)
                DrawClouds(Camera.main);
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

        // One reusable cloud texture for unexplored land. Only touched blocks need their own alpha mask.
        private const int Block = 32, Resolution = 256;
        private const int PixelsPerCell = Resolution / Block;
        private readonly Dictionary<Vector2Int, Texture2D> masks = new();
        private readonly HashSet<Vector2Int> dirty = new();
        private Texture2D clouds;
        private Color32[] pattern, pixels;
        private float[] fringes;

        private void Discover(Vector2Int cell)
        {
            if (!known.Add(cell)) return;
            for (int y = -2; y <= 2; y += 4)
            for (int x = -2; x <= 2; x += 4)
                dirty.Add(new Vector2Int((cell.x + x) >> 5, (cell.y + y) >> 5));
        }

        private void MakeClouds()
        {
            pattern = new Color32[Resolution * Resolution];
            pixels = new Color32[pattern.Length];
            fringes = new float[pattern.Length];
            for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
            {
                pattern[y * Resolution + x] = PixelCloudArt.Sample(x, y, Resolution);
                fringes[y * Resolution + x] = PixelCloudArt.Fringe(x, y, Resolution);
            }
            clouds = NewTexture();
            clouds.SetPixels32(pattern);
            clouds.Apply(false, true);
        }

        private static Texture2D NewTexture() => new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };

        private Texture2D Mask(Vector2Int key)
        {
            masks.TryGetValue(key, out var texture);
            if (!dirty.Remove(key)) return texture ?? clouds;
            if (texture == null) masks[key] = texture = NewTexture();
            System.Array.Copy(pattern, pixels, pattern.Length);
            var unknownOffsets = new Vector2[25];
            for (int y = 0; y < Block; y++)
            for (int x = 0; x < Block; x++)
            {
                var cell = key * Block + new Vector2Int(x, y);
                if (!known.Contains(cell)) continue;
                // Shape the fringe inward only: unexplored cells stay completely opaque.
                int unknownCount = 0;
                for (int j = -2; j <= 2; j++)
                for (int i = -2; i <= 2; i++)
                    if (!known.Contains(cell + new Vector2Int(i, j)))
                        unknownOffsets[unknownCount++] = new Vector2(i, j);
                for (int dy = 0; dy < PixelsPerCell; dy++)
                for (int dx = 0; dx < PixelsPerCell; dx++)
                {
                    int px = x * PixelsPerCell + dx, py = y * PixelsPerCell + dy;
                    int index = py * Resolution + px;
                    if (unknownCount == 0)
                    {
                        pixels[index].a = 0;
                        continue;
                    }
                    float nearest = 9;
                    var offset = new Vector2((dx + .5f) / PixelsPerCell - .5f,
                        (dy + .5f) / PixelsPerCell - .5f);
                    for (int i = 0; i < unknownCount; i++)
                        nearest = Mathf.Min(nearest, (unknownOffsets[i] - offset).sqrMagnitude);
                    float fringe = fringes[index];
                    pixels[index].a = nearest < fringe * fringe ? (byte)255 : (byte)0;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        private void DrawClouds(Camera cam)
        {
            if (clouds == null) MakeClouds();
            int depth = GUI.depth;
            GUI.depth = 900;
            float scale = Screen.height / (2 * cam.orthographicSize);
            Vector2 bottom = (Vector2)cam.transform.position - new Vector2(Screen.width, Screen.height) / (2 * scale);
            float size = Block * scale;
            for (int y = Mathf.FloorToInt(bottom.y / Block); y * Block < bottom.y + Screen.height / scale; y++)
            for (int x = Mathf.FloorToInt(bottom.x / Block); x * Block < bottom.x + Screen.width / scale; x++)
            {
                var rect = new Rect((x * Block - bottom.x) * scale, Screen.height - ((y + 1) * Block - bottom.y) * scale, size, size);
                GUI.DrawTexture(rect, Mask(new Vector2Int(x, y)));
            }
            GUI.depth = depth;
        }

        private void OnDestroy()
        {
            if (clouds != null) Destroy(clouds);
            foreach (var texture in masks.Values) Destroy(texture);
            if (settlers != null) Destroy(settlers);
        }
    }
}
