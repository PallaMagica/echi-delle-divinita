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
                Debug.Log("MILITARY_PASS recruitment, workforce, barracks, posts, two reloads and discharge");
                EditorApplication.Exit(0);
            }
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
