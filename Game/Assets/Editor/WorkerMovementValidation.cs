using System;
using System.Collections.Generic;
using System.IO;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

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
        Debug.Log("Worker movement validation PASS.");
    }
    private static void Require(bool condition, string reason)
    { if (!condition) throw new InvalidOperationException("Worker movement: " + reason); }
}
