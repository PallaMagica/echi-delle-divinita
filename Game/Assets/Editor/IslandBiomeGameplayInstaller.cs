using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echi.Gameplay.Editor
{
    /// <summary>Installs the runtime village prototype into the authored Island Biome demo scene.</summary>
    public static class IslandBiomeGameplayInstaller
    {
        private const string ScenePath = "Assets/Scenes/IslandBiomeDemo.unity";

        [MenuItem("Echi/Install Gameplay In Island Biome Demo")]
        public static void Install()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (Object.FindFirstObjectByType<PrototypeBootstrap>() == null)
            {
                var root = new GameObject("Village Gameplay");
                root.AddComponent<PrototypeBootstrap>();
                EditorSceneManager.MarkSceneDirty(scene);
            }

            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Installed village gameplay into IslandBiomeDemo.");
        }
    }
}
