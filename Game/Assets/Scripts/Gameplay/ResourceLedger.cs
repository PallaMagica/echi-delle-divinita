using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class ResourceLedger : MonoBehaviour
        {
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
