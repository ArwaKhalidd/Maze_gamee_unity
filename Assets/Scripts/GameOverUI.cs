using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the Game Over / Lose screen.
/// Shows title "Game Over", the player's collected score, Restart button, and Main Menu button.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    [Header("UI Elements")]
    public TMP_Text titleText;
    public TMP_Text scoreText;
    public Button restartButton;
    public Button mainMenuButton;

    void Awake()
    {
        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }
    }

    /// <summary>
    /// Displays the Game Over menu with the player's final score.
    /// </summary>
    public void ShowGameOver()
    {
        gameObject.SetActive(true);

        int finalScore = GameManager.Instance != null ? GameManager.Instance.Score : 0;
        if (scoreText != null)
        {
            scoreText.text = $"Coins: {finalScore}";
        }
    }

    void OnRestartClicked()
    {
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
