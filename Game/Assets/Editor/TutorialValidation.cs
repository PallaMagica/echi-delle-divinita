using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

/// <summary>Checks tutorial progress using real deliveries and construction without starting a scene.</summary>
public static class TutorialValidation
{
    private const string Request = "Temp/validate-tutorial";

    [InitializeOnLoadMethod]
    private static void Install() { EditorApplication.update += CheckRequest; }

    private static void CheckRequest()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Check(); File.WriteAllText("Temp/tutorial-validation-result.txt", "PASS"); }
        catch (Exception exception)
        {
            File.WriteAllText("Temp/tutorial-validation-result.txt", exception.ToString());
            Debug.LogException(exception);
        }
    }

    [MenuItem("Echi/Check Tutorial Rules")]
    public static void Check()
    {
        CheckAcceptedFood();
        CheckProgressAndCatchup();
        CheckSkip(false);
        CheckSkip(true);
        Debug.Log("Tutorial rules: accepted deliveries, retained progress, catch-up and non-destructive skip passed.");
    }

    private static void CheckAcceptedFood()
    {
        var root = new GameObject("Tutorial food validation");
        root.SetActive(false);
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            var notifications = 0;
            ledger.ResourcesDelivered += () => notifications++;
            Require(ledger.TotalFoodDeposited == 0, "initial food is not a delivery");
            Require(ledger.DepositFood(100) == 25 && ledger.TotalFoodDeposited == 25 && notifications == 1,
                "only accepted food advances progress");
            Require(ledger.DepositFood(1) == 0 && ledger.DepositFood(-1) == 0 && notifications == 1,
                "full and invalid deliveries do not notify");
            Require(ledger.DepositFood(1, "agriculture") == 0 && ledger.TotalGrainDeposited == 0,
                "rejected grain and ordinary food do not count as a harvest");
            Require(ledger.ConsumeFood(40) && ledger.TotalFoodDeposited == 25,
                "consumption preserves delivered food total");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void CheckProgressAndCatchup()
    {
        using (var fixture = new Fixture())
        {
            fixture.Tutorial.Initialize(fixture.Village);
            var beforeFounding = fixture.Tutorial.Stage;
            fixture.Found();
            fixture.Tutorial.EvaluateProgress();
            Require(!Equals(beforeFounding, fixture.Tutorial.Stage), "founding advances the guide");
            var beforeFood = fixture.Tutorial.Stage;
            fixture.Tutorial.EvaluateProgress();
            Require(Equals(beforeFood, fixture.Tutorial.Stage), "starting food cannot satisfy gathering");
            fixture.Ledger.DepositFood(1);
            fixture.Tutorial.EvaluateProgress();
            Require(!Equals(beforeFood, fixture.Tutorial.Stage), "an accepted food delivery advances gathering");
            var afterFood = fixture.Tutorial.Stage;
            fixture.Ledger.ConsumeFood(fixture.Ledger.StoredFood);
            fixture.Tutorial.EvaluateProgress();
            Require(Equals(afterFood, fixture.Tutorial.Stage), "food consumption cannot regress a completed objective");
            fixture.Ledger.DepositFood(15);
            fixture.CompleteVillageGoals();
            fixture.Tutorial.EvaluateProgress();
            Require(fixture.Tutorial.Stage == TutorialStage.Masonry, "tools lead to masonry");
            fixture.CompleteLaterGoals();
            fixture.Tutorial.EvaluateProgress();
            Require(fixture.Tutorial.Stage == TutorialStage.Harvest, "agriculture alone does not deliver grain");
            fixture.Ledger.DepositFood(1, "agriculture");
            fixture.Tutorial.EvaluateProgress();
            Require(fixture.Tutorial.IsCompleted && !fixture.Tutorial.WasSkipped,
                "real construction and cumulative deliveries complete the guide");
            var house = fixture.House;
            var food = fixture.Ledger.StoredFood;
            var residents = fixture.Population.Current;
            fixture.Tutorial.EvaluateProgress();
            Require(fixture.House == house && fixture.Ledger.StoredFood == food && fixture.Population.Current == residents,
                "completion does not reconstruct or reward the village");
        }

        using (var fixture = new Fixture())
        {
            fixture.Found();
            fixture.Ledger.DepositFood(1);
            fixture.CompleteVillageGoals();
            fixture.CompleteLaterGoals();
            fixture.Ledger.DepositFood(1, "agriculture");
            fixture.Ledger.ConsumeFood(fixture.Ledger.StoredFood);
            fixture.Tutorial.Initialize(fixture.Village);
            fixture.Tutorial.EvaluateProgress();
            Require(fixture.Tutorial.IsCompleted && !fixture.Tutorial.WasSkipped,
                "goals achieved before guide initialization are recognized retroactively");
        }
    }

    private static void CheckSkip(bool founded)
    {
        using (var fixture = new Fixture())
        {
            if (founded)
            {
                fixture.Found();
                fixture.Ledger.DepositFood(1);
                fixture.CompleteHouse();
                fixture.Jobs.TrySetAssignments(1, 1, 1, 0);
            }
            fixture.Tutorial.Initialize(fixture.Village);
            var food = fixture.Ledger.StoredFood;
            var wood = fixture.Ledger.StoredWood;
            var stone = fixture.Ledger.StoredStone;
            var residents = fixture.Population.Current;
            var capacity = fixture.Population.Capacity;
            var completedHouses = fixture.Village.CompletedHouseCount;
            var workers = fixture.Root.GetComponents<WorkerController>();
            fixture.Tutorial.Skip();
            fixture.Tutorial.EvaluateProgress();
            Require(fixture.Tutorial.WasSkipped && !fixture.Tutorial.IsGuidanceVisible,
                "skip removes guidance before and after founding");
            Require(fixture.Village.VillageStarted == founded && fixture.Ledger.StoredFood == food &&
                fixture.Ledger.StoredWood == wood && fixture.Ledger.StoredStone == stone &&
                fixture.Population.Current == residents && fixture.Population.Capacity == capacity &&
                fixture.Village.CompletedHouseCount == completedHouses,
                "skip preserves village, resources, residents, capacity and buildings");
            Require(!founded || (fixture.Jobs.Lumberjacks == 1 && fixture.Jobs.Builders == 1 &&
                fixture.Jobs.Gatherers == 1 && fixture.Jobs.StoneGatherers == 0), "skip preserves assignments");
            Require(fixture.Root.GetComponents<WorkerController>().Length == workers.Length,
                "skip cannot create workers");
            Require(!fixture.Tutorial.BlocksWorldInput(Vector2.zero), "skipped guide cannot block world input");
        }
    }

    private sealed class Fixture : IDisposable
    {
        public readonly GameObject Root;
        public readonly PrototypeBootstrap Village;
        public readonly VillageTutorial Tutorial;
        public readonly ResourceLedger Ledger;
        public readonly VillagePopulation Population;
        public readonly VillageJobCoordinator Jobs;
        public readonly VillageResearch Research;
        public ConstructionSite House { get; private set; }

        public Fixture()
        {
            Root = new GameObject("Tutorial validation fixture");
            // Never activate: PrototypeBootstrap.Awake would start a real village in the user's scene.
            Root.SetActive(false);
            Village = Root.AddComponent<PrototypeBootstrap>();
            Tutorial = Root.AddComponent<VillageTutorial>();
            Ledger = Root.AddComponent<ResourceLedger>();
            Population = Root.AddComponent<VillagePopulation>();
            Population.Initialize(3, 0);
            Population.SetFoodSupply(Ledger);
            Jobs = Root.AddComponent<VillageJobCoordinator>();
            for (var i = 0; i < 3; i++) Jobs.RegisterWorker(Root.AddComponent<WorkerController>());
            Research = Root.AddComponent<VillageResearch>();
            Research.Initialize(Ledger, 8, 6);
            SetField(Village, "ledger", Ledger);
            SetField(Village, "population", Population);
            SetField(Village, "coordinator", Jobs);
            SetField(Village, "<Research>k__BackingField", Research);
        }

        public void Found() { SetField(Village, "villageStarted", true); }

        public void CompleteHouse()
        {
            Require(Ledger.TryDeposit(4), "house wood delivery");
            House = Root.AddComponent<ConstructionSite>();
            House.Initialize(Ledger, null, Population);
            House.Completed += Population.AddHouse;
            GetField<List<ConstructionSite>>(Village, "houses").Add(House);
            Require(House.TryClaimBuilder(77) && House.TryStart(77) && House.AdvanceBuild(77, 4f),
                "real house construction succeeds");
            Require(House.IsComplete && Population.Current == 3, "completed houses shelter founders before arrivals");
        }

        public void CompleteVillageGoals()
        {
            Jobs.TrySetAssignments(1, 1, 1, 0);
            for (var i = 0; i < 3; i++) CompleteHouse();
            Tutorial.Initialize(Village);
            Tutorial.EvaluateProgress();
            Require(Tutorial.Stage == TutorialStage.NewResident && Population.Capacity == 3,
                "founder shelter does not complete the new resident goal");
            CompleteHouse();
            Population.AdvanceSimulation(VillagePopulation.ArrivalIntervalSeconds);
            Require(Population.Current == 4, "fourth house enables timed fourth resident");
            Require(Ledger.TotalDeposited == 16 && Ledger.StoredWood == 0,
                "research uses cumulative wood after construction spending");
            Ledger.DepositStone(6, StoneSourceKind.Pebbles);
            // An inactive fixture has no event subscriptions, so evaluate through its public initializer.
            Research.Initialize(Ledger, 8, 6);
            Require(Research.PrimitiveToolsUnlocked, "primitive tools complete from actual deliveries");
        }

        public void CompleteLaterGoals()
        {
            var dev = Root.AddComponent<VillageDevelopment>();
            dev.Initialize(Village, null);
            SetField(Village, "<Development>k__BackingField", dev);
            Ledger.DepositStone(12, StoneSourceKind.Rock);
            Research.Initialize(Ledger, 8, 6);
            Require(Research.StoneHousesUnlocked, "mined stone unlocks masonry");
            Require(House.StartUpgrade(6, 4) && House.TryClaimBuilder(77) && House.AdvanceBuild(77, 4f),
                "completed upgrade provides a stone house");
            SetField(dev, "<Era>k__BackingField", 2);
            var hall = Root.AddComponent<ConstructionSite>();
            hall.Initialize(Ledger, null, Population);
            hall.ConfigureBuilding(VillageBuilding.ResearchHall, 6, 4);
            Ledger.TryDeposit(6);
            Require(hall.TryClaimBuilder(77) && hall.TryStart(77) && hall.AdvanceBuild(77, 4f), "completed hall");
            SetField(dev, "<ResearchHall>k__BackingField", hall);
            SetField(dev, "<AgricultureUnlocked>k__BackingField", true);
        }

        public void Dispose() { UnityEngine.Object.DestroyImmediate(Root); }
    }

    private static T GetField<T>(object target, string name) =>
        (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);

    private static void SetField(object target, string name, object value) =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Tutorial validation failed: " + message);
    }
}
