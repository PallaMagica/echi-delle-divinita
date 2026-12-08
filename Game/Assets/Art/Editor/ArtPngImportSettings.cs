using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Keeps PNG art under Assets/Art crisp and consistent with the 16 px tile grid.
/// </summary>
internal sealed class ArtPngImportSettings : AssetPostprocessor
{
    private const string ArtRoot = "Assets/Art/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(ArtRoot, StringComparison.OrdinalIgnoreCase) ||
            !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var importer = (TextureImporter)assetImporter;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;

        // The package also includes a full atlas and an enlarged reference preview.
        // Individual 16x16 source sprites are supplied separately, so these two
        // reference images should remain textures rather than become giant sprites.
        if (assetPath.EndsWith("/biome_tileset.png", StringComparison.OrdinalIgnoreCase) ||
            assetPath.EndsWith("/biome_tileset_preview_5x.png", StringComparison.OrdinalIgnoreCase))
        {
            importer.textureType = TextureImporterType.Default;
            importer.maxTextureSize = 4096;
            importer.alphaIsTransparency = false;
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 16;
        importer.alphaIsTransparency = true;

        // Terrain, transition and path cells are centered in their logical cell.
        // World objects use a bottom-center pivot; small ground decals remain centered.
        var normalizedPath = assetPath.Replace('\\', '/');
        if (normalizedPath.Contains("/Resources/VillagerPng/"))
        {
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            // Exported feet end one transparent pixel above the bottom of the canvas.
            settings.spritePivot = new Vector2(.5f, 1f / 16f);
            importer.SetTextureSettings(settings);
            return;
        }
        var isGroundDecal = normalizedPath.EndsWith("/flowers.png", StringComparison.OrdinalIgnoreCase) ||
                            normalizedPath.EndsWith("/lily_pads.png", StringComparison.OrdinalIgnoreCase) ||
                            normalizedPath.EndsWith("/mushrooms.png", StringComparison.OrdinalIgnoreCase);
        if (normalizedPath.Contains("/sprites/") && !isGroundDecal)
        {
            importer.spritePivot = new Vector2(0.5f, 0f);
        }
        else
        {
            importer.spritePivot = new Vector2(0.5f, 0.5f);
        }
    }
}
