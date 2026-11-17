using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class ConstructionSite : MonoBehaviour
        {
            public const int WoodCost = 4;
            private const float BuildDuration = 4f;
            private ResourceLedger ledger;
            private SpriteRenderer visual;
            private float progress;
            public bool IsComplete { get; private set; }
            public float Progress { get { return IsComplete ? 1f : progress / BuildDuration; } }
            public void Initialize(ResourceLedger owner, SpriteRenderer renderer) { ledger = owner; visual = renderer; }
            public bool TryStart()
            {
                if (IsComplete || ledger == null || !ledger.TryConsume(WoodCost)) return false;
                progress = 0; return true;
            }
            public void AdvanceBuild(float deltaTime)
            {
                if (IsComplete) return;
                progress += deltaTime;
                if (progress >= BuildDuration)
                {
                    IsComplete = true;
                    if (visual != null) visual.color = new Color(.39f, .56f, .35f);
                }
            }
        }
}
