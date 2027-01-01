using System;
using Echi.Gameplay;
using UnityEngine;
using static Echi.Gameplay.TradeItem;

public static class ForeignCityValidation
{
    [Serializable]
    private sealed class Ledger
    {
        public int[] stock = null;
        public long cash = 0;
        public int project = -1, construction = 0, lastDawn = 0;
        public bool[] built = null, staffed = null;
    }

    private static Ledger Read(ForeignCity city) => JsonUtility.FromJson<Ledger>(city.ExportJson());

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Città estere · " + message);
    }

    public static void Check()
    {
        var architecture = Resources.Load<Texture2D>("foreign_architecture");
        Require(architecture != null && architecture.width == 160 && architecture.height == 96 &&
            architecture.filterMode == FilterMode.Point && architecture.mipmapCount == 1, "atlante delle città");
        var atlas = Resources.Load<Texture2D>("foreign_people");
        Require(atlas != null && atlas.width == 128 && atlas.height == 48 &&
            atlas.filterMode == FilterMode.Point && atlas.mipmapCount == 1, "atlante dei popoli");
        for (int id = 0; id < 3; id++)
        {
            var far = new ForeignCity(-913, id, 87.5);
            var near = new ForeignCity(-913, id, 87.5);
            var baseline = far.ExportJson();
            ForeignCity Force(int population, long money) => ForeignCity.Restore(baseline
                .Replace("\"population\":8", $"\"population\":{population}").Replace("\"beds\":10", "\"beds\":14")
                .Replace("\"cash\":12000", $"\"cash\":{money}"));
            Require(Force(8, 12000).Strength == 4 && Force(14, 12000).Strength == 7 &&
                Force(14, 0).Strength == 2 && Force(14, 5999).Strength == 3 &&
                Force(14, 6000).Strength == 4 && Force(14, 12000).ExpeditionCost == 50,
                "limiti di popolazione e cassa");
            var funded = Force(14, 12000);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(ForeignCity).GetMethod("Record", flags).Invoke(funded, new object[] { DiplomaticAction.War, 0 });
            var column = typeof(ForeignCity).GetMethod("Mobilize", flags).Invoke(funded, new object[] { Vector2.zero });
            Require(((Array)column.GetType().GetField("troops").GetValue(column)).Length == 7 &&
                Read(ForeignCity.Restore(funded.ExportJson())).cash == 7000 && funded.Strength == 4,
                "pagamento unico e risorse della prossima spedizione");
            var troops = (Array)column.GetType().GetField("troops").GetValue(column);
            var soldier = troops.GetValue(2);
            var type = soldier.GetType();
            var valid = typeof(ForeignRaid).GetMethod("Valid",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            bool Valid() => (bool)valid.Invoke(null, new object[] { column, id, 7 });
            Require(Valid(), "colonna di sette soldati");
            for (int index = 0; index < troops.Length; index++)
                Require(Convert.ToInt32(type.GetField("role").GetValue(troops.GetValue(index))) ==
                    (index % 3 == 2 ? id + 1 : 0), "specialisti per popolo");
            if (id == 1)
            {
                var breach = type.GetMethod("Breach", flags);
                Require((int)breach.Invoke(soldier, new object[] { id }) == 40 &&
                    (int)breach.Invoke(troops.GetValue(0), new object[] { id }) == 20, "danni dei demolitori");
            }
            type.GetField("arrows").SetValue(soldier, id == 2 ? 5 : 1);
            Require(!Valid(), "munizioni illegali");
            Require(Resources.Load<Sprite>("Buildings/" + new[] { "port_shield", "breach_hammer", "bow" }[id]) != null,
                "equipaggiamento straniero");
            for (int i = 0; i < 1800; i++)
            {
                double time = 87.5 + i * .5;
                far.Advance(time, .5, false);
                near.Advance(time, .5, i % 23 < 11);
                if (i == 177)
                {
                    near = ForeignCity.Restore(near.ExportJson());
                    Require(near != null && near.Id == id && near.Seed == -913 && near.TimeSeconds == 176.5,
                        "identità e orologio");
                }
                if (i % 319 != 0) continue;
                TradeCargo a = far.Dispatch(), b = near.Dispatch();
                Require(JsonUtility.ToJson(a) == JsonUtility.ToJson(b), "carico in visita");
                far.Return(a);
                near.Return(b);
            }
            string expected = far.ExportJson();
            for (int i = 0; i < 10; i++) near.Advance(near.TimeSeconds, 0, i % 2 == 0);
            Require(near.ExportJson() == expected && Read(near).lastDawn == 2, "continuità e pausa");
            Require(ForeignCity.Restore(expected.Replace("\"version\":1", "\"version\":99")) == null, "versione");
        }

        var petrea = new ForeignCity(7, 1, 0);
        string firstContact = petrea.ExportJson();
        string legacy = firstContact.Replace("\"relations\":0,\"lastActionDay\":0,\"lastTradeDay\":0,\"lastAction\":0,", "");
        Require(legacy != firstContact && ForeignCity.Restore(legacy).Relations == -15, "primo contatto preesistente");
        Require(petrea.Species == "Ciclopi" && petrea.Dispatch().sell[(int)Stone] == 220, "diffidenza iniziale");
        ForeignCity WithRelations(int score) => ForeignCity.Restore(firstContact
            .Replace("\"relations\":0", $"\"relations\":{score}").Replace("\"lastTradeDay\":0", "\"lastTradeDay\":1"));
        Require(WithRelations(-40).Dispatch().sell[(int)Stone] == 250 &&
            WithRelations(20).Dispatch().sell[(int)Stone] == 180 &&
            WithRelations(60).Dispatch().sell[(int)Stone] == 160, "prezzi diplomatici");
        Require(WithRelations(101) == null && WithRelations(-101) == null &&
            ForeignCity.Restore(firstContact.Replace("\"lastTradeDay\":0", "\"lastTradeDay\":2")) == null,
            "rapporti e date non validi");

        var farms = new ForeignCity(7, 2, 0);
        bool protectedFood = false, resumed = false;
        for (int day = 0; day < 16; day++)
        {
            farms.Advance(day * VillageLife.DaySeconds, VillageLife.DaySeconds, false);
            Ledger ledger = Read(farms);
            TradeCargo trip = farms.Dispatch();
            if (!ledger.staffed[2])
            {
                Require(ledger.staffed[4] && ledger.project == -1 &&
                    trip.stock[(int)Olives] + trip.stock[(int)Oil] == 0, "priorità alimentare");
                protectedFood = true;
            }
            else if (protectedFood && trip.stock[(int)Oil] > 0) resumed = true;
            farms.Return(trip);
            farms = ForeignCity.Restore(farms.ExportJson());
            Require(farms != null, "ripresa dopo l’alba");
        }
        Require(protectedFood && resumed, "crisi e ripresa delle esportazioni");

        Require(ForeignCity.Restore("{}") == null && ForeignCity.Restore("err") == null, "dati invalidi");
        var city = new ForeignCity(18, 0, 0);
        Ledger initial = Read(city);
        TradeCargo cargo = city.Dispatch();
        Require(cargo.stock[(int)Tunic] == 6 && cargo.sell[(int)Tunic] == 300 &&
            cargo.buy[(int)Wool] > 0 && Read(city).cash == initial.cash - cargo.cash, "partenza");
        city = ForeignCity.Restore(city.ExportJson());
        TradeCargo other = city.Dispatch();
        Require(other.stock[(int)Tunic] == 0 && Read(city).stock[(int)Tunic] == 4, "riserva locale");
        city.Return(other);
        cargo.stock[(int)Tunic] -= 4;
        cargo.cash += 1200;
        city.Return(cargo);
        Require(Read(city).cash == initial.cash + 1200 && Read(city).stock[(int)Tunic] == 6, "rientro");

        var supplied = new ForeignCity(18, 0, 0);
        var isolated = new ForeignCity(18, 0, 0);
        TradeCargo wool = supplied.Dispatch();
        wool.stock[(int)Wool] = 30;
        wool.cash -= 30 * wool.buy[(int)Wool];
        supplied.Return(wool);
        supplied.Advance(0, 750, false);
        isolated.Advance(0, 750, true);
        Ledger site = Read(isolated);
        Require(site.project == 3 && site.construction == 30 && !site.built[3] &&
            site.stock[(int)Wood] == initial.stock[(int)Wood] - 6 &&
            site.stock[(int)Stone] == initial.stock[(int)Stone] - 4, "cantiere ovile");
        Require(Read(supplied).project != 3 && Read(supplied).stock[(int)Tunic] > site.stock[(int)Tunic],
            "lana importata");
        isolated = ForeignCity.Restore(isolated.ExportJson());
        isolated.Advance(750, 149, false);
        Require(Read(isolated).built[3] && Read(isolated).stock[(int)Wool] == 0, "prima della tosatura");
        isolated.Advance(899, 1, true);
        Require(Read(isolated).stock[(int)Wool] == 4 &&
            Read(isolated).stock[(int)Wood] == site.stock[(int)Wood], "prima tosatura e materiali");
        int tunics = Read(isolated).stock[(int)Tunic];
        isolated.Advance(900, 85, true);
        Require(Read(isolated).stock[(int)Tunic] == tunics, "lotto ancora in viaggio");
        isolated.Advance(985, 1, true);
        Require(Read(isolated).stock[(int)Tunic] == tunics + 1, "consegna della sartoria");
    }
}
