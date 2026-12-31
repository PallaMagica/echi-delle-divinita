using System;
using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;
using static Echi.Gameplay.VillageHygieneNetwork;
using static Echi.Gameplay.VillageHygieneMaintenance;

public static class HygieneValidation
{
    private static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException("Igiene · " + detail);
    }

    private static Point Site(int id, B kind, int x, int source = 0) =>
        new Point { id = id, kind = kind, door = new Vector3Int(x, 0), source = source };

    private static Resident Person(int id, int x, int wait = 0) =>
        new Resident { id = id, door = new Vector3Int(x, 0), wait = wait };

    private static void CachedCoverage()
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic;
        var root = new GameObject("Service network validation");
        root.SetActive(false);
        try
        {
            var village = root.AddComponent<PrototypeBootstrap>();
            var jobs = root.AddComponent<VillageJobCoordinator>();
            typeof(PrototypeBootstrap).GetField("coordinator", flags).SetValue(village, jobs);
            typeof(PrototypeBootstrap).GetField("workers", flags).SetValue(village, Array.Empty<WorkerController>());
            var hygiene = new VillageHygiene(village);
            object Step(double elapsed)
            {
                typeof(VillageHygiene).GetMethod("Advance", flags)
                    .Invoke(hygiene, new object[] { elapsed, 2d });
                return typeof(VillageHygiene).GetField("water", flags).GetValue(hygiene);
            }

            var first = Step(0);
            Require(first != null && ReferenceEquals(first, Step(2)), "rete invariata");
            var lot = root.AddComponent<ConstructionSite>();
            jobs.RegisterConstruction(lot);
            var unprepared = Step(4);
            Require(!ReferenceEquals(first, unprepared), "nuovo lotto");
            lot.Initialize(null, null);
            var prepared = Step(6);
            Require(!ReferenceEquals(unprepared, prepared), "sgombero del lotto");
            Require(!ReferenceEquals(prepared, Step(VillageLife.DaySeconds - 2)), "priorità alla nuova alba");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    public static void Coverage()
    {
        // The first 24 fill well 1. Later requests with only that option fail,
        // but the last household can still reach well 2 through the overlap.
        var crowded = Enumerable.Range(1, 500).Select(i => Person(i, i == 500 ? 10 : 0));
        var overflow = new VillageHygieneNetwork(new[] { Site(1, B.Well, 0), Site(2, B.Well, 20) },
            crowded, cell => cell.y == 0);
        Require(overflow.Count == 25 && overflow.Service(24) == 1 && overflow.Service(25) == 0 &&
            overflow.Service(500) == 2, "priorità e alternativa dopo la saturazione");

        var well = Site(1, B.Well, 0);
        var fountain = Site(2, B.Fountain, 3, 1);
        var second = Site(3, B.Fountain, 5, 1);
        bool Crossing(Vector3Int cell) => cell.x != 2 || cell.y == 5;
        var residents = Enumerable.Range(1, 24).Select(i => Person(i, i <= 18 ? 1 : 3)).ToArray();
        var net = new VillageHygieneNetwork(new[] { well }, residents, Crossing);
        Require(net.Count == 18 && net.Steps(19) == -1, "il guado richiede 13 passi");
        net = new VillageHygieneNetwork(new[] { well, fountain }, residents, Crossing);
        Require(net.Count == 24 && net.Used(1) == 24 && net.Used(2) == 6, "sei case oltre il guado");
        residents = Enumerable.Range(1, 30).Select(i => Person(i, i <= 24 ? 1 : 3)).ToArray();
        net = new VillageHygieneNetwork(new[] { well, fountain, second }, residents, Crossing);
        Require(net.Count == 24 && net.Used(1) == 24 && net.Steps(30) == 0, "fonte satura");
        net = new VillageHygieneNetwork(new[] { well, fountain, second, Site(4, B.Well, 4) }, residents, Crossing);
        Require(net.Count == 30 && net.Used(1) + net.Used(4) == 30, "reti indipendenti");
        var remote = Enumerable.Range(1, 14).Select(i => Person(i, 3, i == 14 ? 1 : 0)).ToArray();
        net = new VillageHygieneNetwork(new[] { well, fountain }, remote, Crossing);
        Require(net.Count == 12 && net.Service(14) == 2 && net.Service(12) == 0, "attesa e limite fontana");
        remote[0] = Person(1, -12);
        net = new VillageHygieneNetwork(new[] { well, fountain }, remote, Crossing);
        Require(net.Count == 13 && net.Steps(1) == 12, "trasloco al limite di copertura");
        var latrines = new[] { Site(1, B.Latrine, 0), Site(2, B.Latrine, 20) };
        var houses = Enumerable.Range(1, 32).Select(i => Person(i, i <= 16 ? 10 : 0)).ToArray();
        net = new VillageHygieneNetwork(latrines, houses, c => true);
        Require(net.Count == 32 && net.Service(16) == 2 && net.Service(17) == 1, "precedenza alle case senza alternative");
    }

    public static void Maintenance()
    {
        var crew = new VillageHygieneMaintenance();
        var parallel = new VillageHygieneMaintenance();
        parallel.Register(Vector3Int.down, 5);
        parallel.Register(Vector3Int.up, 6);
        parallel.Advance(Day);
        Require(parallel.Select(7).latrine == 5 && parallel.Select(9).latrine == 6 &&
            parallel.Select(11) == null, "un incarico per intervento");
        parallel.Work(2, 7);
        parallel = JsonUtility.FromJson<VillageHygieneMaintenance>(JsonUtility.ToJson(parallel));
        Require(parallel.Work(4, 7) && !parallel.Work(4, 9) && parallel.Work(2, 9) &&
            parallel.repairs == 12, "due addetti dopo il caricamento");
        var first = crew.Register(Vector3Int.zero, 1);
        crew.Advance(Day);
        Require(first.Due && !first.Closed, "un giorno di preavviso");
        var street = crew.Register(Vector3Int.up);
        street.work = 3;
        street.priority = true;
        crew.preferStreet = true;
        crew.Advance(Day);
        Require(first.Closed && crew.Select() == first, "precedenza alla riapertura");
        Require(!crew.Work(2) && crew.Work(4) && !first.Closed, "intervento parziale e riapertura");
        Require(crew.Select() == street && crew.Work(3) && street.work == 0, "pulizia alternata");
        street.work = 3;
        crew.Advance(10);
        var other = crew.Register(Vector3Int.right);
        other.work = 3;
        other.priority = true;
        Require(crew.Select() == street, "attesa a parità di priorità");
        crew.Work(2);
        crew.Advance(2 * Day);
        Require(crew.Select() == first && crew.Work(LatrineWork) && crew.Select() == street &&
            crew.Work(1), "urgenza e ripresa della pulizia parziale");
    }

    [MenuItem("Echi/Check Hygiene")]
    public static void Check()
    {
        CachedCoverage();
        Coverage();
        Maintenance();
        var hygiene = new VillageHygiene(null);
        Require(hygiene.TryRestore(null) && VillageHygiene.IsValid(hygiene.ExportJson()), "salvataggio precedente");
        var crew = new VillageHygieneMaintenance();
        crew.Register(Vector3Int.right, 2).priority = true;
        crew.Advance(Day + 10);
        crew.Select();
        crew.Work(2);
        string json = "{\"version\":1,\"links\":[{\"fountain\":4,\"well\":3}],\"people\":[]," +
            "\"maintenance\":" + JsonUtility.ToJson(crew) + "}";
        Require(hygiene.TryRestore(json), "manutenzione in corso");
        var saved = hygiene.ExportJson();
        var restored = JsonUtility.FromJson<Snapshot>(saved).maintenance;
        int originalCount = restored.tasks.Count;
        Require(restored.Register(Vector3Int.right, 2).priority &&
            restored.Register(Vector3Int.right) != restored.Register(Vector3Int.right, 2) &&
            restored.tasks.Count == originalCount + 1, "indice strade e latrine dopo il caricamento");
        Require(restored.Current.priority && restored.Current.waiting == 10 && restored.Work(4) &&
            restored.repairs == LatrineWork && saved.Contains("\"well\":3"), "priorità, collegamento e scadenza");
        Require(!hygiene.TryRestore(json.Replace("\"well\":3", "\"well\":4")) &&
            !VillageHygiene.IsValid("{}") && hygiene.ExportJson() == saved, "rifiuto atomico dei dati errati");
        Debug.Log("Igiene · verifiche completate");
    }

    [Serializable]
    private sealed class Snapshot { public VillageHygieneMaintenance maintenance; }
}
