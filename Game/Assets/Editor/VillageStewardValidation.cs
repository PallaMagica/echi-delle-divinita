using System;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class VillageStewardValidation
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    [MenuItem("Echi/Check Steward Rules")]
    public static void Check()
    {
        var root = new GameObject("Steward validation");
        root.SetActive(false);
        try
        {
            var village = root.AddComponent<PrototypeBootstrap>();
            var ledger = root.AddComponent<ResourceLedger>();
            var population = root.AddComponent<VillagePopulation>();
            population.Initialize(8, 8);
            population.SetFoodSupply(ledger);
            var jobs = root.AddComponent<VillageJobCoordinator>();
            for (var i = 0; i < 3; i++)
            {
                var worker = new GameObject("worker " + i);
                worker.transform.SetParent(root.transform);
                jobs.RegisterWorker(worker.AddComponent<WorkerController>());
            }
            var development = root.AddComponent<VillageDevelopment>();
            Set(village, "ledger", ledger);
            Set(village, "population", population);
            Set(village, "<Development>k__BackingField", development);
            var steward = root.AddComponent<VillageSteward>();
            steward.Initialize(village, jobs);
            Set(steward, "limit", 3);
            Require(jobs.TrySetAssignments(1, 1, 0, 1), "initial allocation");
            Set(steward, "nominated", true);
            Invoke(steward, "ManageOnce");
            Require(jobs.Gatherers == 1 && jobs.StoneGatherers == 0 && jobs.Builders == 1,
                "food takes priority from a lower priority role even when its target is unmet");
            Invoke(steward, "ManageOnce");
            Require(jobs.Gatherers == 2 && jobs.Builders == 1,
                "food can take wood but retains the last builder for future projects");

            Set(steward, "nominated", false);
            Set(steward, "stone", false);
            Require(jobs.TrySetAssignments(1, 1, 0, 1), "reset allocation");
            Set(steward, "nominated", true);
            Invoke(steward, "ManageOnce");
            Require(jobs.StoneGatherers == 1 && jobs.Gatherers == 1 && jobs.Builders == 1,
                "unmandated jobs are protected while delegated work is reassigned");

            Set(steward, "nominated", false);
            Set(steward, "limit", 1);
            Require(jobs.TrySetAssignments(1, 1, 0, 1), "reset above limit");
            Set(steward, "nominated", true);
            Invoke(steward, "ManageOnce");
            Require(jobs.Lumberjacks == 1 && jobs.Builders == 1 && jobs.Gatherers == 0,
                "existing assignments above mandate limit remain untouched");
            Require(jobs.TrySetAssignments(0, 1, 1, 1), "manual allocation");
            Require(steward.IsPaused, "manual change suspends delegated management");
            Debug.Log("Steward validation passed.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void Set(object target, string field, object value)
    { target.GetType().GetField(field, Hidden).SetValue(target, value); }
    private static void Invoke(object target, string method)
    { target.GetType().GetMethod(method, Hidden).Invoke(target, null); }
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("Steward validation: " + message); }
}
