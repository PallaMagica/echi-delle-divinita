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
            Activate(residents);
            petitions.Evaluate();
            petitions.Evaluate();
            Require(petitions.PendingCount == 1 && messenger.UnreadCount == 1, "Only notify once");
            Require(!petitions.Decide(Petition.Woodcutters, PetitionOutcome.Woodshed), "No free upgrade");
            Require(residents.Morale.Trust == 50 && residents.Morale.Unrest == 0, "No effect for a pending or failed request");
            ledger.DepositStone(6);
            Require(!petitions.Decide(Petition.Woodcutters, PetitionOutcome.Sickles), "Wrong decision rejected");
            Require(petitions.Decide(Petition.Woodcutters, PetitionOutcome.Woodshed) &&
                !petitions.Decide(Petition.Woodcutters, PetitionOutcome.Woodshed) &&
                ledger.StoredStone == 3 && ledger.WoodCapacity == 12, "Single payment and expansion");
            Require(residents.Morale.Trust == 58, "A decision changes trust only once");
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
            // Both petitions were granted. Even at the faster arrival rate,
            // supplies must already be below five when the timer completes.
            ledger.DepositFood(14);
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
            CheckMorale(village, ledger, residents, messenger);
            Debug.Log("PETITION_RULES_PASS");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void Activate(VillagePopulation residents) =>
        typeof(VillageMorale).GetMethod("Activate", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(residents.Morale, null);

    private static void CheckMorale(PrototypeBootstrap village, ResourceLedger ledger,
        VillagePopulation residents, VillageMessenger messenger)
    {
        ledger.DepositFood(60);
        residents.Initialize(10, 11);
        Activate(residents);
        var requests = village.gameObject.AddComponent<VillagePetitions>();
        requests.Initialize(village);
        ledger.TryDeposit(ledger.FreeWoodSpace);
        requests.Evaluate();
        Require(requests.Decide(Petition.Farmers, PetitionOutcome.Declined) &&
            residents.Morale.Trust == 42 && residents.Morale.Unrest == 12, "Cost of declining");
        Require(requests.Decide(Petition.Woodcutters, PetitionOutcome.Declined) &&
            residents.Morale.ArrivalRate == .75, "Lost confidence slows arrival progress");
        residents.AdvanceSimulation(5);
        Require(Math.Abs(residents.ArrivalProgressSeconds - 3.75) < .001, "Slow arrival clock");
        residents.SetArrivalsAllowed(false);
        ledger.ConsumeFood(ledger.StoredFood);
        var messages = messenger.UnreadCount;
        residents.AdvanceSimulation(120);
        Require(residents.Morale.Unrest == 100 && residents.Morale.Wellbeing == 50 &&
            residents.Morale.Trust < 20 && messenger.UnreadCount == messages,
            "A continuing crisis has capped unrest and no repeated warning");
        for (var i = 0; i < 10; i++)
        {
            ledger.DepositFood(60);
            residents.AdvanceSimulation(50);
        }
        Require(residents.Morale.Trust == 50 && residents.Morale.Unrest == 0 &&
            residents.Morale.Wellbeing == 100 && residents.Morale.ArrivalRate == 1 &&
            residents.Current == 10, "Meals restore stability without overriding suspended arrivals");
        residents.Initialize(10, 11);
        Activate(residents);
        requests = village.gameObject.AddComponent<VillagePetitions>();
        requests.Initialize(village);
        requests.Evaluate();
        Require(requests.Decide(Petition.Woodcutters, PetitionOutcome.Woodshed) &&
            requests.Decide(Petition.Farmers, PetitionOutcome.Bins), "Two positive decisions");
        residents.AdvanceSimulation(50);
        Require(residents.Current == 11, "High confidence and good conditions welcome a resident in 50 seconds");
        residents.Initialize(10, 5);
        Activate(residents);
        residents.AdvanceSimulation(10);
        Require(residents.Morale.Shelter == 25 && residents.Morale.Unrest == 5, "Lack of shelter has a proportional effect");
    }

    private static void Set(object target, string field, object value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
