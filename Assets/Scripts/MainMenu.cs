using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Simple Main Menu controller with Play and Exit buttons.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Scene Settings")]
    [Tooltip("Name of the gameplay scene to load when Play is clicked.")]
    public string gameSceneName = "SampleScene";

    /// <summary>Loads the gameplay scene.</summary>
    public void PlayGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>Quits the application (also stops Play Mode in the Unity Editor).</summary>
    public void ExitGame()
    {
        Debug.Log("[MainMenu] Exiting game.");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
