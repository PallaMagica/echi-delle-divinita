using System;
using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MilitaryPlayValidation
{
    private static double started;
    private static int attempts, original, step;
    private static int guard, militia;
    private static float training;

    private static bool companies;
    private static Vector3Int a, b;
    private static int[] roster;

    public static void RunCompanies()
    {
        companies = true;
        Run();
    }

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
        if (!ok) throw new Exception("Military " + step + " · " + message);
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
            if (companies) { CheckCompanies(v); return; }
            var jobs = v.Jobs;
            var production = v.Development.Production;
            var save = v.GetComponent<VillageSave>();
            var depot = v.Resources;
            v.Population.SetArrivalsAllowed(false);
            if (depot.StoredFood < 10) depot.DepositFood(10);
            Time.timeScale = 8;
            WorkerController Find(Trade role) => jobs.Workers.First(w => jobs.TradeOf(w) == role);
            if (step == 0)
            {
                Require(!v.Development.Build(VillageBuilding.Barracks) && !production.Assign(Trade.Guard, true), "era gates");
                Require(jobs.TrySetAssignments(0, 1, 0, 0), "builder");
                Require(production.Assign(Trade.Militia, true) && production.Assign(Trade.Militia, true), "mobilise");
                Require(jobs.Unassigned == 0 && !production.Assign(Trade.Militia, true) &&
                    !jobs.TrySetAssignments(0, 2, 0, 0), "no double assignments");
                militia = Find(Trade.Militia).Routine.EconomyId;
                Require(production.Assign(Trade.Militia, false) && jobs.Unassigned == 1, "release");
                original = v.GetInstanceID();
                Require(save.SaveVillage() && save.LoadVillage(), "reload first era");
                step++;
            }
            else if (step == 1)
            {
                Require(Find(Trade.Militia).Routine.EconomyId == militia && jobs.Builders == 1, "militia restored");
                typeof(VillageDevelopment).GetProperty("Era").SetValue(v.Development, 2);
                depot.TryDeposit(depot.FreeWoodSpace);
                depot.DepositStone(10);
                Require(v.Development.Build(VillageBuilding.Barracks), "authorize barracks");
                Require(!v.Development.Build(VillageBuilding.Barracks) && !production.Assign(Trade.Guard, true), "unfinished or duplicate");
                step++;
            }
            else if (step == 2)
            {
                depot.TryDeposit(depot.FreeWoodSpace);
                depot.DepositStone(10);
                if (!production.Barracks.IsComplete) return;
                Require(Resources.Load<Sprite>("Buildings/barracks") != null, "barracks artwork");
                Require(production.Assign(Trade.Guard, true), "recruit");
                guard = Find(Trade.Guard).Routine.EconomyId;
                Require(jobs.TrySetAssignments(0, 0, 0, 0) && guard != militia &&
                    Find(Trade.Militia).Routine.EconomyId == militia && Find(Trade.Guard).Routine.EconomyId == guard,
                    "preserve people when civilian crews shift");
                step++;
            }
            else if (step == 3)
            {
                var active = typeof(WorkerController).GetProperty("ActiveTrade",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if ((Trade)active.GetValue(Find(Trade.Guard)) != Trade.Guard ||
                    (Trade)active.GetValue(Find(Trade.Militia)) != Trade.Militia) return;
                original = v.GetInstanceID();
                Require(save.SaveVillage() && save.LoadVillage(), "reload barracks");
                step++;
            }
            else if (step == 4)
            {
                Require(production.Barracks.IsComplete && jobs.Unassigned == 1 &&
                    Find(Trade.Militia).Routine.EconomyId == militia && Find(Trade.Guard).Routine.EconomyId == guard,
                    "restored soldiers");
                Require(production.Assign(Trade.Militia, false) && Find(Trade.Guard).Routine.EconomyId == guard &&
                    production.Assign(Trade.Guard, false) && jobs.Unassigned == 3, "demobilise");
                Require(!production.SetTraining(Trade.Militia, true), "no drill without grounds");
                Require(jobs.TrySetAssignments(0, 1, 0, 0), "military works");
                typeof(ResourceLedger).GetProperty("CopperIngots").SetValue(depot, 1);
                typeof(ResourceLedger).GetProperty("IronIngots").SetValue(depot, 1);
                typeof(ResourceLedger).GetProperty("Charcoal").SetValue(depot, 2);
                step++;
            }
            else if (step == 5)
            {
                depot.TryDeposit(depot.FreeWoodSpace);
                depot.DepositStone(10);
                var smithy = production.Smithy;
                foreach (var kind in new[] { VillageBuilding.Forge, VillageBuilding.Armory, VillageBuilding.TrainingGround })
                {
                    var site = jobs.Constructions.FirstOrDefault(b => b.Kind == kind);
                    if (site == null)
                    {
                        if (kind == VillageBuilding.Armory)
                            Require(!smithy.Commission(ForgedTool.Spear, ToolMetal.Copper), "no armory");
                        Require(v.Development.Build(kind) && !v.Development.Build(kind), "unique " + kind);
                        return;
                    }
                    if (!site.IsComplete) return;
                }
                Require(jobs.TrySetAssignments(0, 0, 0, 0) && production.Assign(Trade.Smith, true) &&
                    production.Assign(Trade.Militia, true), "smith and trainee");
                Require(smithy.Commission(ForgedTool.Spear, ToolMetal.Copper) &&
                    !depot.TryConsumeCopper(1, true) && !smithy.Commission(ForgedTool.Axes, ToolMetal.Iron),
                    "shared forge and reserved ingot");
                step++;
            }
            else if (step == 6)
            {
                if (Find(Trade.Militia).Spear != ToolMetal.Copper) return;
                Require(depot.Charcoal == 1 && depot.CopperIngots == 0 &&
                    production.Smithy.Commission(ForgedTool.Cuirass, ToolMetal.Iron) &&
                    production.SetTraining(Trade.Militia, true), "spear delivered, drill ordered");
                step++;
            }
            else if (step == 7)
            {
                var soldier = Find(Trade.Militia);
                if (soldier.Cuirass != ToolMetal.Iron || soldier.TrainingLevel < 1) return;
                Require(depot.Charcoal == 0 && depot.IronIngots == 0 && !production.Smithy.HasMetalTools, "metal consumed, civilian tools unchanged");
                training = soldier.DrillSeconds;
                original = v.GetInstanceID();
                Require(save.SaveVillage() && save.LoadVillage(), "reload equipment");
                step++;
            }
            else if (step == 8)
            {
                var soldier = Find(Trade.Militia);
                Require(soldier.Spear == ToolMetal.Copper && soldier.Cuirass == ToolMetal.Iron &&
                    soldier.DrillSeconds >= training - .01f && jobs.Staffed(Trade.Smith) &&
                    production.TrainingEnabled(Trade.Militia), "saved equipment and training");
                Require(production.SetTraining(Trade.Militia, false) && production.Assign(Trade.Militia, false) &&
                    soldier.Spear == ToolMetal.None && soldier.Cuirass == ToolMetal.None && soldier.TrainingLevel >= 1,
                    "equipment returned, experience retained");
                Require(production.Assign(Trade.Guard, true) && production.SetTraining(Trade.Guard, true), "reissue");
                step++;
            }
            else if (step == 9)
            {
                var soldier = Find(Trade.Guard);
                if (soldier.TrainingLevel < 2 || soldier.Drilling) return;
                Require(soldier.Spear == ToolMetal.Copper && soldier.Cuirass == ToolMetal.Iron, "reissued equipment");
                Debug.Log("MILITARY_PASS barracks, armory, forge, training, discharge, reissue and three reloads");
                EditorApplication.Exit(0);
            }
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    private static void CheckCompanies(PrototypeBootstrap village)
    {
        var jobs = village.Jobs;
        var production = village.Development.Production;
        var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
        var origin = map.WorldToCell(village.VillageCenter);
        village.Population.SetArrivalsAllowed(false);
        if (village.Resources.StoredFood < 10) village.Resources.DepositFood(10);
        if (step == 0)
        {
            foreach (Formation shape in Enum.GetValues(typeof(Formation)))
            for (int turns = 0; turns < 4; turns++)
                Require(Enumerable.Range(0, 8).Select(i => MilitaryCompany.Offset(shape, i, turns)).Distinct().Count() == 8,
                    "distinct positions for " + shape);
            Require(jobs.TrySetAssignments(0, 0, 0, 0), "release workers");
            for (int i = 0; i < 7; i++) Require(village.DebugSpawnResident(village.VillageCenter), "spawn");
            for (int i = 0; i < 3; i++) Require(production.Assign(Trade.Militia, true), "recruit");
            var first = jobs.Companies.Single();
            var free = (from x in Enumerable.Range(-9, 19) from y in Enumerable.Range(-9, 19)
                        let cell = origin + new Vector3Int(x, y)
                        where first.CanStand(cell, Formation.Wedge, 1) select cell).ToList();
            Require(free.Count > 1, "formation space");
            a = free.First();
            b = free.Last();
            Require(first.Deploy(Formation.Wedge, a, b, 1), "deploy patrol");
            Require(!first.Deploy(Formation.Line, origin + Vector3Int.right * 200) &&
                !first.Deploy(Formation.Column, a, a) && first.Order == CompanyOrder.Patrol &&
                first.Destination == a, "reject invalid orders atomically");
            for (int i = 0; i < 7; i++) Require(production.Assign(Trade.Militia, true), "reserves");
            Require(first.Count == 3 && jobs.Companies.Count == 2 && jobs.Companies[1].Count == 7,
                "new recruits stay in the village");
            roster = Enumerable.Range(0, 3).Select(i => first.Member(i).Routine.EconomyId).ToArray();
            step++;
        }
        var company = jobs.Companies[0];
        Time.timeScale = 5;
        if (step == 1 && company.Destination == b)
        {
            for (int i = 0; i < 3; i++)
                Require(map.WorldToCell(company.Member(i).transform.position) == a + MilitaryCompany.Offset(Formation.Wedge, i, 1),
                    "all reached first waypoint");
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            Require(save.SaveVillage() && save.LoadVillage(), "reload patrol");
            step++;
        }
        else if (step == 2)
        {
            Require(jobs.Companies.Count == 2 && company.Count == 3 && company.Destination == b &&
                company.Shape == Formation.Wedge && company.Turns == 1 && company.Order == CompanyOrder.Patrol &&
                roster.SequenceEqual(Enumerable.Range(0, 3).Select(i => company.Member(i).Routine.EconomyId)),
                "patrol membership and direction restored");
            step++;
        }
        else if (step == 3 && company.Destination == a)
        {
            Require(company.Deploy(Formation.Wedge, a, turns: 1), "hold order");
            step++;
        }
        else if (step == 4 && Enumerable.Range(0, 3).All(i =>
            map.WorldToCell(company.Member(i).transform.position) == company.Target(i)))
        {
            Require(company.Order == CompanyOrder.Hold, "hold destination");
            company.Recall();
            Require(company.Order == CompanyOrder.Garrison, "recall");
            for (int i = 0; i < 10; i++) Require(production.Assign(Trade.Militia, false), "discharge");
            Require(jobs.Companies.Count == 0 && jobs.Unassigned == 10, "empty companies removed");
            Debug.Log("COMPANIES_PASS formations, reserves, patrol, reload, hold, recall and discharge");
            EditorApplication.Exit(0);
        }
    }
}
