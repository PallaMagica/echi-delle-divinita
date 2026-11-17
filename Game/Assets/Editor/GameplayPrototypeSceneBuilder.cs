using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echi.Gameplay.Editor
{
    public static class GameplayPrototypeSceneBuilder
    {
        [MenuItem("Echi/Build Gameplay Prototype 01 Scene")]
        public static void Create()
        {
            const string path = "Assets/Scenes/GameplayPrototype01.unity";
            if (System.IO.File.Exists(path)) throw new System.InvalidOperationException("Refusing to overwrite existing scene: " + path);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.transform.position = new Vector3(0, 0, -10);
            camera.backgroundColor = new Color(.63f, .54f, .45f);
            cameraObject.AddComponent<AudioListener>();
            var root = new GameObject("Gameplay Prototype");
            root.AddComponent<PrototypeBootstrap>();
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.Refresh();
            Debug.Log("Created " + path);
        }
    }
}
