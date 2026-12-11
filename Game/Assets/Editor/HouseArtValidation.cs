using System;
using System.IO;
using System.Collections.Generic;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class HouseArtValidation
{
    private const string AssetPath = "Assets/Art/Resources/Buildings/wood_straw_house.png";

    [MenuItem("Echi/Check House Art")]
    public static void Check()
    {
        var sprite = Resources.Load<Sprite>("Buildings/wood_straw_house");
        Require(sprite != null, "runtime resource exists");
        var importer = (TextureImporter)AssetImporter.GetAtPath(AssetPath);
        Require(importer.spriteImportMode == SpriteImportMode.Single && importer.spritePixelsPerUnit == 16 &&
            importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
            importer.textureCompression == TextureImporterCompression.Uncompressed, "crisp sprite import");
        Require(sprite.rect.size == new Vector2(24, 24) && sprite.pivot == new Vector2(12, 12),
            "approved 24px canvas centered on the single-cell house lot");
        var texture = new Texture2D(2, 2);
        var root = new GameObject("House art validation");
        root.SetActive(false);
        try
        {
            Require(texture.LoadImage(File.ReadAllBytes(AssetPath)), "sprite PNG can be decoded");
            var allowed = new HashSet<Color32>();
            foreach (var hex in new[] { "E2BE88", "A08A72", "704B39", "282536" })
            { ColorUtility.TryParseHtmlString("#" + hex, out var color); allowed.Add(color); }
            var visible = 0;
            foreach (Color32 pixel in texture.GetPixels32())
            {
                Require(pixel.a == 0 || pixel.a == 255, "binary alpha without edge halos");
                if (pixel.a == 0) continue;
                Require(allowed.Contains(pixel), "approved world palette only");
                visible++;
            }
            Require(visible > 200 && visible < 400, "visible house and transparent margins");
            var artwork = new GameObject("Offset house artwork");
            artwork.transform.SetParent(root.transform, false);
            var renderer = artwork.AddComponent<SpriteRenderer>();
            renderer.color = Color.red;
            renderer.sortingOrder = 30;
            root.transform.position = new Vector3(3, 5, 0);
            root.transform.localScale = Vector3.one;
            var ledger = root.AddComponent<ResourceLedger>();
            var population = root.AddComponent<VillagePopulation>();
            population.Initialize(3, 0);
            population.SetFoodSupply(ledger);
            var site = root.AddComponent<ConstructionSite>();
            var offset = AutomaticVillageLayout.GetHouseVisualOffset(new Vector3Int(3, 5, 0), 1234);
            site.Initialize(ledger, renderer, population, sprite, offset);
            site.Completed += population.AddHouse;
            Require(!site.TryClaimBuilder(7), "art does not bypass the wood cost");
            Require(ledger.TryDeposit(4) && site.TryClaimBuilder(7) && site.TryStart(7), "normal construction starts");
            Require(renderer.sprite != sprite, "completed art stays hidden during construction");
            Require(site.AdvanceBuild(7, 4), "normal construction completes");
            Require(renderer.sprite == sprite && renderer.color == Color.white && root.transform.localScale == Vector3.one,
                "finished house uses original colors and native scale");
            Require(root.transform.position == new Vector3(3, 5, 0) && renderer.sortingOrder == 30,
                "the lot and sorting remain unchanged");
            Require(artwork.transform.localPosition == new Vector3(offset.x, offset.y, 0f) &&
                offset == AutomaticVillageLayout.GetHouseVisualOffset(new Vector3Int(3, 5, 0), 1234),
                "the finished child artwork has a stable offset while the logical root stays fixed");
            Require(population.Current == 3 && population.Capacity == 1 && population.UnhousedResidents == 2 &&
                ledger.StoredWood == 0, "the first completed house shelters a founder without adding residents");
        }
        finally { UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log("House art validation PASS: pixel grid, palette, transparency, import and construction transition.");
    }

    public static void CheckBatch()
    {
        try
        {
            Check();
            IslandSceneValidation.CheckSavedScene();
            TutorialValidation.Check();
            File.WriteAllText("Temp/house-art-validation-result.txt", "PASS");
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            File.WriteAllText("Temp/house-art-validation-result.txt", exception.ToString());
            EditorApplication.Exit(1);
        }
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("House art validation failed: " + message); }
}
