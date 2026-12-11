using System;
using System.IO;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BalanceValidation
{
    private static double began;
    private static PrototypeBootstrap village;
    private static string folder;
    private static int phase;
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }
    private static string ReadActive(string path)
    {
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var reader = new StreamReader(stream)) return reader.ReadToEnd();
    }
    private static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode && !Application.isPlaying) return;
            EditorApplication.isPaused = false;
            EditorApplication.QueuePlayerLoopUpdate();
            Application.runInBackground = true;
            if (phase == 0)
            {
                village = new GameObject("Telemetry validation village").AddComponent<PrototypeBootstrap>();
                folder = village.Reports.DirectoryPath;
                if (!village.VillageStarted) throw new Exception("Fallback did not found village");
                village.Resources.DepositFood(2, "debug");
                village.Resources.ConsumeFood(1);
                village.Resources.TryDeposit(4, "logging");
                village.Jobs.TrySetAssignments(1, 1, 1, 0);
                Time.timeScale = 0;
                began = EditorApplication.timeSinceStartup;
                phase = 1;
                return;
            }
            if (phase == 1 && EditorApplication.timeSinceStartup - began > 12)
            {
                if (village.Reports.Error != null) throw new Exception(village.Reports.Error);
                var events = ReadActive(Path.Combine(folder, "events.jsonl"));
                if (!events.Contains("resource_flow") || !events.Contains("player_decision"))
                    throw new Exception("Automatic flush lost events");
                var metrics = File.ReadAllText(Path.Combine(folder, "metrics.csv"));
                if (!metrics.Contains("food/debug,2") || !metrics.Contains("food/rations,-1"))
                    throw new Exception("Resource accounting mismatch");
                Time.timeScale = 3;
                began = EditorApplication.timeSinceStartup;
                phase = 2;
                return;
            }
            if (phase == 2 && EditorApplication.timeSinceStartup - began > 2)
            {
                // Simulate the editor clock reset before OnDestroy during Play-mode exit.
                var hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(BalanceRecorder).GetField("startReal", hidden).SetValue(village.Reports, Time.realtimeSinceStartupAsDouble + 100d);
                typeof(BalanceRecorder).GetField("startSim", hidden).SetValue(village.Reports, Time.timeAsDouble + 100d);
                UnityEngine.Object.DestroyImmediate(village.gameObject);
                var manifest = File.ReadAllText(Path.Combine(folder, "manifest.json"));
                if (manifest.Contains("\"simulation_seconds\": 0.0") || manifest.Contains("\"real_seconds\": -")) throw new Exception("Clock regressed during teardown");
                if (!manifest.Contains("closed")) throw new Exception("Session not finalized");
                foreach (var file in new[] {"summary.txt", "events.jsonl", "timeseries.csv", "metrics.csv", "metric_dictionary.json"})
                    if (new FileInfo(Path.Combine(folder, file)).Length == 0) throw new Exception("Empty " + file);
                Debug.Log("BALANCE_VALIDATION_PASS " + folder);
                EditorApplication.Exit(0);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }
}
