using System;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class ResourceLedger : MonoBehaviour
        {
            public event Action ResourcesDelivered;
            public event Action<string, int, int, string> Flow;
            internal void Capture(VillageSnapshot data)
            {
                data.wood = StoredWood;
                data.woodCapacity = WoodCapacity;
                data.stone = StoredStone;
                data.food = StoredFood;
                data.foodCapacity = CurrentFoodCapacity;
                data.deposited = TotalDeposited;
                data.consumed = TotalConsumed;
                data.pebbles = TotalPebblesDeposited;
                data.extracted = TotalExtractedStoneDeposited;
                data.foodDelivered = TotalFoodDeposited;
                data.grainDelivered = TotalGrainDeposited;
                data.grainStock = GrainStock;
            }

            internal void Restore(VillageSnapshot data)
            {
                StoredWood = data.wood;
                WoodCapacity = data.woodCapacity;
                StoredStone = data.stone;
                StoredFood = data.food;
                CurrentFoodCapacity = data.foodCapacity;
                TotalDeposited = data.deposited;
                TotalConsumed = data.consumed;
                TotalPebblesDeposited = data.pebbles;
                TotalExtractedStoneDeposited = data.extracted;
                TotalFoodDeposited = data.foodDelivered;
                TotalGrainDeposited = data.grainDelivered;
                GrainStock = Mathf.Clamp(data.grainStock, 0, StoredFood);
            }

            public int TotalPebblesDeposited { get; private set; }
            public int TotalExtractedStoneDeposited { get; private set; }
            public const int StoneCapacity = 30;
            public int StoredStone { get; private set; }
            public int FreeStoneSpace => StoneCapacity - StoredStone;
            public int DepositStone(int amount) => AddStone(amount, "supply");
            private int AddStone(int amount, string cause)
            {
                var deposited = Mathf.Clamp(amount, 0, FreeStoneSpace);
                StoredStone += deposited;
                if (deposited > 0) Flow?.Invoke("stone", deposited, StoredStone, cause);
                return deposited;
            }
            public bool TryConsumeStone(int amount, string cause = "discard")
            {
                if (amount <= 0 || StoredStone < amount) return false;
                StoredStone -= amount;
                Flow?.Invoke("stone", -amount, StoredStone, cause);
                return true;
            }
            // Untyped/debug supplies above change stock without claiming a gathered origin.
            public int DepositStone(int amount, StoneSourceKind kind)
            {
                var deposited = AddStone(amount, kind.ToString());
                if (deposited == 0) return 0;
                if (kind == StoneSourceKind.Pebbles) TotalPebblesDeposited += deposited;
                else if (kind == StoneSourceKind.Rock) TotalExtractedStoneDeposited += deposited;
                ResourcesDelivered?.Invoke();
                return deposited;
            }
            public const int FoodCapacity = 40;
            public int StoredFood { get; private set; } = 15;
            public int TotalFoodDeposited { get; private set; }
            public int TotalGrainDeposited { get; private set; }
            public int GrainStock { get; private set; }
            internal bool ProcessGrain(int amount, string cause)
            {
                if (amount <= 0 || amount > GrainStock) return false;
                GrainStock -= amount;
                StoredFood -= amount;
                Flow?.Invoke("food", -amount, StoredFood, cause);
                return true;
            }
            public int CurrentFoodCapacity { get; private set; } = FoodCapacity;
            public void AddFoodCapacity(int amount) { CurrentFoodCapacity += Mathf.Max(0, amount); }
            public int FreeFoodSpace => CurrentFoodCapacity - StoredFood;
            public int DepositFood(int amount, string cause = "supply")
            {
                var deposited = Mathf.Clamp(amount, 0, FreeFoodSpace);
                StoredFood += deposited;
                if (deposited > 0)
                {
                    TotalFoodDeposited += deposited;
                    if (cause == "agriculture") { TotalGrainDeposited += deposited; GrainStock += deposited; }
                    Flow?.Invoke("food", deposited, StoredFood, cause);
                    ResourcesDelivered?.Invoke();
                }
                return deposited;
            }
            public bool ConsumeFood(int amount)
            {
                if (amount <= 0 || StoredFood < amount) return false;
                StoredFood -= amount;
                GrainStock = Mathf.Min(GrainStock, StoredFood);
                Flow?.Invoke("food", -amount, StoredFood, "rations");
                return true;
            }
            public const int InitialWoodCapacity = 8;
            public int StoredWood { get; private set; }
            public int WoodCapacity { get; private set; } = InitialWoodCapacity;
            internal void AddWoodCapacity(int amount) { WoodCapacity += Mathf.Max(0, amount); }
            public int FreeWoodSpace { get { return Mathf.Max(0, WoodCapacity - StoredWood); } }
            public int TotalDeposited { get; private set; }
            public int TotalConsumed { get; private set; }
            public bool TryDeposit(int amount, string cause = "delivery")
            {
                if (amount <= 0 || amount > FreeWoodSpace) return false;
                StoredWood += amount;
                TotalDeposited += amount;
                Flow?.Invoke("wood", amount, StoredWood, cause);
                ResourcesDelivered?.Invoke();
                return true;
            }
            public bool TryConsume(int amount, string cause = "construction")
            {
                if (amount <= 0 || StoredWood < amount) return false;
                StoredWood -= amount;
                TotalConsumed += amount;
                Flow?.Invoke("wood", -amount, StoredWood, cause);
                return true;
            }
        }
}
