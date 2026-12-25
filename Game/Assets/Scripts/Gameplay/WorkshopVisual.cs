using UnityEngine;

namespace Echi.Gameplay
{
    // One pair of rows per workshop. The bottom 24 pixels keep the original lot pivot.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WorkshopVisual : MonoBehaviour
    {
        private const int Columns = 12;
        private static Sprite[,] frames;
        private SpriteRenderer artwork;
        private int row;
        private int workFrame = -1;
        internal bool IsWorking { get; private set; }
        private float phase;
        private float rotor;

        internal void Initialize(VillageBuilding kind)
        {
            artwork = GetComponent<SpriteRenderer>();
            row = kind switch
            {
                VillageBuilding.Mill => 0,
                VillageBuilding.Bakery => 2,
                VillageBuilding.Coop => 4,
                _ => -1
            };
            if (frames == null || frames[0, 0] == null)
            {
                var sheet = Resources.Load<Texture2D>("Buildings/workshop_animation");
                if (sheet == null || sheet.width != Columns * 24 || sheet.height != 6 * 32)
                {
                    Debug.LogError("Missing or invalid workshop animation sheet", this);
                    enabled = false;
                    return;
                }
                frames = new Sprite[6, Columns];
                for (var y = 0; y < 6; y++)
                for (var x = 0; x < Columns; x++)
                    frames[y, x] = Sprite.Create(sheet, new Rect(x * 24, (5 - y) * 32, 24, 32),
                        new Vector2(.5f, 12f / 32), 16, 0, SpriteMeshType.FullRect);
            }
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
                // One column per 7.5 degrees. At rest only the loose sail edges move.
                if (working) rotor = Mathf.Repeat(rotor + seconds * 10, Columns);
                phase = Mathf.Repeat(phase + seconds, 3.2f);
                var flutter = !working && (phase < .25f || (phase >= .45f && phase < .6f));
                artwork.sprite = frames[flutter ? 1 : 0, (int)rotor];
                return;
            }

            var fps = row == 2 ? (working ? 8f : 4f) : (working ? 4f : 1.5f);
            phase = Mathf.Repeat(phase + seconds * fps, Columns);
            artwork.sprite = frames[working ? row : row + 1, (int)phase];
        }
    }
}
