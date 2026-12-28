namespace Echi.Gameplay
{
    // One introductory offer per settlement. Later caravans will have their own stock.
    public sealed class VillageTrade
    {
        public const int WoodLimit = 6, StoneLimit = 2;
        public const long WoodPrice = 100, StonePrice = 300;
        public VillageTreasury Treasury { get; } = new VillageTreasury();
        public int WoodSold { get; private set; }
        public int StoneBought { get; private set; }

        public bool CanSellWood(ResourceLedger ledger) =>
            WoodSold < WoodLimit && ledger.StoredWood > 0 && Treasury.BalanceCents <= long.MaxValue - WoodPrice;

        public bool CanBuyStone(ResourceLedger ledger, long reserved = 0) =>
            StoneBought < StoneLimit && ledger.FreeStoneSpace > 0 && Treasury.BalanceCents - reserved >= StonePrice;

        public bool SellWood(ResourceLedger ledger)
        {
            if (!CanSellWood(ledger) || !Treasury.TryCredit(WoodPrice, "Venduto 1 legno")) return false;
            WoodSold++;
            ledger.TryConsume(1, "trade");
            return true;
        }

        public bool BuyStone(ResourceLedger ledger, long reserved = 0)
        {
            if (!CanBuyStone(ledger, reserved) || !Treasury.TryDebit(StonePrice, "Acquistata 1 pietra")) return false;
            StoneBought++;
            ledger.DepositStone(1);
            return true;
        }

        internal void Capture(VillageSnapshot data)
        {
            data.treasury = Treasury.ExportJson();
            data.woodSold = WoodSold;
            data.stoneBought = StoneBought;
        }

        internal static bool Valid(VillageSnapshot data) =>
            (uint)data.woodSold <= WoodLimit && (uint)data.stoneBought <= StoneLimit &&
            (!string.IsNullOrEmpty(data.treasury) || data.woodSold == 0 && data.stoneBought == 0) &&
            VillageTreasury.IsValid(data.treasury);

        internal void Restore(VillageSnapshot data)
        {
            if (!Treasury.TryRestore(data.treasury)) throw new System.IO.InvalidDataException();
            WoodSold = data.woodSold;
            StoneBought = data.stoneBought;
        }
    }
}
