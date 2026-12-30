using System;
using UnityEngine;
using T = Echi.Gameplay.TradeItem;

namespace Echi.Gameplay
{
    // One point of settlement for all visiting and recurring caravans.
    public sealed partial class VillageCommerce : ITradePort
    {
        private readonly PrototypeBootstrap village;
        private readonly int seed;
        private VillageEconomy Economy => village.Economy;
        private ResourceLedger Stock => village.Resources;
        private VillageTreasury Treasury => village.TradeOffer.Treasury;
        private VillageCrafts Crafts => Economy.Crafts;
        public CaravanTrade Caravans { get; private set; }
        public bool Open => village.Development.Era >= 3 && Economy.Open;
        public event Action<string, T, int, long> Exchanged;
        public long Balance => Treasury.BalanceCents;
        public long FreeCash => Math.Max(0, Balance - Economy.Payroll.ReservedCents);

        internal VillageCommerce(PrototypeBootstrap village, int seed)
        {
            this.village = village;
            this.seed = seed;
            Caravans = new CaravanTrade(seed);
        }

        public int Count(T item) => item switch
        {
            T.Bread => Stock.Bread, T.Wood => Stock.StoredWood,
            T.Stone => Stock.StoredStone, T.Copper => Stock.Copper,
            _ => Crafts.Count(TradeCatalog.Product(item))
        };

        private static bool Food(T item) => item is T.Bread or T.Oil or T.Honey or T.Wine or T.Cheese or T.Olives;

        private int Available(T item)
        {
            if (Food(item) && !Economy.FoodSafe) return 0;
            return item switch
            {
                T.Bread => Economy.ExportLimit,
                T.Wood => Math.Max(0, Stock.StoredWood - Crafts.WoodReserve),
                T.Stone or T.Copper => 0,
                _ => Crafts.Exportable(TradeCatalog.Product(item))
            };
        }

        private int Space(T item) => item switch
        {
            T.Bread => Stock.FoodSpaceFor("bread"), T.Wood => Stock.FreeWoodSpace,
            T.Stone => Stock.FreeStoneSpace, T.Copper => Math.Max(0, 60 - Stock.Copper),
            _ => Crafts.ImportSpace(TradeCatalog.Product(item))
        };

        public int Limit(T item, bool import, int price, out string reason)
        {
            if (!Open) { reason = "Banco senza mercante"; return 0; }
            if ((uint)item >= TradeCatalog.Count || price < 1) { reason = "Offerta non valida"; return 0; }
            if (import)
            {
                int space = Space(item);
                long budget = FreeCash / price;
                reason = budget < space ? "Fondi liberi dopo paghe e arretrati" : "Spazio o limite di scorta";
                return (int)Math.Min(space, budget);
            }
            int available = Available(item);
            reason = Food(item) && !Economy.FoodSafe ? "Fame o ripresa alimentare" :
                available < Count(item) ? "Riserva del villaggio o limite giornaliero" : "Scorte insufficienti";
            return (int)Math.Min(available, (long.MaxValue - Balance) / price);
        }

        public bool Exchange(T item, bool import, int price, int quantity, string partner)
        {
            if (quantity <= 0 || quantity > Limit(item, import, price, out _)) return false;
            long total = (long)price * quantity;
            string detail = $"{partner} · {(import ? "acquisto" : "vendita")} {quantity} {TradeCatalog.Name(item)}";
            if (import)
            {
                if (!Treasury.TryDebit(total, detail)) return false;
                switch (item)
                {
                    case T.Bread: Stock.DepositFood(quantity, "bread"); break;
                    case T.Wood: Stock.TryDeposit(quantity, "trade"); break;
                    case T.Stone: Stock.DepositStone(quantity); break;
                    case T.Copper: Stock.ImportCopper(quantity); break;
                    default: Crafts.Import(TradeCatalog.Product(item), quantity); break;
                }
            }
            else
            {
                if (!Treasury.TryCredit(total, detail)) return false;
                switch (item)
                {
                    case T.Bread: Economy.ShipBread(quantity); break;
                    case T.Wood: Stock.TryConsume(quantity, "trade"); break;
                    default:
                        for (int i = 0; i < quantity; i++) Crafts.Take(TradeCatalog.Product(item));
                        break;
                }
                Economy.Settle();
            }
            Exchanged?.Invoke(partner, item, quantity, import ? -total : total);
            return true;
        }

        void ITradePort.RecordTrade(int id) => City(id).RecordTrade();

        public void Report(string message) => village.GetComponent<VillageMessenger>()?.Report(
            "Commercio esterno", message, village.VillageCenter, false, VillageMessenger.Kind.Commerce);
    }

    public sealed partial class VillageCrafts
    {
        internal int WoodReserve => data.wood;
        internal int Exportable(Good item) => Math.Max(0, Count(item) -
            (item == Good.Cloth ? data.cloth : item == Good.Oil ? data.oil : 0));

        internal int ImportSpace(Good item)
        {
            var r = Find((int)item + 1);
            int pending = r == null ? 0 : r.amount * Committed(r);
            return Math.Max(0, Stock(item).limit - Count(item) - pending);
        }

        internal void Import(Good item, int quantity)
        {
            var stock = Stock(item);
            stock.count += quantity;
            int life = Lifetime(item);
            if (life > 0)
                for (int i = 0; i < quantity; i++) stock.life.Add(life);
        }
    }
}
