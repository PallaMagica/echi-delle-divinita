using System;
using System.Collections.Generic;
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
            development.Initialize(village, null);
            Set(village, "coordinator", jobs);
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
            CheckFields(root, development, jobs, steward);
            CheckProfiles(root, ledger, population, jobs, steward, development);
            Debug.Log("Steward validation passed.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    public static void DelegateOnlyFields(VillageSteward steward)
    {
        foreach (var role in new[] { "wood", "food", "building", "stone" }) Set(steward, role, false);
        Set(steward, "limit", 1);
        Set(steward, "farming", true);
        Set(steward, "paused", false);
        Set(steward, "nominated", true);
    }

    private static void CheckFields(GameObject root, VillageDevelopment dev, VillageJobCoordinator jobs, VillageSteward steward)
    {
        Set(dev, "<AgricultureUnlocked>k__BackingField", true);
        var fields = (List<FieldPlot>)typeof(VillageDevelopment).GetField("fields", Hidden).GetValue(dev);
        for (var i = 0; i < 2; i++)
        {
            var plot = new GameObject("Campo " + i);
            plot.transform.SetParent(root.transform);
            var field = plot.AddComponent<FieldPlot>();
            field.Initialize(18, 70, null);
            fields.Add(field);
        }
        Require(jobs.TrySetAssignments(1, 0, 0, 0, 0, 1), "protect one logger and one researcher");
        DelegateOnlyFields(steward);
        Set(steward, "farming", false);
        Invoke(steward, "ManageOnce");
        Require(jobs.Farmers == 0, "fields require explicit delegation");
        Set(steward, "farming", true);
        Invoke(steward, "ManageOnce");
        Require(jobs.Farmers == 1 && fields[0].WorkersAssigned == 1 && !steward.IsPaused, "first field staffed");
        Invoke(steward, "ManageOnce");
        Require(jobs.Farmers == 1 && jobs.Researchers == 1 && jobs.Lumberjacks == 1, "shared cap and protected roles");
        Set(fields[1], "<Stage>k__BackingField", CropStage.Harvesting);
        Invoke(steward, "ManageOnce");
        Require(fields[0].WorkersAssigned == 0 && fields[1].WorkersAssigned == 1 && jobs.Farmers == 1,
            "reassign at the limit for harvest without changing the total");
        foreach (var field in fields) Set(field, "<Stage>k__BackingField", CropStage.Growing);
        Invoke(steward, "ManageOnce");
        Require(jobs.Farmers == 0 && fields[1].WorkersAssigned == 0 && !steward.IsPaused, "release during growth");
        fields[0].AdvanceGrowth(71);
        Invoke(steward, "ManageOnce");
        Require(jobs.Farmers == 1 && fields[0].WorkersAssigned == 1, "return after growth");
        Require(jobs.TrySetAssignments(1, 0, 0, 0, 0, 1) && steward.IsPaused, "manual farmer change suspends mandate");
        fields[0].WorkersAssigned = 0;
        Set(steward, "wood", true);
        Set(steward, "paused", false);
        Invoke(steward, "ManageOnce");
        Require(jobs.Farmers == 1 && fields[0].WorkersAssigned == 1 && jobs.Lumberjacks == 0 &&
            jobs.Researchers == 1 && !steward.IsPaused, "one shared slot can move from wood to harvest");
        Set(fields[0], "<Stage>k__BackingField", CropStage.Growing);
        Invoke(steward, "ManageOnce");
        Require(jobs.Farmers == 0 && fields[0].WorkersAssigned == 0 && jobs.Lumberjacks == 1 &&
            !steward.IsPaused, "return idle farm labour to an authorised job");
        fields[0].AdvanceGrowth(61);
        Invoke(steward, "ManageOnce");
        Require(jobs.Farmers == 0, "Clea waits for maturity");
        Set(steward, "profile", StewardProfile.Mirto);
        Invoke(steward, "ManageOnce");
        Require(jobs.Farmers == 1 && fields[0].WorkersAssigned == 1 && fields[0].Stage == CropStage.Growing,
            "Mirto anticipates a harvest without changing crop growth");
        fields[0].WorkersAssigned = 0;
    }

    private static void CheckProfiles(GameObject root, ResourceLedger ledger, VillagePopulation population,
        VillageJobCoordinator jobs, VillageSteward steward, VillageDevelopment development)
    {
        Set(steward, "nominated", false);
        Set(steward, "farming", false);
        Set(steward, "food", true);
        Set(steward, "stone", true);
        Set(steward, "building", true);
        Set(steward, "limit", 3);
        ledger.DepositFood(6); // 21 stored, goal 20, half a minute for eight residents takes four more.
        var site = root.AddComponent<ConstructionSite>();
        site.Initialize(ledger, null, population);
        site.ConfigureBuilding(VillageBuilding.Granary, 6, 4);
        jobs.RegisterConstruction(site);
        var select = typeof(VillageSteward).GetMethod("SelectCandidate", Hidden);
        foreach (var profile in new[] { StewardProfile.Clea, StewardProfile.Doro })
        {
            Set(steward, "nominated", false);
            jobs.TrySetAssignments(0, 0, 1, 0, 0, 0);
            select.Invoke(steward, new object[] { profile });
            Require(steward.Profile == profile, "candidate selection before nomination");
            Set(steward, "nominated", true);
            select.Invoke(steward, new object[] { StewardProfile.Mirto });
            Require(steward.Profile == profile, "an existing mandate prevents changing candidate");
            Invoke(steward, "ManageOnce");
            Require(profile == StewardProfile.Clea ? jobs.Gatherers == 2 : jobs.StoneGatherers == 1,
                "same village, distinct provisioning and construction decisions");
        }
        ledger.DepositStone(4);
        Invoke(steward, "ManageOnce");
        Require(jobs.Lumberjacks == 1 && ledger.StoredStone == 4, "Doro follows the next deficit without spending");
        ledger.ConsumeFood(ledger.StoredFood);
        population.AdvanceSimulation(10f);
        Invoke(steward, "ManageOnce");
        Require(population.Hungry && jobs.Gatherers == 2, "missed rations override construction priorities");
        Set(steward, "nominated", false);
        jobs.TrySetAssignments(0, 0, 1, 0, 1, 1);
        Set(steward, "farming", true);
        Set(steward, "nominated", true);
        development.Fields[0].WorkersAssigned = 1;
        Set(development.Fields[1], "<Stage>k__BackingField", CropStage.Harvesting);
        Invoke(steward, "ManageOnce");
        Require(jobs.Gatherers == 2 && jobs.Farmers == 0 && jobs.Researchers == 1,
            "a transfer between fields cannot preempt emergency gathering");
        var restore = typeof(VillageSteward).GetMethod("Restore", Hidden);
        foreach (var prudent in new[] { true, false })
        {
            var old = JsonUtility.FromJson(prudent ? "{\"prudent\":true}" : "{\"prudent\":false}",
                restore.GetParameters()[0].ParameterType);
            restore.Invoke(steward, new[] { old });
            Require(steward.Profile == (prudent ? StewardProfile.Clea : StewardProfile.Doro),
                "migrate the profile from a previous mandate");
        }
    }

    private static void Set(object target, string field, object value)
    { target.GetType().GetField(field, Hidden).SetValue(target, value); }
    private static void Invoke(object target, string method)
    { target.GetType().GetMethod(method, Hidden).Invoke(target, null); }
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("Steward validation: " + message); }
}
