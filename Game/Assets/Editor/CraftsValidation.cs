using System;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;
using G = Echi.Gameplay.Good;

public static class CraftsValidation
{
    private static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Botteghe · " + message);
    }

    private static void Batch(VillageCrafts c, B site, ResourceLedger stock = null)
    {
        c.Work(site, 30, stock);
        Require(c.PickUp(site), site.ToString());
        c.Deliver();
    }

    private static VillageCrafts Reload(VillageCrafts c)
    {
        var copy = new VillageCrafts();
        string json = c.ExportJson();
        Require(VillageCrafts.IsValid(json) && copy.TryRestore(json), "ripristino");
        return copy;
    }

    [MenuItem("Echi/Check Crafts")]
    public static void Check()
    {
        const string savedMilk = @"{""count"":2,""life"":[95.70000869035721,95.70000869035721]}";
        const string rounded = @"{""count"":2,""life"":[95.7000086903572,95.7000086903572]}";
        Require(SnapshotTimes.Match(savedMilk, rounded), "arrotondamento delle due scadenze del latte");
        Require(!SnapshotTimes.Match(savedMilk, rounded.Replace("95.", "94.")) &&
            !SnapshotTimes.Match(savedMilk, rounded.Replace(",95.7000086903572", "")) &&
            !SnapshotTimes.Match(savedMilk, rounded.Replace(":2,", ":3,")), "scadenze, lotti e scorte alterati");

        var c = new VillageCrafts();
        c.SetPriority(G.Milk, 3);
        c.SetPriority(G.Wool, 0);
        c.SetLimit(G.Milk, 2);
        c = Reload(c);
        c.Work(B.Sheepfold, 6, null);
        Require(c.PickUp(B.Sheepfold), "mungitura prioritaria");
        c.Advance(40, Season.Spring, false);
        c.Work(B.Sheepfold, 30, null);
        c.Deliver();
        Require(c.Count(G.Milk) == 2 && !c.PickUp(B.Sheepfold), "limite con latte in viaggio");
        c.SetLimit(G.Milk, 4);
        Batch(c, B.Sheepfold);
        Batch(c, B.Dairy);
        c.Advance(80, Season.Spring, false);
        Require(c.Count(G.Milk) == 2, "il casaro usa il latte più vecchio");
        c = new VillageCrafts();
        Batch(c, B.Sheepfold);
        c.Work(B.Weaver, 5, null);
        c = Reload(c);
        Require(c.Count(G.Wool) == 0 && !c.PickUp(B.Weaver), "tessitura parziale");
        c.Work(B.Weaver, 5, null);
        c.Work(B.Sheepfold, 6, null);
        Require(c.NextPickup() == B.Sheepfold && c.PickUp(B.Sheepfold) && !c.PickUp(B.Weaver), "precedenza latte");
        c.Advance(119, Season.Spring, true);
        c = Reload(c);
        Require(c.HasCargo, "latte in viaggio");
        c.Advance(1, Season.Spring, true);
        Require(!c.HasCargo && c.PickUp(B.Weaver), "latte scaduto");
        c.Deliver();
        c.Deliver();
        Batch(c, B.Tailor);
        Require(c.Count(G.Cloth) == 0 && c.Take(G.Tunic) && !c.Take(G.Tunic), "tunica unica");

        Batch(c, B.Sheepfold);
        Batch(c, B.Sheepfold);
        c.Advance(119, Season.Spring, true);
        c.Work(B.Dairy, 1, null);
        c.Advance(2, Season.Spring, true);
        c.Work(B.Dairy, 11, null);
        c.Advance(10, Season.Spring, true);
        Require(c.PickUp(B.Dairy), "caseificio");
        c.Advance(10, Season.Spring, true);
        c.Deliver();
        c.Advance(20, Season.Spring, true);
        Require(Reload(c).OldestCheeseSeconds == 450 && c.Take(G.Cheese), "granaio");
        c.Advance(450, Season.Spring, false);
        Require(c.Count(G.Cheese) == 0, "scadenza formaggio");

        c.Work(B.Vineyard, 30, null);
        c.Work(B.OliveGrove, 30, null);
        c.Advance(359, Season.Summer, false);
        c.Work(B.Vineyard, 30, null);
        Require(!c.PickUp(B.Vineyard), "crescita");
        c.Advance(1, Season.Summer, false);
        Batch(c, B.Vineyard);
        c.Work(B.Winery, 30, null);
        c.Advance(16, Season.Summer, false);
        Batch(c, B.Vineyard);
        c.Work(B.Winery, 30, null);
        c = Reload(c);
        c.Advance(343, Season.Autumn, false);
        Require(!c.PickUp(B.Winery), "fermentazione incompleta");
        c.Advance(361, Season.Autumn, false);
        for (int i = 0; i < 2; i++)
        {
            Require(c.PickUp(B.Winery), "recipiente e lotto successivo");
            c.Deliver();
        }
        Require(c.Count(G.Wine) == 4, "vino");
        c.Work(B.Apiary, 30, null);
        Require(!c.PickUp(B.Apiary), "apiario fuori stagione");
        for (int i = 0; i < 3; i++)
        {
            Batch(c, B.OliveGrove);
            Batch(c, B.OilPress);
            c.Advance(16, Season.Autumn, false);
        }
        string saved = c.ExportJson().Replace("\"oil\":0", "\"oil\":4");
        Require(c.TryRestore(saved), "riserva olio");
        c.AddAsh();
        Batch(c, B.SoapWorks);
        Batch(c, B.HerbGarden);
        Batch(c, B.Perfumer);
        c.AddAsh();
        c.Work(B.SoapWorks, 30, null);
        Require(!c.PickUp(B.SoapWorks) && c.Count(G.Oil) == 4 && c.Count(G.Ash) == 1, "olio protetto");
        c.Advance(1, Season.Spring, false);
        Batch(c, B.Apiary);
        Require(c.Count(G.Honey) == 2 && c.Count(G.Wax) == 1, "cera");
        Require(!c.TryRestore("{}") && !c.TryRestore(c.ExportJson().Replace("\"oil\":4", "\"oil\":-1"))
            && c.Count(G.Oil) == 4, "salvataggio non valido");
        Require(c.TryRestore(null) && c.Count(G.Oil) == 0 && c.TryRestore(""), "vecchi salvataggi");

        var owner = new GameObject("CraftsValidation");
        try
        {
            var stock = owner.AddComponent<ResourceLedger>();
            stock.TryDeposit(4);
            Require(c.TryRestore(c.ExportJson().Replace("\"wood\":0", "\"wood\":3")), "riserva legno");
            c.Work(B.Carpenter, 30, stock);
            Require(stock.StoredWood == 4 && !c.PickUp(B.Carpenter), "legno protetto");
            Batch(c, B.ClayPit);
            Batch(c, B.Pottery, stock);
            Require(stock.StoredWood == 3 && c.Count(G.Vase) == 1, "vaso");
        }
        finally { UnityEngine.Object.DestroyImmediate(owner); }
        Debug.Log("Botteghe verificate");
    }
}
