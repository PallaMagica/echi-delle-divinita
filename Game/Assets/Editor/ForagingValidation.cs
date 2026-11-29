using System;
using System.IO;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class ForagingValidation
{
    private const string Request = "Temp/validate-foraging";
    [InitializeOnLoadMethod]
    private static void Install() { EditorApplication.update += CheckRequest; }
    private static void CheckRequest()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Check(); File.WriteAllText("Temp/foraging-validation-result.txt", "PASS"); }
        catch (Exception exception)
        { File.WriteAllText("Temp/foraging-validation-result.txt", exception.ToString()); Debug.LogException(exception); }
    }
    [MenuItem("Echi/Check Foraging Rules")]
    public static void Check()
    {
        var source = new FoodSource(Vector3Int.zero, Vector2.zero, 2) { Loaded = true };
        Require(source.Reserve(1), "first reservation");
        Require(!source.Reserve(2) && !source.Harvest(2), "exclusive ownership");
        Require(source.Harvest(1) && source.Remaining == 1, "finite stock");
        Require(source.Reserve(2), "released after harvest");
        source.Loaded = false;
        Require(!source.Harvest(2), "unloaded source cannot be harvested");
        source.Release(2);
        source.Loaded = true;
        Require(source.Remaining == 1 && source.Reserve(3) && source.Harvest(3), "stock survives unload");
        Require(!source.Reserve(4) && source.Remaining == 0, "depletion");
        var stone = new StoneSource(Vector3Int.one, Vector2.one, 2) { Loaded = true };
        Require(stone.Reserve(10) && !stone.Reserve(11), "stone reservation");
        Require(stone.Harvest(10) && stone.Remaining == 1, "stone stock");
        stone.Loaded = false;
        stone.Loaded = true;
        Require(stone.Reserve(11) && stone.Harvest(11) && stone.Remaining == 0,
            "stone depletion survives unload");
        Require(!stone.Reserve(12), "depleted stone cannot be reserved");
        var root = new GameObject("Foraging validation");
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            Require(ledger.DepositFood(100) == 25 && ledger.StoredFood == 40, "food capacity");
            Require(ledger.ConsumeFood(5) && ledger.StoredFood == 35 && ledger.StoredWood == 0, "separate food ledger");
            Require(!ledger.ConsumeFood(36) && ledger.StoredFood == 35, "no negative stock");
            Require(ledger.DepositStone(50) == ResourceLedger.StoneCapacity &&
                ledger.StoredStone == ResourceLedger.StoneCapacity && ledger.StoredFood == 35,
                "independent stone capacity");
            var coordinator = root.AddComponent<VillageJobCoordinator>();
            var worker = root.AddComponent<WorkerController>();
            coordinator.RegisterWorker(worker);
            Require(coordinator.TrySetAssignments(0, 0, 1) && coordinator.IsGatherer(worker), "gatherer assignment");
            Require(!coordinator.TrySetAssignments(1, 0, 1) && coordinator.Gatherers == 1, "workforce quota");
            Require(coordinator.TrySetAssignments(1, 0, 0) && !coordinator.IsGatherer(worker), "reassignment");
            Require(coordinator.TrySetAssignments(0, 0, 0, 1) && coordinator.IsStoneGatherer(worker),
                "stone worker assignment");
            Require(!coordinator.TrySetAssignments(0, 0, 1, 1), "shared workforce limit");
            var population = root.AddComponent<VillagePopulation>();
            population.Initialize(5, 5);
            population.SetFoodSupply(ledger);
            ledger.ConsumeFood(35);
            Require(population.Hungry, "food shortage");
            population.AddHouse();
            Require(population.Current == 5 && population.Capacity == 6, "hunger blocks arrivals");
            var arrivals = 0;
            population.ResidentArrived += () => arrivals++;
            population.DebugAddResident();
            Require(population.Current == 6 && population.Capacity == 7 && arrivals == 1,
                "debug resident maintains population and housing");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log("Foraging validation PASS: reservations, depletion, unload, storage, jobs and hunger.");
    }
    private static void Require(bool condition, string rule)
    { if (!condition) throw new InvalidOperationException("Foraging validation failed: " + rule); }
}
