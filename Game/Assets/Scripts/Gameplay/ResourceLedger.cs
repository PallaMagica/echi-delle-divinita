using System;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class ResourceLedger : MonoBehaviour
        {
            public event Action ResourcesDelivered;
            public int TotalPebblesDeposited { get; private set; }
            public int TotalExtractedStoneDeposited { get; private set; }
            public const int StoneCapacity = 30;
            public int StoredStone { get; private set; }
            public int FreeStoneSpace => StoneCapacity - StoredStone;
            public int DepositStone(int amount)
            {
                var deposited = Mathf.Clamp(amount, 0, FreeStoneSpace);
                StoredStone += deposited;
                return deposited;
            }
            public bool TryConsumeStone(int amount)
            {
                if (amount <= 0 || StoredStone < amount) return false;
                StoredStone -= amount;
                return true;
            }
            // Untyped/debug supplies above change stock without claiming a gathered origin.
            public int DepositStone(int amount, StoneSourceKind kind)
            {
                var deposited = DepositStone(amount);
                if (deposited == 0) return 0;
                if (kind == StoneSourceKind.Pebbles) TotalPebblesDeposited += deposited;
                else if (kind == StoneSourceKind.Rock) TotalExtractedStoneDeposited += deposited;
                ResourcesDelivered?.Invoke();
                return deposited;
            }
            public const int FoodCapacity = 40;
            public int StoredFood { get; private set; } = 15;
            public int TotalFoodDeposited { get; private set; }
            public int FreeFoodSpace => FoodCapacity - StoredFood;
            public int DepositFood(int amount)
            {
                var deposited = Mathf.Clamp(amount, 0, FreeFoodSpace);
                StoredFood += deposited;
                if (deposited > 0)
                {
                    TotalFoodDeposited += deposited;
                    ResourcesDelivered?.Invoke();
                }
                return deposited;
            }
            public bool ConsumeFood(int amount)
            {
                if (amount <= 0 || StoredFood < amount) return false;
                StoredFood -= amount;
                return true;
            }
            public const int InitialWoodCapacity = 8;
            public int StoredWood { get; private set; }
            public int WoodCapacity { get; private set; } = InitialWoodCapacity;
            public int FreeWoodSpace { get { return Mathf.Max(0, WoodCapacity - StoredWood); } }
            public int TotalDeposited { get; private set; }
            public int TotalConsumed { get; private set; }
            public bool TryDeposit(int amount)
            {
                if (amount <= 0 || amount > FreeWoodSpace) return false;
                StoredWood += amount;
                TotalDeposited += amount;
                ResourcesDelivered?.Invoke();
                return true;
            }
            public bool TryConsume(int amount)
            {
                if (amount <= 0 || StoredWood < amount) return false;
                StoredWood -= amount;
                TotalConsumed += amount;
                return true;
            }
        }
}
