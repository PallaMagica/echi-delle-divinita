using System;
using UnityEditor;
using UnityEngine;

public static class VillageUIArtValidation
{
    [MenuItem("Echi/Check Village UI Art")]
    public static void Check()
    {
        CheckImport("construction_menu", 1440, 1216);
        CheckImport("gallery_items", 6 * 224, 4 * 192);
        CheckImport("government", 5 * 32, 32);
        CheckImport("chronicle", 10 * 64, 64);
        CheckImport("knowledge", 4 * 256, 176);
        CheckImport("resident_cards", 7 * 224, 4 * 160);
        foreach (var name in new[] { "panel", "card", "button", "hover", "pressed", "quiet" })
        {
            var path = CheckImport(name, 16, 16);
            var image = new Texture2D(2, 2);
            try
            {
                Require(image.LoadImage(System.IO.File.ReadAllBytes(path)), name + ": PNG leggibile");
                var colors = image.GetPixels32();
                foreach (var color in colors) Require(color.a == 0 || color.a == 255, name + ": alpha binaria");
                // The center rows and columns are the portions stretched by the 7px GUI border.
                for (var i = 0; i < 16; i++)
                {
                    Require(colors[i * 16 + 7].Equals(colors[i * 16 + 8]), name + ": centro orizzontale uniforme");
                    Require(colors[7 * 16 + i].Equals(colors[8 * 16 + i]), name + ": centro verticale uniforme");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(image); }
        }
        Debug.Log("Village UI art validation PASS: textures, import, alpha and nine-slice centers.");
    }

    private static string CheckImport(string name, int width, int height)
    {
        var path = "Assets/Art/Resources/VillageUI/" + name + ".png";
        var texture = Resources.Load<Texture2D>("VillageUI/" + name);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        Require(texture != null && texture.width == width && texture.height == height, $"{name}: texture {width}x{height}");
        Require(importer != null && importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
            importer.textureCompression == TextureImporterCompression.Uncompressed, name + ": importazione nitida");
        return path;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Village UI art: " + message);
    }
}
