using System;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CityEconomyValidation
{
    private static double started;
    private static int attempts, original, step;
    private static long paid, balance;
    private static string households, payroll, market;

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
        if (!ok) throw new Exception("City economy " + step + " · " + message);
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
            if (step == 4)
            {
                Require(economy.WagesActive && v.Jobs.Staffed(Trade.Merchant) && production.Market.IsComplete, "staff");
                Require(balance == treasury.BalanceCents && households == economy.Families.ExportJson() &&
                    market == economy.Market.ExportJson() && SnapshotTimes.Match(payroll, economy.Payroll.ExportJson()), "financial state on reload");
                Require(economy.ExportedBread == 2 && economy.BreadReserve == 2 && economy.ReserveSeconds == 60, "export limits");
                Debug.Log("CITY_ECONOMY_PASS construction, wages, bread, reserves, conservation and reload");
                EditorApplication.Exit(0);
                return;
            }
            if (step != 5) Time.timeScale = 15;
            v.Population.SetArrivalsAllowed(false);
            if (step == 0)
            {
                Require(!v.Development.Build(VillageBuilding.Market), "early market");
                typeof(VillageDevelopment).GetProperty("Era").SetValue(v.Development, 3);
                v.Jobs.TrySetAssignments(0, 1, 0, 0);
                depot.TryDeposit(depot.FreeWoodSpace);
                depot.DepositStone(10);
                Require(v.Development.Build(VillageBuilding.Market) && !v.Development.Build(VillageBuilding.Market), "single market");
                step++;
            }
            else if (step == 1)
            {
                depot.TryDeposit(depot.FreeWoodSpace);
                if (!production.Market.IsComplete) return;
                Require(production.Assign(Trade.Merchant, true) && economy.Activate(), "activate market");
                Require(treasury.TryCredit(2000, "Test"), "fund city");
                Require(economy.Payroll.TryScheduleTax(VillagePayroll.Tax.Progressive), "tax policy");
                step++;
            }
            else if (step == 2)
            {
                if (depot.StoredFood < 10) depot.DepositFood(10);
                if (v.Life.Elapsed < VillageLife.DaySeconds || !economy.Open) return;
                paid = economy.Families.TotalCents;
                Require(paid >= 200 && paid + treasury.BalanceCents == 2000, "payday");
                depot.DepositFood(7, "bread");
                economy.SetReserveSeconds(60);
                economy.SetBreadReserve(7);
                Require(!v.Commerce.Exchange(TradeItem.Bread, false, 200, 1, "Prova"), "reserve");
                economy.SetBreadReserve(2);
                Require(v.Commerce.Exchange(TradeItem.Bread, false, 200, 2, "Prova"), "export");
                step++;
            }
            else if (step == 3)
            {
                if (economy.Market.Sales < 2) return;
                Require(economy.Market.Sales == 2 && economy.Families.TotalCents == paid - 200 &&
                    economy.Families.TotalCents + treasury.BalanceCents == 2400, "bread transfer");
                Time.timeScale = 0;
                step = 5;
                return;
            }
            else if (step == 5)
            {
                Require(economy.Open, "paused market");
                var flags = System.Reflection.BindingFlags.NonPublic;
                var snapshot = typeof(PrototypeBootstrap).GetMethod("CaptureVillage",
                    flags | System.Reflection.BindingFlags.Instance).Invoke(v, null);
                var unknown = new VillagePayroll();
                unknown.Accrue(9999, 2, 360);
                unknown.CloseDay();
                snapshot.GetType().GetField("payroll").SetValue(snapshot, unknown.ExportJson());
                Require(!(bool)typeof(VillageEconomy).GetMethod("Valid", flags | System.Reflection.BindingFlags.Static)
                    .Invoke(null, new[] { snapshot }), "reject unknown payroll recipient");
                balance = treasury.BalanceCents;
                households = economy.Families.ExportJson();
                payroll = economy.Payroll.ExportJson();
                market = economy.Market.ExportJson();
                original = v.GetInstanceID();
                var save = v.GetComponent<VillageSave>();
                Require(save.SaveVillage() && save.LoadVillage(), "reload");
                step = 4;
            }
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
