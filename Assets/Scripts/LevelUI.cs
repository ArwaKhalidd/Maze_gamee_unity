using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles Level Complete popup and Game Complete (final celebration) screen.
/// </summary>
public class LevelUI : MonoBehaviour
{
    public static LevelUI Instance { get; private set; }

    [Header("Level Complete Popup")]
    public GameObject levelCompletePanel;
    public TMP_Text levelCompleteText;

    [Header("Game Complete (All 10 Levels) Panel")]
    public GameObject gameCompletePanel;
    public TMP_Text finalCoinsText;
    public TMP_Text finalTimeText;
    public Button replayButton;
    public Button mainMenuButton;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (replayButton != null)
        {
            replayButton.onClick.RemoveAllListeners();
            replayButton.onClick.AddListener(OnReplayClicked);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(false);

        if (gameCompletePanel != null)
            gameCompletePanel.SetActive(false);
    }

    /// <summary>
    /// Displays a brief "Level X Complete!" banner before transitioning to next level.
    /// </summary>
    public void ShowLevelComplete(int levelNumber)
    {
        if (levelCompletePanel != null)
        {
            if (levelCompleteText != null)
            {
                levelCompleteText.text = $"Level {levelNumber} Complete!";
            }
            levelCompletePanel.SetActive(true);
        }
    }

    public void HideLevelComplete()
    {
        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(false);
        }
    }

    /// <summary>
    /// Displays the grand congratulations screen with final statistics after Level 10.
    /// </summary>
    public void ShowGameComplete(int totalCoins, float totalTime)
    {
        if (gameCompletePanel != null)
        {
            if (finalCoinsText != null)
            {
                finalCoinsText.text = $"Total Coins Collected: {totalCoins}";
            }

            if (finalTimeText != null)
            {
                int totalSec = Mathf.FloorToInt(totalTime);
                int mins = totalSec / 60;
                int secs = totalSec % 60;
                finalTimeText.text = $"Total Time: {mins:00}:{secs:00}";
            }

            gameCompletePanel.SetActive(true);
        }
    }

    void OnReplayClicked()
    {
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.ResetToFirstLevel();
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
        }
        else
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }

    void OnMainMenuClicked()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadMainMenu();
        }
    }
}
