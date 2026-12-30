using UnityEngine;

namespace Echi.Gameplay
{
    // One pair of rows per workshop. The bottom 24 pixels keep the original lot pivot.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WorkshopVisual : MonoBehaviour
    {
        private const int Columns = 12, Rows = 20;
        private static Sprite[,] frames;
        private SpriteRenderer artwork;
        private int row;
        private int workFrame = -1;
        internal bool IsWorking { get; private set; }
        private float phase;
        private float rotor;
        private MillBird visitor;

        internal static int RowFor(VillageBuilding kind) => kind switch
        {
            VillageBuilding.Mill => 0,
            VillageBuilding.Bakery => 2,
            VillageBuilding.Coop => 4,
            VillageBuilding.Kiln => 6,
            VillageBuilding.Foundry => 8,
            VillageBuilding.Forge => 10,
            VillageBuilding.Market => 12,
            VillageBuilding.Weaver => 14,
            VillageBuilding.Apiary => 16,
            VillageBuilding.Infirmary => 18,
            _ => -1
        };

        internal void Initialize(VillageBuilding kind)
        {
            artwork = GetComponent<SpriteRenderer>();
            row = RowFor(kind);
            if (frames == null || frames[0, 0] == null)
            {
                var sheet = Resources.Load<Texture2D>("Buildings/workshop_animation");
                if (sheet == null || sheet.width != Columns * 24 || sheet.height != Rows * 32)
                {
                    Debug.LogError("Missing or invalid workshop animation sheet", this);
                    enabled = false;
                    return;
                }
                frames = new Sprite[Rows, Columns];
                for (var y = 0; y < Rows; y++)
                for (var x = 0; x < Columns; x++)
                    frames[y, x] = Sprite.Create(sheet, new Rect(x * 24, (Rows - 1 - y) * 32, 24, 32),
                        new Vector2(.5f, 12f / 32), 16, 0, SpriteMeshType.FullRect);
            }
            if (kind == VillageBuilding.Mill) visitor = new MillBird(artwork);
            Advance(0, false);
        }

        // Stalled work retains its progress, so a nonzero progress bar alone cannot drive animation.
        internal void MarkWorking() => workFrame = Time.frameCount;

        private void LateUpdate()
        {
            if (Time.deltaTime > 0) Advance(Time.deltaTime, workFrame == Time.frameCount);
        }

        private void Advance(float seconds, bool working)
        {
            IsWorking = working;
            if (row == 0)
            {
                // Keep exactly the last working pose while the mill is stopped.
                if (working) rotor = Mathf.Repeat(rotor + seconds * 10, Columns);
                artwork.sprite = frames[0, (int)rotor];
                visitor.Advance(seconds, working, (int)rotor);
                return;
            }

            var fps = row switch
            {
                4 => working ? 4f : 1.5f,
                12 or 18 => working ? 5f : 3f,
                _ => working ? 8f : 4f
            };
            phase = Mathf.Repeat(phase + seconds * fps, Columns);
            artwork.sprite = frames[working ? row : row + 1, (int)phase];
        }
    }
}
