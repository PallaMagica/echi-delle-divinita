using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class VillageResourceValidation
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    [InitializeOnLoadMethod]
    private static void Install() { EditorApplication.update += CheckRequest; }
    private static void CheckRequest()
    {
        const string request = "Temp/validate-village-resources";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try { Check(); File.WriteAllText("Temp/village-resources-validation-result.txt", "PASS"); }
        catch (Exception exception)
        { File.WriteAllText("Temp/village-resources-validation-result.txt", exception.ToString()); Debug.LogException(exception); }
    }
    private static void CheckStartingCoasts()
    {
        // Sample a coarse grid across the initial overview, before any chunks load.
        for (var i = 0; i < 10; i++)
        {
            var terrain = new BiomeSampler(i * 9973, 480, 96, 240, 150, .4f, .6f);
            int sea = 0, shallows = 0, grassOrForest = 0;
            for (var y = -256; y < 256; y += 16)
            for (var x = -448; x < 448; x += 16)
            {
                var biome = terrain.Sample(x, y);
                if (biome == 0) sea++;
                if (biome == 1) shallows++;
                if (biome == 5 || biome == 6) grassOrForest++;
            }
            Require(sea >= 10 && shallows >= 10 && grassOrForest >= 448,
                "starting overview has sea, shallows and inland terrain for seed " + i * 9973);
        }
    }

    [MenuItem("Echi/Check Village Resources")]
    public static void Check()
    {
        CheckStartingCoasts();
        var berries = new FoodSource(Vector3Int.zero, Vector2.zero, 2, true) { Loaded = true };
        Require(berries.Reserve(1) && berries.Harvest(1), "first berry harvested");
        Require(berries.Reserve(1) && berries.Harvest(1), "berry depleted");
        Require(!berries.AdvanceRegrowth(59) && berries.Remaining == 0, "no instant regrowth");
        berries.Loaded = false;
        Require(berries.AdvanceRegrowth(1) && berries.Remaining == 1, "unloaded berry grows gradually");
        Require(!berries.Reserve(1), "unloaded berries cannot be reserved");
        Require(berries.AdvanceRegrowth(90) && berries.Remaining == 2, "regrowth capped at initial capacity");
        berries.Loaded = true;
        Require(berries.Reserve(1) && berries.Harvest(1), "reloaded stock harvestable");
        Require(!berries.AdvanceRegrowth(59), "no banked growth at full capacity");
        berries.ClearPermanently();
        Require(!berries.AdvanceRegrowth(1000) && berries.Remaining == 0 && berries.Owner == 0,
            "construction permanently prevents regrowth and releases owner");
        var mushrooms = new FoodSource(Vector3Int.one, Vector2.one, 1) { Loaded = true };
        Require(mushrooms.Reserve(1) && mushrooms.Harvest(1) && !mushrooms.AdvanceRegrowth(1000),
            "mushrooms remain finite");

        var slowBerries = new FoodSource(Vector3Int.zero, Vector2.zero, 1, true, 90f) { Loaded = true };
        Require(slowBerries.Reserve(1) && slowBerries.Harvest(1), "custom berry depleted");
        Require(!slowBerries.AdvanceRegrowth(89), "custom growth interval respected");
        Require(slowBerries.AdvanceRegrowth(1) && slowBerries.Remaining == 1, "custom growth threshold");

        var root = new GameObject("Village resource validation");
        root.SetActive(false);
        root.AddComponent<Grid>();
        Tile tile = null;
        try
        {
            var world = root.AddComponent<InfiniteBiomeWorld>();
            var mapObject = new GameObject("Validation decoration map");
            mapObject.transform.SetParent(root.transform);
            var map = mapObject.AddComponent<Tilemap>();
            typeof(InfiniteBiomeWorld).GetField("initialized", Hidden).SetValue(world, true);
            typeof(InfiniteBiomeWorld).GetField("decorationTilemap", Hidden).SetValue(world, map);
            var sources = (Dictionary<Vector3Int, FoodSource>)typeof(InfiniteBiomeWorld).GetField("foodSources", Hidden).GetValue(world);
            var tiles = (Dictionary<Vector3Int, TileBase>)typeof(InfiniteBiomeWorld).GetField("berryTiles", Hidden).GetValue(world);
            Require(world.ReserveStone(Vector2.zero, 1) == null && world.FoodSearchMisses == 0,
                "stone search excluded from food telemetry");
            Require(world.ReserveFood(Vector2.zero, 1) == null && world.FoodSearchMisses == 1 && world.FoodSearchAttempts == 1,
                "empty food search counted once");
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = "plants_berry_bush";
            typeof(InfiniteBiomeWorld).GetField("seed", Hidden).SetValue(world, 1234);
            Require(world.ChooseSeed() == 1234 && world.ChooseSeed() == 1234, "fixed seed reproducible");
            typeof(InfiniteBiomeWorld).GetField("seedChosen", Hidden).SetValue(world, false);
            typeof(InfiniteBiomeWorld).GetField("randomizeSeedOnPlay", Hidden).SetValue(world, true);
            var actualSeed = world.ChooseSeed();
            Require(actualSeed >= 0 && world.ChooseSeed() == actualSeed, "random seed selected only once");
            // The overview must classify unloaded coordinates with the same sampler as the world.
            var sampler = new BiomeSampler(1234, 480, 96, 240, 150, .56f, .76f);
            typeof(InfiniteBiomeWorld).GetField("baseTilemap", Hidden).SetValue(world, map);
            typeof(InfiniteBiomeWorld).GetField("sampler", Hidden).SetValue(world, sampler);
            typeof(InfiniteBiomeWorld).GetField("generateFiniteMap", Hidden).SetValue(world, false);
            foreach (var point in new[] { new Vector2(0, 0), new Vector2(-217, 153), new Vector2(900, -450) })
            {
                var cell = map.WorldToCell(point);
                Require(world.TrySampleMapBiome(point, out var biome) && biome == sampler.Sample(cell.x, cell.y),
                    "overview uses the world sampler at " + point);
            }
            typeof(InfiniteBiomeWorld).GetField("viewerChunk", Hidden).SetValue(world, new Vector2Int(100, 100));
            typeof(InfiniteBiomeWorld).GetField("villageChunk", Hidden).SetValue(world, Vector2Int.zero);
            typeof(InfiniteBiomeWorld).GetField("hasVillageChunk", Hidden).SetValue(world, true);
            var within = typeof(InfiniteBiomeWorld).GetMethod("IsWithinDistance", Hidden);
            Require((bool)within.Invoke(world, new object[] { new Vector2Int(1, 0), 2 }) &&
                (bool)within.Invoke(world, new object[] { new Vector2Int(101, 100), 2 }) &&
                !(bool)within.Invoke(world, new object[] { new Vector2Int(50, 50), 2 }),
                "streaming retains village and viewer areas without loading the gap");
            var source = new FoodSource(Vector3Int.zero, Vector2.zero, 1, true) { Loaded = true };
            sources.Add(source.Cell, source);
            tiles.Add(source.Cell, tile);
            map.SetTile(source.Cell, tile);
            Require(source.Reserve(1) && world.HarvestFood(source, 1), "world berry harvest");
            Require(world.FoodHarvested == 1, "harvest telemetry counted once");
            Require(world.GetFoodAvailability(Vector2.zero).loadedStock == 0, "stock telemetry reflects depletion");
            Require(!map.HasTile(source.Cell) && source.Loaded && source.Regrows, "harvest hides berry without clearing it");
            var update = typeof(InfiniteBiomeWorld).GetMethod("UpdateBerryRegrowth", Hidden);
            source.Loaded = false;
            update.Invoke(world, new object[] { 60f });
            Require(world.FoodRegrown == 1, "unloaded regrowth counted");
            Require(source.Remaining == 1 && !map.HasTile(source.Cell), "offscreen growth never paints unloaded chunks");
            source.Loaded = true;
            Require(source.Reserve(1) && source.Harvest(1), "retained offscreen berry stock");
            update.Invoke(world, new object[] { 60f });
            Require(map.GetTile(source.Cell) == tile, "loaded berry sprite returns with growth");
            Require(source.Reserve(1) && world.HarvestFood(source, 1), "deplete before building");
            world.ReserveFarmland(new[] { source.Cell });
            Require(world.IsFarmlandCell(source.Cell), "field footprint reserved");
            update.Invoke(world, new object[] { 300f });
            Require(!source.Regrows && !map.HasTile(source.Cell), "house reservation suppresses invisible bush");
            var cleared = new FoodSource(Vector3Int.right, Vector2.right, 1, true) { Loaded = true };
            sources.Add(cleared.Cell, cleared);
            tiles.Add(cleared.Cell, tile);
            cleared.Reserve(1); cleared.Harvest(1);
            world.TryClearDecoration(cleared.Cell);
            Require(!cleared.Regrows && !cleared.AdvanceRegrowth(300), "clearing empty cell prevents berry reappearance");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            if (tile != null) UnityEngine.Object.DestroyImmediate(tile);
        }
        Debug.Log("Village resource validation passed: gradual regrowth, unloaded stock, finite mushrooms and permanent building clears.");
    }
    [MenuItem("Echi/Check Food Across Seeds")]
    public static void CheckSeedStarts()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Save the scene and exit Play mode before checking seeds.");
        var setup = UnityEditor.SceneManagement.EditorSceneManager.GetSceneManagerSetup();
        var rows = new System.Text.StringBuilder("seed,start_found,x,y,known_sources,loaded_stock,nearby_stock\n");
        try
        {
            foreach (var seed in new[] { 1234, 42, 98765, 2026, 731 })
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/IslandBiomeDemo.unity");
                var world = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>();
                typeof(InfiniteBiomeWorld).GetField("seed", Hidden).SetValue(world, seed);
                typeof(InfiniteBiomeWorld).GetField("randomizeSeedOnPlay", Hidden).SetValue(world, false);
                Require(world.TryFindVillageStart(Vector2.zero, out var start), "start found for seed " + seed);
                Require(world.TryFindVillageStart(Vector2.zero, out var repeated) && repeated == start,
                    "repeatable start for seed " + seed);
                var generate = typeof(InfiniteBiomeWorld).GetMethod("GenerateChunk", Hidden);
                var center = new Vector2Int(Mathf.FloorToInt(start.x / 32), Mathf.FloorToInt(start.y / 32));
                for (var y = -1; y <= 1; y++)
                for (var x = -1; x <= 1; x++)
                    generate.Invoke(world, new object[] { center + new Vector2Int(x, y) });
                var food = world.GetFoodAvailability(start);
                if (seed == 1234) CheckLandscape(world);
                rows.AppendLine(string.Join(",", seed, true,
                    start.x.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    start.y.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    food.knownSources, food.loadedStock, food.nearbyStock));
            }
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/food-seeds.csv", rows.ToString());
            Debug.Log("Food seed validation PASS: five repeatable starts; food availability in Temp/food-seeds.csv");
        }
        finally
        {
            if (setup.Length > 0 && !string.IsNullOrEmpty(setup[0].path))
                UnityEditor.SceneManagement.EditorSceneManager.RestoreSceneManagerSetup(setup);
            else UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);
        }
    }
    private static void CheckLandscape(InfiniteBiomeWorld world)
    {
        var motion = typeof(InfiniteBiomeWorld).GetField("landscape", Hidden).GetValue(world);
        var draw = motion.GetType().GetMethod("Draw", Hidden);
        var camera = Camera.main;
        var tree = world.HarvestableTrees[0];
        var renderer = tree.GetComponent<SpriteRenderer>();
        var original = renderer.sprite;
        var position = tree.transform.position;
        var wood = tree.Remaining;
        var sheet = Resources.Load<Texture2D>("landscape_motion");
        Require(sheet != null && sheet.width == 160 && sheet.height == 432 &&
            sheet.filterMode == FilterMode.Point && sheet.mipmapCount == 1, "crisp motion frames");
        camera.orthographicSize = 5;
        camera.transform.position = position + Vector3.back * 10;
        void Draw(float time, float hour = 12, Vector2? village = null) =>
            draw.Invoke(motion, new object[] { camera, time, hour, village });
        var moved = false;
        for (int tick = 0; tick < 64; tick++)
        {
            Draw(tick / 8f);
            if (renderer.sprite == original) continue;
            var pose = renderer.sprite;
            moved = true;
            Require(pose.texture == sheet && pose.pivot == new Vector2(10, 0) &&
                tree.transform.position == position && tree.Remaining == wood, "wind preserves roots and resources");
            Draw(tick / 8f);
            Require(renderer.sprite == pose, "paused wind stays still");
            camera.transform.position += Vector3.right * 1000;
            Draw(tick / 8f);
            camera.transform.position -= Vector3.right * 1000;
            Draw(tick / 8f);
            Require(renderer.sprite == pose, "wind follows world coordinates after panning");
            break;
        }
        Require(moved, "a gust reaches the canopy");
        camera.orthographicSize = 14;
        var seen = new HashSet<int>();
        for (int tick = 80; tick < 144; tick++)
        {
            bool night = tick >= 112;
            Draw(tick / 8f, night ? 22 : 12, position);
            foreach (var item in world.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!item.enabled || item.name != "Landscape detail") continue;
                int row = 26 - (int)item.sprite.rect.y / 16;
                if (row < 23)
                {
                    Require(item.color == Color.white, "reused terrain details regain full opacity");
                    continue;
                }
                Require(night == (row == 25), "fireflies at night, butterflies and swallows by day");
                seen.Add(row);
                var location = item.transform.position;
                var sprite = item.sprite;
                Draw(tick / 8f, night ? 22 : 12, position);
                Require(item.transform.position == location && item.sprite == sprite, "paused wildlife stays still");
            }
        }
        Require(seen.SetEquals(new[] { 23, 24, 25, 26 }), "both butterfly colors, fireflies and flock visible");
        camera.orthographicSize = 5;
        motion.GetType().GetMethod("Hide", Hidden).Invoke(motion, null);
        foreach (var item in world.GetComponentsInChildren<SpriteRenderer>())
            if (item.name == "Landscape detail") Require(!item.enabled, "regional map hides details");

        // A separate patch on the coast exercises negative chunk coordinates and unloading.
        // Find an actual water/land boundary even when terrain generation changes.
        var coast = Vector2Int.zero;
        var shore = Vector3.zero;
        for (int y = -512; y < -96 && coast == Vector2Int.zero; y += 16)
        for (int x = 96; x < 512; x++)
        {
            if (x % 32 < 7 || x % 32 > 24) continue;
            var point = world.GroundTilemap.GetCellCenterWorld(new Vector3Int(x, y + 8));
            if (!world.TrySampleMapBiome(point, out int water) || water >= 2 ||
                !world.TrySampleMapBiome(point + Vector3.right, out int land) || land < 2) continue;
            shore = point;
            coast = new Vector2Int(x / 32, Mathf.FloorToInt((y + 8) / 32f));
            break;
        }
        Require(coast != Vector2Int.zero, "coastal test patch found");
        typeof(InfiniteBiomeWorld).GetMethod("GenerateChunk", Hidden).Invoke(world, new object[] { coast });
        camera.transform.position = shore + Vector3.back * 10;
        var foam = new HashSet<Sprite>();
        var reflections = new HashSet<Sprite>();
        for (int tick = 0; tick < 64; tick++)
        {
            Draw(tick / 8f);
            foreach (var item in world.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!item.enabled || item.name != "Landscape detail") continue;
                var row = 26 - (int)item.sprite.rect.y / 16;
                if (row < 14) foam.Add(item.sprite);
                if (row == 14) reflections.Add(item.sprite);
            }
        }
        Require(foam.Count >= 8 && reflections.Count == 8, "shoreline foam and water reflections animate");
        motion.GetType().GetMethod("Remove", Hidden).Invoke(motion, new object[] { coast });
        Draw(0);
        foreach (var item in world.GetComponentsInChildren<SpriteRenderer>())
            if (item.name == "Landscape detail") Require(!item.enabled, "unloaded coast leaves no floating details");
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("Village resources: " + message); }
}
