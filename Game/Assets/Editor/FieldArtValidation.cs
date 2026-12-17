using System;
using System.Collections.Generic;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class FieldArtValidation
{
    [MenuItem("Echi/Check Field Art")]
    public static void Check()
    {
        var names = new[] { "preparation", "sowing", "growing", "harvesting", "ready" };
        foreach (var name in names)
        {
            var sprite = Resources.Load<Sprite>("Farming/field_" + name);
            var importer = AssetImporter.GetAtPath("Assets/Art/Resources/Farming/field_" + name + ".png") as TextureImporter;
            Require(sprite != null && sprite.rect.size == new Vector2(16, 16) && sprite.pixelsPerUnit == 16,
                name + " uses 16px tiles at native scale");
            Require(importer != null && importer.spriteImportMode == SpriteImportMode.Single && importer.filterMode == FilterMode.Point &&
                !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed,
                name + " is imported without smoothing");
            var pixels = new Texture2D(2, 2);
            try
            {
                Require(pixels.LoadImage(System.IO.File.ReadAllBytes("Assets/Art/Resources/Farming/field_" + name + ".png")), name + " PNG loads");
                var colors = pixels.GetPixels32();
                for (var i = 0; i < 16; i++)
                {
                    Require(colors[i * 16].Equals(colors[i * 16 + 15]), name + " repeats horizontally");
                    Require(colors[i].Equals(colors[15 * 16 + i]), name + " repeats vertically");
                }
                foreach (var color in colors) Require(color.a == 255, name + " fully covers its ground cell");
            }
            finally { UnityEngine.Object.DestroyImmediate(pixels); }
        }
        var stake = Resources.Load<Sprite>("Farming/field_stake");
        var stakeImporter = AssetImporter.GetAtPath("Assets/Art/Resources/Farming/field_stake.png") as TextureImporter;
        Require(stake != null && stake.rect.size == new Vector2(16, 16) && stake.pixelsPerUnit == 16 &&
            stakeImporter != null && stakeImporter.filterMode == FilterMode.Point, "preparation marker imports as a crisp 16px sprite");
        CheckShape(1, 1);
        CheckShape(3, 3);
        CheckShape(15, 1);
        Debug.Log("Field art validation PASS: stage sprites and 1x1, 3x3, 15x1 tile alignment.");
    }

    private static void CheckShape(int width, int height)
    {
        var obj = new GameObject("Field art validation");
        obj.SetActive(false);
        try
        {
            obj.transform.position = new Vector3(3 + (width - 1) * .5f, -4 + (height - 1) * .5f, 0);
            var plot = obj.AddComponent<FieldPlot>();
            plot.Initialize(18, 70, null, width, height);
            var cells = new List<Vector3Int>();
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++) cells.Add(new Vector3Int(3 + x, -4 + y, 0));
            plot.SetFootprint(cells);
            var visualsList = new List<SpriteRenderer>();
            var markers = new List<SpriteRenderer>();
            foreach (var renderer in obj.GetComponentsInChildren<SpriteRenderer>(true))
                if (renderer.gameObject.name.StartsWith("Field tile ")) visualsList.Add(renderer);
                else if (renderer.gameObject.name == "Field preparation stake") markers.Add(renderer);
            var visuals = visualsList.ToArray();
            Require(visuals.Length == width * height, "one renderer for every cell");
            Require(markers.Count == 4, "four markers delimit the field in preparation");
            foreach (var marker in markers) Require(marker.enabled && marker.sortingOrder == 11, "markers visible above prepared soil");
            var index = 0;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var tile = visuals[index++];
                var position = tile.transform.position;
                Require(tile.sortingOrder == 10, "field appears above terrain transitions and below paths");
                Require(!tile.enabled, "unprepared tile shows the existing terrain");
                Require(Vector2.Distance(position, new Vector2(3 + x, -4 + y)) < .001f,
                    "field sprite aligned to logical footprint");
            }
            Require(plot.Footprint.Count == width * height, "footprint retained");
            Expect(visuals, "preparation");
            plot.WorkersAssigned = 1;
            plot.Claim(1);
            plot.Work(1, 4f * plot.CellCount / 9f);
            var preparedColumns = width / 2;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                Require(visuals[y * width + x].enabled == (x < preparedColumns), "preparation reveals contiguous columns");
            plot.Work(1, 8f * plot.CellCount / 9f + .01f);
            Expect(visuals, "sowing");
            foreach (var tile in visuals) Require(tile.enabled, "completed field remains visible");
            foreach (var marker in markers) Require(!marker.enabled, "markers hide once initial preparation finishes");
            plot.Work(1, 4f * plot.CellCount / 9f + .01f);
            Expect(visuals, "growing");
            plot.AdvanceGrowth(70f);
            Expect(visuals, "harvesting");
            plot.Claim(1);
            plot.Work(1, 8f * plot.CellCount / 9f + .01f);
            Expect(visuals, "ready");
            Require(plot.Take(1, int.MaxValue) > 0, "harvest remains deliverable");
            Expect(visuals, "preparation");
            foreach (var tile in visuals) Require(tile.enabled, "later crop cycles retain cultivated soil");
            foreach (var marker in markers) Require(!marker.enabled, "later crop cycles do not recreate construction markers");
            plot.Claim(1);
            plot.MarkRemoved();
            Require(plot.Removed && !plot.OwnedBy(1) && !plot.Available(1), "removing releases workers");
        }
        finally { UnityEngine.Object.DestroyImmediate(obj); }
    }

    private static void Expect(SpriteRenderer[] visuals, string name)
    {
        var sprite = Resources.Load<Sprite>("Farming/field_" + name);
        foreach (var visual in visuals) Require(visual.sprite == sprite && visual.color == Color.white,
            "phase displays " + name);
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("Field art validation: " + message); }
}
