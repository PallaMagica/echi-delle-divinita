using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class VillageResourceValidation
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    [InitializeOnLoadMethod]
    private static void Install() { EditorApplication.update += CheckRequest; }
    private static void CheckRequest()
    {
        const string request = "Temp/validate-village-resources";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try { Check(); File.WriteAllText("Temp/village-resources-validation-result.txt", "PASS"); }
        catch (Exception exception)
        { File.WriteAllText("Temp/village-resources-validation-result.txt", exception.ToString()); Debug.LogException(exception); }
    }
    [MenuItem("Echi/Check Village Resources")]
    public static void Check()
    {
        var berries = new FoodSource(Vector3Int.zero, Vector2.zero, 2, true) { Loaded = true };
        Require(berries.Reserve(1) && berries.Harvest(1), "first berry harvested");
        Require(berries.Reserve(1) && berries.Harvest(1), "berry depleted");
        Require(!berries.AdvanceRegrowth(29) && berries.Remaining == 0, "no instant regrowth");
        berries.Loaded = false;
        Require(berries.AdvanceRegrowth(1) && berries.Remaining == 1, "unloaded berry grows gradually");
        Require(!berries.Reserve(1), "unloaded berries cannot be reserved");
        Require(berries.AdvanceRegrowth(90) && berries.Remaining == 2, "regrowth capped at initial capacity");
        berries.Loaded = true;
        Require(berries.Reserve(1) && berries.Harvest(1), "reloaded stock harvestable");
        Require(!berries.AdvanceRegrowth(29), "no banked growth at full capacity");
        berries.ClearPermanently();
        Require(!berries.AdvanceRegrowth(1000) && berries.Remaining == 0 && berries.Owner == 0,
            "construction permanently prevents regrowth and releases owner");
        var mushrooms = new FoodSource(Vector3Int.one, Vector2.one, 1) { Loaded = true };
        Require(mushrooms.Reserve(1) && mushrooms.Harvest(1) && !mushrooms.AdvanceRegrowth(1000),
            "mushrooms remain finite");

        var root = new GameObject("Village resource validation");
        root.SetActive(false);
        Tile tile = null;
        try
        {
            var world = root.AddComponent<InfiniteBiomeWorld>();
            var mapObject = new GameObject("Validation decoration map");
            mapObject.transform.SetParent(root.transform);
            var map = mapObject.AddComponent<Tilemap>();
            typeof(InfiniteBiomeWorld).GetField("initialized", Hidden).SetValue(world, true);
            typeof(InfiniteBiomeWorld).GetField("decorationTilemap", Hidden).SetValue(world, map);
            var sources = (Dictionary<Vector3Int, FoodSource>)typeof(InfiniteBiomeWorld).GetField("foodSources", Hidden).GetValue(world);
            var tiles = (Dictionary<Vector3Int, TileBase>)typeof(InfiniteBiomeWorld).GetField("berryTiles", Hidden).GetValue(world);
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = "plants_berry_bush";
            var source = new FoodSource(Vector3Int.zero, Vector2.zero, 1, true) { Loaded = true };
            sources.Add(source.Cell, source);
            tiles.Add(source.Cell, tile);
            map.SetTile(source.Cell, tile);
            Require(source.Reserve(1) && world.HarvestFood(source, 1), "world berry harvest");
            Require(!map.HasTile(source.Cell) && source.Loaded && source.Regrows, "harvest hides berry without clearing it");
            var update = typeof(InfiniteBiomeWorld).GetMethod("UpdateBerryRegrowth", Hidden);
            source.Loaded = false;
            update.Invoke(world, new object[] { 30f });
            Require(source.Remaining == 1 && !map.HasTile(source.Cell), "offscreen growth never paints unloaded chunks");
            source.Loaded = true;
            Require(source.Reserve(1) && source.Harvest(1), "retained offscreen berry stock");
            update.Invoke(world, new object[] { 30f });
            Require(map.GetTile(source.Cell) == tile, "loaded berry sprite returns with growth");
            Require(source.Reserve(1) && world.HarvestFood(source, 1), "deplete before building");
            world.PreventFoodRegrowth(new[] { source.Cell });
            update.Invoke(world, new object[] { 300f });
            Require(!source.Regrows && !map.HasTile(source.Cell), "house reservation suppresses invisible bush");
            var cleared = new FoodSource(Vector3Int.right, Vector2.right, 1, true) { Loaded = true };
            sources.Add(cleared.Cell, cleared);
            tiles.Add(cleared.Cell, tile);
            cleared.Reserve(1); cleared.Harvest(1);
            world.TryClearDecoration(cleared.Cell);
            Require(!cleared.Regrows && !cleared.AdvanceRegrowth(300), "clearing empty cell prevents berry reappearance");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            if (tile != null) UnityEngine.Object.DestroyImmediate(tile);
        }
        Debug.Log("Village resource validation passed: gradual regrowth, unloaded stock, finite mushrooms and permanent building clears.");
    }
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("Village resources: " + message); }
}
