using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class Storage : MonoBehaviour
        {
            private ResourceLedger ledger;
            public int FreeStoneSpace => ledger == null ? 0 : ledger.FreeStoneSpace;
            public int DepositStone(int amount) => ledger == null ? 0 : ledger.DepositStone(amount);
            public int DepositStone(int amount, StoneSourceKind kind) =>
                ledger == null ? 0 : ledger.DepositStone(amount, kind);
            public int FreeFoodSpace => ledger == null ? 0 : ledger.FreeFoodSpace;
            public int DepositFood(int amount, string cause = "foraging") => ledger == null ? 0 : ledger.DepositFood(amount, cause);
            public int FreeWoodSpace { get { return ledger == null ? 0 : ledger.FreeWoodSpace; } }
            public void Initialize(ResourceLedger owner) { ledger = owner; }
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
