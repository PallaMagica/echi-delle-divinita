using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class IslandSceneValidation : IProcessSceneWithReport
{
    private const string ScenePath = "Assets/Scenes/IslandBiomeDemo.unity";

    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report != null && scene.path == ScenePath)
            Validate(scene);
    }

    [MenuItem("Echi/Check Island Scene")]
    public static void CheckSavedScene()
    {
        var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
        try
        {
            Validate(scene);
            Debug.Log("IslandBiomeDemo: the terrain catalog and starting campfire are linked.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static void Validate(Scene scene)
    {
        var roots = scene.GetRootGameObjects();
        var worlds = roots.SelectMany(root => root.GetComponentsInChildren<InfiniteBiomeWorld>(true)).ToArray();
        var villages = roots.SelectMany(root => root.GetComponentsInChildren<PrototypeBootstrap>(true)).ToArray();

        if (worlds.Length == 0 || villages.Length == 0)
            throw new BuildFailedException($"{ScenePath} requires InfiniteBiomeWorld and PrototypeBootstrap.");

        foreach (var world in worlds)
        {
            using var settings = new SerializedObject(world);
            var catalog = settings.FindProperty("catalog")?.objectReferenceValue as IslandBiomeCatalog;
            if (catalog == null || catalog.BiomeCount < 2)
                throw new BuildFailedException($"{ScenePath}: {world.name} needs a readable IslandBiomeCatalog with at least two biomes. Check the catalog's script reference and its .meta file.");
        }

        foreach (var village in villages)
        {
            using var settings = new SerializedObject(village);
            if (!(settings.FindProperty("campfireSprite")?.objectReferenceValue is Sprite))
                throw new BuildFailedException($"{ScenePath}: assign the imported campfire sprite to {village.name}. Check that its sprite import mode matches the scene reference.");
        }
    }
}
