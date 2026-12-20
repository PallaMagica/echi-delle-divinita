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
        Debug.Log("Founding art PASS: PNG palettes/alpha, imports, campfire scene reference, cart fill boundaries, spending and capacity changes.");
    }

    private static void CheckStage(Storage storage, SpriteRenderer renderer, int stage)
    {
        storage.SendMessage("LateUpdate");
        Require(renderer.sprite == Resources.Load<Sprite>("Buildings/storage_cart_" + stage) &&
            renderer.color == Color.white, "cart stage " + stage);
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
