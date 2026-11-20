using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Materializes every ground sprite as a separate Tile asset for deterministic runtime selection.</summary>
internal static class IslandBiomeGroundVariantBuilder
{
    private const string CatalogPath = "Assets/Art/Terrain/IslandBiomeSprites/Unity/IslandBiomeCatalog.asset";
    private const string VariantRoot = "Assets/Art/Terrain/IslandBiomeSprites/Unity/Tiles/GroundVariants";

    [MenuItem("Tools/Echi delle Divinità/Configure Island Biome Ground Variants")]
    private static void ConfigureGroundVariants()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<IslandBiomeCatalog>(CatalogPath);
        if (catalog == null)
            throw new InvalidOperationException("Build the Island Biome Pack before configuring ground variants.");

        EnsureFolder(VariantRoot);
        for (var biomeId = 0; biomeId < catalog.BiomeCount; biomeId++)
        {
            var biome = catalog.GetBiome(biomeId);
            var ruleTile = biome?.groundTile as RuleTile;
            if (ruleTile == null || ruleTile.m_TilingRules == null || ruleTile.m_TilingRules.Count == 0)
                throw new InvalidOperationException($"Biome {biomeId} has no ground RuleTile variants.");

            var sprites = ruleTile.m_TilingRules[0].m_Sprites;
            var uniqueSprites = new List<Sprite>();
            foreach (var sprite in sprites)
            {
                if (sprite != null && !uniqueSprites.Contains(sprite))
                    uniqueSprites.Add(sprite);
            }
            if (uniqueSprites.Count < 15)
                throw new InvalidOperationException($"Biome {biome.terrainName} exposes only {uniqueSprites.Count} ground variants.");

            var folder = $"{VariantRoot}/{biomeId:D2}_{biome.terrainName}";
            EnsureFolder(folder);
            var variants = new TileBase[uniqueSprites.Count];
            for (var variantIndex = 0; variantIndex < uniqueSprites.Count; variantIndex++)
            {
                var path = $"{folder}/{biome.terrainName}_{variantIndex:D2}.asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, path);
                }

                tile.name = Path.GetFileNameWithoutExtension(path);
                tile.sprite = uniqueSprites[variantIndex];
                tile.colliderType = Tile.ColliderType.None;
                tile.flags = TileFlags.LockTransform;
                tile.transform = Matrix4x4.identity;
                EditorUtility.SetDirty(tile);
                variants[variantIndex] = tile;
            }

            biome.groundVariants = variants;
        }

        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log("Configured 32 explicit ground variants for every Island Biome.", catalog);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (string.IsNullOrEmpty(parent))
            throw new InvalidOperationException($"Cannot create root folder {path}.");

        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
