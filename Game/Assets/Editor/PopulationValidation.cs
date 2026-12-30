using System;
using System.IO;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

/// <summary>Deterministic checks of housing, food flow, shortage recovery and arrivals.</summary>
public static class PopulationValidation
{
    private const string Request = "Temp/validate-population";
    [InitializeOnLoadMethod]
    private static void Install() { EditorApplication.update += CheckRequest; }
    private static void CheckRequest()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try
        {
            Check();
            HouseArtValidation.Check();
            File.WriteAllText("Temp/population-validation-result.txt", "PASS");
        }
        catch (Exception exception)
        {
            File.WriteAllText("Temp/population-validation-result.txt", exception.ToString());
            Debug.LogException(exception);
        }
    }

    [MenuItem("Echi/Check Population Rules")]
    public static void Check()
    {
        CheckRosterChanges();
        CheckFounderHousing();
        CheckDistributedConsumption();
        CheckShortageRecovery();
        CheckLowStockArrival();
        CheckCapacityIsNotPopulationLimit();
        CheckStatistics();
        CheckNutrition();
        CheckFoodBalance();
        CheckFoodPolicies();
        CheckStorage();
        CheckFoodLimits();
        CheckSimulationSpeeds();
        Debug.Log("Population PASS: founder shelters, distributed rations, bounded hunger, paused arrivals, recovery, rolling statistics and growth beyond 21.");
    }

    private static void CheckRosterChanges()
    {
        var root = new GameObject("Roster validation");
        root.SetActive(false);
        try
        {
            var jobs = root.AddComponent<VillageJobCoordinator>();
            var roster = jobs.Workers;
            var crew = new WorkerController[6];
            for (int i = 0; i < crew.Length; i++)
            {
                crew[i] = root.AddComponent<WorkerController>();
                jobs.RegisterWorker(crew[i]);
            }
            jobs.RegisterWorker(crew[0]);
            Require(roster.Count == 6, "duplicate registration");
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance;
            var assignment = typeof(VillageJobCoordinator).GetMethod("SetTrade", hidden);
            bool Set(Trade trade, bool on) => (bool)assignment.Invoke(jobs, new object[] { trade, on });
            Require(Set(Trade.Miller, true) && Set(Trade.Baker, true), "specialist assignments");
            Require(jobs.TrySetAssignments(1, 1, 1, 1) && jobs.IsLumberjack(crew[2]) &&
                jobs.IsBuilder(crew[3]) && jobs.IsGatherer(crew[4]) && jobs.IsStoneGatherer(crew[5]) &&
                jobs.TradeOf(crew[0]) == Trade.Miller && jobs.TradeOf(crew[1]) == Trade.Baker, "grow crews");
            Require(jobs.TrySetAssignments(1, 0, 0, 0) && Set(Trade.Miller, false) &&
                jobs.TradeOf(crew[0]) == Trade.None && jobs.TradeOf(crew[1]) == Trade.Baker &&
                roster[1] == crew[1], "release and shift specialists");
            typeof(VillageJobCoordinator).GetMethod("RestoreWorkforce", hidden)
                .Invoke(jobs, new object[] { new[] { crew[5], crew[4], crew[3] } });
            Require(jobs.IsLumberjack(crew[5]) && jobs.TradeOf(crew[4]) == Trade.Baker &&
                !jobs.IsLumberjack(crew[2]) && jobs.TradeOf(crew[1]) == Trade.None, "restore workforce");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void CheckFounderHousing()
    {
        using (var fixture = new Fixture(3, 0))
        {
            Require(fixture.Population.Current == 3 && fixture.Population.UnhousedResidents == 3,
                "founders exist before their houses");
            for (var houses = 0; houses <= 3; houses++)
            {
                if (houses > 0) fixture.Population.AddHouse();
                fixture.WithSupply(120);
                Require(fixture.Population.Current == 3 && fixture.Population.Capacity == houses &&
                    fixture.Population.UnhousedResidents == 3 - houses && fixture.Arrivals == 0,
                    "the first three houses only shelter founders");
            }
            fixture.Population.AddHouse();
            fixture.WithSupply(59);
            Require(fixture.Population.Current == 3, "the fourth house still waits for an arrival");
            fixture.WithSupply(1);
            Require(fixture.Population.Current == 4 && fixture.Arrivals == 1, "the fourth house allows a timed arrival");
            fixture.WithSupply(120);
            Require(fixture.Arrivals == 1, "occupied beds cannot receive extra residents");
            fixture.Population.Initialize(3, 0);
            fixture.Population.DebugAddResident();
            Require(fixture.Population.Current == 4 && fixture.Population.Capacity == 1 &&
                fixture.Population.UnhousedResidents == 3 && fixture.Arrivals == 2,
                "debug residents preserve the founder shelter deficit");
        }
    }

    private static void CheckDistributedConsumption()
    {
        using (var fixture = new Fixture(3, 3))
        {
            fixture.Population.AdvanceSimulation(19);
            Require(fixture.Ledger.StoredFood == 15, "fractional demand does not consume a full ration early");
            fixture.Population.AdvanceSimulation(1);
            Require(fixture.Ledger.StoredFood == 14, "three residents consume their first shared ration after twenty seconds");
            fixture.Population.AdvanceSimulation(40);
            Require(fixture.Ledger.StoredFood == 12 && !fixture.Population.Hungry,
                "distributed consumption preserves three rations per minute");
            fixture.Population.AdvanceSimulation(0);
            Require(fixture.Ledger.StoredFood == 12, "paused simulation consumes nothing");
        }
        using (var fixture = new Fixture(3, 3))
        {
            fixture.Population.AdvanceSimulation(10);
            fixture.Population.DebugAddResident();
            fixture.Population.AdvanceSimulation(7.5f);
            Require(fixture.Ledger.StoredFood == 14, "population changes retain fractional demand");
        }
    }

    private static void CheckShortageRecovery()
    {
        using (var fixture = new Fixture(3, 4))
        {
            fixture.Population.AdvanceSimulation(10);
            fixture.Ledger.ConsumeFood(fixture.Ledger.StoredFood);
            fixture.Population.AdvanceSimulation(5);
            Require(!fixture.Population.Hungry && fixture.Population.FoodState == FoodSupplyState.LowStocks,
                "an empty depot alone is not a missed meal");
            fixture.Population.AdvanceSimulation(5);
            Require(fixture.Population.Hungry && fixture.Population.PendingRations == 1,
                "only an unpaid due ration creates hunger");
            var progress = fixture.Population.ArrivalProgressSeconds;
            fixture.Population.AdvanceSimulation(240);
            Require(fixture.Population.PendingRations == 3 && fixture.Population.Current == 3 &&
                Mathf.Approximately(progress, fixture.Population.ArrivalProgressSeconds),
                "prolonged hunger preserves arrival progress and caps pending rations at population");
            fixture.Ledger.DepositFood(5);
            fixture.Population.AdvanceSimulation(.01f);
            Require(!fixture.Population.Hungry && fixture.Population.PendingRations == 0 &&
                fixture.Ledger.StoredFood == 2 && !fixture.Population.CanWelcomeResident,
                "new food pays pending rations before the recovery interval");
            fixture.Population.AdvanceSimulation(fixture.Population.RecoverySecondsRemaining);
            Require(Mathf.Abs(fixture.Population.ArrivalProgressSeconds - progress) < .002f && fixture.Arrivals == 0,
                "recovery time is not counted as arrival time");
            fixture.WithSupply(VillagePopulation.ArrivalIntervalSeconds - fixture.Population.ArrivalProgressSeconds + .01f);
            Require(fixture.Arrivals == 1 && fixture.Population.Current == 4,
                "arrivals resume from retained progress after stable recovery");
        }
        using (var fixture = new Fixture(3, 3))
        {
            fixture.Ledger.ConsumeFood(15);
            fixture.Population.AdvanceSimulation(20);
            fixture.Ledger.DepositFood(2);
            fixture.Population.AdvanceSimulation(20);
            Require(fixture.Population.PendingRations == 0 && fixture.Ledger.StoredFood == 0,
                "catch-up rations are paid before new demand in the same advance");
        }
    }

    private static void CheckLowStockArrival()
    {
        using (var fixture = new Fixture(3, 4))
        {
            fixture.Ledger.ConsumeFood(14);
            for (var second = 0; second < 60; second++)
            {
                if (fixture.Ledger.StoredFood == 0) fixture.Ledger.DepositFood(1);
                fixture.Population.AdvanceSimulation(1);
                Require(!fixture.Population.Hungry, "regular small deliveries cover every ration");
            }
            Require(fixture.Population.Current == 3 && fixture.Population.ArrivalProgressSeconds == 60,
                "low stocks do not stop the interval, but a completed arrival needs an available ration");
            fixture.Ledger.DepositFood(1);
            fixture.Population.AdvanceSimulation(.01f);
            Require(fixture.Population.Current == 4, "the ready arrival proceeds when one ration becomes available");
        }
    }

    private static void CheckCapacityIsNotPopulationLimit()
    {
        using (var fixture = new Fixture(21, 22))
        {
            fixture.Fill();
            fixture.Population.AdvanceSimulation(60);
            Require(fixture.Population.Current == 22 && fixture.Ledger.StoredFood == 19 && !fixture.Population.Hungry,
                "a paid minute permits the twenty-second resident despite fewer stored units than residents");
        }
        foreach (var initial in new[] { 21, 60 })
        using (var fixture = new Fixture(initial, initial + 3))
        {
            fixture.WithSupply(180, .25f);
            Require(fixture.Population.Current == initial + 3 && !fixture.Population.Hungry,
                "sustained food flow allows growth beyond both twenty-one and the forty-unit depot capacity");
        }
    }

    private static void CheckStatistics()
    {
        using (var fixture = new Fixture(0, 0))
        {
            Require(fixture.Population.DeliveredFoodPerMinute == 0, "initial food is not recorded as production");
            fixture.Ledger.DepositFood(10);
            fixture.Population.AdvanceSimulation(30);
            Require(Mathf.Abs(fixture.Population.DeliveredFoodPerMinute - 20f) < .001f,
                "accepted food deliveries use the observed simulation duration");
            fixture.Population.AdvanceSimulation(121);
            Require(fixture.Population.DeliveredFoodPerMinute == 0 && fixture.Population.StatisticsDurationSeconds == 120,
                "old deliveries expire from bounded rolling statistics");
        }
    }

    private static void CheckSimulationSpeeds()
    {
        var previousSpeed = Time.timeScale;
        try
        {
            foreach (var speed in new[] { 1f, 2f, 3f, 15f })
            using (var fixture = new Fixture(30, 30))
            {
                Time.timeScale = speed;
                fixture.WithSupply(120, Time.timeScale / 60f);
                var eaten = 15 + fixture.Ledger.TotalFoodDeposited - fixture.Ledger.StoredFood;
                Require(eaten == 60 && !fixture.Population.Hungry,
                    "equal simulation duration has equal consumption at x1, x2, x3 and x15");
                Require(Mathf.Abs(fixture.Population.ConsumedFoodPerMinute - 30f) < 1f,
                    "the consumption indicator uses simulation minutes");
            }
        }
        finally { Time.timeScale = previousSpeed; }
    }

    private static void CheckFoodLimits()
    {
        using (var fixture = new Fixture(0, 0))
        {
            var stock = fixture.Ledger;
            foreach (var source in new[] { "agriculture", "berries", "mushrooms", "bread", "eggs" })
            {
                stock.SetFoodLimit(source, 3);
                Require(stock.DepositFood(5, source) == 3 && stock.FoodSpaceFor(source) == 0, "partial delivery " + source);
                stock.SetFoodLimit(source, 0);
                Require(stock.DepositFood(1, source) == 0, "stop deliveries " + source);
            }
            Require(stock.FoodUnits == 30 && stock.TotalFoodDeposited == 15 && stock.TotalGrainDeposited == 3,
                "lower limits preserve stored food and exclude refused deliveries");
            stock.SetFoodLimit("mushrooms", 3);
            fixture.Population.AdvanceSimulation(120);
            Require(stock.FoodSpaceFor("mushrooms") == 3, "expiry frees quota");
            stock.SetFoodLimit("bread", -1);
            Require(stock.DepositFood(100, "bread") == 13 && stock.FreeFoodSpace == 0, "unlimited still respects capacity");
            stock.AddFoodCapacity(20);
            Require(stock.FoodSpaceFor("bread") == 20 && stock.FoodSpaceFor("agriculture") == 0, "expansion preserves limits");
        }
    }

    private static void CheckStorage()
    {
        using (var fixture = new Fixture(0, 0))
        {
            var stock = fixture.Ledger;
            stock.DepositFood(2, "mushrooms");
            stock.DepositFood(1, "berries");
            stock.DepositFood(1, "bread");
            stock.DepositFood(1, "eggs");
            stock.DepositFood(3, "agriculture");
            fixture.Population.AdvanceSimulation(90);
            Require(stock.NextExpirySeconds == 30 && stock.Spoiled == 0, "expiry warning precedes losses");
            stock.DepositFood(1, "mushrooms");
            fixture.Population.AdvanceSimulation(30);
            Require(stock.Mushrooms == 1 && stock.Spoiled == 2 && stock.NextExpirySeconds == 60,
                "fresh delivery retains its own lifetime");
            typeof(ResourceLedger).GetProperty("GranaryActive").SetValue(stock, true);
            Require(stock.NextExpirySeconds == 120, "granary doubles only the remaining time");
            fixture.Population.AdvanceSimulation(119);
            Require(stock.Berries == 1, "protected food remains available");
            fixture.Population.AdvanceSimulation(1);
            Require(stock.Berries == 0 && stock.Spoiled == 3 && stock.NextExpirySeconds == 60,
                "protected food still expires");
            fixture.Population.AdvanceSimulation(1080);
            Require(stock.FoodUnits == 15 && stock.Supplies == 15 && stock.Spoiled == 9 &&
                fixture.Population.ConsumedFoodPerMinute == 0 && stock.GrainStock == 0,
                "spoiled food is distinct from meals and generic supplies survive");
        }
        using (var fixture = new Fixture(0, 0))
        {
            var stock = fixture.Ledger;
            stock.DepositFood(1, "berries");
            fixture.Population.AdvanceSimulation(90);
            stock.DepositFood(1, "berries");
            stock.ConsumeFood(1);
            fixture.Population.AdvanceSimulation(90);
            Require(stock.Berries == 1 && stock.NextExpirySeconds == 90 && stock.Spoiled == 0,
                "oldest food of each kind is served first");
        }
    }

    private static void CheckFoodPolicies()
    {
        using (var fixture = new Fixture(4, 4))
        {
            var population = fixture.Population;
            var stock = fixture.Ledger;
            population.SetFoodPolicy(FoodPolicy.Feast);
            Require(population.Policy == FoodPolicy.Ordinary, "policies wait for the second era");
            typeof(VillageMorale).GetMethod("Activate", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(population.Morale, null);
            stock.DepositFood(5, "berries");
            stock.DepositFood(1, "mushrooms");
            stock.DepositFood(1, "eggs");
            stock.DepositFood(1, "bread");
            Require(population.Variety == 0, "inventory alone gives no bonus");
            population.SetFoodPolicy(FoodPolicy.Rationing);
            Require(population.RequiredFoodPerMinute == 3 && population.FoodAutonomySeconds == 460 &&
                population.Morale.Trust == 40, "rationing changes demand, autonomy and confidence");
            population.AdvanceSimulation(60);
            Require(stock.StoredFood == 20 && population.Variety == 3 && population.Morale.Trust == 50,
                "three distinct meals offset rationing");
            population.SetFoodPolicy(FoodPolicy.Feast);
            Require(population.RequiredFoodPerMinute == 5 && population.ArrivalReserve == 3,
                "abundance increases the half-minute reserve");
            population.AdvanceSimulation(12);
            Require(population.Variety == 4 && population.RecentMenu == "bacche, funghi, uova, pane" &&
                population.Morale.Trust == 70 &&
                population.Morale.ArrivalRate == 1.2, "variety and abundance affect arrivals");
            population.SetFoodPolicy(FoodPolicy.Ordinary);
            population.AdvanceSimulation(120);
            Require(population.Variety == 1 && population.Morale.Trust == 50, "expired variety is removed");
            stock.ConsumeFood(stock.StoredFood);
            population.AdvanceSimulation(15);
            population.SetFoodPolicy(FoodPolicy.Feast);
            Require(population.Hungry && population.FoodTrust == -20, "shortage overrides meal bonuses");
        }
        using (var fixture = new Fixture(1, 1))
        {
            var population = fixture.Population;
            typeof(VillageMorale).GetMethod("Activate", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(population.Morale, null);
            population.AdvanceSimulation(30);
            population.SetFoodPolicy(FoodPolicy.Rationing);
            population.AdvanceSimulation(39);
            Require(fixture.Ledger.StoredFood == 15, "policy changes preserve partial progress");
            population.AdvanceSimulation(1);
            Require(fixture.Ledger.StoredFood == 14 && population.Variety == 0,
                "half a ration at each rate pays one meal and generic supplies give no bonus");
        }
    }

    private static void CheckFoodBalance()
    {
        using (var fixture = new Fixture(40, 40))
        {
            var population = fixture.Population;
            var stock = fixture.Ledger;
            stock.ConsumeFood(15);
            stock.DepositFood(36, "agriculture");
            population.AdvanceSimulation(60);
            Require(population.ConsumedFoodPerMinute == 18 && population.FoodBalancePerMinute == -22 &&
                population.PendingRations == 22, "balance uses full demand even when meals are missed");
            typeof(VillageMorale).GetMethod("Activate", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(population.Morale, null);
            population.SetFoodPolicy(FoodPolicy.Rationing);
            Require(population.FoodBalancePerMinute == -12, "policy changes update the projected balance");
        }
        using (var fixture = new Fixture(0, 0))
        {
            fixture.Ledger.DepositFood(3, "agriculture");
            fixture.Population.AdvanceSimulation(720);
            Require(fixture.Population.SpoiledFoodPerMinute == .75f && fixture.Population.FoodBalancePerMinute == -.75f,
                "three expired grains cost one and a half meals over two minutes");
            fixture.Population.AdvanceSimulation(120);
            Require(fixture.Population.SpoiledFoodPerMinute == 0, "expired grain leaves the rolling window");
        }
    }

    private static void CheckNutrition()
    {
        using (var fixture = new Fixture(1, 1))
        {
            var stock = fixture.Ledger;
            stock.ConsumeFood(15);
            stock.DepositFood(3, "agriculture");
            stock.DepositFood(1, "berries");
            stock.DepositFood(1, "mushrooms");
            stock.DepositFood(1, "bread");
            stock.DepositFood(1, "eggs");
            Require(stock.FoodUnits == 7 && stock.StoredFood == 5 && stock.FreeFoodSpace == 33,
                "physical capacity and full meals are independent");
            fixture.Population.AdvanceSimulation(30);
            Require(Mathf.Abs(fixture.Population.DeliveredFoodPerMinute - 11f) < .001f,
                "nutrition statistics retain half rations");
            Require(stock.ConsumeFood(4) && stock.GrainStock == 3 && stock.Supplies == 0 &&
                stock.Berries + stock.Mushrooms + stock.Bread + stock.Eggs == 0,
                "use prepared foods before grain");
            fixture.Population.AdvanceSimulation(30);
            Require(stock.GrainStock == 1 && stock.StoredFood == 0 && !fixture.Population.Hungry,
                "two grain pay exactly one meal");
            fixture.Population.AdvanceSimulation(60);
            Require(fixture.Population.Hungry && stock.GrainStock == 1, "one grain cannot pay a meal");
            stock.DepositFood(1, "agriculture");
            fixture.Population.AdvanceSimulation(1);
            Require(stock.FoodUnits == 0 && fixture.Population.PendingRations == 0,
                "a second grain completes the outstanding meal");
        }
    }

    private sealed class Fixture : IDisposable
    {
        private readonly GameObject root;
        public readonly ResourceLedger Ledger;
        public readonly VillagePopulation Population;
        public int Arrivals;
        public Fixture(int residents, int beds)
        {
            root = new GameObject("Population validation fixture");
            root.SetActive(false);
            Ledger = root.AddComponent<ResourceLedger>();
            Population = root.AddComponent<VillagePopulation>();
            Population.Initialize(residents, beds);
            Population.SetFoodSupply(Ledger);
            Population.ResidentArrived += () => Arrivals++;
        }
        public void Fill() { Ledger.DepositFood(Ledger.FreeFoodSpace); }
        public void WithSupply(float seconds, float step = 1f)
        {
            var remaining = (double)seconds;
            while (remaining > .0000001)
            {
                var delta = (float)Math.Min(step, remaining);
                Fill();
                Population.AdvanceSimulation(delta);
                remaining -= delta;
            }
        }
        public void Dispose() { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("Population validation failed: " + message); }
}
