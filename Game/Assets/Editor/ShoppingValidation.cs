using System;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;

public static class ShoppingValidation
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException("Vestiario · " + detail);
    }

    private static void Tunic(VillageCrafts crafts)
    {
        crafts.Advance(32, Season.Autumn, false);
        foreach (var site in new[] { B.Sheepfold, B.Weaver, B.Tailor })
        {
            crafts.Work(site, 30, null);
            Require(crafts.PickUp(site), site.ToString());
            crafts.Deliver();
        }
    }

    [MenuItem("Echi/Check City Shopping")]
    public static void Check()
    {
        var root = new GameObject("City purchases");
        root.SetActive(false);
        try
        {
            var life = Activator.CreateInstance(typeof(VillageLife), Instance, null, new object[] { null, 1 }, null);
            var workers = new WorkerController[3];
            for (int i = 0; i < workers.Length; i++)
            {
                var worker = workers[i] = root.AddComponent<WorkerController>();
                var routine = Activator.CreateInstance(typeof(ResidentRoutine), Instance, null,
                    new object[] { life, i, worker }, null);
                typeof(WorkerController).GetProperty("Routine").SetValue(worker, routine);
            }
            var e = (VillageEconomy)Activator.CreateInstance(typeof(VillageEconomy), Instance, null, new object[] { null }, null);
            var cash = new VillageTreasury();
            var shop = e.Shopping;
            void Call(string method, params object[] args) =>
                typeof(CityShopping).GetMethod(method, Instance).Invoke(shop, args);
            void Serve(Season season) => Call("Serve", e, cash, season, true, false);
            e.Families.Sync(workers, cash);
            Call("Sync", workers, e.Families);
            e.Families.Pay(1, 100, cash);
            e.Families.Pay(2, 300, cash);
            e.Families.Pay(3, 400, cash);
            Tunic(e.Crafts);
            Tunic(e.Crafts);
            shop.Clothing = CityShopping.Policy.Subsidy;
            Serve(Season.Autumn);
            Require(shop.Discounts == 100 && cash.BalanceCents == 700 && e.Families.TotalCents == 100 &&
                e.Families.Available(1) == 100 && e.Crafts.Count(Good.Tunic) == 0, "sussidio");
            shop.Clothing = CityShopping.Policy.Public;
            var saved = shop.ExportJson();
            Require(shop.TryRestore(saved) && shop.ExportJson() == saved && !shop.TryRestore("{}"), "ripresa");
            Call("Sync", workers, e.Families);
            Tunic(e.Crafts);
            Serve(Season.Spring);
            Require(e.Crafts.Count(Good.Tunic) == 1, "stagione");
            Serve(Season.Winter);
            Serve(Season.Winter);
            Require(shop.Discounts == 500 && shop.Receipts == 700 && e.Families.Available(1) == 100 &&
                cash.BalanceCents == 700 && e.Crafts.Count(Good.Tunic) == 0, "distribuzione");
            Call("Advance", 8d * VillageLife.DaySeconds - 1);
            Require(shop.Describe(1).StartsWith("Tunica"), "usura anticipata");
            Call("Advance", 1d);
            Require(shop.Describe(1).StartsWith("Abiti di base"), "scadenza");
            Require(shop.TryRestore(null) && shop.Clothing == CityShopping.Policy.Market, "vecchio salvataggio");
            var ledger = root.AddComponent<ResourceLedger>();
            ledger.TryDeposit(8);
            typeof(ResourceLedger).GetProperty("CopperIngots").SetValue(ledger, 1);
            void Produce(B site)
            {
                e.Crafts.Work(site, 30, ledger);
                Require(e.Crafts.PickUp(site), "produzione " + site);
                e.Crafts.Deliver();
            }
            string reserved = e.Crafts.ExportJson().Replace("\"ingots\":0", "\"ingots\":1");
            Require(e.Crafts.TryRestore(reserved), "riserva rame");
            e.Crafts.Work(B.Jeweller, 30, ledger);
            Require(ledger.CopperIngots == 1 && !e.Crafts.PickUp(B.Jeweller), "lingotto protetto");
            Require(e.Crafts.TryRestore(reserved.Replace("\"ingots\":1", "\"ingots\":0")), "libera rame");
            Produce(B.Jeweller);
            Require(ledger.CopperIngots == 0 && e.Crafts.Count(Good.Bracelet) == 1, "bracciale");
            var child = workers[2].Routine;
            typeof(ResidentRoutine).GetProperty("IsChild").SetValue(child, true);
            for (int i = 0; i < 2; i++)
                typeof(ResidentRoutine).GetField("child", Instance).SetValue(workers[i].Routine, child.Name);
            e.Families.Sync(workers, cash);
            Call("Sync", workers, e.Families);
            Produce(B.Carpenter);
            e.Families.Pay(1, 600, cash);
            void Furnish()
            {
                Call("Serve", e, cash, Season.Spring, false, false);
                Call("EndService", e.Families);
            }
            Furnish();
            Furnish();
            Require(shop.Comfort(3).Contains("1,50") && e.Families.Available(3) == 300, "accantonamento");
            e.Families.Pay(1, 400, cash);
            Furnish();
            Require(shop.Comfort(1).Contains("Tavolo") && shop.Comfort(3).Contains("Tavolo") &&
                e.Families.Available(3) == 0, "arredo familiare");
            Produce(B.Carpenter);
            e.Families.Pay(1, 1000, cash);
            Furnish();
            Require(e.Crafts.Count(Good.Table) == 1 && e.Families.Available(3) == 500 &&
                e.Crafts.Count(Good.Bracelet) == 0 && shop.Describe(1).Contains("Bracciale"), "proprietà e acquisto personale");
            string oldRates = System.Text.RegularExpressions.Regex.Replace(new VillagePayroll().ExportJson(),
                @"(""rates"":\[(?:[0-9]+,){16}[0-9]+)(?:,[0-9]+){20}\]", "$1]");
            var migrated = new VillagePayroll();
            Require(oldRates != migrated.ExportJson() && migrated.TryRestore(oldRates) &&
                migrated.ExportJson() == new VillagePayroll().ExportJson(), "vecchie tariffe");
            string workshopRates = System.Text.RegularExpressions.Regex.Replace(new VillagePayroll().ExportJson(),
                @"(""rates"":\[(?:[0-9]+,){33}[0-9]+)(?:,[0-9]+){3}\]", "$1]");
            Require(workshopRates != migrated.ExportJson() && migrated.TryRestore(workshopRates) &&
                migrated.ExportJson() == new VillagePayroll().ExportJson(), "tariffe delle botteghe");
            Require(SnapshotTimes.Match("{\"waiting\":21.457386253401638}", "{\"waiting\":21.45738625340164}") &&
                !SnapshotTimes.Match("{\"waiting\":21.0}", "{\"waiting\":22.0}") &&
                !SnapshotTimes.Match("{\"fee\":1.0}", "{\"fee\":1.000000000000001}"), "precisione tempi");
            foreach (var kind in (B[])Enum.GetValues(typeof(B)))
                if (kind >= B.Sheepfold)
                    Require(Resources.Load<Sprite>("Buildings/" + kind.ToString().ToLowerInvariant()) != null, kind.ToString());
            Debug.Log("SHOPPING_PASS subsidies, distribution, seasons, stock, wear, saves and sprites");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
