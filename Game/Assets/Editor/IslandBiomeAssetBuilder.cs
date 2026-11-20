using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

internal static class IslandBiomeAssetBuilder
{
    private const string PackageRoot = "Assets/Art/Terrain/IslandBiomeSprites";
    private const string UnityRoot = PackageRoot + "/Unity";
    private const string TileRoot = UnityRoot + "/Tiles";
    private const string PaletteRoot = UnityRoot + "/Palettes";
    private const string CatalogPath = UnityRoot + "/IslandBiomeCatalog.asset";
    private const string DemoScenePath = "Assets/Scenes/IslandBiomeDemo.unity";

    [Serializable]
    private sealed class Manifest
    {
        public int tileSize;
        public int columns;
        public int rows;
        public GroundInfo ground;
    }

    [Serializable]
    private sealed class GroundInfo
    {
        public TerrainInfo[] terrains;
    }

    [Serializable]
    private sealed class TerrainInfo
    {
        public int id;
        public string name;
        public int[] rows;
    }

    [MenuItem("Tools/Echi delle Divinità/Build Island Biome Pack")]
    private static void BuildPack()
    {
        if (!AssetDatabase.IsValidFolder(PackageRoot))
            throw new InvalidOperationException("Island biome source package has not been imported.");
        if (AssetDatabase.LoadAssetAtPath<IslandBiomeCatalog>(CatalogPath) != null ||
            File.Exists(Path.Combine(Application.dataPath, "Scenes/IslandBiomeDemo.unity")))
        {
            throw new InvalidOperationException(
                "Generated catalog or demo scene already exists. The builder will not overwrite it.");
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EnsureFolder(UnityRoot);
        EnsureFolder(TileRoot);
        EnsureFolder(TileRoot + "/GroundRules");
        EnsureFolder(TileRoot + "/GroundExtras");
        EnsureFolder(TileRoot + "/Transitions");
        EnsureFolder(TileRoot + "/Paths");
        EnsureFolder(TileRoot + "/Props");
        EnsureFolder(PaletteRoot);
        EnsureFolder(PaletteRoot + "/IslandBiome");

        var manifestPath = PackageRoot + "/biome_tileset.json";
        var manifestJson = File.ReadAllText(Path.Combine(Application.dataPath,
            manifestPath.Substring("Assets/".Length).Replace('/', Path.DirectorySeparatorChar)));
        var manifest = JsonUtility.FromJson<Manifest>(manifestJson);
        if (manifest == null || manifest.tileSize != 16 || manifest.columns != 16 || manifest.rows != 35 ||
            manifest.ground == null || manifest.ground.terrains == null || manifest.ground.terrains.Length != 10)
        {
            throw new InvalidDataException("biome_tileset.json does not match the expected 16x16, 16x35 layout.");
        }

        var biomeSets = new IslandBiomeTileSet[10];
        var groundPalette = new List<PaletteEntry>();
        var transitionPalette = new List<PaletteEntry>();
        var propPalette = new List<PaletteEntry>();
        var pathPalette = new List<PaletteEntry>();

        foreach (var biome in manifest.ground.terrains.OrderBy(item => item.id))
        {
            if (biome.id < 0 || biome.id >= biomeSets.Length || biome.rows == null || biome.rows.Length != 2)
                throw new InvalidDataException($"Invalid terrain layout for {biome.name}.");

            var folder = $"{biome.id:D2}_{biome.name}";
            var variants = new Sprite[32];
            for (var variant = 0; variant < variants.Length; variant++)
            {
                var suffix = variant < 8 ? "plain" : variant < 16 ? "dark" : variant < 24 ? "light" : "detail";
                var png = $"{PackageRoot}/ground/{folder}/{biome.name}_{variant:D2}_{suffix}.png";
                variants[variant] = LoadSprite(png);
            }

            var groundRule = CreateGroundRuleTile(biome.name, variants,
                $"{TileRoot}/GroundRules/{folder}.asset");
            biomeSets[biome.id] = new IslandBiomeTileSet
            {
                terrainId = biome.id,
                terrainName = biome.name,
                groundTile = groundRule,
                transitionMasks = new TileBase[16]
            };
            groundPalette.Add(new PaletteEntry(groundRule, biome.name));

            if (biome.id == 0)
                continue;

            var transitionFolder = $"{PackageRoot}/transitions/{folder}";
            for (var mask = 1; mask < 16; mask++)
            {
                var png = $"{transitionFolder}/{biome.name}_mask_{mask:D2}.png";
                var tile = CreateSpriteTile(LoadSprite(png),
                    $"{TileRoot}/Transitions/{folder}_mask_{mask:D2}.asset");
                biomeSets[biome.id].transitionMasks[mask] = tile;
                transitionPalette.Add(new PaletteEntry(tile, $"{biome.name} {mask:X1}"));
            }
        }

        var extras = new[] { "dirt", "cobblestone", "farmland", "planks" };
        foreach (var name in extras)
        {
            var tile = CreateSpriteTile(LoadSprite($"{PackageRoot}/ground/extra/{name}.png"),
                $"{TileRoot}/GroundExtras/{name}.asset");
            groundPalette.Add(new PaletteEntry(tile, name));
        }

        var pathSprites = new Sprite[16];
        var pathTiles = new TileBase[16];
        for (var mask = 0; mask < 16; mask++)
        {
            pathSprites[mask] = LoadSprite($"{PackageRoot}/path/path_mask_{mask:D2}.png");
            pathTiles[mask] = CreateSpriteTile(pathSprites[mask],
                $"{TileRoot}/Paths/path_mask_{mask:D2}.asset");
            pathSprites[mask] = ((Tile)pathTiles[mask]).sprite;
            pathPalette.Add(new PaletteEntry(pathTiles[mask], $"Path {mask:X1}"));
        }

        var pathRule = CreatePathRuleTile(pathSprites, $"{TileRoot}/Paths/Path_RuleTile.asset");
        pathPalette.Insert(0, new PaletteEntry(pathRule, "Auto Path"));

        foreach (var folder in new[] { "plants", "rocks", "buildings" })
        {
            var assetFolder = $"{PackageRoot}/sprites/{folder}";
            var spritePaths = AssetDatabase.FindAssets("t:Sprite", new[] { assetFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);

            foreach (var spritePath in spritePaths)
            {
                var sprite = LoadSprite(spritePath);
                var tileName = Path.GetFileNameWithoutExtension(spritePath);
                var tile = CreateSpriteTile(sprite,
                    $"{TileRoot}/Props/{folder}_{tileName}.asset");
                propPalette.Add(new PaletteEntry(tile, tileName));
            }
        }

        var catalog = ScriptableObject.CreateInstance<IslandBiomeCatalog>();
        catalog.name = "IslandBiomeCatalog";
        catalog.SetBiomes(biomeSets);
        AssetDatabase.CreateAsset(catalog, CatalogPath);

        CreatePalette("IslandBiome_Ground", groundPalette, 14);
        CreatePalette("IslandBiome_Transitions", transitionPalette, 15);
        CreatePalette("IslandBiome_Paths", pathPalette, 16);
        CreatePalette("IslandBiome_Props", propPalette, 10);
        AssetDatabase.SaveAssets();

        BuildDemoScene(catalog, pathRule, pathTiles, TileRoot);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Island Biome setup built: 10 ground RuleTiles, 135 transition tiles, 16 path masks, " +
                  $"{propPalette.Count} prop tiles, four Tile Palettes, and {DemoScenePath}.");
    }

    private sealed class PaletteEntry
    {
        public readonly TileBase tile;
        public readonly string label;

        public PaletteEntry(TileBase tileBase, string entryLabel)
        {
            tile = tileBase;
            label = entryLabel;
        }
    }

    private static RuleTile CreateGroundRuleTile(string biomeName, Sprite[] variants, string assetPath)
    {
        var ruleTile = AssetDatabase.LoadAssetAtPath<RuleTile>(assetPath);
        if (ruleTile == null)
        {
            if (File.Exists(GetAbsoluteAssetPath(assetPath)))
                throw new InvalidDataException($"A non-RuleTile asset already exists at {assetPath}.");

            ruleTile = ScriptableObject.CreateInstance<RuleTile>();
            AssetDatabase.CreateAsset(ruleTile, assetPath);
        }

        var persistentVariants = new Sprite[variants.Length];
        for (var i = 0; i < variants.Length; i++)
            persistentVariants[i] = PersistLogicalSprite(variants[i], ruleTile);

        ruleTile.name = $"{biomeName}_Ground_RuleTile";
        ruleTile.m_DefaultSprite = persistentVariants[0];
        ruleTile.m_DefaultColliderType = Tile.ColliderType.None;
        ruleTile.m_TilingRules.Clear();

        // The pack labels the last eight variants as rare details. Weighting keeps
        // the seamless plain texture dominant while retaining all four variants groups.
        var weightedSprites = new List<Sprite>();
        for (var i = 0; i < persistentVariants.Length; i++)
        {
            var weight = i < 8 ? 4 : 1;
            for (var repeat = 0; repeat < weight; repeat++)
                weightedSprites.Add(persistentVariants[i]);
        }

        var rule = new RuleTile.TilingRule
        {
            m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random,
            m_Sprites = weightedSprites.ToArray(),
            m_ColliderType = Tile.ColliderType.None,
            m_PerlinScale = 0.35f
        };
        rule.m_Neighbors = Enumerable.Repeat(0, rule.m_NeighborPositions.Count).ToList();
        ruleTile.m_TilingRules.Add(rule);
        EditorUtility.SetDirty(ruleTile);
        return ruleTile;
    }

    private static RuleTile CreatePathRuleTile(Sprite[] maskSprites, string assetPath)
    {
        var ruleTile = AssetDatabase.LoadAssetAtPath<RuleTile>(assetPath);
        if (ruleTile == null)
        {
            if (File.Exists(GetAbsoluteAssetPath(assetPath)))
                throw new InvalidDataException($"A non-RuleTile asset already exists at {assetPath}.");

            ruleTile = ScriptableObject.CreateInstance<RuleTile>();
            AssetDatabase.CreateAsset(ruleTile, assetPath);
        }

        ruleTile.name = "Path_RuleTile";
        ruleTile.m_DefaultSprite = maskSprites[0];
        ruleTile.m_DefaultColliderType = Tile.ColliderType.None;
        ruleTile.m_TilingRules.Clear();

        for (var mask = 0; mask < 16; mask++)
        {
            var rule = new RuleTile.TilingRule
            {
                m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single,
                m_Sprites = new[] { maskSprites[mask] },
                m_ColliderType = Tile.ColliderType.None
            };
            rule.m_Neighbors = Enumerable.Repeat(0, rule.m_NeighborPositions.Count).ToList();
            SetCardinalNeighbor(rule.m_Neighbors, 1, mask, 1); // north
            SetCardinalNeighbor(rule.m_Neighbors, 4, mask, 2); // east
            SetCardinalNeighbor(rule.m_Neighbors, 6, mask, 4); // south
            SetCardinalNeighbor(rule.m_Neighbors, 3, mask, 8); // west
            ruleTile.m_TilingRules.Add(rule);
        }

        EditorUtility.SetDirty(ruleTile);
        return ruleTile;
    }

    private static void SetCardinalNeighbor(List<int> neighbors, int index, int mask, int bit)
    {
        neighbors[index] = (mask & bit) != 0
            ? 1 // RuleTile neighbor: This
            : 2; // RuleTile neighbor: NotThis
    }

    private static Tile CreateSpriteTile(Sprite sprite, string assetPath)
    {
        if (sprite == null)
            throw new InvalidDataException($"Cannot create Tile asset; source sprite missing for {assetPath}.");

        var tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
        if (tile == null)
        {
            if (File.Exists(GetAbsoluteAssetPath(assetPath)))
                throw new InvalidDataException($"A non-Tile asset already exists at {assetPath}.");

            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, assetPath);
        }

        tile.sprite = PersistLogicalSprite(sprite, tile);
        tile.name = Path.GetFileNameWithoutExtension(assetPath);
        tile.color = Color.white;
        tile.colliderType = Tile.ColliderType.None;
        tile.flags = TileFlags.LockTransform;
        tile.transform = Matrix4x4.identity;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static Sprite LoadSprite(string assetPath)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (texture == null)
            throw new InvalidDataException($"Texture not imported or not found: {assetPath}");
        if (texture.width != 16 || texture.height != 16)
            throw new InvalidDataException($"Expected a 16x16 logical texture, got {texture.width}x{texture.height} at {assetPath}");

        // Source .meta files may contain a Sprite Editor slice around the visible
        // alpha. Build from the full texture so transparent margins stay in their
        // original 16x16 pixel positions. Keep the authored pivot policy: world
        // props use bottom-center, while terrain and decals use cell center.
        var normalizedPath = assetPath.Replace('\\', '/');
        var isGroundDecal = normalizedPath.EndsWith("/flowers.png", StringComparison.OrdinalIgnoreCase) ||
                            normalizedPath.EndsWith("/lily_pads.png", StringComparison.OrdinalIgnoreCase) ||
                            normalizedPath.EndsWith("/mushrooms.png", StringComparison.OrdinalIgnoreCase);
        var useBottomPivot = normalizedPath.Contains("/sprites/") && !isGroundDecal;
        var normalizedPivot = useBottomPivot ? new Vector2(.5f, 0f) : new Vector2(.5f, .5f);
        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            normalizedPivot, 16f, 0, SpriteMeshType.FullRect, Vector4.zero, false);
        if (sprite == null)
            throw new InvalidDataException($"Could not create a full-cell Sprite from {assetPath}");
        sprite.name = $"{Path.GetFileNameWithoutExtension(assetPath)}_Logical16";

        if (sprite.rect.width != 16 || sprite.rect.height != 16 ||
            Mathf.Abs(sprite.pixelsPerUnit - 16f) > 0.001f ||
            Vector2.Distance(sprite.pivot, normalizedPivot * 16f) > 0.001f)
        {
            UnityEngine.Object.DestroyImmediate(sprite);
            throw new InvalidDataException($"Failed to create a centered 16x16 Sprite at {assetPath}");
        }

        return sprite;
    }

    private static Sprite PersistLogicalSprite(Sprite sprite, UnityEngine.Object destinationAsset)
    {
        var destinationPath = AssetDatabase.GetAssetPath(destinationAsset);
        if (string.IsNullOrEmpty(destinationPath))
            throw new InvalidOperationException($"Cannot persist Sprite without an asset destination: {sprite.name}");

        var existing = AssetDatabase.LoadAllAssetsAtPath(destinationPath).OfType<Sprite>()
            .FirstOrDefault(candidate => candidate.name == sprite.name);
        if (existing != null)
        {
            if (existing.texture != sprite.texture || existing.rect.width != 16 || existing.rect.height != 16 ||
                Mathf.Abs(existing.pixelsPerUnit - 16f) > 0.001f ||
                Vector2.Distance(existing.pivot, sprite.pivot) > 0.001f)
            {
                UnityEngine.Object.DestroyImmediate(sprite);
                throw new InvalidDataException(
                    $"Existing logical Sprite {sprite.name} in {destinationPath} does not match its source texture.");
            }

            UnityEngine.Object.DestroyImmediate(sprite);
            return existing;
        }

        AssetDatabase.AddObjectToAsset(sprite, destinationAsset);
        return sprite;
    }

    private static string GetAbsoluteAssetPath(string assetPath)
    {
        if (!assetPath.StartsWith("Assets/", StringComparison.Ordinal))
            throw new ArgumentException($"Expected an Assets-relative path, got {assetPath}", nameof(assetPath));

        return Path.Combine(Application.dataPath,
            assetPath.Substring("Assets/".Length).Replace('/', Path.DirectorySeparatorChar));
    }

    private static void CreatePalette(string name, List<PaletteEntry> entries, int columns)
    {
        if (entries.Count == 0)
            throw new InvalidOperationException($"Palette {name} would be empty.");

        var path = $"{PaletteRoot}/IslandBiome/{name}.prefab";
        if (File.Exists(Path.Combine(Application.dataPath, path.Substring("Assets/".Length)
                .Replace('/', Path.DirectorySeparatorChar))))
            throw new IOException($"Palette already exists; refusing to overwrite: {path}");

        var palette = GridPaletteUtility.CreateNewPalette(
            $"{PaletteRoot}/IslandBiome", name, GridLayout.CellLayout.Rectangle,
            GridPalette.CellSizing.Automatic, new Vector3(1f, 1f, 0f), GridLayout.CellSwizzle.XYZ);
        if (palette == null)
            throw new InvalidOperationException($"Could not create Tile Palette {name}.");

        var contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var tilemap = contents.GetComponentInChildren<Tilemap>();
            if (tilemap == null)
                throw new InvalidOperationException($"Tile Palette {name} has no Tilemap child.");

            tilemap.ClearAllTiles();
            for (var i = 0; i < entries.Count; i++)
            {
                var x = i % columns;
                var y = -(i / columns);
                tilemap.SetTile(new Vector3Int(x, y, 0), entries[i].tile);
            }

            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void BuildDemoScene(IslandBiomeCatalog catalog, RuleTile pathRule,
        TileBase[] pathMaskTiles, string tileRoot)
    {
        var previousActiveScene = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            EditorSceneManager.SetActiveScene(scene);
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(12f, 8f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 9f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.08f, 0.13f, 1f);

            var lightObject = new GameObject("Global Light 2D");
            var globalLight = lightObject.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;
            globalLight.color = Color.white;

            var gridObject = new GameObject("Island Biome Grid");
            var grid = gridObject.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            const int mapWidth = 24;
            const int mapHeight = 16;
            var baseMap = CreateTilemap(gridObject.transform, "Biome Base", 0);
            var overlayMaps = new Tilemap[catalog.BiomeCount];
            for (var id = 1; id < overlayMaps.Length; id++)
                overlayMaps[id] = CreateTilemap(gridObject.transform, $"Transition {id:D2}", id);

            var composer = gridObject.AddComponent<IslandBiomeCornerMap>();
            composer.Configure(mapWidth, mapHeight, catalog, baseMap, overlayMaps);
            for (var y = 0; y <= mapHeight; y++)
            {
                for (var x = 0; x <= mapWidth; x++)
                    composer.SetCornerTerrain(x, y, GetDemoTerrain(x, y));
            }
            composer.Rebuild();

            var pathMap = CreateTilemap(gridObject.transform, "Path", 12);
            for (var x = 4; x <= 11; x++)
                pathMap.SetTile(new Vector3Int(x, 7, 0), pathRule);
            for (var y = 4; y <= 7; y++)
                pathMap.SetTile(new Vector3Int(8, y, 0), pathRule);

            var decorMap = CreateTilemap(gridObject.transform, "Plants Rocks Buildings", 20);
            PlaceProp(decorMap, tileRoot, "plants_oak", 8, 10);
            PlaceProp(decorMap, tileRoot, "plants_pine", 15, 10);
            PlaceProp(decorMap, tileRoot, "plants_flowers", 11, 5);
            PlaceProp(decorMap, tileRoot, "rocks_boulder", 18, 7);
            PlaceProp(decorMap, tileRoot, "buildings_cottage", 12, 6);

            if (!EditorSceneManager.SaveScene(scene, DemoScenePath))
                throw new IOException($"Failed to save demo scene at {DemoScenePath}.");
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
            if (previousActiveScene.IsValid())
                EditorSceneManager.SetActiveScene(previousActiveScene);
        }
    }

    private static Tilemap CreateTilemap(Transform parent, string objectName, int sortingOrder)
    {
        var gameObject = new GameObject(objectName, typeof(Tilemap), typeof(TilemapRenderer));
        gameObject.transform.SetParent(parent, false);
        var tilemap = gameObject.GetComponent<Tilemap>();
        tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
        var renderer = gameObject.GetComponent<TilemapRenderer>();
        renderer.sortingOrder = sortingOrder;
        renderer.mode = TilemapRenderer.Mode.Chunk;
        return tilemap;
    }

    private static void PlaceProp(Tilemap tilemap, string tileRoot, string name, int x, int y)
    {
        var path = $"{tileRoot}/Props/{name}.asset";
        var prop = AssetDatabase.LoadAssetAtPath<TileBase>(path);
        if (prop == null)
            throw new InvalidDataException($"Demo prop Tile asset missing: {path}");
        tilemap.SetTile(new Vector3Int(x, y, 0), prop);
    }

    private static int GetDemoTerrain(int x, int y)
    {
        var dx = x - 12f;
        var dy = y - 8f;
        var distance = Mathf.Sqrt(dx * dx + dy * dy);
        if (distance > 10.5f) return 0; // deep ocean
        if (distance > 9.5f) return 1;  // shallows
        if (distance > 8.35f) return 2; // beach

        if (x >= 18 && x <= 20 && y >= 7 && y <= 10) return 9; // ashlands
        if (x >= 14 && x <= 17 && y >= 8 && y <= 11)
            return x >= 15 && x <= 16 && y >= 9 && y <= 10 ? 8 : 7; // snowy peaks / highlands
        if (x >= 5 && x <= 9 && y >= 7 && y <= 11) return 6; // forest
        if (x >= 5 && x <= 8 && y >= 4 && y <= 6) return 4; // savanna
        if (x >= 10 && x <= 12 && y >= 4 && y <= 6) return 3; // swamp
        return 5; // grassland
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath))
            return;

        var parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
        var name = Path.GetFileName(assetPath);
        if (string.IsNullOrEmpty(parent) || !AssetDatabase.IsValidFolder(parent))
            throw new DirectoryNotFoundException($"Cannot create Unity folder; parent missing: {assetPath}");
        AssetDatabase.CreateFolder(parent, name);
    }
}

[CustomEditor(typeof(IslandBiomeCornerMap))]
internal sealed class IslandBiomeCornerMapEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        if (GUILayout.Button("Rebuild terrain from corner IDs"))
        {
            var composer = (IslandBiomeCornerMap)target;
            Undo.RecordObject(composer, "Rebuild Island Biome Terrain");
            composer.Rebuild();
            EditorSceneManager.MarkSceneDirty(composer.gameObject.scene);
        }
    }
}
