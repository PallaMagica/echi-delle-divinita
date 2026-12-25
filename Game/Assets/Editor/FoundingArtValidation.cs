using System;
using System.Collections.Generic;
using System.IO;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class FoundingArtValidation
{
    private const string Campfire = "Assets/Art/Terrain/IslandBiomeSprites/sprites/buildings/campfire.png";

    [MenuItem("Echi/Check Founding Art")]
    public static void Check()
    {
        CheckSprite(Campfire, 16, new[] { "E2BE88", "A08A72", "704B39", "282536", "E89A44", "C96735" });
        for (var i = 0; i < 4; i++)
            CheckSprite("Assets/Art/Resources/Buildings/storage_cart_" + i + ".png", 24,
                new[] { "E2BE88", "A08A72", "704B39", "282536" });
        CheckFireIdle();
        CheckNightLighting();
        IslandSceneValidation.CheckSavedScene();
        var root = new GameObject("Founding art validation");
        try
        {
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 30;
            root.transform.position = new Vector3(3.1f, -1.6f, 0);
            var ledger = root.AddComponent<ResourceLedger>();
            var storage = root.AddComponent<Storage>();
            storage.Initialize(ledger);
            CheckStage(storage, renderer, 1); // The founders already have 15 food.
            Require(ledger.ConsumeFood(15), "remove initial provisions");
            CheckStage(storage, renderer, 0);
            Require(ledger.DepositFood(26) == 26, "supply exactly one third of the 78 places");
            CheckStage(storage, renderer, 1);
            ledger.DepositStone(1);
            CheckStage(storage, renderer, 2);
            ledger.DepositStone(25);
            CheckStage(storage, renderer, 2); // Exactly two thirds.
            ledger.TryDeposit(1);
            CheckStage(storage, renderer, 3);
            ledger.DepositFood(14);
            ledger.DepositStone(4);
            ledger.TryDeposit(7);
            CheckStage(storage, renderer, 3);
            ledger.AddFoodCapacity(100);
            CheckStage(storage, renderer, 2);
            ledger.AddFoodCapacity(100);
            CheckStage(storage, renderer, 1);
            ledger.ConsumeFood(40);
            ledger.TryConsume(8);
            ledger.TryConsumeStone(30);
            CheckStage(storage, renderer, 0);
            ledger.DepositFood(1);
            storage.Initialize(ledger);
            CheckStage(storage, renderer, 1);
            // Exercise the same ledger restore used by village loading, which
            // intentionally emits no delivery events and saves no visual stage.
            var restore = typeof(ResourceLedger).GetMethod("Restore",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var snapshotType = restore.GetParameters()[0].ParameterType;
            restore.Invoke(ledger, new[] { JsonUtility.FromJson(
                "{\"woodCapacity\":8,\"foodCapacity\":40,\"wood\":8,\"stone\":30,\"food\":40}", snapshotType) });
            CheckStage(storage, renderer, 3);
            restore.Invoke(ledger, new[] { JsonUtility.FromJson(
                "{\"woodCapacity\":8,\"foodCapacity\":40}", snapshotType) });
            CheckStage(storage, renderer, 0);
            Require(root.transform.position == new Vector3(3.1f, -1.6f, 0) &&
                root.transform.localScale == Vector3.one && renderer.sortingOrder == 30,
                "the delivery point, native scale and sorting stay fixed");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log("Founding art PASS: PNG palettes/alpha, imports, campfire scene reference, fixed flame base, idle loop/pause, cart fill boundaries, spending, capacity changes and ledger restoration.");
    }

    private static void CheckStage(Storage storage, SpriteRenderer renderer, int stage)
    {
        storage.SendMessage("LateUpdate");
        Require(renderer.sprite == Resources.Load<Sprite>("Buildings/storage_cart_" + stage) &&
            renderer.color == Color.white, "cart stage " + stage);
    }

    private static void CheckNightLighting()
    {
        const System.Reflection.BindingFlags instance = System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance;
        var sky = typeof(VillageSkyOverlay).GetMethod("Sky",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        Color Tint(float hour, out float lights)
        {
            var args = new object[] { hour, 0f };
            var tint = (Color)sky.Invoke(null, args);
            lights = (float)args[1];
            return tint;
        }
        Require(Tint(12, out var noon).a == 0 && noon == 0, "daylight leaves the original art untouched");
        Require(Tint(0, out var night) == Tint(24, out _) && night == 1, "continuous midnight lighting");
        Require(Tint(6, out var dawn) != Tint(18, out var dusk) && dawn == dusk && dawn > 0 && dawn < 1,
            "dawn and dusk have distinct colors and partial light");

        var root = new GameObject("Shared house lighting");
        root.SetActive(false);
        try
        {
            var village = root.AddComponent<PrototypeBootstrap>();
            var life = (VillageLife)Activator.CreateInstance(typeof(VillageLife), instance, null,
                new object[] { village, 0 }, null);
            typeof(PrototypeBootstrap).GetProperty("Life").SetValue(village, life);
            ((List<ConstructionSite>)village.Houses).Add(root.AddComponent<ConstructionSite>());
            var workers = new WorkerController[2];
            typeof(PrototypeBootstrap).GetField("workers", instance).SetValue(village, workers);
            for (int i = 0; i < workers.Length; i++)
            {
                var worker = workers[i] = root.AddComponent<WorkerController>();
                var person = Activator.CreateInstance(typeof(ResidentRoutine), instance, null,
                    new object[] { life, i, worker }, null);
                typeof(WorkerController).GetProperty("Routine").SetValue(worker, person);
                typeof(ResidentRoutine).GetProperty("HouseNumber").SetValue(person, 1);
                typeof(ResidentRoutine).GetField("indoors", instance).SetValue(worker.Routine, true);
            }
            var overlay = root.AddComponent<VillageSkyOverlay>();
            overlay.Initialize(village);
            float Light(float seconds)
            {
                typeof(VillageSkyOverlay).GetMethod("UpdateHouseholds", instance).Invoke(overlay, new object[] { seconds });
                var homes = (Array)typeof(VillageSkyOverlay).GetField("homes", instance).GetValue(overlay);
                var house = homes.GetValue(0);
                return (float)house.GetType().GetField("light").GetValue(house);
            }
            var rest = typeof(ResidentRoutine).GetProperty("Resting");
            rest.SetValue(workers[0].Routine, true);
            Require(Light(0) == 1, "one awake resident keeps shared windows lit on load");
            rest.SetValue(workers[1].Routine, true);
            Require(Light(2) == .5f && Light(0) == .5f && Light(2) == 0, "last sleeper dims lights, respecting pause");
            rest.SetValue(workers[1].Routine, false);
            Require(Light(2) == 1, "wake restores windows");
            foreach (var worker in workers) typeof(ResidentRoutine).GetProperty("HouseNumber").SetValue(worker.Routine, 0);
            Require(Light(0) == 0, "empty houses stay dark");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void CheckFireIdle()
    {
        var original = AssetDatabase.LoadAssetAtPath<Sprite>(Campfire);
        var basePixels = new Texture2D(2, 2);
        Require(basePixels.LoadImage(File.ReadAllBytes(Campfire)), "campfire base PNG");
        try
        {
            for (var i = 1; i < 4; i++)
            {
                var path = "Assets/Art/Resources/Buildings/campfire_idle_" + i + ".png";
                CheckSprite(path, 16, new[] { "E2BE88", "A08A72", "704B39", "282536", "E89A44", "C96735" });
                var texture = new Texture2D(2, 2);
                try
                {
                    Require(texture.LoadImage(File.ReadAllBytes(path)), "idle PNG decode");
                    var changed = 0;
                    for (var y = 0; y < 16; y++)
                    for (var x = 0; x < 16; x++)
                    {
                        var before = (Color32)basePixels.GetPixel(x, y);
                        var after = (Color32)texture.GetPixel(x, y);
                        // Unity PNG coordinates start at the bottom. The lowest
                        // six rows, and every non-flame solid pixel, remain fixed.
                        var warm = before.r == 226 || before.r == 232 || before.r == 201;
                        if (y < 6 || (before.a != 0 && !warm))
                            Require(before.Equals(after), "idle keeps stones and logs fixed");
                        if (!before.Equals(after)) changed++;
                    }
                    Require(changed > 0 && changed < 40, "idle changes a small part of the flame");
                }
                finally { UnityEngine.Object.DestroyImmediate(texture); }
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(basePixels); }
        var root = new GameObject("Campfire idle validation");
        try
        {
            root.transform.position = new Vector3(3, 5, 0);
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 30;
            var visual = root.AddComponent<CampfireVisual>();
            visual.Initialize(original);
            var advance = typeof(CampfireVisual).GetMethod("Advance",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Require(renderer.sprite == original, "idle starts from the approved sprite");
            for (var i = 1; i < 4; i++)
            {
                advance.Invoke(visual, new object[] { .21f });
                Require(renderer.sprite == Resources.Load<Sprite>("Buildings/campfire_idle_" + i), "idle frame " + i);
            }
            var pausedSprite = renderer.sprite;
            advance.Invoke(visual, new object[] { 0f });
            Require(renderer.sprite == pausedSprite, "idle pauses with simulation time");
            advance.Invoke(visual, new object[] { .2f });
            Require(renderer.sprite == original && root.transform.position == new Vector3(3, 5, 0) &&
                root.transform.localScale == Vector3.one && renderer.sortingOrder == 30,
                "idle loops without moving or scaling the campfire");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void CheckSprite(string path, int size, string[] palette)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        Require(sprite != null && sprite.rect.size == new Vector2(size, size), path + " sprite canvas");
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        Require(importer.spriteImportMode == SpriteImportMode.Single && sprite.pixelsPerUnit == 16 &&
            importer.textureShape == TextureImporterShape.Texture2D && importer.filterMode == FilterMode.Point &&
            !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed,
            path + " crisp single sprite import");
        Require(sprite.pivot == new Vector2(size / 2f, size / 2f), path + " centered pivot");
        var allowed = new HashSet<Color32>();
        foreach (var hex in palette)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            allowed.Add(color);
        }
        var texture = new Texture2D(2, 2);
        try
        {
            Require(texture.LoadImage(File.ReadAllBytes(path)), "PNG decode");
            var visible = 0;
            foreach (var pixel in texture.GetPixels32())
            {
                Require(pixel.a == 0 || pixel.a == 255, path + " binary alpha");
                if (pixel.a == 0) continue;
                Require(allowed.Contains(pixel), path + " restricted palette");
                visible++;
            }
            Require(visible > 20 && visible < size * size, path + " visible art and transparent margin");
        }
        finally { UnityEngine.Object.DestroyImmediate(texture); }
    }

    public static void CheckBatch()
    {
        try
        {
            Check();
            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/founding-art-result.txt"), "PASS");
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/founding-art-result.txt"), exception.ToString());
            EditorApplication.Exit(1);
        }
    }

    private static void Require(bool condition, string rule)
    {
        if (!condition) throw new InvalidOperationException("Founding art: " + rule);
    }
}
