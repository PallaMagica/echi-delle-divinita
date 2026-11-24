using System;
using UnityEngine;

namespace Echi.Gameplay
{
    public enum ConstructionState { NotStarted, Building, Complete }

    public sealed class ConstructionSite : MonoBehaviour
        {
            public const int WoodCost = 4;
            private const float BuildDuration = 4f;
            private ResourceLedger ledger;
            private VillagePopulation population;
            private SpriteRenderer visual;
            private float progress;
            private int builderId;
            public ConstructionState State { get; private set; }
            public bool IsComplete { get { return State == ConstructionState.Complete; } }
            public int BuilderId { get { return builderId; } }
            public float Progress { get { return IsComplete ? 1f : progress / BuildDuration; } }
            public event Action Completed;
            public void Initialize(ResourceLedger owner, SpriteRenderer renderer, VillagePopulation villagePopulation = null)
            {
                ledger = owner;
                population = villagePopulation;
                visual = renderer;
                progress = 0;
                builderId = 0;
                State = ConstructionState.NotStarted;
            }

            public bool TryClaimBuilder(int ownerId)
            {
                if (ownerId == 0 || IsComplete || (builderId != 0 && builderId != ownerId)) return false;
                if (population != null && population.Current <= 0) return false;
                if (State == ConstructionState.NotStarted && (ledger == null || ledger.StoredWood < WoodCost)) return false;
                builderId = ownerId;
                return true;
            }

            public bool IsClaimedBy(int ownerId) { return ownerId != 0 && builderId == ownerId; }

            public bool TryStart(int ownerId)
            {
                if (!IsClaimedBy(ownerId) || State != ConstructionState.NotStarted || ledger == null ||
                    !ledger.TryConsume(WoodCost)) return false;
                progress = 0;
                State = ConstructionState.Building;
                return true;
            }

            public bool AdvanceBuild(int ownerId, float deltaTime)
            {
                if (!IsClaimedBy(ownerId) || State != ConstructionState.Building) return false;
                progress += Mathf.Max(0, deltaTime);
                if (progress >= BuildDuration)
                {
                    State = ConstructionState.Complete;
                    builderId = 0;
                    if (visual != null) visual.color = new Color(.39f, .56f, .35f);
                    if (Completed != null) Completed();
                }
                return true;
            }

            public void ReleaseBuilder(int ownerId)
            {
                if (builderId != 0 && builderId == ownerId) builderId = 0;
            }
        }
}
