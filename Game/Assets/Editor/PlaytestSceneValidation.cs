using System;
using System.IO;
using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlaytestSceneValidation
{
    private static readonly (string scene, int population)[] Cases =
    {
        ("Era3_Inizio", 40), ("Era2_Agricoltura", 13), ("Era2_VersoLaCitta", 38),
        ("Era3_Mercato", 43), ("Era3_Botteghe", 45), ("Era3_Inverno", 55)
    };
    private static int index, step, previous;
    private static double started, initialTime;
    private static long balance;
    private static string mainSave, original;

    private static string ScenePath => $"Assets/Scenes/Playtest/{Cases[index].scene}.unity";

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run on a validation copy.");
        EditorSceneManager.OpenScene(ScenePath);
        mainSave = Path.Combine(Application.temporaryCachePath, "validation-village.save");
        original = File.Exists(mainSave) ? File.ReadAllText(mainSave) : null;
        started = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void Require(bool ok, string detail)
    {
        if (!ok) throw new Exception($"{Cases[index].scene} step {step} · {detail}");
    }

    private static void Tick()
    {
        try
        {
            Require(EditorApplication.timeSinceStartup - started < 180, "timeout");
            if (!Application.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            var v = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            if (v == null || v.GetInstanceID() == previous || !v.VillageStarted) return;
            var (name, count) = Cases[index];
            var save = v.GetComponent<VillageSave>();
            Require(v.gameObject.scene.name == name && v.GetComponent<PlaytestScenario>() != null, "scene");
            if (step == 0)
            {
                Require(Time.timeScale == 0 && v.Population.Current == count, "initial population and pause");
                Require(v.Development.Era == (name.StartsWith("Era3") ? 3 : 2), "era");
                if (name == "Era3_Inizio") Require(v.Development.Production.Market == null, "free construction");
                if (name == "Era3_Mercato") Require(!v.Economy.WagesActive && v.Jobs.Staffed(Trade.Merchant), "market");
                if (name == "Era3_Botteghe") Require(v.Economy.WagesActive && v.Commerce.Caravans.HasRoute(0), "route");
                if (name == "Era3_Inverno") Require(v.Residents.Any(w => v.Health.Resting(w.Routine.EconomyId)), "patient");
                initialTime = v.Life.Elapsed;
                balance = v.Commerce.Balance;
                Time.timeScale = 1;
                step++;
                return;
            }
            if (step == 1)
            {
                if (v.Life.Elapsed <= initialTime + .3) return;
                Time.timeScale = 0;
                Require(v.TradeOffer.Treasury.TryCredit(123, "Test") && save.SaveVillage(), "save");
                Require(File.Exists(mainSave + ".playtest-" + name), "dedicated slot");
                previous = v.GetInstanceID();
                Require(save.RestartPlaytest(), "reset");
                step++;
                return;
            }
            if (step == 2)
            {
                Require(v.Commerce.Balance == balance && Math.Abs(initialTime - v.Life.Elapsed) < .00001, $"fresh scenario cash {v.Commerce.Balance} vs {balance} time {v.Life.Elapsed:R} vs {initialTime:R} scale {Time.timeScale}");
                previous = v.GetInstanceID();
                Require(save.LoadVillage(), "load");
                step++;
                return;
            }
            Require(v.Commerce.Balance == balance + 123 && v.Life.Elapsed > initialTime, "personal progress");
            Require((File.Exists(mainSave) ? File.ReadAllText(mainSave) : null) == original, "campaign slot");
            Debug.Log("PLAYTEST_PASS " + name);
            if (++index == Cases.Length) { EditorApplication.update -= Tick; EditorApplication.Exit(0); return; }
            previous = v.GetInstanceID();
            step = 0;
            EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
