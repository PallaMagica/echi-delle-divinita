using System;
using System.IO;
using System.Collections.Generic;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class HouseArtValidation
{
    private const string AssetPath = "Assets/Art/Resources/Buildings/wood_straw_house.png";
    private static readonly string[] BuildingPalette =
        { "E2BE88", "A08A72", "704B39", "282536", "F0E6D0", "5C5A66", "A2522C", "D78949", "52888A", "526140", "87914C" };

    [MenuItem("Echi/Check House Art")]
    public static void Check()
    {
        var sprite = Resources.Load<Sprite>("Buildings/wood_straw_house");
        Require(sprite != null, "runtime resource exists");
        var stoneSprite = CheckBuildingSprite("stone_house_early");
        var hallSprite = CheckBuildingSprite("research_hall_early");
        var granarySprite = CheckBuildingSprite("granary");
        CheckBuildingSprite("stone_house");
        CheckBuildingSprite("kiln");
        CheckBuildingSprite("foundry");
        foreach (var name in new[] { "forge", "market", "weaver", "apiary", "infirmary" })
            CheckBuildingSprite(name);
        CheckBuildingSprite("research_hall");
        var importer = (TextureImporter)AssetImporter.GetAtPath(AssetPath);
        Require(importer.spriteImportMode == SpriteImportMode.Single && importer.spritePixelsPerUnit == 16 &&
            importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
            importer.textureCompression == TextureImporterCompression.Uncompressed, "crisp sprite import");
        Require(sprite.rect.size == new Vector2(24, 24) && sprite.pivot == new Vector2(12, 12),
            "approved 24px canvas centered on the single-cell house lot");
        var visible = CheckBuildingPixels(AssetPath, new[] { "E2BE88", "A08A72", "704B39", "282536" });
        Require(visible > 200 && visible < 400, "visible house and transparent margins");
        var root = new GameObject("House art validation");
        root.SetActive(false);
        try
        {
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
            site.Initialize(ledger, renderer, population, sprite, offset, stoneSprite);
            site.Completed += population.AddHouse;
            CheckStage(renderer, 0, 0);
            Require(!site.TryClaimBuilder(7), "art does not bypass the wood cost");
            Require(ledger.TryDeposit(4) && site.TryClaimBuilder(7) && site.TryStart(7), "normal construction starts");
            for (var stage = 1; stage <= 5; stage++)
            {
                CheckStage(renderer, 0, stage);
                var previous = renderer.sprite;
                Require(!site.AdvanceBuild(8, 1) && site.AdvanceBuild(7, 0) && renderer.sprite == previous,
                    "only active work advances the artwork");
                Require(site.AdvanceBuild(7, .8f), "normal construction advances");
            }
            Require(renderer.sprite == sprite && renderer.color == Color.white && root.transform.localScale == Vector3.one,
                "finished house uses original colors and native scale");
            Require(root.transform.position == new Vector3(3, 5, 0) && renderer.sortingOrder == 30,
                "the lot and sorting remain unchanged");
            Require(artwork.transform.localPosition == new Vector3(offset.x, offset.y, 0f) &&
                offset == AutomaticVillageLayout.GetHouseVisualOffset(new Vector3Int(3, 5, 0), 1234),
                "the finished child artwork has a stable offset while the logical root stays fixed");
            Require(population.Current == 3 && population.Capacity == 1 && population.UnhousedResidents == 2 &&
                ledger.StoredWood == 0, "the first completed house shelters a founder without adding residents");
            site.Completed -= population.AddHouse;
            Require(ledger.DepositStone(4) == 4 && site.StartUpgrade(4, 0) && site.TryClaimBuilder(7),
                "masonry begins on the completed wooden house");
            CheckStage(renderer, 9, 1);
            Require(site.AdvanceBuild(7, 2) && site.Beds == 1 && !site.IsStone,
                "masonry scaffolding preserves the original bed");
            CheckStage(renderer, 9, 3);
            Require(site.AdvanceBuild(7, 2) && site.IsStone && renderer.sprite == stoneSprite &&
                renderer.color == Color.white && artwork.transform.localPosition == new Vector3(offset.x, offset.y, 0f),
                "finished masonry uses its own colors and keeps the existing artwork offset");

            var marker = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            try
            {
                CheckSpecialBuilding(site, renderer, ledger, marker, VillageBuilding.ResearchHall, hallSprite);
                CheckSpecialBuilding(site, renderer, ledger, marker, VillageBuilding.Granary, granarySprite);
                CheckSpecialBuilding(site, renderer, ledger, marker, VillageBuilding.Granary, null);
            }
            finally { UnityEngine.Object.DestroyImmediate(marker); }
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        foreach (var kind in new[] { VillageBuilding.Mill, VillageBuilding.Bakery, VillageBuilding.Coop,
            VillageBuilding.Kiln, VillageBuilding.Foundry, VillageBuilding.Forge, VillageBuilding.Market,
            VillageBuilding.Weaver, VillageBuilding.Apiary, VillageBuilding.Infirmary })
            CheckWorkshopAnimation(kind);
        Debug.Log("House art validation PASS: construction, masonry and workshop animations.");
    }

    private static void CheckWorkshopAnimation(VillageBuilding kind)
    {
        var root = new GameObject(kind + " animation validation");
        try
        {
            var renderer = root.AddComponent<SpriteRenderer>();
            var visual = root.AddComponent<WorkshopVisual>();
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            typeof(WorkshopVisual).GetMethod("Initialize", flags).Invoke(visual, new object[] { kind });
            var advance = typeof(WorkshopVisual).GetMethod("Advance", flags);
            Sprite Step(float seconds, bool working)
            {
                advance.Invoke(visual, new object[] { seconds, working });
                return renderer.sprite;
            }

            var idle = renderer.sprite;
            Require(idle != null && idle.texture.filterMode == FilterMode.Point &&
                idle.rect.size == new Vector2(24, 32) && idle.pivot == new Vector2(12, 12) &&
                idle.pixelsPerUnit == 16, kind + " preserves the 24px lot");
            var changes = false;
            for (var i = 0; i < 32; i++)
                changes |= Step(.25f, false) != idle;
            Require(changes == (kind != VillageBuilding.Mill), kind + " has the expected resting behavior");
            var active = Step(.3f, true);
            var next = Step(.3f, true);
            Require(active != next && Step(0, true) == next, kind + " advances only with simulation time");
            var stopped = Step(.5f, false);
            if (kind == VillageBuilding.Mill)
            {
                Require(stopped == next, "mill holds the last working sprite");
                var bird = root.transform.Find("Mill bird").GetComponent<SpriteRenderer>();
                Require(!bird.enabled, "bird leaves on restart");
                void WaitForLanding()
                {
                    for (int i = 0; i < 300 && !bird.enabled; i++) Step(.1f, false);
                    Require(bird.enabled && bird.sprite.texture == Resources.Load<Texture2D>("mill_bird"),
                        "idle mill receives a visitor");
                }
                WaitForLanding();
                var approach = bird.transform.localPosition;
                Step(.1f, true);
                Require(bird.transform.localPosition.y > approach.y, "restart interrupts the approach");
                Step(1, true);
                Require(!bird.enabled, "bird stays away during work");
                for (int angle = 0; angle < 12; angle++)
                {
                    var pose = Step(.1f, true);
                    WaitForLanding();
                    Step(1.3f, false);
                    var perch = bird.transform.localPosition;
                    var facing = bird.flipX;
                    Require(Step(0, false) == pose && bird.transform.localPosition == perch, "pause holds the perch");
                    Require(Step(2, false) == pose && bird.flipX != facing &&
                        bird.transform.localPosition.y == perch.y, "bird looks around while the sails stay still");
                    Step(.1f, true);
                    Require(bird.enabled && bird.transform.localPosition.y > perch.y, "bird takes off on restart");
                    Step(1.1f, true);
                    Require(!bird.enabled, "flight ends away from the mill");
                }
                WaitForLanding();
                for (int i = 0; i < 90; i++) Step(.1f, false);
                Require(!bird.enabled, "a long idle period includes quiet intervals between visits");
            }
            else
                Require(stopped.rect.y == idle.rect.y && stopped.rect.y != next.rect.y,
                    kind + " returns to the idle row");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static Sprite CheckBuildingSprite(string name)
    {
        var sprite = Resources.Load<Sprite>("Buildings/" + name);
        Require(sprite != null, name + " is available at runtime");
        var path = "Assets/Art/Resources/Buildings/" + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        Require(importer.spriteImportMode == SpriteImportMode.Single && sprite.pixelsPerUnit == 16 &&
            importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
            importer.textureCompression == TextureImporterCompression.Uncompressed, name + " has crisp sprite import");
        Require(sprite.rect.size == new Vector2(24, 24) && sprite.pivot == new Vector2(12, 12),
            name + " uses the centered 24px building canvas");
        var visible = CheckBuildingPixels(path, BuildingPalette);
        Require(visible > 0 && visible < 24 * 24, name + " has artwork and transparent margins");
        return sprite;
    }

    private static int CheckBuildingPixels(string path, string[] palette)
    {
        var texture = new Texture2D(2, 2);
        var name = Path.GetFileNameWithoutExtension(path);
        try
        {
            Require(texture.LoadImage(File.ReadAllBytes(path)), name + " PNG can be decoded");
            var allowed = new HashSet<Color32>();
            foreach (var hex in palette)
            {
                ColorUtility.TryParseHtmlString("#" + hex, out var color);
                allowed.Add(color);
            }
            var visible = 0;
            foreach (var pixel in texture.GetPixels32())
            {
                Require(pixel.a == 0 || pixel.a == 255, name + " has binary alpha without edge halos");
                if (pixel.a == 0) continue;
                Require(allowed.Contains(pixel), name + " uses the approved world palette");
                visible++;
            }
            return visible;
        }
        finally { UnityEngine.Object.DestroyImmediate(texture); }
    }

    private static void CheckStage(SpriteRenderer renderer, int row, int column)
    {
        var sprite = renderer.sprite;
        Require(sprite.texture == Resources.Load<Texture2D>("Buildings/construction") &&
            sprite.rect == new Rect(24 * column, 24 * (10 - row), 24, 24) && sprite.pixelsPerUnit == 16 &&
            sprite.pivot == new Vector2(12, 12) && sprite.texture.filterMode == FilterMode.Point &&
            renderer.color == Color.white, $"construction row {row}, phase {column}");
    }

    private static void CheckSpecialBuilding(ConstructionSite site, SpriteRenderer renderer, ResourceLedger ledger,
        Sprite marker, VillageBuilding kind, Sprite sprite)
    {
        renderer.sprite = marker;
        renderer.color = Color.red;
        renderer.transform.localPosition = Vector3.zero;
        renderer.transform.localScale = Vector3.one * .5f;
        site.Initialize(ledger, renderer);
        site.ConfigureBuilding(kind, 6, 4, sprite);
        Require(ledger.TryDeposit(6) && ledger.DepositStone(4) == 4 && site.TryClaimBuilder(7) && site.TryStart(7),
            kind + " starts after supplying the building materials");
        Require(site.AdvanceBuild(7, 2), kind + " starts framing");
        if (sprite != null) CheckStage(renderer, (int)kind, 3);
        else Require(renderer.sprite == marker && renderer.color == Color.red, "missing art keeps its marker");
        Require(site.AdvanceBuild(7, 2) && site.IsComplete && !site.HasBaseHouse &&
            renderer.transform.localPosition == Vector3.zero && site.transform.position == new Vector3(3, 5, 0) &&
            renderer.sortingOrder == 30, kind + " finishes on the same logical lot");
        if (sprite != null)
            Require(renderer.sprite == sprite && renderer.color == Color.white && renderer.transform.localScale == Vector3.one,
                kind + " uses its own sprite at native scale");
        else
            Require(renderer.sprite == marker && renderer.color == new Color(.74f, .57f, .25f),
                kind + " remains visible if its sprite is missing");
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
