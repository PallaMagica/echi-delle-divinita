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
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = 16;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
    }
}
