using System;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VillageTradeValidation
{
    [MenuItem("Echi/Check City Trade")]
    public static void Check()
    {
        var root = new GameObject("City trade test");
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            var trade = Restore("{}");
            Require(!Valid(JsonUtility.FromJson("{\"woodSold\":6}", SnapshotType)), "Missing ledger after trade");
            Require(!trade.SellWood(ledger) && !trade.BuyStone(ledger), "Empty depot and treasury");
            ledger.TryDeposit(7);
            for (var i = 0; i < 3; i++) Require(trade.SellWood(ledger), "Wood sale");
            Require(ledger.StoredWood == 4 && trade.Treasury.BalanceCents == 300, "Sale proceeds");
            ledger.DepositStone(ResourceLedger.StoneCapacity);
            Require(!trade.BuyStone(ledger) && trade.Treasury.BalanceCents == 300, "Full depot");
            ledger.TryConsumeStone(2);
            Require(trade.BuyStone(ledger) && !trade.BuyStone(ledger), "Insufficient balance");
            var snapshot = Activator.CreateInstance(SnapshotType);
            typeof(VillageTrade).GetMethod("Capture", Internal).Invoke(trade, new[] { snapshot });
            trade = Restore(JsonUtility.ToJson(snapshot));
            Require(trade.WoodSold == 3 && trade.StoneBought == 1 && trade.Treasury.BalanceCents == 0,
                "Offer progress after reload");
            for (var i = 0; i < 3; i++) Require(trade.SellWood(ledger), "Remaining sales");
            Require(!trade.SellWood(ledger) && ledger.StoredWood == 1, "Wood quota");
            Require(trade.BuyStone(ledger) && ledger.FreeStoneSpace == 0, "Last purchase");
            ledger.TryConsumeStone(1);
            trade.Treasury.TryCredit(300, "Test");
            Require(!trade.BuyStone(ledger) && trade.Treasury.BalanceCents == 300, "Stone quota");
            Debug.Log("City trade validation passed");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static double started;
    private static int attempts, originalId, remainingWood;

    public static void RunSaveRegression()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run on a validation copy in batch mode.");
        EditorSceneManager.OpenScene("Assets/Scenes/IslandBiomeDemo.unity");
        var world = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>());
        world.FindProperty("randomizeSeedOnPlay").boolValue = false;
        world.FindProperty("seed").intValue = 1234;
        world.ApplyModifiedPropertiesWithoutUndo();
        started = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        try
        {
            Require(EditorApplication.timeSinceStartup - started < 90, "City save timeout");
            if (!Application.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            var village = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            if (village == null || village.GetInstanceID() == originalId) return;
            if (!village.VillageStarted)
            {
                if (originalId == 0) DevelopmentPlayValidation.TryLanding(village, Camera.main.transform.position, ref attempts);
                return;
            }
            var trade = village.TradeOffer;
            if (originalId == 0)
            {
                // The five progression requirements are exercised separately in CityEraValidation.
                Time.timeScale = 0;
                typeof(VillageDevelopment).GetProperty("Era").SetValue(village.Development, 3);
                village.Resources.TryDeposit(village.Resources.FreeWoodSpace);
                Require(trade.SellWood(village.Resources), "Initial sale");
                remainingWood = village.Resources.StoredWood;
                originalId = village.GetInstanceID();
                var save = village.GetComponent<VillageSave>();
                Require(save.SaveVillage() && save.LoadVillage(), "Save and reload");
                return;
            }
            Require(village.Development.Era == 3 && trade.WoodSold == 1 && trade.StoneBought == 0 &&
                village.Resources.StoredWood == remainingWood && trade.Treasury.BalanceCents == 100,
                "Restored city and partial offer");
            Debug.Log("CITY_SAVE_PASS");
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
    private static Type SnapshotType => typeof(VillageTrade).Assembly.GetType("Echi.Gameplay.VillageSnapshot", true);

    private static bool Valid(object data) =>
        (bool)typeof(VillageTrade).GetMethod("Valid", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new[] { data });

    private static VillageTrade Restore(string json)
    {
        var data = JsonUtility.FromJson(json, SnapshotType);
        var trade = new VillageTrade();
        Require(Valid(data), "Snapshot validation");
        typeof(VillageTrade).GetMethod("Restore", Internal).Invoke(trade, new[] { data });
        return trade;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
