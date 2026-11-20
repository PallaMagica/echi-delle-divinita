using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Assigns each available prop tile to the biome where it belongs.</summary>
internal static class IslandBiomeDecorationCatalogBuilder
{
    private const string CatalogPath = "Assets/Art/Terrain/IslandBiomeSprites/Unity/IslandBiomeCatalog.asset";
    private const string PropRoot = "Assets/Art/Terrain/IslandBiomeSprites/Unity/Tiles/Props/";

    [MenuItem("Tools/Echi delle Divinità/Configure Island Biome Decorations")]
    private static void ConfigureDecorations()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<IslandBiomeCatalog>(CatalogPath);
        if (catalog == null)
            throw new InvalidOperationException("Build the Island Biome Pack before configuring decorations.");

        var definitions = new[]
        {
            CreateSet(0, .012f, "rocks_coral_rock"),
            CreateSet(1, .035f, "plants_lily_pads", "plants_reeds", "rocks_coral_rock"),
            CreateSet(2, .030f, "plants_palm", "rocks_pebbles", "rocks_sandstone", "rocks_coral_rock"),
            CreateSet(3, .070f, "plants_willow", "plants_cattails", "plants_reeds", "plants_lily_pads", "plants_mushrooms"),
            CreateSet(4, .050f, "plants_acacia", "plants_dry_shrub", "rocks_rock", "rocks_sandstone"),
            CreateSet(5, .080f, "plants_tall_grass", "plants_flowers", "plants_lavender", "plants_berry_bush", "rocks_pebbles"),
            CreateSet(6, .125f, "plants_oak", "plants_oak_autumn", "plants_birch", "plants_pine", "plants_fern", "plants_mushrooms", "plants_berry_bush", "rocks_mossy_rock"),
            CreateSet(7, .055f, "plants_pine", "rocks_boulder", "rocks_rock", "rocks_menhir", "rocks_mossy_rock"),
            CreateSet(8, .065f, "plants_snow_pine", "rocks_snowy_rock", "rocks_boulder"),
            CreateSet(9, .050f, "plants_dead_tree", "plants_burnt_stump", "rocks_ember_rock", "rocks_obsidian", "rocks_crystal")
        };

        catalog.SetDecorations(definitions);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log("Configured biome-specific decorations in IslandBiomeCatalog.", catalog);
    }

    private static BiomeDecorationSet CreateSet(int terrainId, float density, params string[] assetNames)
    {
        var tiles = new List<TileBase>(assetNames.Length);
        foreach (var assetName in assetNames)
        {
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>($"{PropRoot}{assetName}.asset");
            if (tile == null)
                throw new InvalidOperationException($"Missing prop tile: {assetName}.");
            tiles.Add(tile);
        }

        return new BiomeDecorationSet
        {
            terrainId = terrainId,
            density = density,
            tiles = tiles.ToArray()
        };
    }
}
