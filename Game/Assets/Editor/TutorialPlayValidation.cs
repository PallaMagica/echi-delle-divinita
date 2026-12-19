using System;
using System.IO;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Runs the normal opening loop with real workers, resources and village placement.</summary>
[InitializeOnLoad]
public static class TutorialPlayValidation
{
    private const string Request = "Temp/validate-tutorial-play";
    private const string ExpansionRequest = "Temp/validate-village-expansion";
    private const string Expansion = "Echi.TutorialPlayValidation.Expansion";
    private const string Result = "Temp/tutorial-play-validation-result.txt";
    private const string Running = "Echi.TutorialPlayValidation.Running";
    private const string Restoring = "Echi.TutorialPlayValidation.Restoring";
    private const string PreviousScene = "Echi.TutorialPlayValidation.PreviousScene";
    private const string ScenePath = "Assets/Scenes/IslandBiomeDemo.unity";
    private static double startedAt;
    private static float startedSimulationAt;
    private static float previousTimeScale;
    private static PrototypeBootstrap village;
    private static ResourceLedger ledger;
    private static VillagePopulation population;
    private static VillageTutorial tutorial;
    private static InfiniteBiomeWorld world;
    private static Vector2 center;
    private static int candidateIndex;
    private static int sceneHandle;
    private static bool founded;

    static TutorialPlayValidation() { EditorApplication.update += Tick; }

    private static void Tick()
    {
        if (EditorApplication.isCompiling) return;
        if (!SessionState.GetBool(Running, false))
        {
            if (File.Exists(ExpansionRequest)) BeginExpansion();
            else if (File.Exists(Request)) Begin();
            return;
        }
        if (SessionState.GetBool(Restoring, false))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var previous = SessionState.GetString(PreviousScene, "");
            SessionState.SetBool(Running, false);
            SessionState.SetBool(Restoring, false);
            if (!string.IsNullOrEmpty(previous) && previous != ScenePath)
                EditorSceneManager.OpenScene(previous);
            if (SessionState.GetBool("Echi.TutorialPlayValidation.Batch", false))
            {
                SessionState.SetBool("Echi.TutorialPlayValidation.Batch", false);
                EditorApplication.Exit(File.ReadAllText(Result).StartsWith("PASS") ? 0 : 1);
            }
            return;
        }
        if (!EditorApplication.isPlaying) return;
        try { Advance(); }
        catch (Exception exception) { Finish("FAIL: " + exception); }
    }

    private static void CheckFoundingPebbles(Vector3 location)
    {
        const System.Reflection.BindingFlags hidden =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var cells = (System.Collections.Generic.List<Vector3Int>)typeof(InfiniteBiomeWorld)
            .GetField("starterResourceCells", hidden).GetValue(world);
        var sources = (System.Collections.Generic.Dictionary<Vector3Int, StoneSource>)typeof(InfiniteBiomeWorld)
            .GetField("stoneSources", hidden).GetValue(world);
        var seeded = (System.Collections.Generic.Dictionary<Vector3Int, TileBase>)typeof(InfiniteBiomeWorld)
            .GetField("villageResourceTiles", hidden).GetValue(world);
        var required = (int)typeof(InfiniteBiomeWorld).GetField("startingPebblesRequired", hidden).GetValue(world);
        var origin = world.GroundTilemap.WorldToCell(location);
        var total = 0;
        if (seeded.Count != cells.Count)
            throw new InvalidOperationException("Founding seeded resources other than pebbles.");
        for (var i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            var source = sources[cell];
            if (seeded[cell].name != "rocks_pebbles" || source.Remaining > 2 ||
                Mathf.Max(Mathf.Abs(cell.x - origin.x), Mathf.Abs(cell.y - origin.y)) < 8)
                throw new InvalidOperationException("Founding pebbles have incorrect stock, kind or distance.");
            total += source.Remaining;
            for (var j = 0; j < i; j++)
                if ((cell - cells[j]).sqrMagnitude < 36)
                    throw new InvalidOperationException("Founding pebble deposits are clustered.");
        }
        if (total != required)
            throw new InvalidOperationException("Founding pebble stock differs from the research requirement.");
    }

    [MenuItem("Echi/Check Tutorial Play Loop")]
    public static void Begin() { Begin(false); }

    [MenuItem("Echi/Check Village Expansion Play Loop")]
    public static void BeginExpansion() { Begin(true); }

    private static void Begin(bool expansion)
    {
        if (File.Exists(Request)) File.Delete(Request);
        if (File.Exists(ExpansionRequest)) File.Delete(ExpansionRequest);
        if (SessionState.GetBool(Running, false)) return;
        var active = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
            active.isDirty || string.IsNullOrEmpty(active.path))
        {
            File.WriteAllText(Result, "BLOCKED: exit Play mode and save the single open scene before running this check.");
            return;
        }
        SessionState.SetString(PreviousScene, active.path);
        SessionState.SetBool(Expansion, expansion);
        SessionState.SetBool(Running, true);
        SessionState.SetBool(Restoring, false);
        startedAt = 0;
        founded = false;
        candidateIndex = 0;
        village = null;
        if (active.path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
        File.WriteAllText(Result, "RUNNING");
        EditorApplication.EnterPlaymode();
    }

    public static void CheckBatch()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool("Echi.TutorialPlayValidation.Batch", true);
        Begin();
    }

    private static void Advance()
    {
        if (startedAt == 0)
        {
            startedAt = EditorApplication.timeSinceStartup;
            startedSimulationAt = Time.time;
            previousTimeScale = Time.timeScale;
            world = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>();
            village = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            if (world == null || village == null || Camera.main == null)
                throw new InvalidOperationException("The island scene has no world, village bootstrap or camera.");
            tutorial = village.GetComponent<VillageTutorial>();
            if (tutorial == null) throw new InvalidOperationException("The bootstrap did not install its tutorial.");
            // Regress the player's reported thirteen-house village on the same terrain seed.
            center = SessionState.GetBool(Expansion, false) ? new Vector2(20.5f, 8.5f) :
                (Vector2)Camera.main.transform.position;
            sceneHandle = village.gameObject.scene.handle;
            Time.timeScale = SessionState.GetBool(Expansion, false) ? 15f : 10f;
        }
        var simulatedSeconds = Time.time - startedSimulationAt;
        if (EditorApplication.timeSinceStartup - startedAt > 180 ||
            simulatedSeconds > (SessionState.GetBool(Expansion, false) ? 1800 : 600))
        {
            Finish("FAIL: opening loop timed out; stage=" + tutorial.Stage +
                ", founded=" + founded + ", simulation seconds=" + simulatedSeconds +
                (village.Resources == null ? "" : ", food=" + village.Resources.StoredFood +
                ", food delivered=" + village.Resources.TotalFoodDeposited +
                ", wood delivered=" + village.Resources.TotalDeposited +
                ", pebbles delivered=" + village.Resources.TotalPebblesDeposited +
                ", housing=" + village.HousingStatus + DescribeWorkers()));
            return;
        }
        if (!founded)
        {
            // Test ordinary placement, not DebugStartVillage or debug supplies. Spread searches over frames.
            const int diameter = 65;
            for (var trial = 0; trial < 16; trial++)
            {
                if (candidateIndex >= diameter * diameter)
                    throw new InvalidOperationException("No valid campfire location within 32 cells of the initial camera.");
                var index = candidateIndex++;
                // First try the suggested center, then scan nearby land.
                var offset = index == 0 ? Vector2.zero :
                    new Vector2((index - 1) % diameter - 32, (index - 1) / diameter - 32);
                if (!world.TryGetCampfireLocation(center + offset, out var location)) continue;
                if (!village.TryFoundVillage(location))
                    throw new InvalidOperationException("A validated ordinary campfire could not found the village.");
                CheckFoundingPebbles(location);
                ledger = village.Resources;
                population = village.Population;
                if (population.Current != 3 || population.Capacity != 0 || !village.Jobs.TrySetAssignments(1, 1, 1, 0))
                    throw new InvalidOperationException("The village must start with three unhoused residents able to accept three jobs.");
                founded = true;
                break;
            }
            return;
        }
        if (village.CompletedHouseCount <= 3 && population.Current != 3)
            throw new InvalidOperationException("A resident arrived before the fourth house.");
        if (village.ActiveHouseCount > 1 || population.Capacity != village.CompletedHouseCount ||
            village.Jobs.Workers.Count != population.Current)
            throw new InvalidOperationException("Housing must build one site at a time and keep real beds and workers consistent.");
        // Three founders first cover food, wood and construction. Reassign after a fourth arrival.
        if (population.Current >= 4 && !village.Jobs.TrySetAssignments(1, 1, 1, 1))
            throw new InvalidOperationException("The fourth resident could not join pebble gathering.");
        // This opening check ends before upgrades. DevelopmentPlayValidation follows the guide to harvest.
        if (tutorial.Stage < TutorialStage.Masonry) return;
        var targetHomes = SessionState.GetBool(Expansion, false) ? 20 : 5;
        // Exercise real clearing and construction beyond current population demand, without debug supplies.
        if (targetHomes > 5 && village.ActiveHouseCount == 0 && village.CompletedHouseCount < targetHomes &&
            ledger.StoredWood >= ConstructionSite.WoodCost)
            village.TryStartHouseConstruction();
        // Continue beyond the guide: later homes must remain accessible to builders too.
        if (village.CompletedHouseCount < targetHomes) return;
        if (tutorial.WasSkipped || village.CompletedHouseCount < 4 || population.Current < 4 ||
            ledger.TotalFoodDeposited == 0 || !village.Research.PrimitiveToolsUnlocked)
            throw new InvalidOperationException("The guide completed without all real opening milestones.");
        if (village.gameObject.scene.handle != sceneHandle || village.Resources != ledger || village.Population != population)
            throw new InvalidOperationException("The tutorial replaced its scene or village systems.");
        var expectedHouse = Resources.Load<Sprite>("Buildings/wood_straw_house");
        var hasFinishedArt = false;
        var houseBounds = new System.Collections.Generic.List<Bounds>();
        foreach (var site in UnityEngine.Object.FindObjectsByType<ConstructionSite>(FindObjectsSortMode.None))
        {
            if (!site.IsComplete) continue;
            var renderer = site.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null && renderer.transform == site.transform)
                throw new InvalidOperationException("House artwork must be separate from the logical lot.");
            if (renderer != null && renderer.transform.localPosition != new Vector3(site.VisualOffset.x, site.VisualOffset.y, 0f))
                throw new InvalidOperationException("House artwork lost its fixed visual offset.");
            if (renderer != null)
            {
                foreach (var bounds in houseBounds)
                    if (bounds.Intersects(renderer.bounds))
                        throw new InvalidOperationException("House artwork overlaps after visual jitter.");
                houseBounds.Add(renderer.bounds);
            }
            if (renderer != null && renderer.sprite == expectedHouse && expectedHouse != null &&
                renderer.color == Color.white && site.transform.localScale == Vector3.one) hasFinishedArt = true;
        }
        if (!hasFinishedArt) throw new InvalidOperationException("No completed house displays the production wood-and-straw sprite.");
        var pathMap = GameObject.Find("Path").GetComponent<Tilemap>();
        var fireCell = world.GroundTilemap.WorldToCell(village.VillageCenter);
        foreach (var cell in AutomaticVillageLayout.GetCampfireRing(fireCell))
            if (!pathMap.HasTile(cell)) throw new InvalidOperationException("The campfire perimeter road has a gap.");
        if (pathMap.HasTile(fireCell)) throw new InvalidOperationException("Roads must not cover the fire itself.");
        var occupied = (System.Collections.Generic.HashSet<Vector3Int>)typeof(PrototypeBootstrap)
            .GetField("reservedHouseCells", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .GetValue(village);
        if (occupied.Count != village.HouseCount)
            throw new InvalidOperationException("Each actual house must reserve exactly one tile.");
        foreach (var cell in occupied)
        {
            var others = new System.Collections.Generic.HashSet<Vector3Int>(occupied);
            others.Remove(cell);
            if (!AutomaticVillageLayout.HasHouseSpacing(cell, others))
                throw new InvalidOperationException("Real houses violate their visual spacing.");
        }
        Finish("PASS: normal village placement, real food and research deliveries, " + targetHomes + " completed homes and fourth resident; " +
            "same scene and systems; simulation seconds=" + simulatedSeconds.ToString("F1"));
    }

    private static void Finish(string result)
    {
        Time.timeScale = previousTimeScale;
        File.WriteAllText(Result, result);
        if (result.StartsWith("PASS")) Debug.Log("Tutorial play loop: " + result);
        else Debug.LogError("Tutorial play loop: " + result);
        SessionState.SetBool(Restoring, true);
        EditorApplication.ExitPlaymode();
    }

    private static string DescribeWorkers()
    {
        var result = "";
        const System.Reflection.BindingFlags hidden =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        foreach (var worker in village.Jobs.Workers)
        {
            var movement = worker.GetComponent<WorkerMovement>();
            result += "\n" + worker.name + ": " + worker.DebugStatus + ", position=" + worker.transform.position +
                ", target=" + typeof(WorkerController).GetField("targetPosition", hidden).GetValue(worker) +
                ", unreachable=" + movement.Unreachable + ", routes=" + movement.RoutesPlanned;
        }
        return result;
    }
}
