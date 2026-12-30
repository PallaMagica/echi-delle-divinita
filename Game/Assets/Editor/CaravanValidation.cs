using System;
using Echi.Gameplay;
using UnityEngine;

public static class CaravanValidation
{
    private sealed class Port : ITradePort
    {
        public bool Open { get; set; } = true;
        public long Balance { get; set; } = 2000;
        public long FreeCash => Math.Max(0, Balance - 800);
        public int[] goods = new int[TradeCatalog.Count];
        public int price = 300, departures, returns, exchanges;
        public bool reject;
        public TradeCargo returned;
        public bool allCities;
        public bool Known(int id) => id == 0 || allCities && (uint)id < 3;
        public string Name(int id) => "Thalassia";
        public string Staples(int id) => "Tuniche";
        public int Distance(int id) => 5;
        public void RecordTrade(int id) { }
        public void Report(string message) { }
        public TradeCargo Dispatch(int id)
        {
            departures++;
            var cargo = new TradeCargo { cash = 400 };
            cargo.stock[(int)TradeItem.Tunic] = 6;
            cargo.sell[(int)TradeItem.Tunic] = price;
            cargo.stock[(int)TradeItem.Cloth] = 6;
            cargo.sell[(int)TradeItem.Cloth] = 300;
            cargo.buy[(int)TradeItem.Bread] = 200;
            return cargo;
        }

        public void Return(int id, TradeCargo cargo)
        {
            returns++;
            returned = cargo;
        }

        public int Count(TradeItem item) => goods[(int)item];
        public int Limit(TradeItem item, bool import, int unitPrice, out string reason)
        {
            reason = import ? "capienza" : "riserva";
            return import ? 100 - Count(item) : Math.Max(0, Count(item) - 1);
        }

        public bool Exchange(TradeItem item, bool import, int unitPrice, int quantity, string partner)
        {
            if (reject) return false;
            Require(Open && quantity > 0 && quantity <= Limit(item, import, unitPrice, out _) &&
                (!import || quantity * unitPrice <= FreeCash), "limiti del banco");
            exchanges++;
            int delta = import ? quantity : -quantity;
            Balance -= delta * unitPrice;
            goods[(int)item] += delta;
            return true;
        }
    }

    private static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException("Carovane · " + detail);
    }

    private static CaravanTrade Reload(CaravanTrade trade)
    {
        var next = new CaravanTrade(42);
        string json = trade.ExportJson();
        Require(next.TryRestore(json) && next.ExportJson() == json, "ricaricamento");
        Require(!next.TryRestore("{}") && next.ExportJson() == json, "rifiuto atomico");
        return next;
    }

    private static void FirstVisit()
    {
        var port = new Port { Open = false, Balance = 800 };
        port.goods[(int)TradeItem.Wood] = 20;
        port.goods[(int)TradeItem.Bread] = 30;
        var trade = new CaravanTrade(42);
        Require(trade.TryRestore(null), "partita precedente");
        trade.Legacy(3, 1);
        trade.Advance(100, port);
        Require(!trade.Started && !trade.OpenRoute(0, port), "banco chiuso");
        port.Open = true;
        trade.Advance(1, port);
        Require(trade.Started && !trade.Trade(TradeItem.Wood, 4, port), "niente vendita parziale manuale");
        port.reject = true;
        Require(!trade.Trade(TradeItem.Wood, 3, port), "rifiuto al banco");
        port.reject = false;
        Require(trade.Trade(TradeItem.Wood, 3, port) && port.Balance == 1100, "legno residuo");
        trade = Reload(trade);
        Require(!trade.Trade(TradeItem.Wood, 1, port) && trade.Trade(TradeItem.Stone, 1, port) &&
            port.Balance == 800 && trade.Trade(TradeItem.Bread, 25, port) &&
            !trade.Trade(TradeItem.Stone, 1, port) && !trade.Trade(TradeItem.Bread, 1, port) &&
            port.Balance == 5800, "offerte introduttive");
        var expiring = new CaravanTrade(42);
        expiring.Advance(59.5, port);
        Require(expiring.Trade(TradeItem.Wood, 1, port), "offerta prima della scadenza");
        expiring = Reload(expiring);
        expiring.Advance(.5, port);
        Require(!expiring.Trade(TradeItem.Wood, 1, port), "scadenza visita");
        trade.Advance(59, port);
        var copy = Reload(trade);
        trade.Advance(1000, port);
        for (int i = 0; i < 1000; i++) copy.Advance(1, port);
        Require(trade.ExportJson() == copy.ExportJson(), "calendario deterministico");
    }

    private static void Catalogue()
    {
        var port = new Port { Balance = 100000 };
        var trade = new CaravanTrade(42);
        var imports = new bool[TradeCatalog.Count];
        var exports = new bool[TradeCatalog.Count];
        // Every stop lasts 60 s and every interval between arrivals is at most 240 s.
        for (int step = 0; step < 18; step++)
        {
            trade.Advance(60, port);
            for (int i = 0; i < imports.Length; i++)
            {
                port.goods[i] = 10;
                if (!trade.Trade((TradeItem)i, 1, port)) continue;
                imports[i] |= port.goods[i] == 11;
                exports[i] |= port.goods[i] == 9;
            }
        }
        for (int i = 0; i < imports.Length; i++)
        {
            var item = (TradeItem)i;
            bool raw = item == TradeItem.Stone || item == TradeItem.Copper || item == TradeItem.Wool ||
                item == TradeItem.Olives || item == TradeItem.Clay;
            Require(raw ? imports[i] : exports[i], "catalogo " + item);
        }
        Require(!imports[(int)TradeItem.Bread] && !imports[(int)TradeItem.Wood] &&
            !exports[(int)TradeItem.Stone] && !exports[(int)TradeItem.Copper], "direzioni riservate");
    }

    private static CaravanTrade Start(Port port)
    {
        var trade = new CaravanTrade(42);
        Require(!trade.OpenRoute(1, port) && trade.OpenRoute(0, port) &&
            !trade.OpenRoute(0, port) && port.departures == 1, "contatto e singola partenza");
        Require(trade.SetOrder(0, TradeItem.Tunic, true, 5, 300, 5), "mandato");
        string json = trade.ExportJson();
        string invalid = json.Replace("\"id\":0", "\"id\":3");
        Require(invalid != json && !trade.TryRestore(invalid) && trade.ExportJson() == json, "città inesistente");
        trade.Advance(4, port);
        return Reload(trade);
    }

    private static void Winter()
    {
        var port = new Port();
        var trade = Start(port);
        Require(trade.OfferPrice(0, TradeItem.Tunic, true) == 300 &&
            trade.OfferPrice(0, TradeItem.Tunic, false) == 0 &&
            trade.OfferPrice(0, TradeItem.Bread, false) == 200 &&
            trade.OfferPrice(0, TradeItem.Wool, false) == 0, "offerte reali del viaggio");
        trade.Advance(6, port);
        Require(trade.OfferPrice(0, TradeItem.Tunic, true) == 0 &&
            trade.OfferPrice(0, TradeItem.Bread, false) == 0, "offerte concluse");
        Require(port.Balance == 800 && port.Count(TradeItem.Tunic) == 4 && port.returns == 0 &&
            trade.ExportJson().Contains("4/5"), "salari e lotto parziale");
        trade = Reload(trade);
        trade.Advance(10, port);
        Require(port.exchanges == 1 && !trade.Trade(TradeItem.Stone, 1, port), "nessun doppio addebito");
        trade.Revoke(0);
        Require(!trade.HasRoute(0) && trade.HasJourney(0), "revoca durante la sosta");
        trade = Reload(trade);
        trade.Advance(60, port);
        Require(!trade.HasJourney(0) && port.returns == 1 && port.departures == 1 &&
            port.returned.cash == 1600 && port.returned.stock[(int)TradeItem.Tunic] == 2, "restituzione del carico");

        port = new Port { price = 400 };
        trade = Start(port);
        trade.Advance(6, port);
        Require(port.exchanges == 0 && trade.ExportJson().Contains("oltre il prezzo massimo"), "soglia");
    }

    private static void Mandates()
    {
        var port = new Port { Balance = 1000 };
        port.goods[(int)TradeItem.Bread] = 8;
        var trade = Start(port);
        trade.SetOrder(0, TradeItem.Bread, false, 5, 200, 1);
        trade.SetOrder(0, TradeItem.Cloth, true, 1, 300, 9);
        trade.Advance(6, port);
        Require(port.Count(TradeItem.Bread) == 6 && port.Count(TradeItem.Cloth) == 1 &&
            port.Count(TradeItem.Tunic) == 1 && port.Balance == 800, "fondi partner, vendita e priorità");
        trade.Suspend(0, true, port);
        trade.Advance(100, port);
        Require(port.departures == 1 && port.returns == 1 && port.returned.stock[(int)TradeItem.Bread] == 2,
            "sospensione al rientro");
        trade = Reload(trade);
        trade.Suspend(0, false, port);
        trade.Suspend(0, true, port);
        trade.Advance(80, port);
        Require(port.departures == 2 && port.returns == 2 && port.exchanges == 3, "sospensione in viaggio");
        trade.Suspend(0, false, port);
        port.Open = false;
        trade.Advance(80, port);
        Require(port.departures == 4 && port.returns == 3 && port.exchanges == 3 &&
            trade.ExportJson().Contains("banco senza addetto"), "visita persa");
        trade.Advance(11, port);
        port.Open = true;
        trade.Advance(1, port);
        Require(port.Count(TradeItem.Bread) == 4 && port.Count(TradeItem.Cloth) == 2 &&
            port.Count(TradeItem.Tunic) == 1, "riapertura durante la visita senza recupero");
    }

    private static void MarketPoses()
    {
        var port = new Port { allCities = true };
        var trade = new CaravanTrade(42);
        for (int id = 0; id < 3; id++) Require(trade.OpenRoute(id, port), "apertura simultanea");
        var market = new GameObject("Caravan validation");
        try
        {
            var atlas = Resources.Load<Texture2D>("caravans");
            Require(atlas != null && atlas.width == 960 && atlas.height == 144 &&
                atlas.filterMode == FilterMode.Point && atlas.mipmapCount == 1, "atlante carovane");
            var type = typeof(CaravanTrade).Assembly.GetType("Echi.Gameplay.CaravanVisuals");
            var visuals = Activator.CreateInstance(type);
            var ground = type.GetNestedType("Ground", System.Reflection.BindingFlags.NonPublic);
            var road = Enum.Parse(ground, "Road");
            var plan = type.GetMethod("Plan", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            var cells = Array.CreateInstance(ground, 13, 13);
            for (int y = 0; y < 13; y += 2)
            for (int x = 0; x < 13; x++) cells.SetValue(road, x, y);
            plan.Invoke(visuals, new object[] { cells, 15 });
            var display = type.GetMethod("Display", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            void Show(double seconds)
            {
                trade.Advance(seconds, port);
                display.Invoke(visuals, new object[] { market.transform, trade });
            }
            SpriteRenderer Train(int id) => market.transform.Find("Carovana " + id).GetComponent<SpriteRenderer>();
            void CheckPoses(bool moving)
            {
                Require(market.transform.childCount == 3, "una carovana per città");
                for (int id = 0; id < 3; id++)
                {
                    var train = Train(id);
                    var sprite = train.sprite;
                    Require(train.enabled && sprite.texture == atlas && sprite.rect.size == new Vector2(80, 24) &&
                        sprite.pivot == new Vector2(40, 1) && sprite.pixelsPerUnit == 16 &&
                        sprite.rect.y == (5 - 2*id - (moving ? 1 : 0)) * 24, "posa della città " + id);
                    if (id > 0) Require(!Train(id - 1).bounds.Intersects(train.bounds), "corsie separate");
                }
            }

            Show(7);
            Require(market.transform.childCount == 0, "carovane lontane");
            Show(2);
            CheckPoses(true);
            var arriving = Train(0).transform.localPosition;
            Show(1);
            CheckPoses(false);
            var parked = Train(0).transform.localPosition;
            var pose = Train(0).sprite;
            Require(parked.x < arriving.x, "ingresso al mercato");
            Show(.5);
            Require(Train(0).sprite != pose && Train(0).transform.localPosition == parked, "sosta animata");
            pose = Train(0).sprite;
            trade = Reload(trade);
            Show(0);
            Require(Train(0).sprite == pose && Train(0).transform.localPosition == parked, "pausa dopo il carico");
            // Elaia arrives alone and takes the central road. Later arrivals must fit around it.
            plan.Invoke(visuals, new object[] { cells, 0 });
            plan.Invoke(visuals, new object[] { cells, 4 });
            Show(0);
            var elaia = Train(2).transform.localPosition;
            Require(elaia.y == -.375f, "Elaia sulla strada centrale");
            plan.Invoke(visuals, new object[] { cells, 15 });
            Show(0);
            CheckPoses(false);
            Require(Train(2).transform.localPosition == elaia, "nuovi arrivi senza spostare Elaia");
            var changed = (Array)cells.Clone();
            changed.SetValue(Enum.Parse(ground, "Blocked"), 2, 6);
            plan.Invoke(visuals, new object[] { changed, 12 });
            Show(0);
            Require(Train(2).enabled && Train(2).transform.localPosition == elaia,
                "sosta invariata con partenze e accesso più corto");
            var narrow = Array.CreateInstance(ground, 13, 13);
            narrow.SetValue(road, 6, 5);
            narrow.SetValue(road, 3, 8);
            plan.Invoke(visuals, new object[] { narrow, 15 });
            Show(0);
            Require(Train(0).enabled && Train(0).sprite.rect.width == 16 &&
                Train(0).transform.localPosition == new Vector3(-3, 1.625f, 0) &&
                !Train(1).enabled && !Train(2).enabled, "solo l'asino da soma sul sentiero stretto");
            plan.Invoke(visuals, new object[] { narrow, 4 });
            Show(0);
            Require(!Train(0).enabled && Train(2).enabled && Train(2).transform.localPosition.x == 0,
                "posto libero per Elaia in assenza delle altre città");
            plan.Invoke(visuals, new object[] { cells, 15 });
            Show(60);
            CheckPoses(true);
            Require(Train(0).transform.localPosition.x < parked.x, "partenza dal mercato");
            Show(2);
            for (int id = 0; id < 3; id++) Require(!Train(id).enabled, "uscita della carovana");
        }
        finally { UnityEngine.Object.DestroyImmediate(market); }
    }

    public static void Check()
    {
        const string saved = @"{""time"":26.802366137504579,""cash"":1234}";
        const string rounded = @"{""time"":26.80236613750458,""cash"":1234}";
        Require(SnapshotTimes.Match(saved, rounded), "arrotondamento timer Unity");
        Require(!SnapshotTimes.Match(saved, rounded.Replace("1234", "1235")) &&
            !SnapshotTimes.Match(saved, rounded.Replace("26.", "27.")), "saldo e durata del viaggio");
        FirstVisit();
        Catalogue();
        Winter();
        Mandates();
        MarketPoses();
        Debug.Log("CARAVAN_PASS routes, simultaneous poses, pause and departure");
    }
}
