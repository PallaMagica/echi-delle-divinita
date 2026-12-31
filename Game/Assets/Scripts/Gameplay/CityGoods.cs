namespace Echi.Gameplay
{
    // Keep this order stable. Goods, workshops and their employees are persisted by index.
    public enum Good { Wool, Milk, Cloth, Tunic, Cheese, Olives, Oil, Grapes, Wine, Honey, Wax, Clay,
        Herbs, Ash, Table, Rug, Vase, Soap, Perfume, Balm, Bracelet, FineVase, Ornament, Robe }

    public static class CityGoods
    {
        private static readonly string[] Names = { "Lana", "Latte", "Tessuto", "Tunica", "Formaggio", "Olive",
            "Olio", "Uva", "Vino", "Miele", "Cera", "Argilla", "Erbe", "Cenere", "Tavolo", "Tappeto", "Vaso",
            "Sapone", "Profumo", "Unguento", "Bracciale", "Ceramica pregiata", "Ornamento", "Abito ricamato" };
        private static readonly int[] Prices = { 0,0,0,4,1,0,1,0,2,1,0,0,0,0,5,6,4,1,3,2,8,10,0,12 };
        private static readonly string[] Shops = { "Ovile", "Tessitoria", "Sartoria", "Caseificio", "Oliveto",
            "Frantoio", "Vigneto", "Cantina", "Apiario", "Cava di argilla", "Orto aromatico", "Falegnameria",
            "Bottega del vasaio", "Saponeria", "Profumeria", "Bottega dell’orafo", "Infermeria", "Erboristeria", "Pozzo", "Fontana", "Latrine", "Caserma", "Armeria", "Campo di addestramento", "Scuderia" };
        private static readonly string[] Roles = { "Pastore", "Tessitore", "Sarto", "Casaro", "Olivicoltore",
            "Frantoiano", "Viticoltore", "Vignaiolo", "Apicoltore", "Cavatore", "Erborista", "Falegname",
            "Vasaio", "Saponaio", "Profumiere", "Orafo", "Trasportatore delle botteghe", "Medico", "Speziale", "Addetto all’igiene", "Miliziano", "Guardia" };
        public static string Name(Good item) => Names[(int)item];
        public static int Price(Good item) => Prices[(int)item] * 100;
        internal static string Title(VillageBuilding kind) => Shops[kind - VillageBuilding.Sheepfold];
        internal static string Role(Trade job) => Roles[job - Trade.Shepherd];
        internal static Trade Job(VillageBuilding kind) => Trade.Shepherd + (kind - VillageBuilding.Sheepfold);
        internal static VillageBuilding Building(Trade job) => VillageBuilding.Sheepfold + (job - Trade.Shepherd);
    }
}
