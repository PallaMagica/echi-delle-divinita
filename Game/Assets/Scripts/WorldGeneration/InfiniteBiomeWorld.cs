using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Streams a deterministic, unbounded biome map into persistent Tilemaps.
/// Assign the catalog, the base Tilemap and one transition Tilemap for every biome ID.
/// The component owns the tiles written to those maps while it is enabled.
/// </summary>
[DisallowMultipleComponent]
public sealed class InfiniteBiomeWorld : MonoBehaviour
{
    [Header("Tilemaps")]
    [SerializeField] private IslandBiomeCatalog catalog;
    [SerializeField] private Tilemap baseTilemap;
    [SerializeField] private Tilemap[] transitionTilemaps = Array.Empty<Tilemap>();
    [SerializeField] private Tilemap decorationTilemap;
    [SerializeField] private Transform viewer;

    [Header("Streaming")]
    [SerializeField, Min(8)] private int chunkSize = 32;
    [SerializeField, Min(1)] private int viewDistanceInChunks = 2;
    [SerializeField, Min(0)] private int unloadPaddingInChunks = 1;
    [SerializeField, Min(1)] private int chunksGeneratedPerFrame = 1;

    [Header("World shape")]
    [SerializeField] private int seed = 12345;
    [SerializeField, Min(32)] private int continentPeriod = 480;
    [SerializeField, Min(1)] private int domainWarpStrength = 96;

    private readonly HashSet<Vector2Int> loadedChunks = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> queuedChunks = new HashSet<Vector2Int>();
    private readonly Queue<Vector2Int> generationQueue = new Queue<Vector2Int>();
    private readonly List<Vector2Int> chunksToUnload = new List<Vector2Int>();

    private IslandBiomeTileSet[] biomes;
    private TileBase[][] groundVariantTiles;
    private TileBase[][] decorationTiles;
    private float[] decorationDensities;
    private TileBase[] tileBuffer;
    private int[] cornerBiomeIds;
    private Vector2Int viewerChunk;
    private bool hasViewerChunk;
    private bool isInitialized;
    private bool cameraControllerReady;

    private void Awake()
    {
        TryInitialize();
    }

    private void Update()
    {
        if (!isInitialized && !TryInitialize())
            return;

        if (viewer == null)
        {
            var mainCamera = Camera.main;
            if (mainCamera == null)
                return;

            viewer = mainCamera.transform;
        }
        EnsureWorldCameraController();

        var viewerCell = baseTilemap.WorldToCell(viewer.position);
        var nextViewerChunk = new Vector2Int(
            FloorDivide(viewerCell.x, chunkSize),
            FloorDivide(viewerCell.y, chunkSize));
        if (!hasViewerChunk || nextViewerChunk != viewerChunk)
        {
            viewerChunk = nextViewerChunk;
            hasViewerChunk = true;
            UpdateStreamingWindow();
        }

        GenerateQueuedChunks();
    }

    private bool TryInitialize()
    {
        if (isInitialized)
            return true;
        if (catalog == null || baseTilemap == null)
            return false;

        var biomeCount = catalog.BiomeCount;
        if (biomeCount < 2 || transitionTilemaps == null || transitionTilemaps.Length < biomeCount)
        {
            Debug.LogError("InfiniteBiomeWorld requires a base map and a transition Tilemap slot for every biome.", this);
            enabled = false;
            return false;
        }

        biomes = new IslandBiomeTileSet[biomeCount];
        groundVariantTiles = new TileBase[biomeCount][];
        for (var id = 0; id < biomeCount; id++)
        {
            biomes[id] = catalog.GetBiome(id);
            if (biomes[id] == null || biomes[id].groundTile == null ||
                (id > 0 && transitionTilemaps[id] == null))
            {
                Debug.LogError($"InfiniteBiomeWorld is missing catalog or Tilemap data for biome {id}.", this);
                enabled = false;
                return false;
            }

            if (id > 0)
            {
                for (var mask = 1; mask < 16; mask++)
                {
                    if (biomes[id].transitionMasks == null || biomes[id].transitionMasks.Length <= mask ||
                        biomes[id].transitionMasks[mask] == null)
                    {
                        Debug.LogError($"InfiniteBiomeWorld is missing transition mask {mask} for biome {id}.", this);
                        enabled = false;
                        return false;
                    }
                }
            }

            groundVariantTiles[id] = CreateGroundVariantTiles(biomes[id]);
        }

        tileBuffer = new TileBase[chunkSize * chunkSize];
        cornerBiomeIds = new int[(chunkSize + 1) * (chunkSize + 1)];
        FindDecorationTilemap();
        CreateDecorationPalettes();
        ClearPrebuiltDemoTiles();
        isInitialized = true;
        return true;
    }

    private void EnsureWorldCameraController()
    {
        if (cameraControllerReady || viewer == null || viewer.GetComponent<Camera>() == null)
            return;

        if (viewer.GetComponent<WorldCameraController>() == null)
            viewer.gameObject.AddComponent<WorldCameraController>();

        cameraControllerReady = true;
    }

    // IslandBiomeDemo contains authored preview tiles. Clear them once so they
    // cannot remain outside the active streaming window at runtime.
    private void ClearPrebuiltDemoTiles()
    {
        baseTilemap.ClearAllTiles();
        for (var biomeId = 1; biomeId < biomes.Length; biomeId++)
            transitionTilemaps[biomeId].ClearAllTiles();
        if (decorationTilemap != null)
            decorationTilemap.ClearAllTiles();
    }

    private void UpdateStreamingWindow()
    {
        chunksToUnload.Clear();
        var unloadDistance = viewDistanceInChunks + unloadPaddingInChunks;
        foreach (var chunk in loadedChunks)
        {
            if (!IsWithinDistance(chunk, unloadDistance))
                chunksToUnload.Add(chunk);
        }

        foreach (var chunk in chunksToUnload)
        {
            ClearChunk(chunk);
            loadedChunks.Remove(chunk);
        }

        // A fast-moving camera can otherwise leave stale chunks in the FIFO queue.
        generationQueue.Clear();
        queuedChunks.Clear();

        // Queue concentric rings so the visible center is generated before its edges.
        for (var radius = 0; radius <= viewDistanceInChunks; radius++)
        {
            for (var y = -radius; y <= radius; y++)
            {
                for (var x = -radius; x <= radius; x++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != radius)
                        continue;

                    var chunk = new Vector2Int(viewerChunk.x + x, viewerChunk.y + y);
                    if (!loadedChunks.Contains(chunk) && queuedChunks.Add(chunk))
                        generationQueue.Enqueue(chunk);
                }
            }
        }
    }

    private void GenerateQueuedChunks()
    {
        var generated = 0;
        while (generated < chunksGeneratedPerFrame && generationQueue.Count > 0)
        {
            var chunk = generationQueue.Dequeue();
            queuedChunks.Remove(chunk);
            if (loadedChunks.Contains(chunk) || !IsWithinDistance(chunk, viewDistanceInChunks))
                continue;

            GenerateChunk(chunk);
            loadedChunks.Add(chunk);
            generated++;
        }
    }

    private void GenerateChunk(Vector2Int chunk)
    {
        var originX = chunk.x * chunkSize;
        var originY = chunk.y * chunkSize;
        var cornerWidth = chunkSize + 1;
        for (var y = 0; y <= chunkSize; y++)
        {
            for (var x = 0; x <= chunkSize; x++)
                cornerBiomeIds[y * cornerWidth + x] = SampleBiome(originX + x, originY + y);
        }

        var bounds = new BoundsInt(originX, originY, 0, chunkSize, chunkSize, 1);
        for (var y = 0; y < chunkSize; y++)
        {
            for (var x = 0; x < chunkSize; x++)
            {
                var index = y * chunkSize + x;
                var biomeId = GetLowestCornerBiome(x, y);
                tileBuffer[index] = GetGroundVariant(biomeId, originX + x, originY + y);
            }
        }
        baseTilemap.SetTilesBlock(bounds, tileBuffer);

        for (var biomeId = 1; biomeId < biomes.Length; biomeId++)
        {
            for (var y = 0; y < chunkSize; y++)
            {
                for (var x = 0; x < chunkSize; x++)
                {
                    var mask = GetTransitionMask(x, y, biomeId);
                    tileBuffer[y * chunkSize + x] = mask == 0 ? null : biomes[biomeId].transitionMasks[mask];
                }
            }
            transitionTilemaps[biomeId].SetTilesBlock(bounds, tileBuffer);
        }

        if (decorationTilemap != null)
        {
            for (var y = 0; y < chunkSize; y++)
            {
                for (var x = 0; x < chunkSize; x++)
                {
                    var biomeId = GetLowestCornerBiome(x, y);
                    tileBuffer[y * chunkSize + x] = GetDecoration(biomeId, originX + x, originY + y);
                }
            }
            decorationTilemap.SetTilesBlock(bounds, tileBuffer);
        }
    }

    private void ClearChunk(Vector2Int chunk)
    {
        Array.Clear(tileBuffer, 0, tileBuffer.Length);
        var bounds = new BoundsInt(chunk.x * chunkSize, chunk.y * chunkSize, 0, chunkSize, chunkSize, 1);
        baseTilemap.SetTilesBlock(bounds, tileBuffer);
        for (var biomeId = 1; biomeId < biomes.Length; biomeId++)
            transitionTilemaps[biomeId].SetTilesBlock(bounds, tileBuffer);
        if (decorationTilemap != null)
            decorationTilemap.SetTilesBlock(bounds, tileBuffer);
    }

    private int GetLowestCornerBiome(int x, int y)
    {
        var cornerWidth = chunkSize + 1;
        var northWest = cornerBiomeIds[(y + 1) * cornerWidth + x];
        var northEast = cornerBiomeIds[(y + 1) * cornerWidth + x + 1];
        var southWest = cornerBiomeIds[y * cornerWidth + x];
        var southEast = cornerBiomeIds[y * cornerWidth + x + 1];
        return Mathf.Min(Mathf.Min(northWest, northEast), Mathf.Min(southWest, southEast));
    }

    private int GetTransitionMask(int x, int y, int biomeId)
    {
        var cornerWidth = chunkSize + 1;
        var mask = 0;
        if (cornerBiomeIds[(y + 1) * cornerWidth + x] >= biomeId) mask |= 1;
        if (cornerBiomeIds[(y + 1) * cornerWidth + x + 1] >= biomeId) mask |= 2;
        if (cornerBiomeIds[y * cornerWidth + x] >= biomeId) mask |= 4;
        if (cornerBiomeIds[y * cornerWidth + x + 1] >= biomeId) mask |= 8;
        return mask;
    }

    private TileBase GetGroundVariant(int biomeId, int worldX, int worldY)
    {
        var variants = groundVariantTiles[biomeId];
        if (variants.Length == 1)
            return variants[0];

        // The hash has a uniform distribution across every authored variant (the
        // repeated entries in the source RuleTile preserve intentional weighting).
        // Seamless tiles may therefore vary at cell level without forming bands.
        var index = Mathf.Min(
            (int)(HashToUnit(worldX, worldY, seed + biomeId * 2017 + 491) * variants.Length),
            variants.Length - 1);
        return variants[index];
    }

    private TileBase GetDecoration(int biomeId, int worldX, int worldY)
    {
        if (decorationTiles == null || biomeId >= decorationTiles.Length || decorationTiles[biomeId] == null ||
            decorationTiles[biomeId].Length == 0)
            return null;

        // Broad habitat noise creates clearings and clusters, instead of a uniform grid.
        var habitat = FractalNoise(worldX, worldY, 52, 3, seed + biomeId * 4093 + 733);
        var chance = HashToUnit(worldX, worldY, seed + biomeId * 811 + 929);
        if (chance > decorationDensities[biomeId] * Mathf.Lerp(.2f, 1.65f, habitat))
            return null;

        var variants = decorationTiles[biomeId];
        var index = Mathf.Min((int)(HashToUnit(worldX, worldY, seed + biomeId * 571 + 187) * variants.Length),
            variants.Length - 1);
        return variants[index];
    }

    private void FindDecorationTilemap()
    {
        if (decorationTilemap != null || baseTilemap == null || baseTilemap.transform.parent == null)
            return;

        foreach (var tilemap in baseTilemap.transform.parent.GetComponentsInChildren<Tilemap>(true))
        {
            if (tilemap.name == "Plants Rocks Buildings")
            {
                decorationTilemap = tilemap;
                return;
            }
        }
    }

    private void CreateDecorationPalettes()
    {
        decorationTiles = new TileBase[biomes.Length][];
        decorationDensities = new float[biomes.Length];
        for (var biomeId = 0; biomeId < biomes.Length; biomeId++)
        {
            var definition = catalog.GetDecorations(biomeId);
            decorationTiles[biomeId] = definition?.tiles ?? Array.Empty<TileBase>();
            decorationDensities[biomeId] = definition == null ? 0f : definition.density;
        }
    }

    private static TileBase[] CreateGroundVariantTiles(IslandBiomeTileSet biome)
    {
        if (biome.groundVariants != null && biome.groundVariants.Length >= 15)
            return biome.groundVariants;

        var ruleTile = biome.groundTile as RuleTile;
        if (ruleTile == null || ruleTile.m_TilingRules == null || ruleTile.m_TilingRules.Count == 0)
            return new[] { biome.groundTile };

        var sourceSprites = ruleTile.m_TilingRules[0].m_Sprites;
        if (sourceSprites == null || sourceSprites.Length == 0)
            return new[] { biome.groundTile };

        var variants = new TileBase[sourceSprites.Length];
        var createdTiles = new Dictionary<Sprite, Tile>();
        for (var index = 0; index < sourceSprites.Length; index++)
        {
            var sprite = sourceSprites[index];
            if (!createdTiles.TryGetValue(sprite, out var tile))
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = $"{biome.terrainName}_RuntimeVariant";
                tile.sprite = sprite;
                tile.colliderType = Tile.ColliderType.None;
                tile.flags = TileFlags.LockTransform;
                tile.hideFlags = HideFlags.DontSave;
                createdTiles.Add(sprite, tile);
            }

            variants[index] = tile;
        }

        return variants;
    }

    private int SampleBiome(int worldX, int worldY)
    {
        // Domain warping bends all climate fields with the same low-frequency flow,
        // preventing visible bands or regular Voronoi-like regions.
        var warpX = FractalNoise(worldX, worldY, continentPeriod * 2, 3, seed + 101) * 2f - 1f;
        var warpY = FractalNoise(worldX, worldY, continentPeriod * 2, 3, seed + 211) * 2f - 1f;
        var warpedX = worldX + Mathf.RoundToInt(warpX * domainWarpStrength);
        var warpedY = worldY + Mathf.RoundToInt(warpY * domainWarpStrength);

        var elevation = FractalNoise(warpedX, warpedY, continentPeriod, 4, seed + 17);
        if (elevation < .30f) return 0; // deep ocean
        if (elevation < .38f) return 1; // shallows
        if (elevation < .43f) return 2; // beach

        var humidity = FractalNoise(warpedX, warpedY, 300, 3, seed + 37);
        var heat = FractalNoise(warpedX, warpedY, 360, 3, seed + 59);
        var volcanic = FractalNoise(warpedX, warpedY, 180, 3, seed + 83);
        if (volcanic > .78f && elevation > .55f) return 9; // ashlands: rare, compact regions
        if (elevation > .82f) return 8; // snowy peaks
        if (elevation > .70f) return 7; // highlands
        if (humidity > .69f && elevation < .60f) return 3; // swamp
        if (heat > .63f && humidity < .52f) return 4; // savanna
        return humidity > .58f ? 6 : 5; // forest or grassland
    }

    private bool IsWithinDistance(Vector2Int chunk, int distance)
    {
        return Math.Abs((long)chunk.x - viewerChunk.x) <= distance &&
               Math.Abs((long)chunk.y - viewerChunk.y) <= distance;
    }

    private static int FloorDivide(int value, int divisor)
    {
        var quotient = value / divisor;
        return value % divisor < 0 ? quotient - 1 : quotient;
    }

    // Integer lattice coordinates keep the noise stable even far from the origin.
    private static float FractalNoise(int x, int y, int basePeriod, int octaves, int noiseSeed)
    {
        var total = 0f;
        var amplitude = 1f;
        var amplitudeSum = 0f;
        for (var octave = 0; octave < octaves; octave++)
        {
            var period = Mathf.Max(1, basePeriod >> octave);
            total += ValueNoise(x, y, period, noiseSeed + octave * 7919) * amplitude;
            amplitudeSum += amplitude;
            amplitude *= .5f;
        }
        return total / amplitudeSum;
    }

    private static float ValueNoise(int x, int y, int period, int noiseSeed)
    {
        var cellX = FloorDivide(x, period);
        var cellY = FloorDivide(y, period);
        var localX = (float)(x - (long)cellX * period) / period;
        var localY = (float)(y - (long)cellY * period) / period;
        localX = SmoothStep(localX);
        localY = SmoothStep(localY);

        var south = Mathf.Lerp(HashToUnit(cellX, cellY, noiseSeed), HashToUnit(cellX + 1, cellY, noiseSeed), localX);
        var north = Mathf.Lerp(HashToUnit(cellX, cellY + 1, noiseSeed), HashToUnit(cellX + 1, cellY + 1, noiseSeed), localX);
        return Mathf.Lerp(south, north, localY);
    }

    private static float SmoothStep(float value)
    {
        return value * value * (3f - 2f * value);
    }

    private static float HashToUnit(int x, int y, int noiseSeed)
    {
        unchecked
        {
            var value = (uint)noiseSeed;
            value ^= (uint)x * 0x9E3779B9u;
            value = (value << 13) | (value >> 19);
            value ^= (uint)y * 0x85EBCA6Bu;
            value ^= value >> 16;
            value *= 0x7FEB352Du;
            value ^= value >> 15;
            value *= 0x846CA68Bu;
            value ^= value >> 16;
            return (value & 0x00FFFFFFu) / 16777215f;
        }
    }
}
