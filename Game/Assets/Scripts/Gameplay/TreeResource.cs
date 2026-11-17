using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class TreeResource : MonoBehaviour
        {
            private int remaining;
            private int capacity;
            private float regrowSeconds;
            private float regrowTimer;
            private SpriteRenderer visual;
            public int Remaining { get { return remaining; } }
            public void Initialize(int stock, float regrow) { capacity = stock; remaining = stock; regrowSeconds = regrow; }
            public void SetVisual(SpriteRenderer renderer) { visual = renderer; }
            private void Update()
            {
                if (remaining >= capacity) return;
                regrowTimer += Time.deltaTime;
                if (regrowTimer >= regrowSeconds) { remaining = capacity; regrowTimer = 0; if (visual != null) visual.enabled = true; }
            }
            public bool TryHarvest()
            {
                if (remaining <= 0) return false;
                remaining--; regrowTimer = 0;
                if (remaining == 0 && visual != null) visual.enabled = false;
                return true;
            }
        }
}
