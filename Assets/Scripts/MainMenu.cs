using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main Menu controller with:
/// - Play / New Game (Starts from Level 1)
/// - Continue (Continues from highest unlocked level, saved in PlayerPrefs)
/// - Exit Game
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Scene Settings")]
    [Tooltip("Name of the gameplay scene to load when Play is clicked.")]
    public string gameSceneName = "SampleScene";

    [Header("UI References (Optional)")]
    public Button continueButton;
    public TMP_Text continueButtonText;

    void Start()
    {
        int highestUnlocked = LevelManager.GetHighestUnlockedLevel();

        if (continueButton != null)
        {
            // Only enable Continue if player has progressed past Level 1
            bool hasProgress = highestUnlocked > 1;
            continueButton.interactable = hasProgress;

            if (continueButtonText != null)
            {
                continueButtonText.text = hasProgress
                    ? $"Continue (Lvl {highestUnlocked})"
                    : "Continue";
            }
        }
    }

    /// <summary>Starts a new game from Level 1.</summary>
    public void PlayGame()
    {
        LevelManager.SetContinueLevel(1);
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>Continues the game from the highest unlocked level.</summary>
    public void ContinueGame()
    {
        int highestUnlocked = LevelManager.GetHighestUnlockedLevel();
        LevelManager.SetContinueLevel(highestUnlocked);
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
