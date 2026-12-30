using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Editor check for obstacle detours and unreachable destinations.</summary>
public static class WorkerMovementValidation
{
    private const string Request = "Temp/validate-worker-movement";
    [InitializeOnLoadMethod]
    private static void Install() { EditorApplication.update += CheckRequest; }
    private static void CheckRequest()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling) return;
        File.Delete(Request);
        try { Check(); File.WriteAllText("Temp/worker-movement-result.txt", "PASS"); }
        catch (Exception e)
        { File.WriteAllText("Temp/worker-movement-result.txt", e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("Echi/Check Worker Movement")]
    public static void Check()
    {
        var start = Vector3Int.zero;
        var goal = new Vector3Int(4, 0, 0);
        var water = new HashSet<Vector3Int>
        {
            new Vector3Int(1, 0, 0), new Vector3Int(2, 0, 0), new Vector3Int(3, 0, 0)
        };
        var route = new List<Vector3Int>();
        bool Land(Vector3Int cell) => cell.x >= 0 && cell.x <= 4 && cell.y >= 0 && cell.y <= 2 && !water.Contains(cell);
        Require(WorkerMovement.TryFindPath(start, goal, Land, route), "detour exists");
        Require(route.Count == 6 && route[route.Count - 1] == goal, "shortest route");
        foreach (var cell in route) Require(Land(cell), "route never crosses water");
        water.Add(new Vector3Int(0, 1, 0));
        Require(!WorkerMovement.TryFindPath(start, goal, Land, route) && route.Count == 0,
            "isolated worker cannot walk through obstacle");
        Require(!WorkerMovement.TryFindPath(start, new Vector3Int(200, 0, 0),
            cell => true, route), "distant target bounded");
        water.Remove(Vector3Int.up);
        Require(WorkerMovement.TryFindPath(start, goal, Land, route) && route.Count == 6,
            "a failed search leaves the pooled frontier empty");
        CheckHouseFootprint();
        Debug.Log("Worker movement validation PASS.");
    }

    private static void CheckHouseFootprint()
    {
        var root = new GameObject("House movement footprint validation");
        var worldRoot = new GameObject("Inactive movement world");
        worldRoot.SetActive(false);
        try
        {
            var world = worldRoot.AddComponent<InfiniteBiomeWorld>();
            root.AddComponent<Grid>();
            var mapRoot = new GameObject("Ground");
            mapRoot.transform.SetParent(root.transform);
            var ground = mapRoot.AddComponent<Tilemap>();
            var houseRoot = new GameObject("Single cell house");
            houseRoot.transform.SetParent(root.transform);
            houseRoot.transform.position = new Vector3(.5f, .5f, 0f);
            var house = houseRoot.AddComponent<ConstructionSite>();
            house.Initialize(null, null);
            var worker = root.AddComponent<WorkerMovement>();
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(WorkerMovement).GetField("world", hidden).SetValue(worker, world);
            typeof(WorkerMovement).GetField("ground", hidden).SetValue(worker, ground);
            typeof(WorkerMovement).GetMethod("RefreshStructures", hidden).Invoke(worker, null);
            var blocked = (HashSet<Vector3Int>)typeof(WorkerMovement).GetField("blockedStructures", hidden).GetValue(worker);
            Require(blocked.Contains(Vector3Int.zero), "the single house cell blocks movement");
            Require(!blocked.Contains(Vector3Int.right) && !blocked.Contains(Vector3Int.up) &&
                !blocked.Contains(Vector3Int.left) && !blocked.Contains(Vector3Int.down),
                "house collision leaves the adjacent work tiles and passages free");
            var jobs = root.AddComponent<VillageJobCoordinator>();
            var blocks = typeof(VillageJobCoordinator).GetMethod("BlocksMovement", hidden);
            bool AtHouse() => (bool)blocks.Invoke(jobs, new object[] { Vector3Int.zero, ground });
            Require(!AtHouse(), "empty district");
            jobs.RegisterConstruction(house);
            Require(AtHouse(), "new construction enters the shared index");
            houseRoot.SetActive(false);
            Require(!AtHouse(), "inactive building releases its cell");
            houseRoot.SetActive(true);
            Require(AtHouse(), "active building blocks its cell");
            jobs.Initialize(null, null, null);
            Require(!AtHouse(), "reset clears the shared index");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(worldRoot);
        }
    }
    private static void Require(bool condition, string reason)
    { if (!condition) throw new InvalidOperationException("Worker movement: " + reason); }
}
