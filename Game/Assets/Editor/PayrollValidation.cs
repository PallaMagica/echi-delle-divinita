using System;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;
using Tax = Echi.Gameplay.VillagePayroll.Tax;

public static class PayrollValidation
{
    [MenuItem("Echi/Check Village Payroll")]
    public static void Check()
    {
        var payroll = new VillagePayroll();
        // The last pre-military version ended with the caretaker rate.
        var legacy = payroll.ExportJson().Replace(",300,300]", "]");
        Require(legacy != payroll.ExportJson() && payroll.TryRestore(legacy), "Pre-military wage policy");
        var defence = new int[7 + (int)Trade.Guard];
        defence[6 + (int)Trade.Militia] = 2;
        defence[6 + (int)Trade.Guard] = 1;
        Require(payroll.DailyNetCents(defence) == 900, "Military rates and headcount");
        var army = new VillagePayroll();
        Require(army.TryScheduleRate(6 + (int)Trade.Guard, 500) && army.TryScheduleTax(Tax.Flat) &&
            army.MilitaryPay(2, 1, true) == 900, "military forecast uses active rates");
        army.CloseDay();
        Require(army.MilitaryPay(2, 1, false) == 1100 && army.MilitaryPay(2, 1, true) == 990 &&
            army.DailyNetCents(defence) == 990 && army.ReservedCents == 0, "military forecast after tax without accrual");
        var treasury = new VillageTreasury();
        long[] received = new long[8];
        Action<int, long> pay = (id, amount) => received[id] += amount;
        payroll.Accrue(1, 5, 180);
        payroll.Accrue(1, 15, 180);
        payroll.Accrue(2, 0, 360);
        payroll.Accrue(2, 16, 360);
        Require(payroll.ReservedCents == 600, "Mixed jobs, merchant and unemployment");
        Require(payroll.TryScheduleRate(5, 300) && payroll.TryScheduleTax(Tax.Progressive), "Schedule");
        var staff = new int[17];
        staff[0] = 4;
        staff[5] = 2;
        staff[16] = 1;
        Require(payroll.DailyNetCents(staff) == 700 && payroll.ArrearsCents == 0, "Today's rates before dawn");
        payroll = Reload(payroll);
        payroll.CloseDay();
        Require(payroll.DailyNetCents(staff) == 840 && payroll.ArrearsCents == 600, "Net forecast after dawn");
        payroll.Accrue(3, 5, 360);
        Require(payroll.ReservedCents == 900, "Deferred rate");
        payroll.CloseDay();
        payroll.Settle(treasury, pay);
        Require(payroll.ReservedCents == 900, "Empty treasury");
        treasury.TryCredit(301, "Test");
        payroll.Settle(treasury, pay);
        Require(received[1] == 151 && received[2] == 150 && received[3] == 0, "FIFO and cent tie");
        payroll = Reload(payroll);
        treasury.TryCredit(579, "Test");
        payroll.Settle(treasury, pay);
        Require(received[1] == 300 && received[2] == 300 && received[3] == 280 &&
            treasury.BalanceCents == 0 && payroll.ReservedCents == 0, "Net debit and progressive tax");

        payroll.Accrue(4, 15, 360);
        payroll.TryScheduleTax(Tax.Flat);
        payroll.CloseDay();
        treasury.TryCredit(200, "Test");
        payroll.Settle(treasury, pay);
        Require(received[4] == 200 && payroll.ReservedCents == 200, "Exempt first instalment");
        payroll = Reload(payroll);
        treasury.TryCredit(150, "Test");
        payroll.Settle(treasury, pay);
        Require(received[4] == 350 && payroll.ReservedCents == 0, "Original brackets after tax change");
        payroll.Accrue(4, 15, 360);
        payroll.CloseDay();
        treasury.TryCredit(360, "Test");
        payroll.Settle(treasury, pay);
        Require(received[4] == 710 && treasury.BalanceCents == 0, "Uniform rate");

        payroll.Accrue(5, 1, 8.1); // 4.5 cents gross, 0.5 cents tax.
        payroll.CloseDay();
        Require(payroll.ReservedCents == 5, "Half-up gross");
        treasury.TryCredit(4, "Test");
        payroll.Settle(treasury, pay);
        Require(received[5] == 4 && payroll.ReservedCents == 0, "Half-up tax");

        payroll.TryScheduleTax(Tax.Progressive);
        payroll.CloseDay();
        for (int day = 0; day < 2; day++)
        {
            payroll.Accrue(6, 1, 360);
            payroll.CloseDay();
        }
        treasury.TryCredit(400, "Test");
        payroll.Settle(treasury, pay);
        Require(received[6] == 400 && payroll.ReservedCents == 0, "Separate daily exemptions");

        payroll.Accrue(7, 1, 180);
        payroll = Reload(payroll);
        payroll.Accrue(7, 15, 180);
        payroll.CloseDay();
        treasury.TryCredit(280, "Test");
        payroll.Settle(treasury, pay);
        Require(received[7] == 280 && payroll.ReservedCents == 0, "Combine jobs before applying brackets");

        payroll.Accrue(1, 1, 360);
        payroll.Accrue(2, 15, 360);
        payroll.CloseDay();
        treasury.TryCredit(300, "Test");
        payroll.Settle(treasury, pay);
        Require(received[1] == 400 && received[2] == 500 && payroll.ReservedCents == 300, "Proportional gross");
        string saved = payroll.ExportJson();
        Require(!payroll.TryRestore(saved.Replace("\"id\":1", "\"id\":0")) &&
            !VillagePayroll.IsValid(saved.Replace("\"withheld\":0", "\"withheld\":1")) &&
            !VillagePayroll.IsValid("{}") && payroll.ExportJson() == saved, "Reject corrupt data atomically");
        Require(payroll.TryRestore(null) && payroll.ReservedCents == 0 && VillagePayroll.IsValid(""), "Legacy saves");
        treasury = new VillageTreasury();
        treasury.TryCredit(100, "Test");
        payroll.Accrue(1, 1, 360);
        payroll.CloseDay();
        payroll.Settle(treasury, (id, cents) => treasury.TryCredit(cents, "Eredità senza eredi"));
        Require(payroll.ReservedCents == 0 && treasury.BalanceCents == 100, "Returned funds settle remaining debt");
        Debug.Log("Village payroll validation passed");
    }

    private static VillagePayroll Reload(VillagePayroll payroll)
    {
        var restored = new VillagePayroll();
        string json = payroll.ExportJson();
        Require(VillagePayroll.IsValid(json) && restored.TryRestore(json) &&
            restored.ReservedCents == payroll.ReservedCents && restored.ExportJson() == json, "Round trip");
        return restored;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
