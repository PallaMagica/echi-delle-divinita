using System;
using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class VillageRoadValidation
{
    private static int attempts, originalId;
    private static double began;
    private static Vector3Int improved;
    private static bool sawWork, restored;

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run on a validation copy in batch mode.");
        EditorSceneManager.OpenScene("Assets/Scenes/IslandBiomeDemo.unity");
        var world = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>());
        world.FindProperty("randomizeSeedOnPlay").boolValue = false;
        world.FindProperty("seed").intValue = 1234;
        world.ApplyModifiedPropertiesWithoutUndo();
        began = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static int Level(Tilemap map, Vector3Int cell)
    {
        var sprite = map.GetSprite(cell);
        if (sprite == null || sprite.texture.name != "village_roads" || sprite.pixelsPerUnit != 16)
            throw new Exception("Missing road sprite at " + cell);
        return 3 - (int)sprite.rect.y / 48;
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup - began > 120) throw new Exception("Road validation timed out");
            if (!Application.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            var village = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            if (village == null || village.GetInstanceID() == originalId) return;
            Time.timeScale = 12;
            if (!village.VillageStarted)
            {
                if (originalId == 0) DevelopmentPlayValidation.TryLanding(village, Camera.main.transform.position, ref attempts);
                return;
            }
            var jobs = village.Jobs;
            if (originalId == 0) jobs.TrySetAssignments(1, 1, 1, 0);
            if (!village.Houses.Any(h => h.IsComplete)) return;
            var map = UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None).Single(t => t.name == "Path");
            var center = map.WorldToCell(village.VillageCenter);
            var ring = AutomaticVillageLayout.GetCampfireRing(center);
            if (village.Development.Era == 1)
            {
                if (ring.Any(c => Level(map, c) != 1)) throw new Exception("Expected dirt paths around campfire");
                // Exercise each visual tier independently of the research timeline.
                typeof(VillageDevelopment).GetProperty("Era").SetValue(village.Development, 2);
                return;
            }
            sawWork |= jobs.Workers.Any(w => w.State == WorkerState.ImproveRoad && w.VisualWork == VillagerActivity.Build);
            if (originalId == 0)
            {
                if (!ring.Any(c => Level(map, c) == 2)) return;
                improved = ring.First(c => Level(map, c) == 2);
                if (!sawWork || (improved - center).sqrMagnitude != 1 || ring.Count(c => Level(map, c) == 2) != 1)
                    throw new Exception("Expected one builder to improve a central segment first");
                originalId = village.GetInstanceID();
                var save = village.GetComponent<VillageSave>();
                if (!save.SaveVillage() || !save.LoadVillage()) throw new Exception("Road save/load failed");
                return;
            }
            if (!restored)
            {
                if (Level(map, improved) != 2 || ring.Count(c => Level(map, c) == 1) != 7)
                    throw new Exception("Road levels changed on reload");
                restored = true;
                typeof(VillageDevelopment).GetProperty("Era").SetValue(village.Development, 3);
            }
            if (!ring.Any(c => Level(map, c) == 3)) return;
            Debug.Log("ROAD_PASS dirt, builder, central ochre segment, reload and paving");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
