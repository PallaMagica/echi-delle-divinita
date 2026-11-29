using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class Storage : MonoBehaviour
        {
            private ResourceLedger ledger;
            public int FreeFoodSpace => ledger == null ? 0 : ledger.FreeFoodSpace;
            public int DepositFood(int amount) => ledger == null ? 0 : ledger.DepositFood(amount);
            public int FreeWoodSpace { get { return ledger == null ? 0 : ledger.FreeWoodSpace; } }
            public void Initialize(ResourceLedger owner) { ledger = owner; }
            public bool Deposit(ref int carried)
            {
                if (ledger == null || carried <= 0 || ledger.FreeWoodSpace <= 0) return false;
                var amount = Mathf.Min(carried, ledger.FreeWoodSpace);
                if (!ledger.TryDeposit(amount)) return false;
                carried -= amount;
                return true;
            }
        }
}
