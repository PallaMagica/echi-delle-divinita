using System;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CityHealthPlayValidation
{
    private static double started;
    private static int attempts, original, step;
    private static string health, hygiene;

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
        if (!ok) throw new Exception("City health " + step + " · " + message);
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
            var depot = v.Resources;
            var production = v.Development.Production;
            if (step == 6)
            {
                Require(v.Jobs.Staffed(Trade.Doctor) && v.Jobs.Caretakers == 2, "staff restored");
                Require(SnapshotTimes.Match(health, v.Health.ExportJson()) &&
                    SnapshotTimes.Match(hygiene, v.Hygiene.ExportJson()), "district and visit restored");
                Require(economy.Families.VisitFee == 100, "held payment");
                step++;
            }
            if (step != 5) Time.timeScale = 15;
            v.Population.SetArrivalsAllowed(false);
            if (depot.StoredFood < 10) depot.DepositFood(10);
            if (step == 0)
            {
                Require(!v.Development.Build(VillageBuilding.Well), "early well");
                typeof(VillageDevelopment).GetProperty("Era").SetValue(v.Development, 3);
                v.Jobs.TrySetAssignments(0, 1, 0, 0);
                step++;
            }
            if (step == 1)
            {
                depot.TryDeposit(depot.FreeWoodSpace);
                depot.DepositStone(10);
                foreach (var kind in new[] { VillageBuilding.Well, VillageBuilding.Latrine, VillageBuilding.Fountain,
                    VillageBuilding.Infirmary, VillageBuilding.Apothecary, VillageBuilding.Market })
                {
                    var site = System.Linq.Enumerable.FirstOrDefault(v.Jobs.Constructions, b => b.Kind == kind);
                    if (site == null)
                    {
                        if (kind >= VillageBuilding.Well)
                        {
                            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                            object[] args = { kind, (Vector3)v.VillageCenter, null, null };
                            Require((bool)typeof(PrototypeBootstrap).GetMethod("PlanBuilding", flags).Invoke(v, args), "plan " + kind);
                            var entrance = (Vector3)typeof(PrototypeBootstrap).GetMethod("Entrance", flags)
                                .Invoke(v, new[] { args[2], args[3] });
                            Require(!string.IsNullOrEmpty(v.Hygiene.Preview(kind, entrance)), "preview " + kind);
                            Require((bool)typeof(VillageDevelopment).GetMethod("BuildNear", flags)
                                .Invoke(v.Development, new[] { args[0], args[1], args[3] }), "authorize " + kind);
                        }
                        else Require(v.Development.Build(kind), "build " + kind);
                        return;
                    }
                    if (!site.IsComplete) return;
                }
                v.Jobs.TrySetAssignments(0, 0, 0, 0);
                Require(production.Assign(Trade.Apothecary, true) && production.Assign(Trade.CraftPorter, true), "pharmacy");
                economy.Crafts.Work(VillageBuilding.HerbGarden, 12, depot);
                Require(economy.Crafts.PickUp(VillageBuilding.HerbGarden), "herbs");
                economy.Crafts.Deliver();
                step++;
            }
            else if (step == 2 && v.Health.Doses == 1)
            {
                Require(economy.Crafts.Count(Good.Herbs) == 0 && !v.Dispensary.Carrying, "remedy delivered");
                Require(production.Assign(Trade.Apothecary, false) && production.Assign(Trade.CraftPorter, false), "release");
                Require(production.Assign(Trade.Doctor, true) && production.Assign(Trade.Caretaker, true) &&
                    production.Assign(Trade.Caretaker, true), "health staff");
                Require(economy.Activate(), "payroll");
                foreach (var worker in v.Residents) economy.Families.Pay(worker.Routine.EconomyId, 100, v.TradeOffer.Treasury);
                // Jump to the guaranteed snow period and activate private visits after the grace period.
                typeof(VillageLife).GetProperty("Elapsed").SetValue(v.Life, 3960d);
                var state = typeof(VillageHealth).GetField("state", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).GetValue(v.Health);
                state.GetType().GetField("winter").SetValue(state, 3870d);
                var policy = state.GetType().GetField("policy");
                policy.SetValue(state, Enum.Parse(policy.FieldType, "Private"));
                step++;
            }
            else if (step == 3)
            {
                if (v.Life.Elapsed < 3970) return;
                string services = v.Hygiene.Describe(v.Residents[0].Routine.EconomyId);
                Require(services.Contains("passi") && services.Contains("Latrine") &&
                    (services.Contains("Pozzo") || services.Contains("Fontana")), services);
                step++;
            }
            else if (step == 4)
            {
                Require(v.Life.Elapsed < 4200, "no visit · " + v.Health.ExportJson());
                if (economy.Families.VisitFee == 0) return;
                Time.timeScale = 0;
                step++;
            }
            else if (step == 5)
            {
                health = v.Health.ExportJson();
                hygiene = v.Hygiene.ExportJson();
                original = v.GetInstanceID();
                var save = v.GetComponent<VillageSave>();
                Require(save.SaveVillage() && save.LoadVillage(), "reload");
                step++;
            }
            else if (step == 7)
            {
                Require(v.Life.Elapsed < 4230, "visit not completed");
                if (v.TradeOffer.Treasury.BalanceCents == 0) return;
                Require(v.Health.Doses == 0 && v.TradeOffer.Treasury.BalanceCents == 100 &&
                    economy.Families.TotalCents == 200, "one dose, one payment");
                Debug.Log("CITY_HEALTH_PASS district, pharmacy, delivery, winter, doctor, payment and reload");
                EditorApplication.Exit(0);
            }
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
