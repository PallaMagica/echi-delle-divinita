using System;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class HealthValidation
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private const double Hour = VillageLife.DaySeconds / 24d;

    private static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException("Salute · " + detail);
    }

    private static object Call(object owner, string method, params object[] args) =>
        owner.GetType().GetMethod(method, Instance).Invoke(owner, args);

    private static object State(VillageHealth health) =>
        typeof(VillageHealth).GetField("state", Instance).GetValue(health);

    private static void Exposure()
    {
        var type = typeof(VillageHealth).GetNestedType("Person", BindingFlags.NonPublic);
        var person = Activator.CreateInstance(type, true);
        double Cold() => (double)type.GetField("cold").GetValue(person);
        bool Resting() => (bool)type.GetField("resting").GetValue(person);
        void Step(double hours, int rate, double wear = 0) => Call(person, "Step", hours * Hour, rate, wear * Hour);
        Step(4, 2);
        Require(Cold() == 8 && !Resting(), "soglia del rallentamento");
        Step(2, 2);
        Require(Cold() == 12, "neve fino a mezzogiorno");
        Step(3, 0);
        Step(6, 2, 6);
        Require(Cold() == 6, "tunica");
        Step(2, 0);
        Step(6, 2, 3);
        Require(Cold() == 9, "scadenza alle nove");
        Step(7, 1);
        Require(Cold() == 16 && Resting(), "malessere");
        Step(.5, 0);
        Require(Cold() == 14 && Resting(), "riposo spontaneo");
        type.GetField("care").SetValue(person, 1);
        Step(1, 0);
        Require(Cold() == 8 && Resting(), "a otto punti si resta a riposo");
        Step(.01, 0);
        Require(!Resting(), "ripresa");
        var first = typeof(VillageHealth).GetMethod("FirstWinter", BindingFlags.Static | BindingFlags.NonPublic);
        Require((double)first.Invoke(null, new object[] { 66 * Hour }) == 258 * Hour &&
            (double)first.Invoke(null, new object[] { 66 * Hour + 1 }) == 354 * Hour, "otto giorni interi");
    }

    [MenuItem("Echi/Check Village Health")]
    public static void Check()
    {
        Exposure();
        var root = new GameObject("Health validation");
        root.SetActive(false);
        try
        {
            var village = root.AddComponent<PrototypeBootstrap>();
            var jobs = root.AddComponent<VillageJobCoordinator>();
            var life = (VillageLife)Activator.CreateInstance(typeof(VillageLife), Instance, null, new object[] { village, 1 }, null);
            var economy = (VillageEconomy)Activator.CreateInstance(typeof(VillageEconomy), Instance, null, new object[] { village }, null);
            var workers = new WorkerController[3];
            typeof(PrototypeBootstrap).GetField("workers", Instance).SetValue(village, workers);
            typeof(PrototypeBootstrap).GetField("coordinator", Instance).SetValue(village, jobs);
            typeof(PrototypeBootstrap).GetProperty("Life").SetValue(village, life);
            typeof(PrototypeBootstrap).GetProperty("Economy").SetValue(village, economy);
            for (int i = 0; i < workers.Length; i++)
            {
                var worker = workers[i] = root.AddComponent<WorkerController>();
                var routine = Activator.CreateInstance(typeof(ResidentRoutine), Instance, null, new object[] { life, i, worker }, null);
                typeof(WorkerController).GetProperty("Routine").SetValue(worker, routine);
                typeof(ResidentRoutine).GetProperty("Resting").SetValue(routine, true);
                jobs.RegisterWorker(worker);
            }
            Require((bool)Call(jobs, "SetTrade", Trade.Doctor, true), "incarico");
            var cash = village.TradeOffer.Treasury;
            var families = economy.Families;
            families.Sync(workers, cash);
            families.Pay(2, 100, cash);
            families.Pay(3, 40, cash);
            var health = new VillageHealth(village);
            Require(health.TryRestore(null) && !VillageHealth.IsValid("{}"), "compatibilità");
            var state = State(health);
            state.GetType().GetField("winter").SetValue(state, 258 * Hour);
            var policy = state.GetType().GetField("policy");
            policy.SetValue(state, Enum.Parse(policy.FieldType, "Private"));
            Call(health, "Sync");
            var people = (System.Collections.IList)state.GetType().GetField("people").GetValue(state);
            for (int i = 1; i < 3; i++)
            {
                var p = people[i];
                Call(p, "Step", 8 * Hour, 2, 0d);
            }
            void Work(float seconds) => Call(health, "DoctorWork", seconds);
            void Reload()
            {
                string save = health.ExportJson();
                Require(VillageHealth.IsValid(save) && health.TryRestore(save) &&
                    families.TryRestore(families.ExportJson()) && health.ExportJson() == save, "ripresa");
            }
            typeof(PrototypeBootstrap).GetProperty("Health").SetValue(village, health);
            var doctor = workers[0];
            typeof(WorkerController).GetField("village", Instance).SetValue(doctor, village);
            typeof(WorkerController).GetProperty("ActiveTrade", Instance).SetValue(doctor, Trade.Doctor);
            string Held() => Call(doctor, "CargoFor", Trade.Doctor).ToString();
            string ordinary = health.ExportJson(), unpaid = families.ExportJson();
            Work(1);
            Require(families.VisitFee == 100 && Held() == "None", "assistenza senza fiala");
            Require(health.TryRestore(ordinary) && families.TryRestore(unpaid), "ripristino senza rimedi");
            for (int i = 0; i < 12; i++) Require(health.AddDose(), "scorta");
            string before = health.ExportJson(), accounts = families.ExportJson();
            Work(1);
            Require(families.VisitFee == 100 && families.Available(2) == 0 && health.Doses == 12 &&
                !health.AddDose(), "prenotazione e capienza");
            Work(3);
            Require(jobs.TrySetAssignments(1, 0), "aggiunta boscaiolo durante la visita");
            Call(health, "Advance", 258 * Hour, Hour / 2);
            Require(jobs.TradeOf(doctor) == Trade.Doctor && families.VisitFee == 100 && Held() == "Remedy",
                "stesso medico, tariffa e dose dopo il cambio di organico");
            Require(jobs.TrySetAssignments(0, 0) && jobs.TradeOf(doctor) == Trade.Doctor, "rilascio boscaiolo");
            Reload();
            Call(health, "SetEmergency", true);
            Reload();
            Require(families.Available(2) == 100 && families.VisitFee == 0, "rilascio immediato");
            Require(Held() == "Remedy", "fiala durante la cura dopo il caricamento");
            Work(4.5f);
            Require(Held() == "None", "fiala rimossa al termine della visita");
            Work(1);
            Call(health, "SetEmergency", false);
            Work(7.5f);
            Require(health.Doses == 10 && cash.BalanceCents == 0 && families.Available(3) == 40, "revoca durante il viaggio");
            Call(health, "Advance", 259 * Hour, Hour);
            Require(!health.Resting(2) && !health.Resting(3), "recupero a sei punti");
            Require(health.TryRestore(before) && families.TryRestore(accounts), "ripristino privato");
            Work(1);
            Call(health, "Advance", 258 * Hour, 3 * Hour);
            Require(health.Doses == 12 && families.Available(2) == 100 && families.VisitFee == 0, "visita annullata");
            Require(health.TryRestore(before), "nuovo episodio");
            Work(1);
            Work(7.5f);
            policy.SetValue(State(health), Enum.Parse(policy.FieldType, "Subsidized"));
            Work(1);
            Require(families.VisitFee == 40, "sovvenzione");
            Work(7.5f);
            Require(cash.BalanceCents == 140 && families.Available(3) == 0, "incasso unico");
            Require(health.TryRestore(before) && families.TryRestore(accounts), "nuova coda");
            Work(1);
            people = (System.Collections.IList)state.GetType().GetField("people").GetValue(State(health));
            Call(people[0], "Step", 8 * Hour, 2, 0d);
            Call(health, "Advance", 258 * Hour, 1d);
            Require(health.Resting(1) && families.VisitFee == 0 && health.Doses == 12, "medico indisposto");
            Call(health, "SetEmergency", true);
            state.GetType().GetField("automatic").SetValue(State(health), true);
            Call(health, "Advance", 258 * Hour, 3 * Hour);
            Require(!health.Emergency, "revoca automatica");
            Debug.Log("Salute · verifiche completate");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
