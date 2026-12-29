using System;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class HouseholdValidation
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception("Household validation failed: " + message);
    }

    private static void Set(object owner, string name, object value)
    {
        var type = owner.GetType();
        var property = type.GetProperty(name, Instance);
        if (property != null) property.SetValue(owner, value);
        else type.GetField(name, Instance).SetValue(owner, value);
    }

    private static VillageHouseholds Reload(VillageHouseholds original)
    {
        string json = original.ExportJson();
        var copy = new VillageHouseholds();
        Require(VillageHouseholds.IsValid(json) && copy.TryRestore(json) &&
            copy.TotalCents == original.TotalCents && copy.ExportJson() == json, "round trip");
        return copy;
    }

    [MenuItem("Echi/Check Village Households")]
    public static void Check()
    {
        var root = new GameObject("Household validation");
        root.SetActive(false);
        try
        {
            var life = Activator.CreateInstance(typeof(VillageLife), Instance, null, new object[] { null, 1 }, null);
            WorkerController Resident(int id)
            {
                var worker = root.AddComponent<WorkerController>();
                var routine = Activator.CreateInstance(typeof(ResidentRoutine), Instance, null,
                    new object[] { life, id - 1, worker }, null);
                Set(worker, "Routine", routine);
                return worker;
            }

            var first = Resident(1);
            var second = Resident(2);
            var child = Resident(3);
            var partner = Resident(4);
            var baby = Resident(5);
            var treasury = new VillageTreasury();
            var money = new VillageHouseholds();
            money.Sync(new[] { first, second }, treasury);
            money.Pay(1, 41, treasury);
            Set(first.Routine, "child", child.Routine.Name);
            Set(second.Routine, "child", child.Routine.Name);
            Set(child.Routine, "IsChild", true);
            money.Sync(new[] { first, second, child }, treasury);
            money.Pay(1, 201, treasury);
            money.Pay(2, 400, treasury);
            Require(money.Available(1) == 142 && money.Available(2) == 200 &&
                money.Available(3) == 300 && money.TotalCents == 642, "savings and first odd cent");
            Set(first.Routine, "Retired", true);
            Set(second.Routine, "Retired", true);
            money.Sync(new[] { first, second, child }, treasury);
            var medical = Reload(money);
            var clinic = new VillageTreasury();
            Require(medical.TrySpend(3, 260) && medical.ReserveVisit(1, 100) &&
                medical.Available(3) == 0 && !medical.TrySpend(2, 201), "shared visit hold");
            medical.Pay(2, 200, clinic);
            medical = Reload(medical);
            medical.Sync(new[] { first, second, child }, clinic);
            Require(medical.Available(3) == 100 && medical.CompleteVisit(clinic) &&
                medical.Available(3) == 100 && clinic.BalanceCents == 100, "visit preserves original split across payday");
            medical.ReleaseVisit();
            Require(medical.Available(1) == 182 && medical.TotalCents == 482, "single debit");
            var held = new System.Collections.Generic.Dictionary<int, long>();
            var quote = typeof(VillageHouseholds).GetMethod("QuoteDemand", Instance);
            long Demand(int id) => (long)quote.Invoke(money, new object[] { id, 300L, held });
            Require(Demand(3) == 300 && Demand(1) == 142 && Demand(2) == 200 && money.TotalCents == 642,
                "A single fund covers only one unmet order");
            Set(first.Routine, "Retired", false);
            Set(second.Routine, "Retired", false);
            money = Reload(money);
            Set(first.Routine, "HouseNumber", 9);
            money.Sync(new[] { child, second, first }, treasury);
            money.Pay(1, 201, treasury);
            Require(money.Available(1) == 242 && money.Available(3) == 401, "rounding after move");
            Require(!money.TrySpend(1, 243) && !money.TrySpend(3, 0) && !money.TrySpend(2, -1) &&
                money.TotalCents == 843 && money.TrySpend(3, 100), "protected savings");
            Set(second.Routine, "Retired", true);
            money.Sync(new[] { first, second, child }, treasury);
            Require(money.Available(2) == 501 && money.TrySpend(2, 310) &&
                money.Available(3) == 0 && money.Available(2) == 191, "fund before retirement savings");

            money.Sync(new[] { second, child }, treasury);
            money = Reload(money);
            money.Pay(1, 58, treasury);
            Require(money.TotalCents == 491 && money.Available(3) == 0, "minor inheritance lock");
            money.Pay(2, 100, treasury);
            money.Sync(new[] { child }, treasury);
            money = Reload(money);
            money.Sync(new[] { child }, treasury);
            Require(money.TotalCents == 591 && !money.TrySpend(3, 1), "single closure to minor");
            Set(child.Routine, "IsChild", false);
            money.Sync(new[] { child }, treasury);
            Require(money.Available(3) == 591, "adult inheritance release");

            Set(child.Routine, "child", baby.Routine.Name);
            Set(partner.Routine, "child", baby.Routine.Name);
            Set(baby.Routine, "IsChild", true);
            money.Sync(new[] { child, partner, baby }, treasury);
            money.Sync(new[] { partner, baby }, treasury);
            money = Reload(money);
            money.Pay(1, 9, treasury);
            Set(baby.Routine, "IsChild", false);
            money.Sync(new[] { baby }, treasury);
            Require(money.Available(5) == 600, "inherited arrears across generations");
            money.Sync(Array.Empty<WorkerController>(), treasury);
            money.Pay(5, 37, treasury);
            Require(treasury.BalanceCents == 637 && money.TotalCents == 0, "no surviving heir");

            money = new VillageHouseholds();
            Set(first.Routine, "Retired", true);
            Set(baby.Routine, "IsChild", true);
            money.Sync(new[] { first, second, child, partner, baby }, treasury);
            money.Pay(3, 302, treasury);
            Require(money.Available(3) == 151 && money.Available(1) == 76 && money.Available(5) == 75,
                "one combined contribution");
            money = Reload(money);
            money.Pay(3, 302, treasury);
            Require(money.Available(3) == 302 && money.Available(1) == 151 &&
                money.Available(5) == 151 && money.TotalCents == 604, "alternating funds");
            money.Pay(3, 300, treasury);
            money = Reload(money);
            money.Pay(3, 300, treasury);
            Require(money.Available(3) == 602 && money.Available(1) == 301 &&
                money.Available(5) == 301 && money.TotalCents == 1204, "two three-drachma payments");
            money.Sync(new[] { child, partner, baby }, treasury);
            Require(money.Available(3) == 903 && money.Available(5) == 301 &&
                money.TotalCents == 1204, "both parents gone, only origin fund closes");
            string saved = money.ExportJson();
            foreach (string invalid in new[] { "{", "{}", saved.Replace("903", "-1"),
                saved.Replace("\"id\":1", "\"id\":2"), saved.Replace("\"childId\":3", "\"childId\":1") })
                Require(!VillageHouseholds.IsValid(invalid) && !money.TryRestore(invalid) &&
                    money.ExportJson() == saved, "atomic rejection");
            foreach (string legacy in new[] { null, "" })
                Require(money.TryRestore(saved) && VillageHouseholds.IsValid(legacy) &&
                    money.TryRestore(legacy) && money.TotalCents == 0, "legacy reset");
            Debug.Log("HOUSEHOLDS_PASS savings, contributions, purchases, inheritance and saves");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
