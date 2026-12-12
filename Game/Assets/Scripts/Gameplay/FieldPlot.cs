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
        public float RemainingGrowth => Mathf.Max(0, growthSeconds - progress);
        private float progress, growthSeconds;
        private int yield;
        private readonly System.Collections.Generic.HashSet<int> owners = new System.Collections.Generic.HashSet<int>();
        private readonly System.Collections.Generic.List<Vector3Int> footprint = new System.Collections.Generic.List<Vector3Int>();
        public System.Collections.Generic.IReadOnlyList<Vector3Int> Footprint => footprint;
        public bool Removed { get; private set; }
        public void SetFootprint(System.Collections.Generic.IEnumerable<Vector3Int> cells)
        { footprint.Clear(); footprint.AddRange(cells); }
        public void MarkRemoved() { Removed = true; owners.Clear(); }
        private int workersAssigned;
        public int WorkersAssigned { get => workersAssigned; set => workersAssigned = Mathf.Clamp(value, 0, WorkerLimit); }
        public int Width { get; private set; } = 3;
        public int Height { get; private set; } = 3;
        public int CellCount => Width * Height;
        public int WorkerLimit => Mathf.CeilToInt(CellCount / 6f);
        public string Description => Width + " x " + Height + " | " + yield + " cibi | crescita " + growthSeconds + " s";
        private float WorkScale => CellCount / 9f;
        private BalanceRecorder reports;
        private SpriteRenderer visual;
        private static Sprite square;
        public void Initialize(int harvestYield, float growth, BalanceRecorder recorder, int width = 3, int height = 0)
        {
            if (height == 0) height = width;
            if (width < 1 || height < 1 || width > 15 || height > 15 || width * height > 15)
                throw new System.ArgumentOutOfRangeException(nameof(width), "A field supports up to 15 tiles");
            Width = width; Height = height;
            yield = Mathf.Max(1, Mathf.RoundToInt(harvestYield * WorkScale)); growthSeconds = Mathf.Max(1, growth); reports = recorder;
            if (square == null) square = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), Vector2.one * .5f, 1);
            visual = gameObject.AddComponent<SpriteRenderer>(); visual.sprite = square;
            visual.sortingOrder = 5; transform.localScale = new Vector3(Width - .2f, Height - .2f, 1);
            SetStage(CropStage.Preparation);
        }
        private void SetStage(CropStage value)
        {
            Stage = value; progress = 0;
            if (visual != null) visual.color = value == CropStage.Preparation ? new Color(.40f,.25f,.15f,.85f) :
                value == CropStage.Growing ? new Color(.37f,.55f,.20f,.85f) : new Color(.78f,.65f,.24f,.85f);
            reports?.Record("crop_stage_changed", name, value.ToString());
        }
        public bool Available(int worker) => !Removed && worker != 0 && Stage != CropStage.Growing && (owners.Contains(worker) || owners.Count < WorkersAssigned);
        public void Claim(int worker) { if (worker != 0 && owners.Count < Mathf.Max(1, WorkersAssigned)) owners.Add(worker); }
        public void Release(int worker) { owners.Remove(worker); }
        public bool OwnedBy(int worker) => owners.Contains(worker);
        private void Update() { AdvanceGrowth(Time.deltaTime); }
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
            if (progress < duration * WorkScale) return;
            if (Stage == CropStage.Preparation) SetStage(CropStage.Sowing);
            else if (Stage == CropStage.Sowing) { SetStage(CropStage.Growing); owners.Clear(); }
            else { Stock = yield; SetStage(CropStage.Ready); reports?.Record("crop_produced", name, "food", yield); }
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
