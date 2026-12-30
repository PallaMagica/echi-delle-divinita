using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Echi.Gameplay;

/// <summary>Streams deterministic biome chunks into persistent Tilemaps.</summary>
[DisallowMultipleComponent]
public sealed class InfiniteBiomeWorld : MonoBehaviour
{
    [Header("Tilemaps")]
    [SerializeField] private IslandBiomeCatalog catalog;
    [SerializeField] private Tilemap baseTilemap;
    [SerializeField] private Tilemap[] transitionTilemaps = Array.Empty<Tilemap>();
    [SerializeField] private Tilemap decorationTilemap;
    private Tilemap pathTilemap;
    [SerializeField] private Transform viewer;
    private LandscapeMotion landscape;
    private WorldCameraController worldCamera;

    [Header("Streaming")]
    [SerializeField, Min(8)] private int chunkSize = 32;
    [SerializeField, Min(1)] private int viewDistanceInChunks = 2;
    [SerializeField, Min(0)] private int unloadPaddingInChunks = 1;
    [SerializeField, Min(1)] private int chunksGeneratedPerFrame = 1;

    [Header("World shape")]
    [SerializeField] private int seed = 12345;
    [SerializeField] private bool randomizeSeedOnPlay;
    private bool seedChosen;
    internal int TerrainVersion { get; private set; } = 1;

    [Header("Food gathering balance")]
    [SerializeField, Min(.1f)] private float berryRegrowthSeconds = FoodSource.BerryRegrowthSeconds;
    [SerializeField, Min(1)] private int berryFoodCapacity = 4;
    [SerializeField, Min(1)] private int mushroomFoodCapacity = 2;
    [SerializeField, Min(.1f)] private float foodGatherSeconds = .8f;
    public float FoodGatherSeconds => Mathf.Max(.1f, foodGatherSeconds);
    public float BerryRegrowthInterval => Mathf.Max(.1f, berryRegrowthSeconds);
    public long FoodHarvested { get; private set; }
    public long FoodRegrown { get; private set; }
    public long FoodSearchMisses { get; private set; }
    public long FoodSearchAttempts { get; private set; }

    public int ChooseSeed()
    {
        if (!seedChosen)
        {
            if (VillageSave.Pending != null)
            {
                seed = VillageSave.Pending.seed;
                TerrainVersion = VillageSave.Pending.terrainVersion;
            }
            else if (randomizeSeedOnPlay) seed = (BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0) & int.MaxValue) % 1000000;
            seedChosen = true;
        }
        return seed;
    }

    [Serializable]
    public struct FoodAvailability
    {
        public int knownSources, loadedSources, loadedStock, freeLoadedSources;
        public int nearbySources, nearbyStock, knownRegrowingBushes;
        public float radius;
    }
    // Includes registered sources only. Loaded and nearby do not imply path reachability.
    public FoodAvailability GetFoodAvailability(Vector2 center, float radius = 32f)
    {
        var result = new FoodAvailability { radius = radius };
        foreach (var source in foodSources.Values)
        {
            result.knownSources++;
            if (source.Regrows) result.knownRegrowingBushes++;
            if (!source.Loaded) continue;
            result.loadedSources++;
            result.loadedStock += source.Remaining;
            if (source.Remaining > 0 && source.Owner == 0) result.freeLoadedSources++;
            if ((source.Position - center).sqrMagnitude > radius * radius) continue;
            result.nearbySources++;
            result.nearbyStock += source.Remaining;
        }
        return result;
    }
    [SerializeField, Min(32)] private int continentPeriod = 480;
    [SerializeField, Min(1)] private int domainWarpStrength = 96;
    [SerializeField, Min(32)] private int mountainRidgePeriod = 240;
    [SerializeField, Min(1)] private int mountainRidgeWarpStrength = 150;
    [SerializeField, Range(0f, 1f)] private float highlandThreshold = .56f;
    [SerializeField, Range(0f, 1f)] private float snowyPeakThreshold = .76f;

    [Header("Temporary finite gameplay map")]
    [SerializeField] private bool generateFiniteMap = true;
    [SerializeField, Min(64)] private int finiteMapWidth = 256;
    [SerializeField, Min(64)] private int finiteMapHeight = 256;

    [Header("Development validation")]
    [SerializeField] private bool validateEveryBaseTileWrite = true;

    private readonly Dictionary<Vector3Int, StoneSource> stoneSources = new Dictionary<Vector3Int, StoneSource>();
    private VillageResearch research;
    public bool CanExtractStone => research != null && research.PrimitiveToolsUnlocked;
    public void SetResearch(VillageResearch villageResearch) { research = villageResearch; }
    private readonly Dictionary<Vector3Int, TileBase> debugResourceTiles = new Dictionary<Vector3Int, TileBase>();
    private readonly Dictionary<Vector3Int, TileBase> villageResourceTiles = new Dictionary<Vector3Int, TileBase>();
    private readonly Dictionary<Vector3Int, TileBase> berryTiles = new Dictionary<Vector3Int, TileBase>();
    private readonly Dictionary<Vector3Int, Tile> villageTreeTiles = new Dictionary<Vector3Int, Tile>();
    private readonly Dictionary<Vector3Int, int> villageTreeStock = new Dictionary<Vector3Int, int>();
    private int startingPebblesRequired = 6;
    private readonly HashSet<Vector3Int> farmlandCells = new HashSet<Vector3Int>();
    internal HashSet<Vector3Int> DistrictPlots { get; } = new();
    internal HashSet<Vector3Int> DistrictCells { get; } = new();
    internal bool HasDistrictResource(Vector3Int cell) =>
        foodSources.ContainsKey(cell) || stoneSources.ContainsKey(cell) || debugResourceTiles.ContainsKey(cell);
    public bool IsFarmlandCell(Vector3Int cell) => farmlandCells.Contains(cell);
    public void ReserveFarmland(IEnumerable<Vector3Int> cells)
    {
        PreventFoodRegrowth(cells);
        farmlandCells.UnionWith(cells);
    }
    public void ReleaseFarmland(IEnumerable<Vector3Int> cells)
    {
        foreach (var cell in cells) farmlandCells.Remove(cell);
    }
    public int Seed => seed;
    private readonly List<Vector3Int> starterResourceCells = new List<Vector3Int>();
    private bool villageStartPrepared;
    private Vector3Int preparedVillageCell;

    public void ConfigureVillageStart(int pebblesRequired)
    {
        startingPebblesRequired = Mathf.Max(1, pebblesRequired);
        cachedCampfireRevision = -1;
    }

    public enum DebugResourceKind { Tree, Mushrooms, Berries, Pebbles, Rock }

    /// <summary>Places a gatherable resource on a visible, empty land cell for play-mode tests.</summary>
    public bool TryPlaceDebugResource(Vector2 position, DebugResourceKind kind, out string reason)
    {
        reason = "Seleziona una cella di terra libera e generata.";
        if ((!initialized && !Initialize()) || decorationTilemap == null || baseTilemap == null) return false;
        var cell = baseTilemap.WorldToCell(position);
        if (!baseTilemap.HasTile(cell) || DistrictCells.Contains(cell) || IsFarmlandCell(cell) || decorationTilemap.HasTile(cell) ||
            (pathTilemap != null && pathTilemap.HasTile(cell)) ||
            debugResourceTiles.ContainsKey(cell) || SampleBiome(cell.x, cell.y) < 2) return false;
        var center = (Vector2)decorationTilemap.GetCellCenterWorld(cell);
        foreach (var tree in harvestableTrees)
            if (tree != null && ((Vector2)tree.transform.position - center).sqrMagnitude < 1f) return false;

        var tileName = kind == DebugResourceKind.Tree ? "plants_oak" :
            kind == DebugResourceKind.Mushrooms ? "plants_mushrooms" :
            kind == DebugResourceKind.Berries ? "plants_berry_bush" :
            kind == DebugResourceKind.Pebbles ? "rocks_pebbles" : "rocks_rock";
        Tile tile = null;
        for (var biome = 0; biome < catalog.BiomeCount && tile == null; biome++)
        {
            var set = catalog.GetDecorations(biome);
            if (set == null || set.tiles == null) continue;
            foreach (var candidate in set.tiles)
                if (candidate != null && candidate.name == tileName) { tile = candidate as Tile; break; }
        }
        if (tile == null || tile.sprite == null)
        {
            reason = "Sprite della risorsa non disponibile nel catalogo.";
            return false;
        }

        // Prevent the original procedural decoration from returning after a chunk reload.
        clearedDecorationCells.Add(new Vector2Int(cell.x, cell.y));
        if (kind == DebugResourceKind.Tree)
        {
            var root = new GameObject($"Debug Tree {cell.x},{cell.y}");
            root.transform.SetParent(transform, false);
            root.transform.position = center;
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = tile.sprite;
            renderer.sortingOrder = 21;
            landscape.AddTree(GetChunkAt(center), cell, renderer);
            var tree = root.AddComponent<TreeResource>();
            tree.Initialize(3);
            tree.Depleted += OnDebugTreeDepleted;
            harvestableTrees.Add(tree);
            TreeSpawned?.Invoke(tree);
        }
        else
        {
            debugResourceTiles.Add(cell, tile);
            decorationTilemap.SetTile(cell, tile);
            if (kind == DebugResourceKind.Mushrooms || kind == DebugResourceKind.Berries)
            {
                foodSources[cell] = new FoodSource(cell, center, kind == DebugResourceKind.Mushrooms ? Mathf.Max(1, mushroomFoodCapacity) : Mathf.Max(1, berryFoodCapacity),
                    kind == DebugResourceKind.Berries, BerryRegrowthInterval) { Loaded = true };
                if (kind == DebugResourceKind.Berries) berryTiles[cell] = tile;
            }
            else
                stoneSources[cell] = new StoneSource(cell, center, kind == DebugResourceKind.Pebbles ? 2 : 4,
                    kind == DebugResourceKind.Pebbles ? StoneSourceKind.Pebbles : StoneSourceKind.Rock) { Loaded = true };
        }
        placementRevision++;
        reason = "Risorsa piazzata.";
        return true;
    }

    private void OnDebugTreeDepleted(TreeResource tree)
    {
        tree.Depleted -= OnDebugTreeDepleted;
        harvestableTrees.Remove(tree);
        TreeRemoved?.Invoke(tree);
        placementRevision++;
    }
    public StoneSource ReserveStone(Vector2 position, int owner)
    {
        StoneSource nearest = null;
        var distance = float.MaxValue;
        foreach (var source in stoneSources.Values)
        {
            // Until primitive tools are unlocked, only loose pebbles can be gathered by hand.
            if ((source.Kind != StoneSourceKind.Pebbles && !CanExtractStone) || !source.Loaded ||
                source.Remaining <= 0 || source.Owner != 0) continue;
            var candidate = (source.Position - position).sqrMagnitude;
            if (candidate >= distance) continue;
            distance = candidate;
            nearest = source;
        }
        return nearest != null && nearest.Reserve(owner) ? nearest : null;
    }
    public bool HarvestStone(StoneSource source, int owner)
    {
        if (source == null || (source.Kind != StoneSourceKind.Pebbles && !CanExtractStone) ||
            !source.Harvest(owner)) return false;
        if (source.Remaining == 0) TryClearDecoration(source.Cell);
        return true;
    }
    private readonly Dictionary<Vector3Int, FoodSource> foodSources = new Dictionary<Vector3Int, FoodSource>();
    public FoodSource ReserveFood(Vector2 position, int owner, bool berries = true, bool mushrooms = true)
    {
        FoodSearchAttempts++;
        FoodSource nearest = null;
        var distance = float.MaxValue;
        foreach (var source in foodSources.Values)
        {
            if (!source.Loaded || source.Remaining <= 0 || source.Owner != 0) continue;
            if (source.Regrows ? !berries : !mushrooms) continue;
            var candidate = (source.Position - position).sqrMagnitude;
            if (candidate >= distance) continue;
            distance = candidate;
            nearest = source;
        }
        if (nearest != null && nearest.Reserve(owner)) return nearest;
        FoodSearchMisses++;
        return null;
    }
    public bool HarvestFood(FoodSource source, int owner)
    {
        if (source == null || !source.Harvest(owner)) return false;
        FoodHarvested++;
        if (source.Remaining == 0)
        {
            if (source.Regrows)
            {
                decorationTilemap.SetTile(source.Cell, null);
                placementRevision++;
            }
            else TryClearDecoration(source.Cell);
        }
        return true;
    }

    private readonly HashSet<Vector2Int> loadedChunks = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> pendingChunks = new HashSet<Vector2Int>();
    private readonly Queue<Vector2Int> chunkQueue = new Queue<Vector2Int>();
    private readonly List<Vector2Int> chunksToUnload = new List<Vector2Int>();
    private readonly Dictionary<Vector2Int, List<TreeResource>> treesByChunk = new Dictionary<Vector2Int, List<TreeResource>>();
    private readonly Dictionary<TreeResource, Vector2Int> treeCells = new Dictionary<TreeResource, Vector2Int>();
    private readonly HashSet<Vector2Int> felledTreeCells = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> clearedDecorationCells = new HashSet<Vector2Int>();
    private readonly List<TreeResource> harvestableTrees = new List<TreeResource>();
    private Vector3Int cachedCampfireCell;
    private Vector3 cachedCampfireLocation;
    private int cachedCampfireRevision = -1;
    private int placementRevision;
    internal int PlacementRevision => placementRevision;
    private bool cachedCampfireValid;
    private readonly HashSet<Vector3Int> treeObstacles = new();
    private int obstacleRevision = -1;

    // Tree placement, depletion and chunk changes already invalidate placementRevision.
    internal bool HasTreeAt(Vector3Int cell)
    {
        if (obstacleRevision != placementRevision)
        {
            treeObstacles.Clear();
            foreach (var tree in harvestableTrees)
                if (tree != null) treeObstacles.Add(baseTilemap.WorldToCell(tree.transform.position));
            obstacleRevision = placementRevision;
        }
        return treeObstacles.Contains(cell);
    }

    public IReadOnlyList<TreeResource> HarvestableTrees => harvestableTrees;
    public event Action<TreeResource> TreeSpawned;
    public event Action<TreeResource> TreeRemoved;

    // Retain only the walkability bit for each loaded cell, using the same
    // four corner samples that generated the terrain.
    private readonly Dictionary<Vector2Int, bool[]> walkableChunks = new();

    /// <summary>Loaded land passable by people; buildings have stricter terrain rules.</summary>
    public bool IsWalkableCell(Vector3Int cell)
    {
        if (!initialized && !Initialize() || baseTilemap.GetTile(cell) == null) return false;
        var chunk = new Vector2Int(FloorDivide(cell.x, chunkSize), FloorDivide(cell.y, chunkSize));
        if (walkableChunks.TryGetValue(chunk, out var cells))
            return cells[(cell.y - chunk.y * chunkSize) * chunkSize + cell.x - chunk.x * chunkSize];
        for (var y = 0; y <= 1; y++)
        for (var x = 0; x <= 1; x++)
        {
            var biome = SampleBiome(cell.x + x, cell.y + y);
            if (biome < 2 || biome > 8) return false;
        }
        return true;
    }

    /// <summary>Only loaded, walkable village terrain may hold a building or a path.</summary>
    public bool IsVillageTerrainCell(Vector3Int cell)
    {
        if (!initialized && !Initialize()) return false;
        if (baseTilemap.GetTile(cell) == null) return false;
        // The rendered tile uses four biome corners, so all four must allow
        // village structures to avoid a beach or mountain transition.
        for (var y = 0; y <= 1; y++)
        for (var x = 0; x <= 1; x++)
        {
            var biome = SampleBiome(cell.x + x, cell.y + y);
            if (biome < 4 || biome > 6) return false;
        }
        return true;
    }

    /// <summary>Removes a worked decoration and keeps it cleared if its chunk streams again.</summary>
    public bool TryClearDecoration(Vector3Int cell)
    {
        if (!initialized && !Initialize() || decorationTilemap == null) return false;
        var decoration = decorationTilemap.GetTile(cell);
        // A harvested berry bush is temporarily invisible; clearing its cell for
        // a building must still cancel its future regrowth.
        if (foodSources.TryGetValue(cell, out var existingFood))
        {
            existingFood.ClearPermanently();
            berryTiles.Remove(cell);
            villageResourceTiles.Remove(cell);
            debugResourceTiles.Remove(cell);
            clearedDecorationCells.Add(new Vector2Int(cell.x, cell.y));
            placementRevision++;
        }
        if (decoration == null || decoration.name.StartsWith("buildings_", StringComparison.OrdinalIgnoreCase))
            return false;
        if (stoneSources.TryGetValue(cell, out var stone))
        {
            stone.Loaded = false;
            stone.Release(stone.Owner);
        }
        if (foodSources.TryGetValue(cell, out var food))
        {
            food.Loaded = false;
            food.Release(food.Owner);
        }
        clearedDecorationCells.Add(new Vector2Int(cell.x, cell.y));
        debugResourceTiles.Remove(cell);
        villageResourceTiles.Remove(cell);
        decorationTilemap.SetTile(cell, null);
        placementRevision++;
        return true;
    }

    public Tilemap GroundTilemap => baseTilemap;
    public Tilemap DecorationTilemap => decorationTilemap;

    public void PreventFoodRegrowth(IEnumerable<Vector3Int> cells)
    {
        foreach (var cell in cells)
            if (foodSources.TryGetValue(cell, out var food))
            {
                food.ClearPermanently();
                berryTiles.Remove(cell);
                villageResourceTiles.Remove(cell);
                debugResourceTiles.Remove(cell);
                clearedDecorationCells.Add(new Vector2Int(cell.x, cell.y));
                decorationTilemap.SetTile(cell, null);
            }
        placementRevision++;
    }

    private void UpdateBerryRegrowth(float seconds)
    {
        foreach (var pair in foodSources)
        {
            var source = pair.Value;
            var previousStock = source.Remaining;
            var grew = source.AdvanceRegrowth(seconds);
            FoodRegrown += source.Remaining - previousStock;
            if (!grew || !source.Loaded ||
                !berryTiles.TryGetValue(pair.Key, out var tile)) continue;
            // House/path planning permanently clears sources before occupying cells.
            if (decorationTilemap != null && !decorationTilemap.HasTile(pair.Key) &&
                (pathTilemap == null || !pathTilemap.HasTile(pair.Key)))
            {
                decorationTilemap.SetTile(pair.Key, tile);
                placementRevision++;
            }
        }
    }

    private Tile FindResourceTile(string name)
    {
        for (var biome = 0; biome < catalog.BiomeCount; biome++)
        {
            var set = catalog.GetDecorations(biome);
            if (set?.tiles == null) continue;
            foreach (var tile in set.tiles)
                if (tile is Tile candidate && candidate.name == name && candidate.sprite != null)
                    return candidate;
        }
        return null;
    }

    private static readonly Vector3Int[] StarterDirections =
        { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };

    // Validate without mutating the world: hover previews cannot spawn resources.
    private bool TryPlanStarterResources(Vector3 center)
    {
        starterResourceCells.Clear();
        FindPathTilemap();
        if (!AutomaticVillageLayout.TryPlanHouse(center, center + new Vector3(3.1f, -1.6f),
                this, baseTilemap, decorationTilemap, pathTilemap, harvestableTrees, out var plan)) return false;
        if (FindResourceTile("rocks_pebbles") == null) return false;
        var excluded = new HashSet<Vector3Int>(plan.FootprintCells);
        excluded.UnionWith(plan.PathCells);
        var origin = baseTilemap.WorldToCell(center);
        var start = baseTilemap.WorldToCell(center + new Vector3(0, -1.6f));
        var treeCells = new HashSet<Vector3Int>();
        foreach (var tree in harvestableTrees)
            if (tree != null) treeCells.Add(baseTilemap.WorldToCell(tree.transform.position));
        var reachable = ReachableStarterCells(start, origin, treeCells);
        var storageCell = baseTilemap.WorldToCell(center + new Vector3(3.1f, -1.6f));
        if (!reachable.Contains(storageCell)) return false;
        var needed = Mathf.CeilToInt(startingPebblesRequired / 2f);
        var candidates = new List<Vector3Int>();
        // Keep the founding clearing free. Spread deposits through the outer area.
        for (var y = -16; y <= 16; y++)
        for (var x = -16; x <= 16; x++)
        {
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) < 8) continue;
            var cell = origin + new Vector3Int(x, y, 0);
            if (!reachable.Contains(cell) || excluded.Contains(cell) ||
                (pathTilemap != null && pathTilemap.HasTile(cell)) || foodSources.ContainsKey(cell) ||
                stoneSources.ContainsKey(cell)) continue;
            var freeNeighbors = 0;
            foreach (var direction in StarterDirections)
                if (reachable.Contains(cell + direction)) freeNeighbors++;
            if (freeNeighbors == 4) candidates.Add(cell);
        }
        while (starterResourceCells.Count < needed)
        {
            var bestDistance = -1;
            var best = Vector3Int.zero;
            foreach (var cell in candidates)
            {
                var distance = (cell - origin).sqrMagnitude;
                foreach (var selected in starterResourceCells)
                    distance = Mathf.Min(distance, (cell - selected).sqrMagnitude);
                if (distance < 36 || distance <= bestDistance) continue;
                bestDistance = distance;
                best = cell;
            }
            if (bestDistance < 0) return false;
            starterResourceCells.Add(best);
        }
        if (starterResourceCells.Count != needed) return false;
        // All resource approach cells must remain connected after adding props.
        treeCells.UnionWith(starterResourceCells);
        reachable = ReachableStarterCells(start, origin, treeCells);
        if (!reachable.Contains(storageCell)) return false;
        bool wood = false, food = false;
        foreach (var cell in reachable)
        {
            foreach (var direction in StarterDirections)
            {
                var nearby = cell + direction;
                if (treeCells.Contains(nearby) && !starterResourceCells.Contains(nearby)) wood = true;
                if (foodSources.TryGetValue(nearby, out var source) && source.Loaded && source.Remaining > 0) food = true;
            }
            if (wood && food) break;
        }
        if (!wood || !food) return false;
        foreach (var resource in starterResourceCells)
        {
            var accessible = true;
            foreach (var direction in StarterDirections)
                if (!reachable.Contains(resource + direction)) { accessible = false; break; }
            if (!accessible) return false;
        }
        return true;
    }

    private HashSet<Vector3Int> ReachableStarterCells(Vector3Int start, Vector3Int origin,
        HashSet<Vector3Int> blocked)
    {
        var result = new HashSet<Vector3Int>();
        var queue = new Queue<Vector3Int>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            if (result.Contains(cell) || Mathf.Abs(cell.x - origin.x) > 18 ||
                Mathf.Abs(cell.y - origin.y) > 18 || !IsWalkableCell(cell) || blocked.Contains(cell) ||
                decorationTilemap.HasTile(cell)) continue;
            result.Add(cell);
            foreach (var direction in StarterDirections) queue.Enqueue(cell + direction);
        }
        return result;
    }

    /// <summary>Seeds only the research pebbles once, retaining the validated first house lot.</summary>
    public bool PrepareVillageStart(Vector3 center)
    {
        if (villageStartPrepared) return baseTilemap.WorldToCell(center) == preparedVillageCell;
        if (!TryPlanStarterResources(center)) return false;
        var tile = FindResourceTile("rocks_pebbles");
        var remaining = startingPebblesRequired;
        foreach (var cell in starterResourceCells)
        {
            var position = decorationTilemap.GetCellCenterWorld(cell);
            clearedDecorationCells.Add(new Vector2Int(cell.x, cell.y));
            villageResourceTiles[cell] = tile;
            decorationTilemap.SetTile(cell, tile);
            var stock = Mathf.Min(2, remaining);
            stoneSources[cell] = new StoneSource(cell, position, stock,
                StoneSourceKind.Pebbles) { Loaded = true };
            remaining -= stock;
        }
        preparedVillageCell = baseTilemap.WorldToCell(center);
        villageStartPrepared = true;
        placementRevision++;
        return true;
    }

    public bool LandingAreaLoaded(Vector2 position)
    {
        if (generateFiniteMap) return baseTilemap.HasTile(baseTilemap.WorldToCell(position));
        var center = GetChunkAt(position);
        for (int y = -viewDistanceInChunks; y <= viewDistanceInChunks; y++)
        for (int x = -viewDistanceInChunks; x <= viewDistanceInChunks; x++)
            if (!loadedChunks.Contains(center + new Vector2Int(x, y))) return false;
        return true;
    }

    public bool TryGetCampfireLocation(Vector3 worldPosition, out Vector3 location)
    {
        location = worldPosition;
        if (!initialized && !Initialize()) return false;
        var cell = baseTilemap.WorldToCell(worldPosition);
        if (cachedCampfireRevision == placementRevision && cachedCampfireCell == cell)
        {
            location = cachedCampfireLocation;
            return cachedCampfireValid;
        }
        cachedCampfireCell = cell;
        cachedCampfireRevision = placementRevision;
        cachedCampfireValid = IsCampfireCellValid(cell, out cachedCampfireLocation);
        location = cachedCampfireLocation;
        return cachedCampfireValid;
    }

    private bool IsCampfireCellValid(Vector3Int cell, out Vector3 location)
    {
        location = baseTilemap.GetCellCenterWorld(cell);
        if (baseTilemap.GetTile(cell) == null) return false;
        // Leave room for the starting villagers, depot and first house.
        for (var y = -3; y <= 3; y++)
        for (var x = -2; x <= 5; x++)
        {
            if (baseTilemap.GetTile(new Vector3Int(cell.x + x, cell.y + y, 0)) == null) return false;
            var biome = SampleBiome(cell.x + x, cell.y + y);
            if (biome != 4 && biome != 5 && biome != 6) return false;
        }
        if (decorationTilemap != null &&
            (decorationTilemap.HasTile(cell) ||
             decorationTilemap.HasTile(cell + new Vector3Int(3, -2, 0)) ||
             decorationTilemap.HasTile(cell + new Vector3Int(3, -1, 0)))) return false;
        if (pathTilemap != null)
            for (var y = -1; y <= 1; y++)
            for (var x = -1; x <= 1; x++)
                if (pathTilemap.HasTile(cell + new Vector3Int(x, y, 0))) return false;
        foreach (var tree in harvestableTrees)
            if (tree != null && (Vector2.Distance(tree.transform.position, location) < 1.5f ||
                Vector2.Distance(tree.transform.position, location + new Vector3(3.1f, -1.6f)) < 1.5f))
                return false;
        return TryPlanStarterResources(location);
    }

    /// <summary>Finds a land clearing beside a harvestable forest tree for a new village.</summary>
    public bool TryFindVillageStart(Vector2 preferredWorldPosition, out Vector2 start)
    {
        start = preferredWorldPosition;
        if (!initialized && !Initialize()) return false;
        var center = baseTilemap.WorldToCell(preferredWorldPosition);
        for (var radius = 0; radius <= 64; radius++)
        {
            for (var by = -radius; by <= radius; by++)
            for (var bx = -radius; bx <= radius; bx++)
            {
                if (Mathf.Max(Mathf.Abs(bx), Mathf.Abs(by)) != radius) continue;
                var blockX = FloorDivide(center.x, 2) + bx;
                var blockY = FloorDivide(center.y, 2) + by;
                var choice = Hash(blockX, blockY, seed + 9187) % 4u;
                var treeX = blockX * 2 + (int)(choice & 1u);
                var treeY = blockY * 2 + (int)(choice >> 1);
                if (SampleBiome(treeX, treeY) != 6) continue;
                var habitat = Mathf.PerlinNoise((treeX + seed) * .035f, (treeY - seed) * .035f);
                if (!IsForestTreeCell(treeX, treeY, habitat)) continue;
                foreach (var offset in new[] { new Vector2Int(8, 0), new Vector2Int(-8, 0),
                    new Vector2Int(0, 8), new Vector2Int(0, -8) })
                {
                    var villageX = treeX + offset.x;
                    var villageY = treeY + offset.y;
                    var biome = SampleBiome(villageX, villageY);
                    if (biome != 5 && biome != 6) continue;
                    start = baseTilemap.GetCellCenterWorld(new Vector3Int(villageX, villageY, 0));
                    return true;
                }
            }
        }
        return false;
    }

    private IslandBiomeTileSet[] biomes;
    private TileBase[][] groundVariants;
    private HashSet<Sprite>[] allowedGroundSprites;
    private BiomeSampler sampler;
    private int[] cornerBiomeIds;
    private TileBase[] baseTiles;
    private TileBase[] layerTiles;
    private Vector2Int viewerChunk;
    private PrototypeBootstrap villageAnchor;
    private bool hasVillageChunk;
    private Vector2Int villageChunk;
    private bool hasViewerChunk;
    private bool initialized;
    private bool hasValidatedInitialChunk;

    internal bool SupportsVillageSave => !generateFiniteMap;

    internal void CaptureResources(VillageSnapshot data)
    {
        data.felled = new List<Vector2Int>(felledTreeCells).ToArray();
        data.cleared = new List<Vector2Int>(clearedDecorationCells).ToArray();
        var trees = new Dictionary<Vector3Int, int>(villageTreeStock);
        foreach (var pair in treeCells)
            if (pair.Key.Remaining < 3) trees[(Vector3Int)pair.Value] = pair.Key.Remaining;
        var stocks = new List<VillageSnapshot.Stock>();
        foreach (var pair in trees)
            stocks.Add(new VillageSnapshot.Stock { cell = pair.Key, amount = pair.Value });
        data.trees = stocks.ToArray();
        stocks.Clear();
        foreach (var s in stoneSources.Values)
        {
            if (!villageResourceTiles.TryGetValue(s.Cell, out var tile)) debugResourceTiles.TryGetValue(s.Cell, out tile);
            if (s.Remaining == 0 || (tile == null && s.Remaining == s.InitialStock)) continue;
            stocks.Add(new VillageSnapshot.Stock { cell = s.Cell, amount = s.Remaining, kind = s.Kind,
                capacity = s.InitialStock, tile = tile == null ? "" : tile.name });
        }
        data.stones = stocks.ToArray();
        stocks.Clear();
        foreach (var s in foodSources.Values)
        {
            debugResourceTiles.TryGetValue(s.Cell, out var tile);
            if ((!s.Regrows && s.Remaining == 0) || (tile == null && s.Remaining == s.Capacity)) continue;
            stocks.Add(new VillageSnapshot.Stock { cell = s.Cell, amount = s.Remaining, capacity = s.Capacity,
                timer = s.RegrowthTimer, regrows = s.Regrows, tile = tile == null ? "" : tile.name });
        }
        data.plants = stocks.ToArray();
    }

    private void RestoreResources(VillageSnapshot data)
    {
        felledTreeCells.UnionWith(data.felled);
        clearedDecorationCells.UnionWith(data.cleared);
        foreach (var s in data.trees) villageTreeStock[s.cell] = s.amount;
        foreach (var s in data.stones)
        {
            var stone = new StoneSource(s.cell, decorationTilemap.GetCellCenterWorld(s.cell), s.capacity, s.kind);
            stone.Restore(s.amount);
            stoneSources[s.cell] = stone;
            if (!string.IsNullOrEmpty(s.tile)) villageResourceTiles[s.cell] = FindResourceTile(s.tile);
        }
        foreach (var s in data.plants)
        {
            var food = new FoodSource(s.cell, decorationTilemap.GetCellCenterWorld(s.cell), s.capacity, s.regrows, BerryRegrowthInterval);
            food.Restore(s.amount, s.timer);
            foodSources[s.cell] = food;
            if (string.IsNullOrEmpty(s.tile)) continue;
            var tile = FindResourceTile(s.tile);
            debugResourceTiles[s.cell] = tile;
            if (s.regrows) berryTiles[s.cell] = tile;
        }
        preparedVillageCell = baseTilemap.WorldToCell(data.center);
        villageStartPrepared = true;
    }

    private void Awake()
    {
        Initialize();
    }

    private void Start()
    {
        if (!initialized && !Initialize())
            return;
        if (generateFiniteMap)
        {
            if (!ResolveViewer())
                return;
            StartCoroutine(GenerateFiniteGameplayMap());
            return;
        }
        if (!ResolveViewer())
            return;

        UpdateViewerChunk();
        var save = VillageSave.Pending;
        if (save != null) RestoreResources(save);
        // Rebuild the village neighbourhood before binding construction obstacles.
        var radius = save == null ? 0 : viewDistanceInChunks;
        for (var y = -radius; y <= radius; y++)
        for (var x = -radius; x <= radius; x++)
        {
            var chunk = viewerChunk + new Vector2Int(x, y);
            GenerateChunk(chunk);
            loadedChunks.Add(chunk);
        }
        if (save != null)
        {
            VillageSave.Pending = null;
            FindFirstObjectByType<PrototypeBootstrap>().RestoreVillage(save);
        }
        QueueMissingChunks();
        Debug.Log($"InfiniteBiomeWorld generated verified initial chunk {viewerChunk}.", this);
    }

    private void LateUpdate()
    {
        if (landscape == null) return;
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return;
        if (worldCamera == null || worldCamera.gameObject != cam.gameObject)
            worldCamera = cam.GetComponent<WorldCameraController>();
        if (worldCamera != null && worldCamera.IsMapView) landscape.Hide();
        else if (villageAnchor != null && villageAnchor.Life != null)
            landscape.Draw(cam, (float)villageAnchor.Life.Elapsed, villageAnchor.Life.Hour, villageAnchor.VillageCenter);
        else landscape.Draw(cam, Time.time, 12, null);
    }

    private void OnDisable() => landscape?.Hide();

    private void Update()
    {
        UpdateBerryRegrowth(Time.deltaTime);
        if (generateFiniteMap)
            return;
        if (!initialized && !Initialize() || !ResolveViewer())
            return;

        if (villageAnchor == null) villageAnchor = FindFirstObjectByType<PrototypeBootstrap>();
        var villageReady = villageAnchor != null && villageAnchor.VillageStarted;
        var nextVillageChunk = villageReady ? GetChunkAt(villageAnchor.VillageCenter) : default;
        var anchorChanged = villageReady != hasVillageChunk || (villageReady && nextVillageChunk != villageChunk);
        hasVillageChunk = villageReady;
        villageChunk = nextVillageChunk;
        var nextChunk = GetChunkAt(viewer.position);
        if (!hasViewerChunk || nextChunk != viewerChunk || anchorChanged)
        {
            viewerChunk = nextChunk;
            hasViewerChunk = true;
            UnloadDistantChunks();
            QueueMissingChunks();
        }

        var generated = 0;
        while (generated < chunksGeneratedPerFrame && chunkQueue.Count > 0)
        {
            var chunk = chunkQueue.Dequeue();
            pendingChunks.Remove(chunk);
            if (loadedChunks.Contains(chunk) || !IsWithinDistance(chunk, viewDistanceInChunks))
                continue;

            GenerateChunk(chunk);
            loadedChunks.Add(chunk);
            generated++;
        }
    }

    private bool Initialize()
    {
        if (initialized)
            return true;
        if (catalog == null || baseTilemap == null || catalog.BiomeCount < 2 ||
            transitionTilemaps == null || transitionTilemaps.Length < catalog.BiomeCount)
        {
            Debug.LogError("InfiniteBiomeWorld requires a catalog, base Tilemap and one transition Tilemap slot per biome.", this);
            enabled = false;
            return false;
        }

        ChooseSeed();
        biomes = new IslandBiomeTileSet[catalog.BiomeCount];
        groundVariants = new TileBase[catalog.BiomeCount][];
        allowedGroundSprites = new HashSet<Sprite>[catalog.BiomeCount];
        for (var biomeId = 0; biomeId < catalog.BiomeCount; biomeId++)
        {
            var biome = catalog.GetBiome(biomeId);
            if (biome == null || biome.groundVariants == null || biome.groundVariants.Length < 15 ||
                (biomeId > 0 && transitionTilemaps[biomeId] == null))
            {
                Debug.LogError($"Biome {biomeId} does not satisfy the ground-variant contract.", this);
                enabled = false;
                return false;
            }

            var sprites = new HashSet<Sprite>();
            foreach (var variant in biome.groundVariants)
            {
                if (!(variant is Tile tile) || tile.sprite == null)
                {
                    Debug.LogError($"Biome {biome.terrainName} has a ground variant without a Tile sprite.", this);
                    enabled = false;
                    return false;
                }
                sprites.Add(tile.sprite);
            }
            if (sprites.Count < 15)
            {
                Debug.LogError($"Biome {biome.terrainName} exposes only {sprites.Count} distinct ground sprites.", this);
                enabled = false;
                return false;
            }

            biomes[biomeId] = biome;
            groundVariants[biomeId] = biome.groundVariants;
            allowedGroundSprites[biomeId] = sprites;
        }

        sampler = new BiomeSampler(seed, continentPeriod, domainWarpStrength, mountainRidgePeriod,
            mountainRidgeWarpStrength, highlandThreshold, snowyPeakThreshold, TerrainVersion == 0);
        cornerBiomeIds = new int[(chunkSize + 1) * (chunkSize + 1)];
        baseTiles = new TileBase[chunkSize * chunkSize];
        layerTiles = new TileBase[chunkSize * chunkSize];
        FindDecorationTilemap();
        FindPathTilemap();
        landscape = new LandscapeMotion(this, pathTilemap, chunkSize);
        ClearRuntimeMaps();
        initialized = true;
        return true;
    }

    private bool ResolveViewer()
    {
        if (viewer == null && Camera.main != null)
            viewer = Camera.main.transform;
        if (viewer == null)
        {
            Debug.LogError("InfiniteBiomeWorld requires a Viewer or Main Camera.", this);
            enabled = false;
            return false;
        }

        if (viewer.GetComponent<Camera>() != null && viewer.GetComponent<WorldCameraController>() == null)
            viewer.gameObject.AddComponent<WorldCameraController>();
        return true;
    }

    private void UpdateViewerChunk()
    {
        viewerChunk = GetChunkAt(viewer.position);
        hasViewerChunk = true;
    }

    private Vector2Int GetChunkAt(Vector3 worldPosition)
    {
        var cell = baseTilemap.WorldToCell(worldPosition);
        return new Vector2Int(FloorDivide(cell.x, chunkSize), FloorDivide(cell.y, chunkSize));
    }

    private void GenerateChunk(Vector2Int chunk)
    {
        landscape.Begin(chunk);
        var walkable = new bool[chunkSize * chunkSize];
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
                var biomeId = GetLowestCornerBiome(x, y);
                walkable[y * chunkSize + x] = biomeId >= 2 && GetTransitionMask(x, y, 9) == 0;
                baseTiles[y * chunkSize + x] = GetGroundVariant(biomeId, originX + x, originY + y);
                landscape.AddCell(chunk, originX + x, originY + y, biomeId,
                    biomeId < 2 ? GetTransitionMask(x, y, 2) : 0);
            }
        }
        baseTilemap.SetTilesBlock(bounds, baseTiles);
        walkableChunks[chunk] = walkable;
        placementRevision++;

        for (var biomeId = 1; biomeId < biomes.Length; biomeId++)
        {
            for (var y = 0; y < chunkSize; y++)
            {
                for (var x = 0; x < chunkSize; x++)
                {
                    var mask = GetTransitionMask(x, y, biomeId);
                    layerTiles[y * chunkSize + x] = mask == 0 ? null : biomes[biomeId].transitionMasks[mask];
                }
            }
            transitionTilemaps[biomeId].SetTilesBlock(bounds, layerTiles);
        }

        if (validateEveryBaseTileWrite && !hasValidatedInitialChunk)
        {
            VerifyBaseTileWrites(originX, originY);
            VerifyHomogeneousCellsAreNotCovered(originX, originY);
            hasValidatedInitialChunk = true;
        }

        GenerateDecorations(bounds, originX, originY);
    }


    private void VerifyBaseTileWrites(int originX, int originY)
    {
        for (var y = 0; y < chunkSize; y++)
        {
            for (var x = 0; x < chunkSize; x++)
            {
                var index = y * chunkSize + x;
                var cell = new Vector3Int(originX + x, originY + y, 0);
                var expected = baseTiles[index];
                var actual = baseTilemap.GetTile(cell);
                var actualSprite = baseTilemap.GetSprite(cell);
                var biomeId = GetLowestCornerBiome(x, y);
                if (actual != expected || actualSprite == null || !allowedGroundSprites[biomeId].Contains(actualSprite))
                    throw new InvalidOperationException($"Ground variant verification failed at {cell}: expected {expected.name}, got {actual?.name}.");
            }
        }
    }

    private void VerifyHomogeneousCellsAreNotCovered(int originX, int originY)
    {
        var cornerWidth = chunkSize + 1;
        for (var y = 0; y < chunkSize; y++)
        {
            for (var x = 0; x < chunkSize; x++)
            {
                var biome = cornerBiomeIds[y * cornerWidth + x];
                if (cornerBiomeIds[(y + 1) * cornerWidth + x] != biome ||
                    cornerBiomeIds[(y + 1) * cornerWidth + x + 1] != biome ||
                    cornerBiomeIds[y * cornerWidth + x + 1] != biome)
                    continue;

                var cell = new Vector3Int(originX + x, originY + y, 0);
                for (var overlayId = 1; overlayId < biomes.Length; overlayId++)
                {
                    if (transitionTilemaps[overlayId].GetTile(cell) != null)
                        throw new InvalidOperationException(
                            $"Transition overlay {overlayId} covers homogeneous biome {biome} at {cell}.");
                }
            }
        }
    }

    private void GenerateDecorations(BoundsInt bounds, int originX, int originY)
    {
        if (decorationTilemap == null)
            return;

        var chunk = new Vector2Int(FloorDivide(originX, chunkSize), FloorDivide(originY, chunkSize));
        var chunkTrees = new List<TreeResource>();
        treesByChunk[chunk] = chunkTrees;

        for (var y = 0; y < chunkSize; y++)
        {
            for (var x = 0; x < chunkSize; x++)
            {
                var biomeId = GetLowestCornerBiome(x, y);
                var set = catalog.GetDecorations(biomeId);
                var worldX = originX + x;
                var worldY = originY + y;
                if (clearedDecorationCells.Contains(new Vector2Int(worldX, worldY)))
                {
                    var clearedCell = new Vector3Int(worldX, worldY, 0);
                    if (villageTreeTiles.TryGetValue(clearedCell, out var treeTile) &&
                        !felledTreeCells.Contains(new Vector2Int(worldX, worldY)))
                    {
                        SpawnForestTree(chunkTrees, worldX, worldY, treeTile.sprite);
                        layerTiles[y * chunkSize + x] = null;
                        continue;
                    }
                    if (debugResourceTiles.TryGetValue(clearedCell, out var debugTile) ||
                        villageResourceTiles.TryGetValue(clearedCell, out debugTile))
                    {
                        layerTiles[y * chunkSize + x] = debugTile;
                        if (foodSources.TryGetValue(clearedCell, out var debugFood))
                        {
                            debugFood.Loaded = true;
                            if (debugFood.Remaining == 0) layerTiles[y * chunkSize + x] = null;
                        }
                        if (stoneSources.TryGetValue(clearedCell, out var debugStone)) debugStone.Loaded = true;
                    }
                    else layerTiles[y * chunkSize + x] = null;
                    continue;
                }
                var habitat = Mathf.PerlinNoise((worldX + seed) * .035f, (worldY - seed) * .035f);
                var clusteredDensity = set == null ? 0f : set.density * Mathf.Lerp(.15f, 1.65f, habitat);
                // Broad humidity patches form groves and clearings. One deterministic
                // candidate per 2x2 cells keeps canopies apart across chunk borders.
                if (biomeId == 6 && set != null && set.tiles != null && set.tiles.Length >= 4 &&
                    !felledTreeCells.Contains(new Vector2Int(worldX, worldY)) &&
                    IsForestTreeCell(worldX, worldY, habitat))
                {
                    var tile = set.tiles[Hash(worldX, worldY, seed + 7301) % 4u] as Tile;
                    if (tile != null && tile.sprite != null)
                    {
                        SpawnForestTree(chunkTrees, worldX, worldY, tile.sprite);
                        layerTiles[y * chunkSize + x] = null;
                        continue;
                    }
                }
                if (set == null || set.tiles == null || set.tiles.Length == 0 ||
                    HashToUnit(worldX, worldY, seed + biomeId * 1013) >= clusteredDensity)
                {
                    layerTiles[y * chunkSize + x] = null;
                    continue;
                }
                // In forests the first four catalog entries are tree sprites. All
                // visible trees must be the harvestable objects spawned above.
                var firstDecoration = biomeId == 6 && set.tiles.Length > 4 ? 4 : 0;
                var decorationCount = set.tiles.Length - firstDecoration;
                layerTiles[y * chunkSize + x] = set.tiles[firstDecoration +
                    (int)(Hash(worldX, worldY, seed + biomeId * 1231) % (uint)decorationCount)];
                var foodTile = layerTiles[y * chunkSize + x];
                // Use existing biome props, never a second random resource distribution.
                if (foodTile != null && IsCommonStone(foodTile.name))
                {
                    var cell = new Vector3Int(worldX, worldY, 0);
                    if (!stoneSources.TryGetValue(cell, out var stone))
                    {
                        var stock = foodTile.name == "rocks_boulder" ? 8 :
                            foodTile.name == "rocks_pebbles" ? 2 : 4;
                        stone = new StoneSource(cell, decorationTilemap.GetCellCenterWorld(cell), stock,
                            foodTile.name == "rocks_pebbles" ? StoneSourceKind.Pebbles : StoneSourceKind.Rock);
                        stoneSources.Add(cell, stone);
                    }
                    stone.Loaded = true;
                    if (stone.Remaining == 0) layerTiles[y * chunkSize + x] = null;
                }
                if (foodTile != null && (foodTile.name == "plants_mushrooms" || foodTile.name == "plants_berry_bush"))
                {
                    var cell = new Vector3Int(worldX, worldY, 0);
                    if (!foodSources.TryGetValue(cell, out var source))
                    {
                        source = new FoodSource(cell, decorationTilemap.GetCellCenterWorld(cell),
                            foodTile.name == "plants_mushrooms" ? Mathf.Max(1, mushroomFoodCapacity) : Mathf.Max(1, berryFoodCapacity), foodTile.name == "plants_berry_bush", BerryRegrowthInterval);
                        foodSources.Add(cell, source);
                    }
                    if (source.Regrows) berryTiles[cell] = foodTile;
                    source.Loaded = true;
                    if (source.Remaining == 0) layerTiles[y * chunkSize + x] = null;
                }
            }
        }
        decorationTilemap.SetTilesBlock(bounds, layerTiles);
    }

    private static bool IsCommonStone(string name)
    {
        return name == "rocks_pebbles" || name == "rocks_rock" ||
            name == "rocks_sandstone" || name == "rocks_mossy_rock" ||
            name == "rocks_boulder" || name == "rocks_snowy_rock";
    }

    private bool IsForestTreeCell(int x, int y, float habitat)
    {
        if (habitat < .43f) return false;
        var blockX = FloorDivide(x, 2);
        var blockY = FloorDivide(y, 2);
        var choice = Hash(blockX, blockY, seed + 9187) % 4u;
        if (x != blockX * 2 + (int)(choice & 1u) || y != blockY * 2 + (int)(choice >> 1)) return false;
        return HashToUnit(blockX, blockY, seed + 5197) < Mathf.InverseLerp(.43f, .67f, habitat);
    }

    private void SpawnForestTree(List<TreeResource> chunkTrees, int x, int y, Sprite sprite)
    {
        var cell = new Vector3Int(x, y, 0);
        var treeObject = new GameObject($"Forest Tree {x},{y}");
        treeObject.transform.SetParent(transform, false);
        treeObject.transform.position = decorationTilemap.GetCellCenterWorld(cell);
        var renderer = treeObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 21;
        landscape.AddTree(GetChunkAt(treeObject.transform.position), cell, renderer);
        var resource = treeObject.AddComponent<TreeResource>();
        resource.Initialize(villageTreeStock.TryGetValue(cell, out var stock) ? stock : 3);
        resource.Depleted += OnTreeDepleted;
        treeCells.Add(resource, new Vector2Int(x, y));
        chunkTrees.Add(resource);
        harvestableTrees.Add(resource);
        placementRevision++;
        TreeSpawned?.Invoke(resource);
    }

    private void OnTreeDepleted(TreeResource tree)
    {
        if (!treeCells.TryGetValue(tree, out var cell)) return;
        felledTreeCells.Add(cell);
        villageTreeTiles.Remove(new Vector3Int(cell.x, cell.y, 0));
        villageTreeStock.Remove(new Vector3Int(cell.x, cell.y, 0));
        treeCells.Remove(tree);
        var chunk = new Vector2Int(FloorDivide(cell.x, chunkSize), FloorDivide(cell.y, chunkSize));
        if (treesByChunk.TryGetValue(chunk, out var trees)) trees.Remove(tree);
        harvestableTrees.Remove(tree);
        placementRevision++;
        tree.Depleted -= OnTreeDepleted;
        TreeRemoved?.Invoke(tree);
    }

    private System.Collections.IEnumerator GenerateFiniteGameplayMap()
    {
        ClearRuntimeMaps();
        var minChunkX = FloorDivide(-finiteMapWidth / 2, chunkSize);
        var minChunkY = FloorDivide(-finiteMapHeight / 2, chunkSize);
        var maxChunkX = FloorDivide(finiteMapWidth / 2 - 1, chunkSize);
        var maxChunkY = FloorDivide(finiteMapHeight / 2 - 1, chunkSize);
        var centerChunk = Vector2Int.zero;
        GenerateChunk(centerChunk);
        Debug.Log("Generated central finite-map chunk.", this);
        var generatedThisFrame = 0;
        for (var chunkY = minChunkY; chunkY <= maxChunkY; chunkY++)
        {
            for (var chunkX = minChunkX; chunkX <= maxChunkX; chunkX++)
            {
                if (chunkX == centerChunk.x && chunkY == centerChunk.y)
                    continue;
                GenerateChunk(new Vector2Int(chunkX, chunkY));
                generatedThisFrame++;
                if (generatedThisFrame >= chunksGeneratedPerFrame)
                {
                    generatedThisFrame = 0;
                    yield return null;
                }
            }
        }
        Debug.Log($"Generated finite gameplay map {finiteMapWidth}x{finiteMapHeight} containing all biome regions.", this);
    }

    /// <summary>Samples the same terrain classifier as chunk generation without loading a chunk.</summary>
    public bool TrySampleMapBiome(Vector2 worldPosition, out int biome)
    {
        biome = 0;
        if (!initialized && !Initialize()) return false;
        var cell = baseTilemap.WorldToCell(worldPosition);
        if (generateFiniteMap && (cell.x < -finiteMapWidth / 2 || cell.x >= finiteMapWidth / 2 ||
            cell.y < -finiteMapHeight / 2 || cell.y >= finiteMapHeight / 2)) return false;
        biome = SampleBiome(cell.x, cell.y);
        return true;
    }

    private int SampleBiome(int worldX, int worldY)
    {
        return sampler.Sample(worldX, worldY);
    }

    private void QueueMissingChunks()
    {
        chunkQueue.Clear();
        pendingChunks.Clear();
        QueueChunksAround(viewerChunk);
        if (hasVillageChunk) QueueChunksAround(villageChunk);
    }

    private void QueueChunksAround(Vector2Int center)
    {
        for (var radius = 0; radius <= viewDistanceInChunks; radius++)
        {
            for (var y = -radius; y <= radius; y++)
            {
                for (var x = -radius; x <= radius; x++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != radius)
                        continue;
                    var chunk = new Vector2Int(center.x + x, center.y + y);
                    if (!loadedChunks.Contains(chunk) && pendingChunks.Add(chunk))
                        chunkQueue.Enqueue(chunk);
                }
            }
        }
    }

    private void UnloadDistantChunks()
    {
        chunksToUnload.Clear();
        var distance = viewDistanceInChunks + unloadPaddingInChunks;
        foreach (var chunk in loadedChunks)
        {
            if (!IsWithinDistance(chunk, distance))
                chunksToUnload.Add(chunk);
        }
        foreach (var chunk in chunksToUnload)
        {
            foreach (var source in stoneSources.Values)
                if (FloorDivide(source.Cell.x, chunkSize) == chunk.x && FloorDivide(source.Cell.y, chunkSize) == chunk.y)
                { source.Loaded = false; source.Release(source.Owner); }
            foreach (var source in foodSources.Values)
                if (FloorDivide(source.Cell.x, chunkSize) == chunk.x && FloorDivide(source.Cell.y, chunkSize) == chunk.y)
                { source.Loaded = false; source.Release(source.Owner); }
            if (treesByChunk.TryGetValue(chunk, out var chunkTrees))
            {
                foreach (var tree in chunkTrees)
                {
                    TreeRemoved?.Invoke(tree);
                    harvestableTrees.Remove(tree);
                    if (tree != null)
                    {
                        if (treeCells.TryGetValue(tree, out var resourceCell))
                        {
                            var key = new Vector3Int(resourceCell.x, resourceCell.y, 0);
                            if (tree.Remaining < 3 || villageTreeTiles.ContainsKey(key)) villageTreeStock[key] = tree.Remaining;
                        }
                        tree.Depleted -= OnTreeDepleted;
                        treeCells.Remove(tree);
                        Destroy(tree.gameObject);
                    }
                }
                treesByChunk.Remove(chunk);
            }
            Array.Clear(layerTiles, 0, layerTiles.Length);
            var bounds = new BoundsInt(chunk.x * chunkSize, chunk.y * chunkSize, 0, chunkSize, chunkSize, 1);
            walkableChunks.Remove(chunk);
            baseTilemap.SetTilesBlock(bounds, layerTiles);
            for (var biomeId = 1; biomeId < biomes.Length; biomeId++)
                transitionTilemaps[biomeId].SetTilesBlock(bounds, layerTiles);
            if (decorationTilemap != null)
                decorationTilemap.SetTilesBlock(bounds, layerTiles);
            loadedChunks.Remove(chunk);
            landscape.Remove(chunk);
            placementRevision++;
        }
    }

    private int GetLowestCornerBiome(int x, int y)
    {
        var width = chunkSize + 1;
        return Mathf.Min(Mathf.Min(cornerBiomeIds[(y + 1) * width + x], cornerBiomeIds[(y + 1) * width + x + 1]),
            Mathf.Min(cornerBiomeIds[y * width + x], cornerBiomeIds[y * width + x + 1]));
    }

    private int GetTransitionMask(int x, int y, int biomeId)
    {
        var width = chunkSize + 1;
        var mask = 0;
        if (cornerBiomeIds[(y + 1) * width + x] >= biomeId) mask |= 1;
        if (cornerBiomeIds[(y + 1) * width + x + 1] >= biomeId) mask |= 2;
        if (cornerBiomeIds[y * width + x] >= biomeId) mask |= 4;
        if (cornerBiomeIds[y * width + x + 1] >= biomeId) mask |= 8;

        // A full mask is an opaque terrain tile, not a boundary. Rendering it on
        // a transition Tilemap hides the varied tile selected for the base layer.
        return mask == 15 ? 0 : mask;
    }

    private TileBase GetGroundVariant(int biomeId, int worldX, int worldY)
    {
        var variants = groundVariants[biomeId];
        if (variants == null || variants.Length == 0)
            return biomes[biomeId].groundTile;

        var selection = HashToUnit(worldX, worldY, seed + biomeId * 2017 + 491);
        var index = Mathf.Min((int)(selection * variants.Length), variants.Length - 1);
        return variants[index];
    }

    private void FindDecorationTilemap()
    {
        if (decorationTilemap != null || baseTilemap.transform.parent == null)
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

    private void FindPathTilemap()
    {
        if (pathTilemap != null || baseTilemap.transform.parent == null) return;
        foreach (var tilemap in baseTilemap.transform.parent.GetComponentsInChildren<Tilemap>(true))
            if (tilemap.name == "Path")
            {
                pathTilemap = tilemap;
                return;
            }
    }

    private void ClearRuntimeMaps()
    {
        landscape.Clear();
        foreach (var source in stoneSources.Values) { source.Loaded = false; source.Release(source.Owner); }
        foreach (var source in foodSources.Values) { source.Loaded = false; source.Release(source.Owner); }
        foreach (var tree in harvestableTrees)
        {
            TreeRemoved?.Invoke(tree);
            if (tree != null)
            {
                tree.Depleted -= OnTreeDepleted;
                tree.Depleted -= OnDebugTreeDepleted;
                Destroy(tree.gameObject);
            }
        }
        harvestableTrees.Clear();
        treeCells.Clear();
        treesByChunk.Clear();
        placementRevision++;
        walkableChunks.Clear();
        baseTilemap.ClearAllTiles();
        for (var biomeId = 1; biomeId < transitionTilemaps.Length; biomeId++)
            if (transitionTilemaps[biomeId] != null) transitionTilemaps[biomeId].ClearAllTiles();
        if (decorationTilemap != null) decorationTilemap.ClearAllTiles();
    }

    private bool IsWithinDistance(Vector2Int chunk, int distance)
    {
        return IsNear(chunk, viewerChunk, distance) || (hasVillageChunk && IsNear(chunk, villageChunk, distance));
    }

    private static bool IsNear(Vector2Int chunk, Vector2Int center, int distance)
    {
        return Math.Abs((long)chunk.x - center.x) <= distance && Math.Abs((long)chunk.y - center.y) <= distance;
    }

    internal static int FloorDivide(int value, int divisor)
    {
        var quotient = value / divisor;
        return value % divisor < 0 ? quotient - 1 : quotient;
    }

    internal static uint Hash(int x, int y, int salt)
    {
        unchecked
        {
            var value = (uint)salt ^ (uint)x * 0x9E3779B9u ^ (uint)y * 0x85EBCA6Bu;
            value ^= value >> 16;
            value *= 0x7FEB352Du;
            value ^= value >> 15;
            value *= 0x846CA68Bu;
            return value ^ value >> 16;
        }
    }

    private static float HashToUnit(int x, int y, int salt) => (Hash(x, y, salt) & 0x00FFFFFFu) / 16777215f;
}

/// <summary>Pure deterministic terrain classifier, independent from Tilemaps and scene objects.</summary>
public sealed class BiomeSampler
{
    private readonly int seed;
    private readonly int continentPeriod;
    private readonly int domainWarpStrength;
    private readonly int mountainRidgePeriod;
    private readonly int mountainRidgeWarpStrength;
    private readonly float highlandThreshold;
    private readonly float snowyPeakThreshold;
    private readonly float deepSeaLimit, waterLimit, beachLimit;

    public BiomeSampler(int worldSeed, int continentalNoisePeriod, int warpStrength,
        int ridgePeriod, int ridgeWarpStrength, float highlandLimit, float snowyLimit, bool legacyCoast = false)
    {
        seed = worldSeed;
        // Old saves rebuild terrain from the seed, including the ground under existing homes.
        continentPeriod = Mathf.Max(32, legacyCoast ? continentalNoisePeriod : continentalNoisePeriod / 2);
        deepSeaLimit = legacyCoast ? .24f : .405f;
        waterLimit = legacyCoast ? .31f : .435f;
        beachLimit = legacyCoast ? .36f : .45f;
        domainWarpStrength = Mathf.Max(1, warpStrength);
        mountainRidgePeriod = Mathf.Max(32, ridgePeriod);
        mountainRidgeWarpStrength = Mathf.Max(1, ridgeWarpStrength);
        highlandThreshold = Mathf.Clamp01(highlandLimit);
        snowyPeakThreshold = Mathf.Clamp(snowyLimit, highlandThreshold, 1f);
    }

    public int Sample(int worldX, int worldY)
    {
        var warpX = Fractal(worldX, worldY, continentPeriod * 2, 3, seed + 101) * 2f - 1f;
        var warpY = Fractal(worldX, worldY, continentPeriod * 2, 3, seed + 211) * 2f - 1f;
        var x = worldX + Mathf.RoundToInt(warpX * domainWarpStrength);
        var y = worldY + Mathf.RoundToInt(warpY * domainWarpStrength);

        var continentalness = Fractal(x, y, continentPeriod, 4, seed + 17);
        if (continentalness < deepSeaLimit) return 0;
        if (continentalness < waterLimit) return 1;
        if (continentalness < beachLimit) return 2;

        var ridgeWarpX = x + Mathf.RoundToInt((Fractal(x, y, 720, 2, seed + 131) * 2f - 1f) * mountainRidgeWarpStrength);
        var ridgeWarpY = y + Mathf.RoundToInt((Fractal(x, y, 720, 2, seed + 251) * 2f - 1f) * mountainRidgeWarpStrength);
        var ridge = 1f - Mathf.Abs(2f * Fractal(ridgeWarpX, ridgeWarpY, mountainRidgePeriod, 3, seed + 379) - 1f);
        var mountainRegion = SmoothStep(Mathf.InverseLerp(.57f, .70f, Fractal(x, y, 960, 2, seed + 421)));
        var mountain = Mathf.Pow(ridge, 5f) * mountainRegion *
            SmoothStep(Mathf.InverseLerp(.43f, .62f, continentalness));
        if (mountain > snowyPeakThreshold) return 8;
        if (mountain > highlandThreshold) return 7;

        var humidity = Fractal(x, y, 300, 3, seed + 37);
        var heat = Fractal(x, y, 360, 3, seed + 59);
        var volcanic = Fractal(x, y, 180, 3, seed + 83);
        if (volcanic > .78f && continentalness > .55f) return 9;

        // The same continental/humidity fields still drive the world, but their
        // ranges are deliberately partitioned so grassland, forest and swamp
        // each form a substantial land biome instead of grassland filling most
        // of the playable island.
        if (humidity > .64f && continentalness < .68f) return 3;
        if (heat > .63f && humidity < .52f) return 4;
        return humidity > .50f ? 6 : 5;
    }

    private static float Fractal(int x, int y, int basePeriod, int octaves, int noiseSeed)
    {
        var total = 0f;
        var amplitude = 1f;
        var sum = 0f;
        for (var octave = 0; octave < octaves; octave++)
        {
            total += ImprovedPerlinNoise.Fractal01(x, y, Mathf.Max(1, basePeriod >> octave), 1,
                noiseSeed + octave * 7919) * amplitude;
            sum += amplitude;
            amplitude *= .5f;
        }
        return total / sum;
    }

    private static float SmoothStep(float value) => value * value * (3f - 2f * value);
}
