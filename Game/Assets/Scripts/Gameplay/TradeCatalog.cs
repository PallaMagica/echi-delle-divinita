using System;

namespace Echi.Gameplay
{
    // Stable positions in saved cargo manifests. Prices and cash are in cents.
    public enum TradeItem { Bread, Wood, Stone, Copper, Wool, Cloth, Tunic, Cheese, Oil, Vase, Bracelet,
        Robe, Clay, Honey, Wine, Soap, Perfume, Balm, Table, Rug, FineVase, Olives }

    [Serializable]
    public sealed class TradeCargo
    {
        public long cash;
        public int[] stock = new int[TradeCatalog.Count];
        public int[] buy = new int[TradeCatalog.Count];
        public int[] sell = new int[TradeCatalog.Count];
    }

    public static class TradeCatalog
    {
        public const int Count = (int)TradeItem.Olives + 1;
        public static string Name(TradeItem item) => item switch
        {
            TradeItem.Bread => "Pane", TradeItem.Wood => "Legno",
            TradeItem.Stone => "Pietra", TradeItem.Copper => "Rame grezzo",
            _ => CityGoods.Name(Product(item))
        };
        private static readonly Good[] Goods = { Good.Wool, Good.Cloth, Good.Tunic, Good.Cheese, Good.Oil,
            Good.Vase, Good.Bracelet, Good.Robe, Good.Clay, Good.Honey, Good.Wine, Good.Soap, Good.Perfume,
            Good.Balm, Good.Table, Good.Rug, Good.FineVase, Good.Olives };
        internal static Good Product(TradeItem item) => Goods[item - TradeItem.Wool];
    }

    public interface ITradePort
    {
        bool Open { get; }
        long Balance { get; }
        long FreeCash { get; }
        bool Known(int id);
        string Name(int id);
        string Staples(int id);
        int Distance(int id);
        TradeCargo Dispatch(int id);
        void Return(int id, TradeCargo cargo);
        int Count(TradeItem item);
        int Limit(TradeItem item, bool import, int price, out string reason);
        bool Exchange(TradeItem item, bool import, int price, int quantity, string partner);
        void RecordTrade(int id);
        void Report(string message);
    }
}
