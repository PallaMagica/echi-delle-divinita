using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class Storage : MonoBehaviour
        {
            private ResourceLedger ledger;
            private SpriteRenderer artwork;
            private Sprite[] loadStages;
            private int displayedStage = -1;
            internal float WorkRate(ForgedTool tool) => ledger == null ? 1f : ledger.WorkRate(tool);
            public int FreeStoneSpace => ledger == null ? 0 : ledger.FreeStoneSpace;
            public int DepositStone(int amount) => ledger == null ? 0 : ledger.DepositStone(amount);
            public int DepositStone(int amount, StoneSourceKind kind) =>
                ledger == null ? 0 : ledger.DepositStone(amount, kind);
            public int FreeFoodSpace => ledger == null ? 0 : ledger.FreeFoodSpace;
            public int FoodSpaceFor(string source) => ledger == null ? 0 : ledger.FoodSpaceFor(source);
            public int DepositFood(int amount, string cause = "foraging") => ledger == null ? 0 : ledger.DepositFood(amount, cause);
            public int FreeWoodSpace { get { return ledger == null ? 0 : ledger.FreeWoodSpace; } }
            public void Initialize(ResourceLedger owner)
            {
                ledger = owner;
                artwork = GetComponent<SpriteRenderer>();
                if (artwork == null) return;
                loadStages = new Sprite[4];
                for (var i = 0; i < loadStages.Length; i++)
                {
                    loadStages[i] = Resources.Load<Sprite>("Buildings/storage_cart_" + i);
                    if (loadStages[i] == null) Debug.LogError("Missing storage cart sprite: " + i, this);
                }
                displayedStage = -1;
                LateUpdate();
            }

            private void LateUpdate()
            {
                if (ledger == null || artwork == null || loadStages == null) return;
                // Poll the ledger so spending, capacity upgrades and save restoration
                // are reflected as well as deliveries. No extra saved visual state.
                var stored = ledger.StoredWood + ledger.StoredStone + ledger.FoodUnits;
                var capacity = ledger.WoodCapacity + ResourceLedger.StoneCapacity + ledger.CurrentFoodCapacity;
                var stage = stored <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(3f * stored / Mathf.Max(1, capacity)), 1, 3);
                if (stage == displayedStage) return;
                displayedStage = stage;
                artwork.sprite = loadStages[stage];
                artwork.color = Color.white;
            }
            public bool Deposit(ref int carried, string cause = "logging")
            {
                if (ledger == null || carried <= 0 || ledger.FreeWoodSpace <= 0) return false;
                var amount = Mathf.Min(carried, ledger.FreeWoodSpace);
                if (!ledger.TryDeposit(amount, cause)) return false;
                carried -= amount;
                return true;
            }
        }
}
