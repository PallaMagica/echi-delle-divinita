using System;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Session research progress based on actual deliveries, never on current stock.</summary>
    public sealed class VillageResearch : MonoBehaviour
    {
        private ResourceLedger ledger;
        private int extractedStoneBeforeTools;
        public int RequiredWood { get; private set; }
        public int RequiredPebbles { get; private set; }
        public bool PrimitiveToolsUnlocked { get; private set; }
        public int RequiredExtractedStone { get; private set; }
        public int MasonryStoneProgress => !PrimitiveToolsUnlocked || ledger == null ? 0 :
            Mathf.Max(0, ledger.TotalExtractedStoneDeposited - extractedStoneBeforeTools);
        public bool StoneHousesUnlocked { get; private set; }
        public event Action PrimitiveToolsCompleted;
        public event Action StoneHousesCompleted;

        public void Initialize(ResourceLedger resources, int woodRequired, int pebblesRequired,
            int extractedStoneRequired = 12)
        {
            if (ledger != null) ledger.ResourcesDelivered -= Evaluate;
            ledger = resources;
            RequiredWood = Mathf.Max(1, woodRequired);
            RequiredPebbles = Mathf.Max(1, pebblesRequired);
            RequiredExtractedStone = Mathf.Max(1, extractedStoneRequired);
            if (ledger != null && isActiveAndEnabled) ledger.ResourcesDelivered += Evaluate;
            Evaluate();
        }

        private void OnEnable()
        {
            if (ledger != null) ledger.ResourcesDelivered += Evaluate;
            Evaluate();
        }

        private void OnDisable()
        {
            if (ledger != null) ledger.ResourcesDelivered -= Evaluate;
        }

        internal void Capture(VillageSnapshot data)
        {
            data.tools = PrimitiveToolsUnlocked;
            data.masonry = StoneHousesUnlocked;
            data.beforeTools = extractedStoneBeforeTools;
        }

        internal void Restore(VillageSnapshot data)
        {
            PrimitiveToolsUnlocked = data.tools;
            StoneHousesUnlocked = data.masonry;
            extractedStoneBeforeTools = data.beforeTools;
        }

        private void Evaluate()
        {
            if (ledger == null) return;
            if (!PrimitiveToolsUnlocked && ledger.TotalDeposited >= RequiredWood &&
                ledger.TotalPebblesDeposited >= RequiredPebbles)
            {
                extractedStoneBeforeTools = ledger.TotalExtractedStoneDeposited;
                PrimitiveToolsUnlocked = true;
                PrimitiveToolsCompleted?.Invoke();
            }
            if (!PrimitiveToolsUnlocked || StoneHousesUnlocked || MasonryStoneProgress < RequiredExtractedStone) return;
            StoneHousesUnlocked = true;
            StoneHousesCompleted?.Invoke();
        }
    }
}
