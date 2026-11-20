using System;
using UnityEngine;
using UnityEngine.Tilemaps;

[Serializable]
public sealed class IslandBiomeTileSet
{
    public int terrainId;
    public string terrainName;
    public TileBase groundTile;
    public TileBase[] groundVariants = Array.Empty<TileBase>();
    public TileBase[] transitionMasks = new TileBase[16];
}

[Serializable]
public sealed class BiomeDecorationSet
{
    public int terrainId;
    [Range(0f, 1f)] public float density;
    public TileBase[] tiles = Array.Empty<TileBase>();
}

[CreateAssetMenu(fileName = "IslandBiomeCatalog", menuName = "Echi/Island Biome Catalog")]
public sealed class IslandBiomeCatalog : ScriptableObject
{
    [SerializeField] private IslandBiomeTileSet[] biomes = Array.Empty<IslandBiomeTileSet>();
    [SerializeField] private BiomeDecorationSet[] decorations = Array.Empty<BiomeDecorationSet>();

    public int BiomeCount => biomes == null ? 0 : biomes.Length;

    public IslandBiomeTileSet GetBiome(int terrainId)
    {
        if (biomes == null || terrainId < 0 || terrainId >= biomes.Length)
            return null;

        var biome = biomes[terrainId];
        return biome != null && biome.terrainId == terrainId ? biome : null;
    }

    public void SetBiomes(IslandBiomeTileSet[] definitions)
    {
        biomes = definitions ?? Array.Empty<IslandBiomeTileSet>();
    }

    public BiomeDecorationSet GetDecorations(int terrainId)
    {
        if (decorations == null)
            return null;

        foreach (var definition in decorations)
        {
            if (definition != null && definition.terrainId == terrainId)
                return definition;
        }
        return null;
    }

    public void SetDecorations(BiomeDecorationSet[] definitions)
    {
        decorations = definitions ?? Array.Empty<BiomeDecorationSet>();
    }
}

/// <summary>
/// Builds a layered Tilemap from the four terrain IDs stored at each cell's corners.
/// Transition masks follow biome_tileset.json: NW=1, NE=2, SW=4, SE=8.
/// </summary>
[DisallowMultipleComponent]
public sealed class IslandBiomeCornerMap : MonoBehaviour
{
    [SerializeField, Min(1)] private int width = 24;
    [SerializeField, Min(1)] private int height = 16;
    [SerializeField] private IslandBiomeCatalog catalog;
    [SerializeField] private Tilemap baseTilemap;
    [SerializeField] private Tilemap[] transitionTilemaps = Array.Empty<Tilemap>();
    [SerializeField] private int[] cornerTerrainIds = Array.Empty<int>();

    public int Width => width;
    public int Height => height;
    public int CornerColumns => width + 1;
    public int CornerRows => height + 1;

    public void Configure(int mapWidth, int mapHeight, IslandBiomeCatalog tileCatalog,
        Tilemap groundMap, Tilemap[] overlays)
    {
        width = Mathf.Max(1, mapWidth);
        height = Mathf.Max(1, mapHeight);
        catalog = tileCatalog;
        baseTilemap = groundMap;
        transitionTilemaps = overlays ?? Array.Empty<Tilemap>();
        cornerTerrainIds = new int[(width + 1) * (height + 1)];
    }

    public int GetCornerTerrain(int x, int y)
    {
        ValidateCornerCoordinates(x, y);
        return cornerTerrainIds[y * (width + 1) + x];
    }

    public void SetCornerTerrain(int x, int y, int terrainId)
    {
        ValidateCornerCoordinates(x, y);
        if (catalog == null || catalog.GetBiome(terrainId) == null)
            throw new ArgumentOutOfRangeException(nameof(terrainId), "Terrain ID is not present in the catalog.");

        cornerTerrainIds[y * (width + 1) + x] = terrainId;
    }

    public void Rebuild()
    {
        ValidateConfiguration();

        baseTilemap.ClearAllTiles();
        foreach (var overlay in transitionTilemaps)
        {
            if (overlay != null)
                overlay.ClearAllTiles();
        }

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var northWest = GetCornerTerrain(x, y + 1);
                var northEast = GetCornerTerrain(x + 1, y + 1);
                var southWest = GetCornerTerrain(x, y);
                var southEast = GetCornerTerrain(x + 1, y);
                var lowestTerrain = Mathf.Min(northWest, northEast, southWest, southEast);
                var highestTerrain = Mathf.Max(northWest, northEast, southWest, southEast);
                var cell = new Vector3Int(x, y, 0);

                baseTilemap.SetTile(cell, catalog.GetBiome(lowestTerrain).groundTile);

                for (var terrainId = lowestTerrain + 1; terrainId <= highestTerrain; terrainId++)
                {
                    var mask = 0;
                    if (northWest >= terrainId) mask |= 1;
                    if (northEast >= terrainId) mask |= 2;
                    if (southWest >= terrainId) mask |= 4;
                    if (southEast >= terrainId) mask |= 8;

                    if (mask == 0)
                        continue;

                    var overlay = transitionTilemaps[terrainId];
                    var transitionTile = catalog.GetBiome(terrainId).transitionMasks[mask];
                    if (overlay == null || transitionTile == null)
                        throw new InvalidOperationException(
                            $"Missing transition layer or mask tile for terrain {terrainId}, mask {mask}.");

                    overlay.SetTile(cell, transitionTile);
                }
            }
        }

        baseTilemap.RefreshAllTiles();
        foreach (var overlay in transitionTilemaps)
        {
            if (overlay != null)
                overlay.RefreshAllTiles();
        }
    }

    private void ValidateConfiguration()
    {
        if (catalog == null)
            throw new InvalidOperationException("Island biome catalog is not assigned.");
        if (baseTilemap == null)
            throw new InvalidOperationException("Base Tilemap is not assigned.");
        if (transitionTilemaps == null || transitionTilemaps.Length < catalog.BiomeCount)
            throw new InvalidOperationException("A transition Tilemap slot is required for every terrain ID.");
        if (cornerTerrainIds == null || cornerTerrainIds.Length != (width + 1) * (height + 1))
            throw new InvalidOperationException("Corner terrain data does not match map dimensions.");

        for (var y = 0; y <= height; y++)
        {
            for (var x = 0; x <= width; x++)
            {
                var terrainId = cornerTerrainIds[y * (width + 1) + x];
                if (catalog.GetBiome(terrainId) == null)
                    throw new InvalidOperationException($"Corner ({x}, {y}) uses unknown terrain ID {terrainId}.");
            }
        }
    }

    private void ValidateCornerCoordinates(int x, int y)
    {
        if (x < 0 || x > width || y < 0 || y > height)
            throw new ArgumentOutOfRangeException(nameof(x), "Corner coordinates must be inside the corner grid.");
        if (cornerTerrainIds == null || cornerTerrainIds.Length != (width + 1) * (height + 1))
            throw new InvalidOperationException("Corner terrain data has not been initialized.");
    }
}
