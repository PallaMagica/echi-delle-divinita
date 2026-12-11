using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class VillageLayoutValidation
{
    [InitializeOnLoadMethod]
    private static void Install() { EditorApplication.update += CheckRequest; }

    private static void CheckRequest()
    {
        const string request = "Temp/validate-village-layout";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try { Check(); File.WriteAllText("Temp/village-layout-result.txt", "PASS"); }
        catch (Exception exception)
        { File.WriteAllText("Temp/village-layout-result.txt", exception.ToString()); Debug.LogException(exception); }
    }

    [MenuItem("Echi/Check Village Layout")]
    public static void Check()
    {
        // A one-cell lot on each side must remain buildable outside the protected road ring.
        foreach (var origin in new[] { new Vector3Int(1, 2, 0), new Vector3Int(-2, 1, 0),
            new Vector3Int(-1, -2, 0), new Vector3Int(2, -1, 0) })
        using (var fixture = new Fixture())
        {
            var lot = new HashSet<Vector3Int> { origin };
            for (var y = -40; y <= 40; y++)
            for (var x = -40; x <= 40; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (lot.Contains(cell) || fixture.Paths.Contains(cell)) continue;
                if (x == 0 || y == 0) fixture.Paths.Add(cell);
                else fixture.Houses.Add(cell);
            }
            Require(fixture.TerrainValid(origin) && fixture.TerrainValid(Vector3Int.zero) && fixture.TerrainValid(new Vector3Int(8, 0, 0)),
                "test lot and street use valid terrain at " + origin);
            Require(fixture.Plan(out var plan), "a connected lot is buildable in every quadrant of the fire: " + origin);
            foreach (var cell in plan.FootprintCells) Require(lot.Contains(cell), "the intended nearby lot is selected");
            fixture.Accept(plan);
        }

        using (var fixture = new Fixture())
        {
            // A packed inner district keeps its streets; available land lies outside the old radius.
            for (var y = -12; y <= 12; y++)
            for (var x = -12; x <= 12; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (fixture.Paths.Contains(cell)) continue;
                if (x == 0 || y == 0) fixture.Paths.Add(cell);
                else fixture.Houses.Add(cell);
            }
            Require(fixture.Plan(out var plan), "search expands beyond a full inner district");
            var outside = false;
            foreach (var cell in plan.FootprintCells)
                outside |= Mathf.Abs(cell.x) > 12 || Mathf.Abs(cell.y) > 12;
            Require(outside, "the new lot is beyond the old radius of twelve");
            fixture.Accept(plan);
        }

        using (var fixture = new Fixture())
        {
            var groundCount = fixture.Ground.GetUsedTilesCount();
            var timer = new System.Diagnostics.Stopwatch();
            var totalMilliseconds = 0d;
            var worstMilliseconds = 0d;
            for (var i = 0; i < 40; i++)
            {
                timer.Restart();
                Require(fixture.Plan(out var plan), "forty connected homes fit; failed before house " + (i + 1) +
                    ", occupied=" + string.Join(";", fixture.Houses));
                timer.Stop();
                totalMilliseconds += timer.Elapsed.TotalMilliseconds;
                worstMilliseconds = Math.Max(worstMilliseconds, timer.Elapsed.TotalMilliseconds);
                fixture.Accept(plan);
            }
            var timings = "40 house plans: average=" + (totalMilliseconds / 40).ToString("F2") +
                " ms, worst=" + worstMilliseconds.ToString("F2") + " ms (Unity Editor).";
            Debug.Log(timings);
            File.WriteAllText("Temp/village-layout-timings.txt", timings);
            Require(fixture.Ground.GetUsedTilesCount() == groundCount && fixture.RoadMap.GetUsedTilesCount() == 0,
                "planning does not paint or alter the world");
            fixture.Ground.ClearAllTiles();
            Require(!fixture.Plan(out _), "unavailable terrain is still rejected");
        }
        Debug.Log("Village layout PASS: four sides, compact fire, extended search, forty connected homes and read-only planning.");
    }

    private sealed class Fixture : IDisposable
    {
        private readonly GameObject root;
        private readonly Tile tile;
        private readonly InfiniteBiomeWorld world;
        public readonly Tilemap Ground;
        public readonly Tilemap RoadMap;
        private readonly Tilemap decorations;
        public readonly HashSet<Vector3Int> Houses = new HashSet<Vector3Int>();
        public readonly HashSet<Vector3Int> Paths = new HashSet<Vector3Int>();

        public Fixture()
        {
            root = new GameObject("Village layout fixture");
            root.AddComponent<Grid>();
            Ground = Map("Ground");
            RoadMap = Map("Roads");
            decorations = Map("Decorations");
            var worldRoot = new GameObject("Inactive layout world");
            worldRoot.transform.SetParent(root.transform);
            worldRoot.SetActive(false);
            world = worldRoot.AddComponent<InfiniteBiomeWorld>();
            Set("initialized", true);
            Set("baseTilemap", Ground);
            Set("decorationTilemap", decorations);
            Set("sampler", new BiomeSampler(0, 100000, 1, 100000, 1, 1f, 1f));
            Paths.UnionWith(AutomaticVillageLayout.GetCampfireRing(Vector3Int.zero));
            tile = ScriptableObject.CreateInstance<Tile>();
            for (var y = -40; y <= 40; y++)
            for (var x = -40; x <= 40; x++) Ground.SetTile(new Vector3Int(x, y, 0), tile);
        }

        public bool Plan(out AutomaticVillageLayout.Plan plan) => AutomaticVillageLayout.TryPlanHouse(
            new Vector3(.5f, .5f), new Vector3(10.5f, .5f), world, Ground, decorations,
            RoadMap, Array.Empty<TreeResource>(), Houses, Paths, out plan);

        public bool TerrainValid(Vector3Int cell) => world.IsVillageTerrainCell(cell);

        public void Accept(AutomaticVillageLayout.Plan plan)
        {
            Require(plan.FootprintCells.Count == 1, "every house occupies exactly one cell");
            foreach (var cell in plan.FootprintCells)
            {
                Require(cell != Vector3Int.zero && !Houses.Contains(cell) && !Paths.Contains(cell),
                    "house preserves the fire, existing homes and streets");
                Require(!AutomaticVillageLayout.IsExpansionCorridor(cell, Vector3Int.zero),
                    "single-cell homes cannot seal the ring's expansion exits");
                Houses.Add(cell);
            }
            foreach (var cell in plan.PathCells)
            {
                Require(cell != Vector3Int.zero && !Houses.Contains(cell), "roads leave fire and houses clear");
                Paths.Add(cell);
            }
            var ring = AutomaticVillageLayout.GetCampfireRing(Vector3Int.zero);
            var plannedRoads = new HashSet<Vector3Int>(plan.PathCells);
            for (var i = 0; i < ring.Count; i++)
            {
                Require(plannedRoads.Contains(ring[i]) && !Houses.Contains(ring[i]),
                    "every plan prepares the complete ring and preserves it from houses");
                Require((ring[i] - ring[(i + 1) % ring.Count]).sqrMagnitude == 1,
                    "the eight perimeter tiles form a continuous orthogonal loop");
            }
            var route = new List<Vector3Int>();
            Require(WorkerMovement.TryFindPath(Vector3Int.zero, plan.EntranceCell,
                cell => cell == Vector3Int.zero || Paths.Contains(cell), route), "every entrance stays connected to the fire");
            Require(WorkerMovement.TryFindPath(Vector3Int.zero, new Vector3Int(8, 0, 0),
                cell => cell == Vector3Int.zero || Paths.Contains(cell), route), "the depot approach remains connected");
        }

        private Tilemap Map(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root.transform);
            return child.AddComponent<Tilemap>();
        }
        private void Set(string name, object value) => typeof(InfiniteBiomeWorld)
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(world, value);
        public void Dispose() { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(tile); }
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("Village layout: " + message); }
}
