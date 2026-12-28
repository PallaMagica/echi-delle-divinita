using System;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class TreasuryValidation
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception("Treasury validation failed: " + message);
    }

    [MenuItem("Echi/Check Village Treasury")]
    public static void Check()
    {
        var treasury = new VillageTreasury();
        string empty = treasury.ExportJson();
        Require(treasury.BalanceCents == 0 && VillageTreasury.IsValid(empty), "opening balance");
        Require(treasury.TryCredit(205, "Vendita") && treasury.TryDebit(6, "Paga") &&
            treasury.BalanceCents == 199, "exact cents");
        Require(treasury.Summary.StartsWith("-0,06 dracme · Paga") &&
            treasury.Summary.Contains("+2,05 dracme · Vendita"), "recent movements");

        string saved = treasury.ExportJson();
        Require(!treasury.TryDebit(200, "Scoperto"), "overdraft");
        foreach (long invalid in new[] { 0L, -1L, long.MinValue })
            Require(!treasury.TryCredit(invalid, "Vendita") && !treasury.TryDebit(invalid, "Paga"), "amount");
        Require(!treasury.TryCredit(1, null) && !treasury.TryDebit(1, " ") &&
            !treasury.TryDebit(1, "A\nB"), "reason");
        Require(saved == treasury.ExportJson(), "rejected transactions leave no trace");

        foreach (string invalid in new[] { "{", "{}", " ", saved.Replace("199", "198"),
            saved.Replace("205", "-205"), saved.Replace("205", "205.5"), saved.Replace("Paga", "") })
        {
            Require(!VillageTreasury.IsValid(invalid) && !treasury.TryRestore(invalid), "invalid ledger");
            Require(saved == treasury.ExportJson(), "failed restore is atomic");
        }

        Require(treasury.TryDebit(199, "Acquisto") && treasury.TryCredit(long.MaxValue, "Incasso"),
            "full range");
        Require(!treasury.TryCredit(1, "Overflow") && treasury.BalanceCents == long.MaxValue, "overflow");
        var copy = new VillageTreasury();
        Require(copy.TryRestore(treasury.ExportJson()) && copy.TryDebit(long.MaxValue, "Pagamento") &&
            copy.BalanceCents == 0, "maximum balance round trip");

        for (int i = 1; i <= 21; i++) Require(copy.TryCredit(i, "Lotto " + i), "rolling ledger");
        string recent = copy.ExportJson();
        Require(!recent.Contains("Incasso") && recent.Contains("Lotto 2\"") &&
            treasury.TryRestore(recent) && treasury.BalanceCents == 231 &&
            treasury.Summary == copy.Summary && treasury.ExportJson() == recent, "persistent history");
        foreach (string legacy in new[] { null, "" })
            Require(treasury.TryRestore(recent) && VillageTreasury.IsValid(legacy) &&
                treasury.TryRestore(legacy) && treasury.ExportJson() == empty, "legacy reset");
        Debug.Log("TREASURY_PASS balances, history, validation and legacy saves");
    }
}
