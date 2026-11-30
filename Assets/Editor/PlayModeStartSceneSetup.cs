#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Automatically configures Unity Editor Play Mode to always start from MainMenu.unity,
/// even when SampleScene or another scene is currently open in the Editor.
/// </summary>
[InitializeOnLoad]
public static class PlayModeStartSceneSetup
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";

    static PlayModeStartSceneSetup()
    {
        EditorApplication.delayCall += SetMainMenuAsStartScene;
    }

    public static void SetMainMenuAsStartScene()
    {
        SceneAsset mainMenuScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath);
        if (mainMenuScene != null && EditorSceneManager.playModeStartScene != mainMenuScene)
        {
            EditorSceneManager.playModeStartScene = mainMenuScene;
        }
    }
}
#endif
