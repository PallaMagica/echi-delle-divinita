using System;
using System.Collections.Generic;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class FieldWorkPositionsValidation
{
    [MenuItem("Echi/Check Field Work Positions")]
    public static void Check()
    {
        var root = new GameObject("Field work positions validation");
        root.SetActive(false);
        try
        {
            var field = root.AddComponent<FieldPlot>();
            var cells = new List<Vector3Int>();
            for (var y = 0; y < 3; y++) for (var x = 0; x < 3; x++) cells.Add(new Vector3Int(x, y, 0));
            field.SetFootprint(cells);
            bool Reachable(Vector3Int p) => p != new Vector3Int(0, 0, 0);
            Require(FieldWorkPositions.TryReserve(field, 1, Vector3Int.zero, Reachable, out var first), "first reachable cell");
            Require(first != Vector3Int.zero && cells.Contains(first), "unreachable cell rejected");
            Require(FieldWorkPositions.TryReserve(field, 2, Vector3Int.zero, Reachable, out var second) && second != first,
                "second worker uses a different cell");
            Require(FieldWorkPositions.TryReserve(field, 3, Vector3Int.zero, Reachable, out var third) && third != first && third != second,
                "third worker uses a different cell");
            Require(FieldWorkPositions.TryReserve(field, 1, Vector3Int.one, _ => false, out var stable) && stable == first,
                "reservation remains stable while another worker moves");
            FieldWorkPositions.Release(field, 2);
            Require(FieldWorkPositions.TryReserve(field, 4, second, p => p == second, out var reused) && reused == second,
                "released cell can be used after reassignment");
            Require(!FieldWorkPositions.TryReserve(field, 5, Vector3Int.zero, _ => false, out _),
                "no reservation when no candidate can be reached");
            foreach (var worker in new[] { 1, 3, 4 }) FieldWorkPositions.Release(field, worker);
            var farmer = new GameObject("Farmer");
            farmer.transform.SetParent(root.transform);
            var movement = farmer.AddComponent<WorkerMovement>();
            var work = farmer.AddComponent<VillageSpecialWork>();
            var id = work.GetInstanceID();
            field.WorkersAssigned = 1;
            field.Claim(id);
            var assigned = default(Vector3Int);
            Require(field.OwnedBy(id) && FieldWorkPositions.TryReserve(field, id, Vector3Int.zero, Reachable, out assigned),
                "farmer claims a field and its working cell");
            var hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(VillageSpecialWork).GetField("plot", hidden).SetValue(work, field);
            typeof(VillageSpecialWork).GetField("movement", hidden).SetValue(work, movement);
            typeof(VillageSpecialWork).GetField("fieldCell", hidden).SetValue(work, assigned);
            typeof(VillageSpecialWork).GetField("hasFieldCell", hidden).SetValue(work, true);
            typeof(VillageSpecialWork).GetMethod("ReleasePlot", hidden).Invoke(work, null);
            Require(!field.OwnedBy(id) && FieldWorkPositions.TryReserve(field, 7, assigned, p => p == assigned, out _),
                "leaving a field releases both the owner and the working cell");
            FieldWorkPositions.Release(field, 7);
            field.MarkRemoved();
            Require(!FieldWorkPositions.TryReserve(field, 6, Vector3Int.zero, _ => true, out _), "removed field accepts no reservations");
            var destroyedRoot = new GameObject("Destroyed field cleanup");
            var destroyedField = destroyedRoot.AddComponent<FieldPlot>();
            destroyedField.SetFootprint(cells);
            Require(FieldWorkPositions.TryReserve(destroyedField, 8, Vector3Int.zero, _ => true, out _), "reserve before destruction");
            UnityEngine.Object.DestroyImmediate(destroyedRoot);
            var entries = (System.Collections.IDictionary)typeof(FieldWorkPositions).GetField("reservations",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
            Require(!entries.Contains(destroyedField), "destroyed field clears its reservations immediately");
            Debug.Log("Field work positions validation PASS: distinct reachable cells, stability, release and removal.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("Field work positions: " + message); }
}
