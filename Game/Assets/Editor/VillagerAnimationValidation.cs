using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class VillagerAnimationValidation
{
    [InitializeOnLoadMethod]
    private static void Install() { EditorApplication.update += CheckRequest; }
    private static void CheckRequest()
    {
        const string request = "Temp/validate-villager-animations";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try { Check(); File.WriteAllText("Temp/villager-animation-result.txt", "PASS"); }
        catch (Exception exception)
        {
            File.WriteAllText("Temp/villager-animation-result.txt", exception.ToString());
            Debug.LogException(exception);
        }
    }

    [MenuItem("Echi/Check Villager Animations")]
    public static void Check()
    {
        var freshSettings = new TextureImporterSettings { textureShape = TextureImporterShape.TextureCube };
        ArtPngImportSettings.ConfigureVillagerSettings(freshSettings);
        Require(freshSettings.textureType == TextureImporterType.Sprite &&
            freshSettings.textureShape == TextureImporterShape.Texture2D &&
            freshSettings.spriteMode == (int)SpriteImportMode.Single && freshSettings.spritePixelsPerUnit == 16 &&
            freshSettings.spritePivot == new Vector2(.5f, 1f / 16f), "fresh settings cannot turn PNG frames into cubemaps");
        foreach (var clip in new[] { "idle", "walk", "wood", "stone", "food" })
        for (var frame = 0; frame < 4; frame++)
        {
            var name = clip + "_" + frame;
            var sprite = Resources.Load<Sprite>("VillagerPng/" + name);
            Require(sprite != null && sprite.rect.size == new Vector2(16, 16) && sprite.pixelsPerUnit == 16,
                "PNG frame and native pixel scale: " + name);
            Require(sprite.pivot == new Vector2(8, 1), "fixed feet pivot: " + name);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
            Require(importer.textureType == TextureImporterType.Sprite &&
                importer.textureShape == TextureImporterShape.Texture2D &&
                importer.spriteImportMode == SpriteImportMode.Single, "loadable 2D sprite import: " + name);
            Require(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
                importer.textureCompression == TextureImporterCompression.Uncompressed, "crisp import: " + name);
        }
        var root = new GameObject("Villager animation validation");
        try
        {
            var renderer = root.AddComponent<SpriteRenderer>();
            var visual = root.AddComponent<VillagerVisual>();
            Invoke(visual, "Awake"); // Editor checks do not run MonoBehaviour lifecycle callbacks.
            var worker = root.AddComponent<WorkerController>();
            var food = root.AddComponent<FoodGathering>();
            var stone = root.AddComponent<StoneGathering>();
            Set(worker, "foodGathering", food); Set(worker, "stoneGathering", stone);
            Require(visual.HasArtwork && worker.VisualWork == VillagerActivity.Idle, "idle uses PNG artwork");
            var foodSource = new FoodSource(Vector3Int.zero, Vector2.right, 6) { Loaded = true };
            foodSource.Reserve(food.GetInstanceID()); Set(food, "source", foodSource);
            Require(!food.IsGathering, "a reserved source is not an active gathering animation");
            Set(food, "timer", .1f);
            Require(worker.VisualWork == VillagerActivity.GatherFood, "animate food only during actual work");
            Set(food, "cargo", 1);
            Require(worker.VisualWork == VillagerActivity.Idle, "carrying food is not gathering");
            Set(food, "cargo", 0); foodSource.Loaded = false;
            Require(worker.VisualWork == VillagerActivity.Idle, "unloaded food stops work animation");
            foreach (var kind in new[] { StoneSourceKind.Pebbles, StoneSourceKind.Rock })
            {
                var source = new StoneSource(Vector3Int.one, Vector2.one, 4, kind) { Loaded = true };
                source.Reserve(stone.GetInstanceID()); Set(stone, "source", source); Set(stone, "timer", .1f);
                Require(worker.VisualWork == (kind == StoneSourceKind.Pebbles ?
                    VillagerActivity.GatherPebbles : VillagerActivity.MineStone), "hands for pebbles, pick for rocks");
                source.Release(stone.GetInstanceID());
                Require(worker.VisualWork == VillagerActivity.Idle, "released reservation stops animation");
            }
            Set(worker, "<State>k__BackingField", WorkerState.Gathering);
            Require(worker.VisualWork == VillagerActivity.ChopWood, "tree gathering uses chopping");
            Set(worker, "<State>k__BackingField", WorkerState.MoveToResource);
            Require(worker.VisualWork == VillagerActivity.Idle, "travel state does not play work gestures");
            Set(worker, "<State>k__BackingField", WorkerState.Clearing);
            Set(worker, "preparationWasTree", true);
            Require(worker.VisualWork == VillagerActivity.ChopWood, "clearing a tree uses chopping");
            Set(worker, "preparationWasTree", false);
            Require(worker.VisualWork == VillagerActivity.Idle, "clearing plants does not invent an axe job");
            var originalPosition = root.transform.position;
            foreach (VillagerActivity activity in Enum.GetValues(typeof(VillagerActivity)))
            {
                Set(visual, "<Activity>k__BackingField", activity);
                Set(visual, "facingRight", true); Set(visual, "animationTime", 0f); Invoke(visual, "RenderFrame");
                var first = renderer.sprite;
                if (activity == VillagerActivity.Idle)
                {
                    Set(visual, "animationTime", .21f); Invoke(visual, "RenderFrame");
                    Require(renderer.sprite == first, "idle holds each pose longer than a work gesture");
                }
                Set(visual, "animationTime", activity == VillagerActivity.Idle ? .41f : .21f);
                Invoke(visual, "RenderFrame");
                Require(renderer.sprite != null && renderer.sprite != first,
                    "timed animation advances frames: " + activity);
                if (activity == VillagerActivity.Idle)
                {
                    Set(visual, "animationTime", 1.61f); Invoke(visual, "RenderFrame");
                    Require(renderer.sprite == first, "idle loops after 1.6 seconds");
                }
                Set(visual, "facingRight", false); Invoke(visual, "RenderFrame");
                Require(renderer.flipX && root.transform.position == originalPosition,
                    "mirroring changes artwork without moving the worker");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log("Villager animation validation PASS: PNG frames, feet pivots, actual work, timing and mirroring.");
    }
    private static void Set(object target, string field, object value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    private static void Invoke(object target, string method) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException("Villager animation validation failed: " + message); }
}
