using UnityEngine;
namespace Echi.Gameplay
{
    public enum CropStage { Preparation, Sowing, Growing, Harvesting, Ready }
    public sealed class FieldPlot : MonoBehaviour
    {
        public CropStage Stage { get; private set; }
        public int Stock { get; private set; }
        public string Status => Stage == CropStage.Preparation ? "Preparazione" : Stage == CropStage.Sowing ? "Semina" :
            Stage == CropStage.Growing ? "Crescita" : Stage == CropStage.Harvesting ? "Raccolta" : "Attesa di trasporto";
        internal VillageLife Calendar { get; set; }
        public float RemainingGrowth
        {
            get
            {
                float remaining = Mathf.Max(0, growthSeconds - progress);
                return Stage == CropStage.Growing && Calendar != null && Calendar.SeasonalGrowth
                    ? Calendar.Climate.TimeToGrow(Calendar.Elapsed, remaining) : remaining;
            }
        }
        public float GrowthProgress => growthSeconds <= 0 ? 0 : Mathf.Clamp01(progress / growthSeconds);
        private float progress, growthSeconds;
        private int yield;
        internal bool HasSickles { get; set; }
        public int HarvestYield => yield + SickleBonus(CellCount, HasSickles);
        internal static int SickleBonus(int area, bool sickles) => sickles ? (area + 2) / 3 : 0;
        internal static int BaseYield(int area, int standardYield) => Mathf.Max(1, Mathf.RoundToInt(standardYield * (area / 9f)));
        private readonly System.Collections.Generic.HashSet<int> owners = new System.Collections.Generic.HashSet<int>();
        private readonly System.Collections.Generic.List<Vector3Int> footprint = new System.Collections.Generic.List<Vector3Int>();
        public System.Collections.Generic.IReadOnlyList<Vector3Int> Footprint => footprint;
        public bool Removed { get; private set; }
        public void SetFootprint(System.Collections.Generic.IEnumerable<Vector3Int> cells)
        { footprint.Clear(); footprint.AddRange(cells); }
        public void MarkRemoved() { Removed = true; owners.Clear(); FieldWorkPositions.ReleaseField(this); }
        private int workersAssigned;
        public int WorkersAssigned { get => workersAssigned; set => workersAssigned = Mathf.Clamp(value, 0, WorkerLimit); }
        public int Width { get; private set; } = 3;
        public int Height { get; private set; } = 3;
        public int CellCount => Width * Height;
        public int WorkerLimit => WorkerSlots(CellCount);
        internal static int WorkerSlots(int area) => Mathf.CeilToInt(area / 6f);
        public string Description => Width + " x " + Height + " | " + HarvestYield + " grani | crescita base " + growthSeconds + " s";
        private float WorkScale => CellCount / 9f;
        private BalanceRecorder reports;
        private SpriteRenderer visual;
        private readonly System.Collections.Generic.List<SpriteRenderer> tileVisuals = new System.Collections.Generic.List<SpriteRenderer>();
        private readonly System.Collections.Generic.List<SpriteRenderer> preparationMarkers = new System.Collections.Generic.List<SpriteRenderer>();
        private bool firstPreparation = true;
        private static Sprite[] cropSprites;
        private static Sprite square;
        public void Initialize(int harvestYield, float growth, BalanceRecorder recorder, int width = 3, int height = 0)
        {
            if (height == 0) height = width;
            if (width < 1 || height < 1 || width > 15 || height > 15 || width * height > 15)
                throw new System.ArgumentOutOfRangeException(nameof(width), "A field supports up to 15 tiles");
            Width = width; Height = height;
            yield = BaseYield(CellCount, harvestYield); growthSeconds = Mathf.Max(1, growth); reports = recorder;
            if (cropSprites == null)
            {
                var names = new[] { "preparation", "sowing", "growing", "harvesting", "ready" };
                cropSprites = new Sprite[names.Length];
                for (var i = 0; i < names.Length; i++) cropSprites[i] = Resources.Load<Sprite>("Farming/field_" + names[i]);
            }
            var hasAllSprites = true;
            foreach (var sprite in cropSprites) if (sprite == null) hasAllSprites = false;
            if (hasAllSprites)
            {
                // Render one native-scale tile per occupied cell: stretching a
                // single sprite would distort furrows on rectangular fields.
                for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    var child = new GameObject("Field tile " + x + "," + y);
                    child.transform.SetParent(transform, false);
                    child.transform.localPosition = new Vector3(x - (Width - 1) * .5f, y - (Height - 1) * .5f, 0);
                    var tile = child.AddComponent<SpriteRenderer>();
                    // Above terrain transition layers (up to 9), below paths and
                    // decorations, so crops remain visible on every green biome.
                    tile.sortingOrder = 10;
                    tileVisuals.Add(tile);
                }
                var stake = Resources.Load<Sprite>("Farming/field_stake");
                if (stake != null)
                {
                    // Four small stakes mark the future plot while soil is still
                    // being cleared. They are visual only and occupy no cell.
                    for (var y = -1; y <= 1; y += 2)
                    for (var x = -1; x <= 1; x += 2)
                    {
                        var marker = new GameObject("Field preparation stake");
                        marker.transform.SetParent(transform, false);
                        marker.transform.localPosition = new Vector3(x * (Width * .5f - .15f), y * (Height * .5f - .15f), 0);
                        var renderer = marker.AddComponent<SpriteRenderer>();
                        renderer.sprite = stake;
                        renderer.sortingOrder = 11;
                        preparationMarkers.Add(renderer);
                    }
                }
            }
            else
            {
                // A missing import must not prevent the agricultural simulation.
                if (square == null) square = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), Vector2.one * .5f, 1);
                visual = gameObject.AddComponent<SpriteRenderer>(); visual.sprite = square;
                visual.sortingOrder = 10; transform.localScale = new Vector3(Width - .2f, Height - .2f, 1);
            }
            SetStage(CropStage.Preparation);
        }
        internal VillageSnapshot.Plot Capture() => new VillageSnapshot.Plot
        {
            position = transform.position, name = name, cells = footprint.ToArray(), width = Width, height = Height,
            stock = Stock, workers = WorkersAssigned, progress = progress, stage = Stage, first = firstPreparation
        };

        internal void Restore(VillageSnapshot.Plot data)
        {
            SetFootprint(data.cells);
            SetStage(data.stage);
            firstPreparation = data.first;
            progress = data.progress;
            Stock = data.stock;
            WorkersAssigned = data.workers;
            UpdatePreparationVisual();
        }

        private void SetStage(CropStage value)
        {
            Stage = value; progress = 0;
            foreach (var tile in tileVisuals) if (tile != null) tile.sprite = cropSprites[(int)value];
            if (value != CropStage.Preparation) firstPreparation = false;
            UpdatePreparationVisual();
            if (visual != null) visual.color = value == CropStage.Preparation ? new Color(.40f,.25f,.15f,.85f) :
                value == CropStage.Growing ? new Color(.37f,.55f,.20f,.85f) : new Color(.78f,.65f,.24f,.85f);
            reports?.Record("crop_stage_changed", name, value.ToString());
        }
        private void UpdatePreparationVisual()
        {
            var showing = firstPreparation && Stage == CropStage.Preparation && preparationMarkers.Count > 0;
            foreach (var marker in preparationMarkers) if (marker != null) marker.enabled = showing;
            // Reveal contiguous columns as the real preparation work advances.
            // This changes only presentation; a paused or unstaffed field remains
            // exactly where its work left off.
            var preparedColumns = showing ? Mathf.Clamp(Mathf.FloorToInt(progress / (8f * WorkScale) * Width), 0, Width) : Width;
            for (var i = 0; i < tileVisuals.Count; i++)
                if (tileVisuals[i] != null) tileVisuals[i].enabled = !showing || i % Width < preparedColumns;
        }
        public bool Available(int worker) => !Removed && worker != 0 && Stage != CropStage.Growing && (owners.Contains(worker) || owners.Count < WorkersAssigned);
        public void Claim(int worker) { if (worker != 0 && owners.Count < Mathf.Max(1, WorkersAssigned)) owners.Add(worker); }
        public void Release(int worker) { owners.Remove(worker); }
        public bool OwnedBy(int worker) => owners.Contains(worker);
        public void AdvanceGrowth(float seconds)
        {
            if (Stage != CropStage.Growing) return;
            progress += Mathf.Max(0, seconds);
            if (progress >= growthSeconds) SetStage(CropStage.Harvesting);
        }
        public void Work(int worker, float seconds)
        {
            if (!owners.Contains(worker) || Stage == CropStage.Ready || Stage == CropStage.Growing) return;
            progress += Mathf.Max(0, seconds);
            var duration = Stage == CropStage.Preparation ? 8f : Stage == CropStage.Sowing ? 4f : 8f;
            if (Stage == CropStage.Preparation && firstPreparation) UpdatePreparationVisual();
            if (progress < duration * WorkScale) return;
            if (Stage == CropStage.Preparation) SetStage(CropStage.Sowing);
            else if (Stage == CropStage.Sowing) { SetStage(CropStage.Growing); owners.Clear(); }
            else { Stock = HarvestYield; SetStage(CropStage.Ready); reports?.Record("crop_produced", name, "food", Stock); }
        }
        public int Take(int worker, int capacity)
        {
            if (!owners.Contains(worker) || Stage != CropStage.Ready) return 0;
            var amount = Mathf.Min(Mathf.Max(0, capacity), Stock);
            Stock -= amount;
            if (Stock == 0) { owners.Clear(); SetStage(CropStage.Preparation); }
            return amount;
        }
    }
}
