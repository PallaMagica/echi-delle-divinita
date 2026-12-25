using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Sparse, world-anchored effects. No changes to the terrain or resource tiles.</summary>
internal sealed class LandscapeMotion
{
    private const int Glint = 14, Grass = 15, Crown = 18, Leaf = 22;
    private const int Butterfly = 23, Firefly = 25, Swallow = 26, Rows = 27;
    private struct Spot
    {
        public Vector3Int cell;
        public Vector3 center;
        public int row;
        public uint hash;
        public SpriteRenderer tree;
        public Sprite original;
    }

    private readonly Dictionary<Vector2Int, List<Spot>> chunks = new();
    private readonly List<SpriteRenderer> pool = new();
    private readonly InfiniteBiomeWorld world;
    private readonly Tilemap paths;
    private readonly int size;
    private static Sprite[,] frames;
    private int used;
    private int tick = -1;
    private Vector2Int lastMin, lastMax;
    private bool dirty;

    internal LandscapeMotion(InfiniteBiomeWorld owner, Tilemap paths, int size)
    {
        world = owner;
        this.paths = paths;
        this.size = size;
    }

    internal void Begin(Vector2Int chunk)
    {
        chunks[chunk] = new List<Spot>();
        dirty = true;
    }

    internal void Remove(Vector2Int chunk)
    {
        chunks.Remove(chunk);
        dirty = true;
    }

    internal void Clear()
    {
        chunks.Clear();
        Hide();
    }

    internal void AddCell(Vector2Int chunk, int x, int y, int biome, int beachMask)
    {
        if (biome >= 2 && (biome < 4 || biome > 6)) return;
        var hash = InfiniteBiomeWorld.Hash(x, y, world.Seed + 2719);
        if (beachMask == 0 && hash % (biome < 2 ? 6u : 10u) != 0) return;
        var cell = new Vector3Int(x, y);
        var center = world.GroundTilemap.GetCellCenterWorld(cell);
        int row = beachMask != 0 ? beachMask - 1 : biome < 2 ? Glint : Grass + biome - 4;
        if (row >= Glint)
            center += new Vector3((int)(hash >> 8 & 7) - 3, (int)(hash >> 12 & 7) - 3) / 16;
        chunks[chunk].Add(new Spot { cell = cell, center = center, row = row, hash = hash });
    }

    internal void AddTree(Vector2Int chunk, Vector3Int cell, SpriteRenderer tree)
    {
        int row = tree.sprite.name switch
        {
            "oak_Logical16" => Crown, "oak_autumn_Logical16" => Crown + 1, "birch_Logical16" => Crown + 2, "pine_Logical16" => Crown + 3, _ => -1
        };
        if (row < 0 || !chunks.TryGetValue(chunk, out var spots)) return;
        spots.Add(new Spot { cell = cell, center = tree.transform.position, tree = tree, original = tree.sprite,
            row = row, hash = InfiniteBiomeWorld.Hash(cell.x, cell.y, world.Seed + 4051) });
        dirty = true;
    }

    internal void Hide()
    {
        for (int i = 0; i < used; i++) pool[i].enabled = false;
        used = 0;
        dirty = true;
    }

    internal void Draw(Camera camera, float time, float hour, Vector2? village)
    {
        var half = new Vector3(camera.orthographicSize * camera.aspect + 2, camera.orthographicSize + 2);
        var map = world.GroundTilemap;
        var min = (Vector2Int)map.WorldToCell(camera.transform.position - half);
        var max = (Vector2Int)map.WorldToCell(camera.transform.position + half);
        int now = Mathf.FloorToInt(time * 8);
        if (!dirty && now == tick && min == lastMin && max == lastMax) return;
        tick = now;
        lastMin = min;
        lastMax = max;
        dirty = false;
        float daylight = Mathf.Clamp01((6 - Mathf.Abs(hour - 12)) * .8f);
        float night = Mathf.Clamp01(Mathf.Abs(hour - 12) - 6);
        int previous = used;
        used = 0;
        for (int y = InfiniteBiomeWorld.FloorDivide(min.y, size); y <= InfiniteBiomeWorld.FloorDivide(max.y, size); y++)
        for (int x = InfiniteBiomeWorld.FloorDivide(min.x, size); x <= InfiniteBiomeWorld.FloorDivide(max.x, size); x++)
        {
            if (!chunks.TryGetValue(new Vector2Int(x, y), out var spots)) continue;
            foreach (var spot in spots)
            {
                var cell = spot.cell;
                if (cell.x < min.x || cell.x > max.x || cell.y < min.y || cell.y > max.y) continue;
                DrawSpot(spot, daylight, night);
            }
        }
        if (village.HasValue && daylight > 0) DrawFlock(village.Value, camera.transform.position, half, daylight);
        for (int i = used; i < previous; i++) pool[i].enabled = false;
    }

    private void DrawSpot(Spot spot, float daylight, float night)
    {
        var cell = spot.cell;
        if (spot.row < Glint)
        {
            // Adjacent crests travel together along the actual beach contours.
            int wave = (tick + cell.x + cell.y) & 31;
            if (wave < 24) Show(spot.center, spot.row, wave / 3);
            return;
        }
        if (spot.row == Glint)
        {
            int shimmer = (tick + (int)(spot.hash >> 16)) & 63;
            if (shimmer < 8) Show(spot.center, Glint, shimmer);
            return;
        }

        // Wind passes from west to east, then the landscape settles.
        int gust = (tick - 2 * cell.x + cell.y + (int)(spot.hash & 3)) & 63;
        int pose = gust < 16 ? gust / 2 : 0;
        if (spot.row < Crown)
        {
            if (!world.IsFarmlandCell(cell) && (paths == null || !paths.HasTile(cell)) &&
                (world.DecorationTilemap == null || !world.DecorationTilemap.HasTile(cell)))
            {
                Show(spot.center, spot.row, pose);
                DrawInsects(spot, daylight, night);
            }
            return;
        }
        if (spot.tree == null || !spot.tree.gameObject.activeInHierarchy) return;
        var sprite = pose == 0 ? spot.original : Frame(spot.row, pose);
        if (spot.tree.sprite != sprite) spot.tree.sprite = sprite;
        if (spot.row == Crown + 3 || (spot.hash & 7) != 0 || gust < 4 || gust >= 20) return;
        int age = gust - 4;
        var drift = new Vector3(age + Mathf.Round(2 * Mathf.Sin(age * .6f)), 13 - age) / 16;
        Show(spot.center + drift, Leaf, age / 2);
    }

    private void DrawInsects(Spot spot, float daylight, float night)
    {
        // The grass sampler already uses the low hash bits. Use independent bits for habitats.
        int seed = (int)(spot.hash >> 12);
        int phase = tick + seed;
        if (daylight > 0 && seed % 9 == 0)
        {
            int age = phase & 127;
            if (age >= 72) return;
            float flight = Mathf.Clamp01(Mathf.Min(age, 72 - age) / 8f);
            float x = 7 * Mathf.Sin(age * Mathf.PI / 16);
            float y = 4 + 3 * Mathf.Sin(age * .31f) + 2 * Mathf.Cos(age * .55f);
            var offset = new Vector3(Mathf.Round(x * flight), Mathf.Round(y * flight)) / 16;
            Show(spot.center + offset, Butterfly + (seed & 1), age & 7, daylight * flight);
        }
        else if (night > 0 && spot.row != Grass && seed % 7 == 0)
        {
            for (int i = 0; i < 2; i++)
            {
                int pulse = (phase + 13 * i) & 31;
                if (pulse >= 16) continue;
                float angle = ((phase + i * 43) & 127) * Mathf.PI / 64;
                var drift = new Vector3(Mathf.Round(8 * Mathf.Cos(2 * angle)),
                    4 + Mathf.Round(5 * Mathf.Sin(3 * angle))) / 16;
                Show(spot.center + drift, Firefly, pulse / 2, night);
            }
        }
    }

    private void DrawFlock(Vector2 village, Vector3 camera, Vector3 half, float daylight)
    {
        // One crossing per minute of simulation. The route stays fixed when the camera moves.
        int pass = tick / 480;
        int age = tick % 480;
        if (age >= 192) return;
        uint seed = InfiniteBiomeWorld.Hash(pass, 0, world.Seed);
        float fade = Mathf.Clamp01(Mathf.Min(age, 192 - age) / 12f);
        var lead = village + new Vector2((age - 96) * .32f,
            (int)(seed % 7) - 3 + 1.3f * Mathf.Sin(age * .04f));
        int count = 3 + (int)(seed % 3);
        for (int i = 0; i < count; i++)
        {
            int rank = (i + 1) / 2;
            float side = i % 2 == 0 ? 1 : -1;
            var point = lead + new Vector2(-rank * .9f - .12f * i,
                side * rank * .52f + Mathf.Sin(age * .19f + i * 2) * .09f);
            if (Mathf.Abs(point.x - camera.x) > half.x || Mathf.Abs(point.y - camera.y) > half.y) continue;
            int beat = (age + i * 3) & 15;
            Show(point, Swallow, Mathf.Min(7, beat), daylight * fade);
        }
    }

    private void Show(Vector3 center, int row, int frame, float alpha = 1)
    {
        if (used == pool.Count)
        {
            var item = new GameObject("Landscape detail").AddComponent<SpriteRenderer>();
            item.transform.SetParent(world.transform, false);
            pool.Add(item);
        }
        var renderer = pool[used++];
        renderer.transform.position = center;
        renderer.sortingOrder = row == Swallow ? 40 : row >= Leaf ? 22 : 10;
        renderer.color = new Color(1, 1, 1, alpha);
        renderer.sprite = Frame(row, frame);
        renderer.enabled = true;
    }

    private static Sprite Frame(int row, int column)
    {
        if (frames == null || frames[0, 0] == null)
        {
            var sheet = Resources.Load<Texture2D>("landscape_motion");
            frames = new Sprite[Rows, 8];
            for (int y = 0; y < Rows; y++)
            for (int x = 0; x < 8; x++)
                frames[y, x] = Sprite.Create(sheet, new Rect(x * 20, (Rows - 1 - y) * 16, 20, 16),
                    new Vector2(.5f, y >= Crown && y < Leaf ? 0 : .5f), 16, 0, SpriteMeshType.FullRect);
        }
        return frames[row, column];
    }
}
