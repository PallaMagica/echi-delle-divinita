using System;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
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

    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
    private static Type SnapshotType => typeof(VillageTrade).Assembly.GetType("Echi.Gameplay.VillageSnapshot", true);

    private static VillageTrade Restore(string json)
    {
        var data = JsonUtility.FromJson(json, SnapshotType);
        var trade = new VillageTrade();
        Require((bool)typeof(VillageTrade).GetMethod("Valid", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new[] { data }), "Snapshot validation");
        typeof(VillageTrade).GetMethod("Restore", Internal).Invoke(trade, new[] { data });
        return trade;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
