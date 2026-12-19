using System;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class PetitionValidation
{
    [MenuItem("Echi/Check Village Petitions")]
    public static void Check()
    {
        var root = new GameObject("Petition validation");
        root.SetActive(false);
        try
        {
            var village = root.AddComponent<PrototypeBootstrap>();
            var ledger = root.AddComponent<ResourceLedger>();
            var residents = root.AddComponent<VillagePopulation>();
            residents.Initialize(10, 11);
            residents.SetFoodSupply(ledger);
            var jobs = root.AddComponent<VillageJobCoordinator>();
            jobs.RegisterWorker(root.AddComponent<WorkerController>());
            jobs.TrySetAssignments(1, 0);
            var dev = root.AddComponent<VillageDevelopment>();
            dev.Initialize(village, null);
            Set(village, "ledger", ledger);
            Set(village, "population", residents);
            Set(village, "coordinator", jobs);
            Set(village, "<Development>k__BackingField", dev);
            var messenger = root.AddComponent<VillageMessenger>();
            messenger.Initialize(village);
            var petitions = root.AddComponent<VillagePetitions>();
            petitions.Initialize(village);
            ledger.TryDeposit(ledger.FreeWoodSpace);
            petitions.Evaluate();
            Require(petitions.PendingCount == 0, "No audiences before the second era");
            Set(dev, "<Era>k__BackingField", 2);
            petitions.Evaluate();
            petitions.Evaluate();
            Require(petitions.PendingCount == 1 && messenger.UnreadCount == 1, "Only notify once");
            Require(!petitions.Decide(Petition.Woodcutters, PetitionOutcome.Woodshed), "No free upgrade");
            ledger.DepositStone(6);
            Require(!petitions.Decide(Petition.Woodcutters, PetitionOutcome.Sickles), "Wrong decision rejected");
            Require(petitions.Decide(Petition.Woodcutters, PetitionOutcome.Woodshed) &&
                !petitions.Decide(Petition.Woodcutters, PetitionOutcome.Woodshed) &&
                ledger.StoredStone == 3 && ledger.WoodCapacity == 12, "Single payment and expansion");
            ledger.ConsumeFood(ledger.StoredFood);
            residents.AdvanceSimulation(7);
            var speed = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                typeof(VillagePetitions).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(petitions, null);
            }
            finally { Time.timeScale = speed; }
            Require(petitions.Decide(Petition.Families, PetitionOutcome.Reserve), "Missed meal triggers petition");
            ledger.DepositFood(16);
            residents.AdvanceSimulation(75);
            Require(residents.Current == 10 && residents.ArrivalProgressSeconds >= 60 && !residents.CanWelcomeResident,
                "Low reserve holds the arrival without resetting the timer");
            ledger.DepositFood(5);
            residents.AdvanceSimulation(.1f);
            Require(residents.Current == 11, "Arrival resumes at the reserve threshold");
            petitions.Evaluate();
            Require(petitions.PendingCount == 0, "Foraging is not grain");
            ledger.DepositFood(1, "agriculture");
            petitions.Evaluate();
            Require(petitions.Decide(Petition.Farmers, PetitionOutcome.Bins) &&
                ledger.StoredWood == 4 && ledger.CurrentFoodCapacity == 60, "Bins cost wood and add capacity");
            petitions.Evaluate();
            Require(petitions.PendingCount == 0 && messenger.UnreadCount == 3, "Closed decisions stay closed");
            Debug.Log("PETITION_RULES_PASS");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void Set(object target, string field, object value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
