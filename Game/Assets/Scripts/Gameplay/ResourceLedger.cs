using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class ResourceLedger : MonoBehaviour
        {
            public int StoredWood { get; private set; }
            public bool TryDeposit(int amount) { if (amount <= 0) return false; StoredWood += amount; return true; }
            public bool TryConsume(int amount) { if (amount <= 0 || StoredWood < amount) return false; StoredWood -= amount; return true; }
        }
}
