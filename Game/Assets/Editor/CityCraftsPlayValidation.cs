using System;
using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CityCraftsPlayValidation
{
    private static double started;
    private static int attempts, original, step;
    private static long paid, balance;
    private static string shopping, stock;

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use a batch validation copy.");
        EditorSceneManager.OpenScene("Assets/Scenes/IslandBiomeDemo.unity");
        var world = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>());
        world.FindProperty("randomizeSeedOnPlay").boolValue = false;
        world.FindProperty("seed").intValue = 1234;
        world.ApplyModifiedPropertiesWithoutUndo();
        started = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception("City crafts " + step + " · " + message);
    }

    private static void Tick()
    {
        try
        {
            Require(EditorApplication.timeSinceStartup - started < 150, "timeout");
            if (!Application.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            var v = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            if (v == null || v.GetInstanceID() == original) return;
            if (!v.VillageStarted)
            {
                if (original == 0) DevelopmentPlayValidation.TryLanding(v, Camera.main.transform.position, ref attempts);
                return;
            }
            var economy = v.Economy;
            var treasury = v.TradeOffer.Treasury;
            var depot = v.Resources;
            var production = v.Development.Production;
            var crafts = economy.Crafts;
            if (step == 7)
            {
                Require(v.Jobs.Staffed(Trade.CraftPorter) && production.Site(Trade.Tailor).IsComplete, "staff and sites");
                Require(SnapshotTimes.Match(shopping, economy.Shopping.ExportJson()) && SnapshotTimes.Match(stock, crafts.ExportJson()), "stock and clothing");
                Require(treasury.BalanceCents == balance && economy.Families.TotalCents == paid, "balances");
                Debug.Log("CITY_CRAFTS_PASS construction, porter, wool, weaving, tailoring, purchase and reload");
                EditorApplication.Exit(0);
                return;
            }
            if (step != 6) Time.timeScale = 15;
            v.Population.SetArrivalsAllowed(false);
            if (depot.StoredFood < 10) depot.DepositFood(10);
            if (step == 0)
            {
                Require(!v.Development.Build(VillageBuilding.Sheepfold), "early sheepfold");
                typeof(VillageDevelopment).GetProperty("Era").SetValue(v.Development, 3);
                v.Jobs.TrySetAssignments(0, 1, 0, 0);
                step++;
            }
            if (step == 1)
            {
                depot.TryDeposit(depot.FreeWoodSpace);
                depot.DepositStone(10);
                foreach (var job in new[] { Trade.Merchant, Trade.Shepherd, Trade.Weaver, Trade.Tailor })
                {
                    var site = production.Site(job);
                    if (site == null)
                    {
                        var kind = (VillageBuilding)((int)VillageBuilding.Market + (int)job - (int)Trade.Merchant);
                        Require(v.Development.Build(kind), "build " + kind);
                        return;
                    }
                    if (!site.IsComplete) return;
                }
                v.Jobs.TrySetAssignments(0, 0, 0, 0);
                Require(production.Assign(Trade.Shepherd, true) && production.Assign(Trade.CraftPorter, true), "shepherd");
                crafts.SetPriority(Good.Milk, 0);
                step++;
            }
            else if (step == 2 && crafts.HasCargo)
            {
                var porter = v.Jobs.Workers.Single(w => v.Jobs.TradeOf(w) == Trade.CraftPorter);
                Require(v.Jobs.TrySetAssignments(1, 0) && v.Jobs.TradeOf(porter) == Trade.CraftPorter,
                    "porter keeps wool when adding a lumberjack");
                Require(production.Assign(Trade.Shepherd, false) && v.Jobs.TradeOf(porter) == Trade.CraftPorter,
                    "porter keeps wool when releasing another specialist");
                Require(v.Jobs.TrySetAssignments(0, 0) && v.Jobs.TradeOf(porter) == Trade.CraftPorter &&
                    crafts.HasCargo, "porter keeps wool when releasing the lumberjack");
                step++;
            }
            else if (step == 3 && crafts.Count(Good.Wool) >= 2)
            {
                Require(production.Assign(Trade.Weaver, true), "weaver");
                step++;
            }
            else if (step == 4 && crafts.Count(Good.Cloth) >= 1)
            {
                Require(production.Assign(Trade.Weaver, false) && production.Assign(Trade.Tailor, true), "tailor");
                Require(production.Assign(Trade.Merchant, true) && economy.Activate(), "merchant");
                economy.Families.Pay(v.Residents[0].Routine.EconomyId, 400, treasury);
                step++;
            }
            else if (step == 5 && economy.Shopping.Receipts > 0)
            {
                Require(economy.Shopping.Receipts == 400 && treasury.BalanceCents + economy.Families.TotalCents == 400,
                    "tunic revenue");
                Time.timeScale = 0;
                step++;
            }
            else if (step == 6)
            {
                balance = treasury.BalanceCents;
                paid = economy.Families.TotalCents;
                shopping = economy.Shopping.ExportJson();
                stock = crafts.ExportJson();
                original = v.GetInstanceID();
                var save = v.GetComponent<VillageSave>();
                Require(save.SaveVillage() && save.LoadVillage(), "reload");
                step++;
            }
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
