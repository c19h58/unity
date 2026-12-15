using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class OpenMarketScene
{
    private const string MarketPath = "Assets/Scenes/Market.unity";
    private const string SamplePath = "Assets/Scenes/SampleScene.unity";
    private const string StartupKey = "MarketScene.InitialViewOpened";

    static OpenMarketScene()
    {
        if (!UnityEngine.Application.isBatchMode)
            EditorApplication.delayCall += OpenOnInitialView;
    }

    [MenuItem("Tools/Market/Open Scene")]
    private static void OpenFromMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            Open();
    }

    private static void OpenOnInitialView()
    {
        string key = StartupKey + "." + UnityEngine.Application.dataPath;
        if (EditorPrefs.GetBool(key) || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (SceneManager.sceneCount == 1)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path == MarketPath)
            {
                EditorPrefs.SetBool(key, true);
                return;
            }

            if (!scene.isDirty && (string.IsNullOrEmpty(scene.path) || scene.path == SamplePath))
            {
                Open();
                EditorPrefs.SetBool(key, SceneManager.GetActiveScene().path == MarketPath);
            }
        }
    }

    private static void Open()
    {
        if (SceneManager.GetActiveScene().path != MarketPath)
            EditorSceneManager.OpenScene(MarketPath);

        var camera = UnityEngine.Camera.main;
        var view = SceneView.lastActiveSceneView;
        if (camera != null && view != null)
        {
            var pivot = camera.transform.position + camera.transform.forward * 23f;
            view.LookAt(pivot, camera.transform.rotation, 22f, false, true);
        }
    }
}
