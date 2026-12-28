using System;
using System.Collections.Generic;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class CityEraValidation
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    [MenuItem("Echi/Check City Era")]
    public static void Check()
    {
        var root = new GameObject("City era validation");
        root.SetActive(false);
        try
        {
            var village = root.AddComponent<PrototypeBootstrap>();
            var ledger = root.AddComponent<ResourceLedger>();
            var population = root.AddComponent<VillagePopulation>();
            population.Initialize(40, 40);
            var jobs = root.AddComponent<VillageJobCoordinator>();
            var steward = root.AddComponent<VillageSteward>();
            var messenger = root.AddComponent<VillageMessenger>();
            var dev = root.AddComponent<VillageDevelopment>();
            Set(village, "population", population);
            Set(village, "ledger", ledger);
            Set(village, "coordinator", jobs);
            Property(village, "Reports", root.AddComponent<BalanceRecorder>());
            Property(village, "Development", dev);
            dev.Initialize(village, null);
            messenger.Initialize(village);
            Property(dev, "Era", 2);
            var houses = (List<ConstructionSite>)village.Houses;
            for (int i = 0; i < 10; i++)
            {
                var house = root.AddComponent<ConstructionSite>();
                Property(house, "State", ConstructionState.Complete);
                Property(house, "IsStone", true);
                houses.Add(house);
            }

            var production = dev.Production;
            var oven = root.AddComponent<ConstructionSite>();
            Property(oven, "State", ConstructionState.Complete);
            Property(production, "Bakery", oven);
            ((List<Trade>)Field(jobs, "trades")).Add(Trade.Baker);
            var state = Field(production, "state");
            Set(state, "ovenFlour", 2);
            ledger.TryDeposit(1);
            var tools = typeof(ResourceLedger).GetProperty("Tools", Members).GetValue(ledger);
            Set(tools, "axes", ToolMetal.Copper);
            Set(steward, "nominated", true);
            Call(production, "Work", Trade.Baker, 15f);
            Blocked(dev, "Unfinished bread");
            Call(production, "Work", Trade.Baker, 1f);
            Require(production.BreadProduced, "First successful batch");
            Set(state, "bread", 0);
            Restore(dev, Capture(dev));
            Require(dev.Production.BreadProduced, "Bread history survives consumption and reload");

            Property(population, "Current", 39);
            Blocked(dev, "39 residents");
            Property(population, "Current", 40);
            Property(houses[9], "IsStone", false);
            Blocked(dev, "Nine stone houses");
            Property(houses[9], "IsStone", true);
            Set(tools, "axes", ToolMetal.None);
            Set(tools, "order", ForgedTool.Picks);
            Blocked(dev, "Pending forge order");
            Set(tools, "order", ForgedTool.None);
            Set(tools, "picks", ToolMetal.Iron);
            Set(steward, "nominated", false);
            Blocked(dev, "No mandate");
            Set(steward, "nominated", true);
            Set(steward, "paused", true);
            Call(dev, "AdvanceEra");
            Require(dev.Era == 3 && messenger.UnreadCount == 1, "Exact thresholds and paused mandate");
            Property(population, "Current", 39);
            Set(steward, "nominated", false);
            Call(dev, "AdvanceEra");
            var city = Capture(dev);
            Property(dev, "Era", 2);
            Restore(dev, city);
            Call(dev, "AdvanceEra");
            Require(dev.Era == 3 && messenger.UnreadCount == 1, "Permanent city without repeated notification");

            Restore(dev, "{\"era\":2,\"campaign\":[],\"fields\":[]}");
            Require(!dev.Production.BreadProduced, "No invented legacy progress");
            Restore(dev, "{\"era\":2,\"campaign\":[],\"fields\":[],\"production\":{\"bread\":1}}");
            Require(dev.Production.BreadProduced, "Legacy bread waiting at bakery");
            Restore(dev, "{\"era\":2,\"campaign\":[],\"fields\":[],\"bread\":1}");
            Require(dev.Production.BreadProduced, "Legacy bread in storage");
            Restore(dev, "{\"era\":2,\"campaign\":[],\"fields\":[],\"recentMeals\":[0,0,0,12,0]}");
            Require(dev.Production.BreadProduced, "Legacy bread recently eaten");
            Restore(dev, "{\"era\":2,\"campaign\":[],\"fields\":[],\"residents\":[{\"freight\":" +
                (int)Freight.Bread + ",\"parcels\":1}]}");
            Require(dev.Production.BreadProduced, "Legacy bread in transit");
            Debug.Log("CITY_ERA_PASS");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static Type Snapshot => typeof(VillageDevelopment).Assembly.GetType("Echi.Gameplay.VillageSnapshot", true);
    private static string Capture(VillageDevelopment dev)
    {
        var data = Activator.CreateInstance(Snapshot);
        Call(dev, "Capture", data);
        return JsonUtility.ToJson(data);
    }

    private static void Restore(VillageDevelopment dev, string json) =>
        Call(dev, "Restore", JsonUtility.FromJson(json, Snapshot));

    private static void Blocked(VillageDevelopment dev, string reason)
    {
        Call(dev, "AdvanceEra");
        Require(dev.Era == 2, reason);
    }

    private static void Call(object obj, string name, params object[] args) =>
        obj.GetType().GetMethod(name, Members).Invoke(obj, args);
    private static object Field(object obj, string name) => obj.GetType().GetField(name, Members).GetValue(obj);
    private static void Set(object obj, string name, object value) =>
        obj.GetType().GetField(name, Members).SetValue(obj, value);
    private static void Property(object obj, string name, object value) =>
        obj.GetType().GetProperty(name, Members).SetValue(obj, value);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
