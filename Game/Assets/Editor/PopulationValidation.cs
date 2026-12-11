using System;
using System.IO;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

/// <summary>Checks that founders receive shelter before housing permits village growth.</summary>
public static class PopulationValidation
{
    private const string Request = "Temp/validate-population";
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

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
        var root = new GameObject("Population validation");
        root.SetActive(false);
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            var population = root.AddComponent<VillagePopulation>();
            population.Initialize(3, 0);
            population.SetFoodSupply(ledger);
            var arrivals = 0;
            population.ResidentArrived += () => arrivals++;
            Require(population.Current == 3 && population.Capacity == 0 && population.UnhousedResidents == 3,
                "three founders exist before any shelter is built");
            for (var houses = 0; houses <= 3; houses++)
            {
                if (houses > 0) population.AddHouse();
                // Even a full arrival interval cannot add a resident without a spare bed.
                TickAtArrivalThreshold(population);
                Require(population.Current == 3 && population.Capacity == houses &&
                    population.UnhousedResidents == 3 - houses && population.AvailableHousing == 0 && arrivals == 0,
                    "the first three houses only shelter the founders");
            }
            population.AddHouse();
            Require(population.Current == 3 && population.Capacity == 4 && population.AvailableHousing == 1 && arrivals == 0,
                "the fourth completed house provides a spare bed without an instant arrival");
            Tick(population);
            Require(population.Current == 3, "new arrivals still wait for their interval");
            TickAtArrivalThreshold(population);
            Require(population.Current == 4 && population.AvailableHousing == 0 && arrivals == 1,
                "the fourth house permits exactly one timed arrival");
            TickAtArrivalThreshold(population);
            Require(population.Current == 4 && arrivals == 1, "occupied beds cannot receive extra residents");

            population.AddHouse();
            ledger.ConsumeFood(ledger.StoredFood);
            TickAtArrivalThreshold(population);
            Require(population.Hungry && population.Current == 4 && arrivals == 1,
                "food shortage blocks arrival even with a spare bed");
            ledger.DepositFood(10);
            Tick(population);
            Require(population.Current == 4, "food recovery starts a fresh arrival wait");
            TickAtArrivalThreshold(population);
            Require(population.Current == 5 && arrivals == 2, "arrivals resume when food is available");

            population.Initialize(3, 0);
            population.DebugAddResident();
            Require(population.Current == 4 && population.Capacity == 1 && population.UnhousedResidents == 3 && arrivals == 3,
                "debug residents add a matching temporary bed without sheltering founders for free");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log("Population rules PASS: unhoused founders, first three shelters, fourth-house timed arrival, hunger and debug capacity.");
    }

    private static void TickAtArrivalThreshold(VillagePopulation population)
    {
        typeof(VillagePopulation).GetField("arrivalTimer", Hidden).SetValue(population, VillagePopulation.ArrivalIntervalSeconds);
        Tick(population);
    }

    private static void Tick(VillagePopulation population)
    {
        typeof(VillagePopulation).GetField("foodTimer", Hidden).SetValue(population, 0f);
        typeof(VillagePopulation).GetMethod("Update", Hidden).Invoke(population, null);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Population validation failed: " + message);
    }
}
