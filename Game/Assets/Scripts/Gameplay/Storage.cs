using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class Storage : MonoBehaviour
        {
            private ResourceLedger ledger;
            public void Initialize(ResourceLedger owner) { ledger = owner; }
            public bool Deposit(ref int carried)
            {
                if (ledger == null || carried <= 0 || !ledger.TryDeposit(carried)) return false;
                carried = 0; return true;
            }
        }
}
