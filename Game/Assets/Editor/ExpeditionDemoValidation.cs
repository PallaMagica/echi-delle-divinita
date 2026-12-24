using System;
using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExpeditionDemoValidation
{
    private static double start;
    private static int original, count;

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch validation only");
        EditorSceneManager.OpenScene("Assets/Scenes/ExpeditionDemo.unity");
        start = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup - start > 90) throw new Exception("Demo timed out");
            if (!Application.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            var village = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            if (village == null || !village.VillageStarted) return;
            var map = village.Exploration;
            if (original != 0 && original == village.GetInstanceID()) return;
            Time.timeScale = 6;
            if (original == 0)
            {
                if (map.DiscoveryCount < 2) return;
                count = map.DiscoveryCount;
                original = village.GetInstanceID();
                var save = village.GetComponent<VillageSave>();
                if (map.PendingDiscoveries != count || !save.SaveVillage() || !save.LoadVillage())
                    throw new Exception("Could not resume a demo journey");
                return;
            }
            if (map.DiscoveryCount < count) throw new Exception("Lost discoveries on reload");
            if (map.Expedition.Completed == 0 || village.Jobs.Staffed(Trade.Explorer)) return;
            var reports = village.GetComponent<VillageMessenger>().Messages;
            var sprites = village.GetComponentsInChildren<SpriteRenderer>()
                .Select(r => r.sprite).Intersect(Resources.LoadAll<Sprite>("Discoveries")).Count();
            if (sprites != 5 || map.DiscoveryCount != 5 || map.PendingDiscoveries != 0 ||
                reports.Count(m => m.Detail.Contains("ha segnalato un luogo")) != 5)
                throw new Exception($"Incomplete demo: {sprites} sprites, {map.DiscoveryCount} discoveries");
            Debug.Log("EXPEDITION_DEMO_PASS five discoveries and reports after reload");
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }
}
