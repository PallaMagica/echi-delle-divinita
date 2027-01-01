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
        CheckAccessAndOffsets();
        var trunk = Vector3Int.right * 2;
        var branch = trunk + Vector3Int.right;
        var end = branch + Vector3Int.up;
        var traffic = AutomaticVillageLayout.RoadDemand(Vector3Int.zero,
            new[] { Vector3Int.right, trunk, branch, end, branch + Vector3Int.right },
            new[] { trunk, branch, branch, end, branch + Vector3Int.right, branch + Vector3Int.right });
        Require(traffic[trunk] == 6 && traffic[branch] == 5 && traffic[end] == 1,
            "shared routes count all entrances including opposite doors");
        using (var fixture = new Fixture()) fixture.CheckFieldSpacing();
        using (var fixture = new Fixture())
        {
            Require(fixture.PlanSouth(out var hall), "research hall has a reachable south entrance");
            Require(hall.EntranceCell == hall.FootprintCells[0] + Vector3Int.down,
                "research hall entrance is in front of its door");
            Require(new HashSet<Vector3Int>(hall.PathCells).Contains(hall.EntranceCell),
                "the entrance remains on the reserved road network");
        }
        foreach (var side in new[] { -1, 1 })
        using (var fixture = new Fixture())
        {
            var mill = new Vector3Int(0, side * 9, 0);
            var door = mill - Vector3Int.up * side;
            fixture.Houses.Add(mill);
            for (var y = -8; y <= 8; y++) fixture.Paths.Add(new Vector3Int(1, y, 0));
            fixture.Paths.Add(door);
            var bakery = new VillagePlanning(VillageBuilding.Bakery);
            bakery.AddSite(VillageBuilding.Mill, mill, door);
            Require(fixture.Plan(out var plan, bakery) && Vector3Int.Distance(plan.EntranceCell, door) <= 2,
                "bakery follows the mill to either end of the street");
            fixture.Accept(plan);
        }
        foreach (var seed in new[] { 0, 1234, 8675309 })
        using (var fixture = new Fixture(seed))
        {
            var housing = new VillagePlanning(VillageBuilding.House);
            var first = Vector3Int.zero;
            for (var i = 0; i < 24; i++)
            {
                Require(fixture.Plan(out var plan, housing), "three residential clusters remain buildable");
                var lot = plan.FootprintCells[0];
                var delta = lot - first;
                var distance = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
                if (i % 8 == 0)
                {
                    Require(i == 0 || distance > 5, "a full group starts a new residential street");
                    first = lot;
                }
                else Require(distance <= 5, "homes stay near the first house on open land");
                fixture.Accept(plan);
                housing.AddSite(VillageBuilding.House, lot, plan.EntranceCell);
            }
        }
        using (var fixture = new Fixture())
        {
            var housing = new VillagePlanning(VillageBuilding.House);
            var well = new VillagePlanning(VillageBuilding.Well);
            for (var x = -10; x <= -1; x++) fixture.Paths.Add(new Vector3Int(x, 0, 0));
            for (var x = -5; x >= -9; x -= 2)
            {
                var lot = new Vector3Int(x, 1, 0);
                fixture.Houses.Add(lot);
                housing.AddSite(VillageBuilding.House, lot, lot + Vector3Int.down);
                well.AddSite(VillageBuilding.House, lot, lot + Vector3Int.down);
            }
            var reserved = new Vector3Int(-7, -1, 0);
            Require(fixture.Plan(out var service, well) && service.FootprintCells[0] == reserved,
                "a well takes the first free frontage opposite the houses");
            Require(fixture.Plan(out var home, housing) && fixture.Paths.Contains(home.EntranceCell),
                "housing reuses the established street");
            fixture.Accept(home);
            Require(!fixture.Paths.Contains(reserved) && AutomaticVillageLayout.HasHouseSpacing(reserved, fixture.Houses),
                "housing and roads leave room for the future well");
        }
        var seedLayouts = new HashSet<string>();
        foreach (var seed in new[] { 0, 1234, 8675309 })
        using (var fixture = new Fixture(seed))
        {
            var signature = "";
            for (var i = 0; i < 10; i++)
            {
                Require(fixture.Plan(out var plan), "seeded village remains buildable");
                Require(fixture.Plan(out var repeat), "repeated planning remains buildable");
                Require(plan.HouseWorldPosition == repeat.HouseWorldPosition && plan.VisualOffset == repeat.VisualOffset,
                    "planning is repeatable without consuming a global random stream");
                signature += plan.FootprintCells[0].ToString();
                fixture.Accept(plan);
            }
            seedLayouts.Add(signature);
        }
        Require(seedLayouts.Count == 3, "different seeds produce different settlement layouts");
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
                else if (Mathf.Abs(cell.x - origin.x) > 1 || Mathf.Abs(cell.y - origin.y) > 1)
                    fixture.Houses.Add(cell);
                else fixture.Paths.Add(cell);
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
        Debug.Log("Village layout PASS: production chains, residential clusters, service frontage, extended search and connected roads.");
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

        public Fixture(int seed = 1234)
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
            Set("seed", seed);
            Set("baseTilemap", Ground);
            Set("decorationTilemap", decorations);
            Set("sampler", new BiomeSampler(0, 100000, 1, 100000, 1, 1f, 1f));
            Paths.UnionWith(AutomaticVillageLayout.GetCampfireRing(Vector3Int.zero));
            tile = ScriptableObject.CreateInstance<Tile>();
            for (var y = -40; y <= 40; y++)
            for (var x = -40; x <= 40; x++) Ground.SetTile(new Vector3Int(x, y, 0), tile);
        }

        public bool Plan(out AutomaticVillageLayout.Plan plan, VillagePlanning planning = null) => AutomaticVillageLayout.TryPlanHouse(
            new Vector3(.5f, .5f), new Vector3(10.5f, .5f), world, Ground, decorations,
            RoadMap, Array.Empty<TreeResource>(), Houses, Paths, out plan, planning: planning);

        public bool PlanSouth(out AutomaticVillageLayout.Plan plan) => AutomaticVillageLayout.TryPlanHouse(
            new Vector3(.5f, .5f), new Vector3(10.5f, .5f), world, Ground, decorations,
            RoadMap, Array.Empty<TreeResource>(), Houses, Paths, out plan, southEntranceOnly: true);

        public void CheckFieldSpacing()
        {
            Require(Plan(out var original), "initial residential lot");
            var lot = original.FootprintCells[0];
            var field = new[] { lot + new Vector3Int(1, 1, 0) };
            world.ReserveFarmland(field);
            Require(!AutomaticVillageLayout.HasHouseSpacing(lot, Houses, world), "diagonal field buffer");
            Require(!AutomaticVillageLayout.HasHouseSpacing(lot + Vector3Int.up, Houses, world), "side field buffer");
            Require(AutomaticVillageLayout.HasHouseSpacing(lot + Vector3Int.left, Houses, world), "one empty tile suffices");
            Require(Plan(out var alternate) && alternate.FootprintCells[0] != lot, "house planner respects field buffer");
            world.ReleaseFarmland(field);
            Require(Plan(out var restored) && restored.FootprintCells[0] == lot, "removed field releases buffer");
        }

        public bool TerrainValid(Vector3Int cell) => world.IsVillageTerrainCell(cell);

        public void Accept(AutomaticVillageLayout.Plan plan)
        {
            Require(plan.FootprintCells.Count == 1, "every house occupies exactly one cell");
            foreach (var cell in plan.FootprintCells)
            {
                Require(cell != Vector3Int.zero && !Houses.Contains(cell) && !Paths.Contains(cell),
                    "house preserves the fire, existing homes and streets");
                Require(AutomaticVillageLayout.HasHouseSpacing(cell, Houses),
                    "house centres keep at least two tiles of separation, including diagonals");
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
            var depotAccess = false;
            foreach (var gate in new[] { new Vector3Int(8, -1, 0), new Vector3Int(8, 0, 0), new Vector3Int(8, 1, 0),
                new Vector3Int(9, -2, 0), new Vector3Int(10, -2, 0), new Vector3Int(11, -2, 0),
                new Vector3Int(12, -1, 0), new Vector3Int(12, 0, 0), new Vector3Int(12, 1, 0),
                new Vector3Int(9, 2, 0), new Vector3Int(10, 2, 0), new Vector3Int(11, 2, 0) })
                depotAccess |= Paths.Contains(gate) && WorkerMovement.TryFindPath(Vector3Int.zero, gate,
                    cell => cell == Vector3Int.zero || Paths.Contains(cell), route);
            Require(depotAccess, "an actual depot approach remains connected");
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

    private static void CheckAccessAndOffsets()
    {
        var corridor = new Dictionary<Vector3Int, float>();
        for (var x = -3; x <= 3; x++) corridor[new Vector3Int(x, 0, 0)] = 0f;
        Require(!AutomaticVillageLayout.PreservesAccess(Vector3Int.zero, corridor),
            "a home cannot close the only land passage");
        for (var x = -3; x <= 3; x++) corridor[new Vector3Int(x, 1, 0)] = 0f;
        Require(AutomaticVillageLayout.PreservesAccess(Vector3Int.zero, corridor),
            "a genuine alternative passage permits a lot without fixed radial exclusions");
        var offsets = new HashSet<Vector2>();
        for (var x = -8; x <= 8; x++)
        {
            var offset = AutomaticVillageLayout.GetHouseVisualOffset(new Vector3Int(x, 4, 0), 1234);
            Require(Mathf.Abs(offset.x) <= .125f && Mathf.Abs(offset.y) <= .125f && offset != Vector2.zero,
                "visual variation is limited to one or two pixels");
            Require(Mathf.Approximately(offset.x * 16f, Mathf.Round(offset.x * 16f)) &&
                Mathf.Approximately(offset.y * 16f, Mathf.Round(offset.y * 16f)), "offsets use whole pixels");
            offsets.Add(offset);
        }
        Require(offsets.Count > 4, "nearby homes have varied visual offsets");
    }
}
