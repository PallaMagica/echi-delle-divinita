using System;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class VillageMessengerValidation
{
    [MenuItem("Echi/Check Messenger Rules")]
    public static void Check()
    {
        var oldSpeed = Time.timeScale;
        var root = new GameObject("Messenger validation");
        try
        {
            var messenger = root.AddComponent<VillageMessenger>();
            Time.timeScale = 3f;
            messenger.Report("Test", "A real system would provide event details.", Vector2.zero, true);
            Require(messenger.PausedForMessage && Time.timeScale == 0f, "urgent report pauses");
            messenger.Report("Second", "", Vector2.one, true, VillageMessenger.Kind.Expedition);
            Require(messenger.Messages[0].EventKind == VillageMessenger.Kind.Village &&
                messenger.Messages[1].EventKind == VillageMessenger.Kind.Expedition, "event type is independent of urgency");
            messenger.ResumeAfterMessage();
            Require(Time.timeScale == 3f, "multiple reports retain previous speed");
            Require(messenger.UnreadCount == 2, "reports remain unread");
            messenger.MarkAllRead();
            Require(messenger.UnreadCount == 0 && messenger.Messages.Count == 2 && messenger.Messages[0].Read,
                "reading retains history");
            messenger.AutoPauseUrgent = false;
            messenger.Report("No pause", "", Vector2.zero, true);
            Require(Time.timeScale == 3f, "automatic pause can be disabled");
            messenger.AutoPauseUrgent = true;
            Time.timeScale = 0f;
            messenger.Report("Already paused", "", Vector2.zero, true);
            messenger.ResumeAfterMessage();
            Require(Time.timeScale == 0f, "manual pause is never resumed by messenger");
            CheckShortageTransitions();
            Debug.Log("Messenger validation passed.");
        }
        finally
        {
            Time.timeScale = oldSpeed;
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void CheckShortageTransitions()
    {
        // Keep the bootstrap inactive so its regular Awake cannot create scene objects.
        var root = new GameObject("Messenger shortage validation");
        root.SetActive(false);
        try
        {
            var village = root.AddComponent<PrototypeBootstrap>();
            var population = root.AddComponent<VillagePopulation>();
            var ledger = root.AddComponent<ResourceLedger>();
            var messenger = root.AddComponent<VillageMessenger>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(PrototypeBootstrap).GetField("population", flags).SetValue(village, population);
            typeof(PrototypeBootstrap).GetField("villageStarted", flags).SetValue(village, true);
            var life = (VillageLife)Activator.CreateInstance(typeof(VillageLife), flags, null, new object[] { village, 42 }, null);
            typeof(PrototypeBootstrap).GetProperty("Life").SetValue(village, life);
            population.SetFoodSupply(ledger);
            population.Initialize(20, 20);
            Require(ledger.ConsumeFood(ledger.StoredFood), "empty initial supply");
            messenger.Initialize(village);
            var tick = typeof(VillageMessenger).GetMethod("Update", flags);

            Time.timeScale = 2f;
            population.AdvanceSimulation(3f);
            tick.Invoke(messenger, null);
            Require(population.Hungry && messenger.Messages.Count == 1 && messenger.PausedForMessage,
                "actual unpaid ration reports and pauses");
            var alert = messenger.Messages[0];
            string reportedAt = life.Clock;
            typeof(VillageLife).GetProperty("Elapsed").SetValue(life, (double)VillageLife.DaySeconds);
            Require(alert.EventKind == VillageMessenger.Kind.FoodShortage && alert.Clock == reportedAt &&
                alert.Clock != life.Clock, "shortage retains its original village clock and type");
            tick.Invoke(messenger, null);
            Require(messenger.Messages.Count == 1, "one alert while shortage persists");
            messenger.ResumeAfterMessage();
            Require(Time.timeScale == 2f, "resume previous simulation speed");

            ledger.DepositFood(1);
            population.AdvanceSimulation(.1f);
            tick.Invoke(messenger, null);
            Require(!population.Hungry && population.RecoverySecondsRemaining > 0f,
                "ration paid but recovery still underway");
            population.AdvanceSimulation(3f);
            tick.Invoke(messenger, null);
            Require(population.Hungry && messenger.Messages.Count == 1 && Time.timeScale == 2f,
                "short fluctuation in same crisis does not alert or pause again");

            ledger.DepositFood(40);
            population.AdvanceSimulation(16f);
            tick.Invoke(messenger, null);
            Require(!population.Hungry && population.RecoverySecondsRemaining == 0f,
                "stable supply completes recovery");
            Require(ledger.ConsumeFood(ledger.StoredFood), "empty recovered supplies");
            population.AdvanceSimulation(3f);
            tick.Invoke(messenger, null);
            Require(population.Hungry && messenger.Messages.Count == 2 && messenger.PausedForMessage,
                "new crisis after recovery reports and pauses again");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Messenger validation: " + message);
    }
}
