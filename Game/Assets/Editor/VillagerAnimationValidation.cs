using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class VillagerAnimationValidation
{
    [InitializeOnLoadMethod]
    private static void Install() { EditorApplication.update += CheckRequest; }
    private static void CheckRequest()
    {
        const string request = "Temp/validate-villager-animations";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try { Check(); File.WriteAllText("Temp/villager-animation-result.txt", "PASS"); }
        catch (Exception exception)
        {
            File.WriteAllText("Temp/villager-animation-result.txt", exception.ToString());
            Debug.LogException(exception);
        }
    }

    [MenuItem("Echi/Check Villager Animations")]
    public static void Check()
    {
        var freshSettings = new TextureImporterSettings { textureShape = TextureImporterShape.TextureCube };
        ArtPngImportSettings.ConfigureVillagerSettings(freshSettings);
        Require(freshSettings.textureType == TextureImporterType.Sprite &&
            freshSettings.textureShape == TextureImporterShape.Texture2D &&
            freshSettings.spriteMode == (int)SpriteImportMode.Single && freshSettings.spritePixelsPerUnit == 16 &&
            freshSettings.spritePivot == new Vector2(.5f, 1f / 16f), "fresh settings cannot turn PNG frames into cubemaps");
        foreach (var clip in new[] { "idle", "walk", "wood", "stone", "food" })
        for (var frame = 0; frame < (clip == "idle" ? 6 : 4); frame++)
        {
            var name = clip + "_" + frame;
            var sprite = Resources.Load<Sprite>("VillagerPng/" + name);
            Require(sprite != null && sprite.rect.size == new Vector2(16, 16) && sprite.pixelsPerUnit == 16,
                "PNG frame and native pixel scale: " + name);
            Require(sprite.pivot == new Vector2(8, 1), "fixed feet pivot: " + name);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
            Require(importer.textureType == TextureImporterType.Sprite &&
                importer.textureShape == TextureImporterShape.Texture2D &&
                importer.spriteImportMode == SpriteImportMode.Single, "loadable 2D sprite import: " + name);
            Require(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
                importer.textureCompression == TextureImporterCompression.Uncompressed, "crisp import: " + name);
        }
        foreach (var clip in new[] { "era_idle", "era_walk", "era_wood", "era_stone", "era_food",
            "farmer_idle", "farmer_walk", "farmer_prepare", "farmer_sow", "farmer_harvest" })
        for (var frame = 0; frame < (clip.EndsWith("_idle") ? 6 : 4); frame++)
        {
            var name = clip + "_" + frame;
            var sprite = Resources.Load<Sprite>("VillagerPng/" + name);
            Require(sprite != null && sprite.rect.size == new Vector2(16, 16) && sprite.pixelsPerUnit == 16 &&
                sprite.pivot == new Vector2(8, 1), "era and farmer frame with fixed feet: " + name);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
            Require(importer.textureType == TextureImporterType.Sprite && importer.textureShape == TextureImporterShape.Texture2D &&
                importer.spriteImportMode == SpriteImportMode.Single && importer.filterMode == FilterMode.Point &&
                !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed,
                "crisp era and farmer sprite: " + name);
        }
        var root = new GameObject("Villager animation validation");
        try
        {
            var renderer = root.AddComponent<SpriteRenderer>();
            var visual = root.AddComponent<VillagerVisual>();
            Invoke(visual, "Awake"); // Editor checks do not run MonoBehaviour lifecycle callbacks.
            CheckAgeClips();
            CheckReactions();
            var resolve = typeof(VillagerVisual).GetMethod("ResolveFrames", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (var item in new[] {
                new { Activity = VillagerActivity.PrepareField, Clip = "farmer_prepare" },
                new { Activity = VillagerActivity.SowField, Clip = "farmer_sow" },
                new { Activity = VillagerActivity.HarvestField, Clip = "farmer_harvest" } })
            {
                var frames = (Sprite[])resolve.Invoke(null, new object[] { item.Activity, true, true });
                Require(frames.Length == 4 && frames[0] == Resources.Load<Sprite>("VillagerPng/" + item.Clip + "_0") &&
                    frames[0] != frames[1], "farm activity selects its own animation: " + item.Activity);
            }
            var farmerIdle = (Sprite[])resolve.Invoke(null, new object[] { VillagerActivity.Idle, true, true });
            var eraIdle = (Sprite[])resolve.Invoke(null, new object[] { VillagerActivity.Idle, false, true });
            var firstEraIdle = (Sprite[])resolve.Invoke(null, new object[] { VillagerActivity.Idle, false, false });
            Require(farmerIdle[0] == Resources.Load<Sprite>("VillagerPng/farmer_idle_0") &&
                eraIdle[0] == Resources.Load<Sprite>("VillagerPng/era_idle_0") &&
                firstEraIdle[0] == Resources.Load<Sprite>("VillagerPng/idle_0"), "correct appearance for era and job");
            var worker = root.AddComponent<WorkerController>();
            var jobs = root.AddComponent<VillageJobCoordinator>();
            var special = root.AddComponent<VillageSpecialWork>();
            jobs.RegisterWorker(worker); Set(worker, "coordinator", jobs); Set(worker, "specialWork", special);
            Require(jobs.TrySetAssignments(0, 0, 0, 0, 1, 0), "assign farmer");
            foreach (var item in new[] {
                new { Stage = "Preparation", Activity = VillagerActivity.PrepareField },
                new { Stage = "Sowing", Activity = VillagerActivity.SowField },
                new { Stage = "Harvesting", Activity = VillagerActivity.HarvestField } })
            {
                Set(special, "<Activity>k__BackingField", item.Stage);
                Require(worker.VisualWork == item.Activity, "actual crop work selects " + item.Activity);
            }
            Require(jobs.TrySetAssignments(0, 0, 0, 0, 0, 0) && worker.VisualWork == VillagerActivity.Idle,
                "unassigned farmer does not keep a stale farm animation");
            CheckCityCharacters(visual, worker, jobs, renderer);
            var food = root.AddComponent<FoodGathering>();
            var stone = root.AddComponent<StoneGathering>();
            Set(worker, "foodGathering", food); Set(worker, "stoneGathering", stone);
            Require(visual.HasArtwork && worker.VisualWork == VillagerActivity.Idle, "idle uses PNG artwork");
            var foodSource = new FoodSource(Vector3Int.zero, Vector2.right, 6) { Loaded = true };
            foodSource.Reserve(food.GetInstanceID()); Set(food, "source", foodSource);
            Require(!food.IsGathering, "a reserved source is not an active gathering animation");
            Set(food, "timer", .1f);
            Require(worker.VisualWork == VillagerActivity.GatherFood, "animate food only during actual work");
            Set(food, "cargo", 1);
            Require(worker.VisualWork == VillagerActivity.Idle, "carrying food is not gathering");
            Set(food, "cargo", 0); foodSource.Loaded = false;
            Require(worker.VisualWork == VillagerActivity.Idle, "unloaded food stops work animation");
            foreach (var kind in new[] { StoneSourceKind.Pebbles, StoneSourceKind.Rock })
            {
                var source = new StoneSource(Vector3Int.one, Vector2.one, 4, kind) { Loaded = true };
                source.Reserve(stone.GetInstanceID()); Set(stone, "source", source); Set(stone, "timer", .1f);
                Require(worker.VisualWork == (kind == StoneSourceKind.Pebbles ?
                    VillagerActivity.GatherPebbles : VillagerActivity.MineStone), "hands for pebbles, pick for rocks");
                source.Release(stone.GetInstanceID());
                Require(worker.VisualWork == VillagerActivity.Idle, "released reservation stops animation");
            }
            Set(worker, "<State>k__BackingField", WorkerState.Gathering);
            Require(worker.VisualWork == VillagerActivity.ChopWood, "tree gathering uses chopping");
            Set(worker, "<State>k__BackingField", WorkerState.MoveToResource);
            Require(worker.VisualWork == VillagerActivity.Idle, "travel state does not play work gestures");
            Set(worker, "<State>k__BackingField", WorkerState.Clearing);
            Set(worker, "preparationWasTree", true);
            Require(worker.VisualWork == VillagerActivity.ChopWood, "clearing a tree uses chopping");
            Set(worker, "preparationWasTree", false);
            Require(worker.VisualWork == VillagerActivity.Idle, "clearing plants does not invent an axe job");
            var lot = root.AddComponent<ConstructionSite>();
            lot.Initialize(root.AddComponent<ResourceLedger>(), null);
            lot.ConfigureBuilding(VillageBuilding.House, 0, 0);
            Set(worker, "construction", lot);
            Set(worker, "<State>k__BackingField", WorkerState.Building);
            Require(lot.TryClaimBuilder(worker.WorkerId) && lot.TryStart(worker.WorkerId) &&
                worker.VisualWork == VillagerActivity.Build, "the assigned builder uses a hammer");
            lot.ReleaseBuilder(worker.WorkerId);
            Require(worker.VisualWork == VillagerActivity.Idle, "releasing the site stops the hammer");
            var originalPosition = root.transform.position;
            foreach (VillagerActivity activity in Enum.GetValues(typeof(VillagerActivity)))
            {
                Set(visual, "<Activity>k__BackingField", activity);
                Set(visual, "facingRight", true); Set(visual, "animationTime", 0f); Invoke(visual, "RenderFrame");
                var first = renderer.sprite;
                if (activity == VillagerActivity.Idle)
                {
                    Set(visual, "animationTime", .21f); Invoke(visual, "RenderFrame");
                    Require(renderer.sprite == first, "idle holds each pose longer than a work gesture");
                }
                Set(visual, "animationTime", activity == VillagerActivity.Idle ? .46f : .21f);
                Invoke(visual, "RenderFrame");
                Require(renderer.sprite != null && renderer.sprite != first,
                    "timed animation advances frames: " + activity);
                var impact = root.transform.Find("Work impact")?.GetComponent<SpriteRenderer>();
                var row = activity == VillagerActivity.ChopWood || activity == VillagerActivity.Build ? 2 :
                    activity == VillagerActivity.MineStone ? 1 : activity == VillagerActivity.PrepareField ? 0 : -1;
                Require((impact != null && impact.enabled) == (row >= 0), "impact only on tool contact: " + activity);
                if (activity == VillagerActivity.Idle)
                {
                    Set(visual, "animationTime", 2.41f); Invoke(visual, "RenderFrame");
                    Require(renderer.sprite == first, "idle loops after 2.4 seconds");
                }
                Set(visual, "facingRight", false); Invoke(visual, "RenderFrame");
                Require(renderer.flipX && root.transform.position == originalPosition,
                    "mirroring changes artwork without moving the worker");
                if (row >= 0)
                {
                    for (var frame = 0; frame < 4; frame++)
                    {
                        Set(visual, "animationTime", .21f + frame * .05f); Invoke(visual, "RenderFrame");
                        Require(impact.enabled && impact.flipX && impact.sprite.rect == new Rect(frame * 24, row * 12, 24, 12) &&
                            impact.sprite.pivot == new Vector2(8, 1) && impact.sprite.pixelsPerUnit == 16 &&
                            impact.sprite.texture.filterMode == FilterMode.Point, "mirrored pixel impact: " + activity);
                    }
                    Set(visual, "animationTime", .41f); Invoke(visual, "RenderFrame");
                    Require(!impact.enabled, "impact clears after contact: " + activity);
                }
            }
            Set(visual, "<Activity>k__BackingField", VillagerActivity.Idle);
            var phases = new[] { 0f, .449f, .451f, .799f, .801f, 1.099f, 1.101f, 1.449f, 1.451f, 1.699f, 1.701f, 2.399f, 2.401f };
            var expected = new[] { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 0 };
            for (var i = 0; i < phases.Length; i++)
            {
                Set(visual, "animationTime", phases[i]); Invoke(visual, "RenderFrame");
                Require(renderer.sprite == Resources.Load<Sprite>("VillagerPng/idle_" + expected[i]),
                    "idle matches the approved preview timing at " + phases[i]);
            }
            visual.Initialize(0); Invoke(visual, "RenderFrame");
            var firstPhase = renderer.sprite;
            visual.Initialize(1); Invoke(visual, "RenderFrame");
            Require(renderer.sprite != firstPhase, "villagers do not all breathe in sync");
            CheckCargo(visual, worker, stone, food, special);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log("Villager animation validation PASS: PNG frames, feet pivots, actual work, timing and mirroring.");
    }

    private static void CheckCityCharacters(VillagerVisual visual, WorkerController worker,
        VillageJobCoordinator jobs, SpriteRenderer renderer)
    {
        var sheet = Resources.Load<Texture2D>("city_characters");
        var assign = typeof(VillageJobCoordinator).GetMethod("SetTrade", BindingFlags.Instance | BindingFlags.NonPublic);
        Set(visual, "worker", worker);
        foreach (var (trade, row) in new[] { (Trade.Merchant, 0), (Trade.Doctor, 1), (Trade.Explorer, 2),
            (Trade.Smith, 3), (Trade.Porter, 4), (Trade.CraftPorter, 4) })
        {
            Require((bool)assign.Invoke(jobs, new object[] { trade, true }), "assign " + trade);
            void Pose(VillagerActivity activity, float time, int column)
            {
                Set(visual, "<Activity>k__BackingField", activity);
                Set(visual, "animationTime", time);
                Invoke(visual, "RenderFrame");
                Require(renderer.sprite.texture == sheet &&
                    renderer.sprite.rect == new Rect(16 * column, 16 * (5 - row), 16, 16),
                    $"{trade} {activity} column {column}");
            }
            Pose(VillagerActivity.Idle, 0, 0);
            Pose(VillagerActivity.Walk, .13f, 5);
            if (trade == Trade.Explorer) Pose(VillagerActivity.Idle, 5.25f, 9);
            else
            {
                Set(worker, "<ActiveTrade>k__BackingField", trade);
                Pose(row == 4 ? VillagerActivity.Walk : VillagerActivity.Idle, 0, 8);
                Set(worker, "<ActiveTrade>k__BackingField", Trade.None);
            }
            Pose(VillagerActivity.Idle, 0, 0);
            Require((bool)assign.Invoke(jobs, new object[] { trade, false }), "release " + trade);
        }
        Invoke(visual, "RenderFrame");
        Require(renderer.sprite.texture != sheet, "remove uniform on reassignment");
    }

    private static void CheckCargo(VillagerVisual visual, WorkerController worker, StoneGathering stone,
        FoodGathering food, VillageSpecialWork special)
    {
        Set(visual, "worker", worker);
        Set(visual, "facingRight", true);
        Set(visual, "<Activity>k__BackingField", VillagerActivity.Walk);
        Set(visual, "animationTime", 0f);
        var root = visual.transform;
        SpriteRenderer CheckColumn(int column)
        {
            Invoke(visual, "RenderFrame");
            var item = root.Find("Carried goods").GetComponent<SpriteRenderer>();
            Require(item.enabled && item.sprite.rect == new Rect(8 * column, 0, 8, 8) &&
                item.sprite.texture.width == 37 * 8 && item.sprite.texture.height == 8 &&
                item.sprite.texture.filterMode == FilterMode.Point &&
                item.sprite.pixelsPerUnit == 16, "visible cargo column " + column);
            return item;
        }

        var kinds = typeof(VillagerVisual).Assembly.GetType("Echi.Gameplay.CargoKind");
        foreach (Good good in Enum.GetValues(typeof(Good)))
            Require(Enum.GetName(kinds, 9 + (int)good) == good.ToString(), "cargo column order for " + good);
        var ore = typeof(WorkerController).GetField("ore", BindingFlags.Instance | BindingFlags.NonPublic);
        ore.SetValue(worker, Enum.Parse(ore.FieldType, "Copper")); CheckColumn(32);
        ore.SetValue(worker, Enum.Parse(ore.FieldType, "Iron")); CheckColumn(33);
        ore.SetValue(worker, Enum.Parse(ore.FieldType, "None"));
        Set(stone, "cargo", 1); CheckColumn(1); Set(stone, "cargo", 0);
        Set(food, "heldFood", "berries"); CheckColumn(2);
        Set(food, "cargo", 1); Set(food, "cargoSource", "mushrooms"); CheckColumn(3);
        Set(food, "cargo", 0); Set(food, "heldFood", null);
        Set(special, "cargo", 3); CheckColumn(4); Set(special, "cargo", 0);
        Set(worker, "<Parcels>k__BackingField", 2);
        foreach (var freight in new[] { Freight.Flour, Freight.Bread, Freight.Eggs })
        {
            Set(worker, "<Cargo>k__BackingField", freight);
            CheckColumn(freight == Freight.Flour ? 5 : freight == Freight.Bread ? 6 : 7);
        }
        Set(worker, "<Parcels>k__BackingField", 0);
        var village = root.gameObject.AddComponent<PrototypeBootstrap>();
        var economy = (VillageEconomy)Activator.CreateInstance(typeof(VillageEconomy),
            BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { village }, null);
        Set(village, "<Economy>k__BackingField", economy);
        Set(village, "<Dispensary>k__BackingField", new VillageDispensary(village));
        Set(worker, "village", village);
        var jobs = root.GetComponent<VillageJobCoordinator>();
        var assign = typeof(VillageJobCoordinator).GetMethod("SetTrade", BindingFlags.Instance | BindingFlags.NonPublic);
        void Porter(bool enabled) => Require((bool)assign.Invoke(jobs, new object[] { Trade.CraftPorter, enabled }),
            "change workshop porter");
        var crafts = economy.Crafts;
        Porter(true);
        crafts.Work(VillageBuilding.Sheepfold, 8, null);
        Require(crafts.PickUp(VillageBuilding.Sheepfold), "wool pickup");
        var batch = CheckColumn(8);
        Porter(false);
        Invoke(visual, "RenderFrame");
        Require(!batch.enabled && crafts.HasCargo, "unassigned porter leaves the shared batch");
        Porter(true);
        crafts.Deliver();
        crafts.Work(VillageBuilding.Weaver, 10, null);
        Require(crafts.PickUp(VillageBuilding.Weaver) && crafts.TryRestore(crafts.ExportJson()), "cloth in transit");
        CheckColumn(10);
        crafts.Deliver();
        crafts.SetPriority(Good.Milk, 3);
        crafts.Work(VillageBuilding.Sheepfold, 6, null);
        Require(crafts.PickUp(VillageBuilding.Sheepfold), "milk pickup");
        CheckColumn(9);
        crafts.Advance(121, Season.Spring, false);
        Invoke(visual, "RenderFrame");
        Require(!batch.enabled && !crafts.HasCargo, "expired cargo disappears");
        var dispensary = village.Dispensary;
        Require(dispensary.TryRestore(dispensary.ExportJson().Replace("\"carrying\":false", "\"carrying\":true")),
            "restore a remedy in transit");
        CheckColumn(34);
        Porter(false);
        Set(worker, "carried", 2);
        var load = CheckColumn(0);
        var initial = load.transform.localPosition;
        Set(visual, "facingRight", false); Set(visual, "animationTime", .13f);
        CheckColumn(0);
        Require(load.flipX && load.transform.localPosition.x == -initial.x &&
            load.transform.localPosition.y == initial.y - 1f / 16, "cargo follows direction and step");
        var body = visual.GetComponent<SpriteRenderer>();
        body.enabled = false; Invoke(visual, "RenderFrame");
        Require(!load.enabled, "no floating cargo indoors");
        body.enabled = true;

        var depot = new GameObject("Cargo validation depot");
        try
        {
            var ledger = depot.AddComponent<ResourceLedger>();
            var storage = depot.AddComponent<Storage>();
            storage.Initialize(ledger);
            Set(worker, "storage", storage);
            ledger.TryDeposit(ledger.FreeWoodSpace);
            Invoke(worker, "DepositWood");
            Require(worker.Carried == 2 && root.Find("Unloading") == null, "full depot prevents unloading");
            ledger.TryConsume(1);
            Invoke(worker, "DepositWood");
            CheckColumn(0);
            var drop = root.Find("Unloading").GetComponent<SpriteRenderer>();
            Require(worker.Carried == 1 && drop.enabled && drop.sprite == load.sprite, "partial delivery keeps remainder");
            Set(visual, "unloadStart", Time.time - .3f); CheckColumn(0);
            Require(!drop.enabled, "drop expires");
            ledger.TryConsume(1);
            Invoke(worker, "DepositWood"); Invoke(visual, "RenderFrame");
            Require(!load.enabled && drop.enabled && worker.Carried == 0, "last unit leaves the carrier");
        }
        finally { UnityEngine.Object.DestroyImmediate(depot); }
    }

    private static void CheckReactions()
    {
        var sheet = Resources.Load<Texture2D>("villager_reactions");
        Require(sheet != null && sheet.width == 112 && sheet.height == 240 &&
            sheet.filterMode == FilterMode.Point && sheet.mipmapCount == 1, "social poses at native pixel scale");
        var reactions = typeof(VillagerVisual).Assembly.GetType("Echi.Gameplay.VillageReactions");
        var frame = reactions.GetMethod("Frame", BindingFlags.Static | BindingFlags.NonPublic);
        var gestures = Enum.GetValues(frame.GetParameters()[0].ParameterType);
        var seen = new HashSet<Sprite>();
        for (int outfit = 0; outfit < 3; outfit++)
        for (int stride = 0; stride <= 4; stride++)
        foreach (var gesture in gestures)
        {
            Sprite Sample(float time, bool hungry) => (Sprite)frame.Invoke(null,
                new object[] { gesture, time, hungry, outfit == 2, outfit != 0, stride });
            Require(Sample(-.1f, false) == null && Sample(1.2f, false) == null, "gesture has finite duration");
            var tired = Sample(2f, true);
            Require(tired != null && tired.rect.x == 96, "fatigue after the gesture");
            for (int step = 0; step < 7; step++)
            {
                var pose = Sample(.08f + .16f * step, false);
                if (pose == null) continue;
                Require(pose.texture == sheet && pose.pivot == new Vector2(8, 1) && pose.pixelsPerUnit == 16 &&
                    pose.rect.y == (14 - outfit * 5 - stride) * 16, "social pose preserves outfit, stride and feet");
                seen.Add(pose);
            }
        }
        Require(seen.Count == 105, "all social poses reachable and shared");
    }

    private static void CheckAgeClips()
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var stage = typeof(VillagerVisual).GetMethod("Stage", flags);
        var clips = typeof(VillagerVisual).GetMethod("AgeFrames", flags);
        foreach (var (age, expected) in new (int, string)[] {
            (0,"toddler"), (4,"toddler"), (5,"child"), (11,"child"), (12,"teen"),
            (17,"teen"), (18,null), (64,null), (65,"elder"), (90,"elder") })
        {
            Require((string)stage.Invoke(null, new object[] { age }) == expected, "age boundary " + age);
        }
        foreach (var band in new[] { "toddler", "child", "teen", "elder" })
        foreach (var era in new[] { false, true })
        foreach (var walk in new[] { false, true })
        {
            var frames = (Sprite[])clips.Invoke(null, new object[] { band, era, walk });
            var prefix = (era ? "era_" : "") + band + (walk ? "_walk_" : "_idle_");
            Require(frames.Length == (walk ? 4 : 6), prefix + "length");
            for (var i = 0; i < frames.Length; i++)
            {
                var frame = frames[i];
                Require(frame == Resources.Load<Sprite>("VillagerPng/" + prefix + i) &&
                    frame.pivot == new Vector2(8, 1) && frame.pixelsPerUnit == 16 &&
                    frame.rect.size == new Vector2(16, 16) && frame.texture.filterMode == FilterMode.Point &&
                    frame.texture.mipmapCount == 1, prefix + i);
            }
        }
    }

    private static void Set(object target, string field, object value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    private static void Invoke(object target, string method) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("Villager animation validation failed: " + message); }
}
