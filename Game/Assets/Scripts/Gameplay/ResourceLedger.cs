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
                data.food = FoodUnits;
                data.nextFood = nextFood;
                data.berries = Berries;
                data.mushrooms = Mushrooms;
                data.bread = Bread;
                data.eggs = Eggs;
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
                FoodUnits = data.food;
                nextFood = data.nextFood;
                berries = data.berries;
                mushrooms = data.mushrooms;
                bread = data.bread;
                eggs = data.eggs;
                NetHalfRations = 0;
                CurrentFoodCapacity = data.foodCapacity;
                TotalDeposited = data.deposited;
                TotalConsumed = data.consumed;
                TotalPebblesDeposited = data.pebbles;
                TotalExtractedStoneDeposited = data.extracted;
                TotalFoodDeposited = data.foodDelivered;
                TotalGrainDeposited = data.grainDelivered;
                GrainStock = data.grainStock;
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
            private int berries, mushrooms, bread, eggs, nextFood;
            public int Berries => berries;
            public int Mushrooms => mushrooms;
            public int Bread => bread;
            public int Eggs => eggs;
            public int Supplies => FoodUnits - GrainStock - berries - mushrooms - bread - eggs;
            public int FoodUnits { get; private set; } = 15;
            public int StoredFood => MealsAfterProcessing(0);
            public int MealsAfterProcessing(int grain) => FoodUnits - GrainStock + (GrainStock - grain) / 2;
            // Deliveries minus workshop inputs, in half rations. Meals are tracked separately.
            internal int NetHalfRations { get; private set; }
            public int TotalFoodDeposited { get; private set; }
            public int TotalGrainDeposited { get; private set; }
            public int GrainStock { get; private set; }
            internal bool ProcessGrain(int amount, string cause)
            {
                if (amount <= 0 || amount > GrainStock) return false;
                GrainStock -= amount;
                FoodUnits -= amount;
                NetHalfRations -= amount;
                Flow?.Invoke("food", -amount, FoodUnits, cause);
                return true;
            }
            public int CurrentFoodCapacity { get; private set; } = FoodCapacity;
            public void AddFoodCapacity(int amount) { CurrentFoodCapacity += Mathf.Max(0, amount); }
            public int FreeFoodSpace => CurrentFoodCapacity - FoodUnits;
            public int DepositFood(int amount, string cause = "supply")
            {
                var deposited = Mathf.Clamp(amount, 0, FreeFoodSpace);
                FoodUnits += deposited;
                if (deposited > 0)
                {
                    TotalFoodDeposited += deposited;
                    NetHalfRations += cause == "agriculture" ? deposited : deposited * 2;
                    switch (cause)
                    {
                        case "agriculture": TotalGrainDeposited += deposited; GrainStock += deposited; break;
                        case "berries": berries += deposited; break;
                        case "mushrooms": mushrooms += deposited; break;
                        case "bread": bread += deposited; break;
                        case "eggs": eggs += deposited; break;
                    }
                    Flow?.Invoke("food", deposited, FoodUnits, cause);
                    ResourcesDelivered?.Invoke();
                }
                return deposited;
            }
            public bool ConsumeFood(int amount) => ConsumeFood(amount, null);
            internal bool ConsumeFood(int amount, double[] recentMeals)
            {
                if (amount <= 0 || StoredFood < amount) return false;
                var supplies = Supplies;
                var prepared = Mathf.Min(amount, berries + mushrooms + eggs + bread);
                // Alternate available foods even when a single source can cover every meal.
                for (var served = 0; served < prepared;)
                {
                    int available;
                    switch (nextFood)
                    {
                        case 0: available = berries; if (available > 0) berries--; break;
                        case 1: available = mushrooms; if (available > 0) mushrooms--; break;
                        case 2: available = eggs; if (available > 0) eggs--; break;
                        default: available = bread; if (available > 0) bread--; break;
                    }
                    if (available > 0)
                    {
                        served++;
                        if (recentMeals != null) recentMeals[nextFood] = VillagePopulation.FoodStatisticsWindowSeconds;
                    }
                    nextFood = (nextFood + 1) % 4;
                }
                var grainMeals = Mathf.Max(0, amount - prepared - supplies);
                if (grainMeals > 0 && recentMeals != null) recentMeals[4] = VillagePopulation.FoodStatisticsWindowSeconds;
                GrainStock -= grainMeals * 2;
                FoodUnits -= amount + grainMeals;
                Flow?.Invoke("food", -amount - grainMeals, FoodUnits, "rations");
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
