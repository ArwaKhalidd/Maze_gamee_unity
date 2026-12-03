using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the Game Over / Lose screen.
/// Shows title "Game Over", the player's collected score, Restart button, and Exit button.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    [Header("UI Elements")]
    public TMP_Text titleText;
    public TMP_Text scoreText;
    public Button restartButton;
    public Button mainMenuButton; // Also acts as Exit button

    void Awake()
    {
        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (mainMenuButton != null)
        {
            TMP_Text btnLabel = mainMenuButton.GetComponentInChildren<TMP_Text>();
            if (btnLabel != null) btnLabel.text = "Exit";

            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(OnExitClicked);
        }
    }

    /// <summary>
    /// Displays the Game Over menu with the player's final score.
    /// </summary>
    public void ShowGameOver()
    {
        gameObject.SetActive(true);

        Image bg = GetComponent<Image>();
        if (bg != null) bg.color = new Color(0.08f, 0.10f, 0.16f, 0.95f);

        if (titleText != null)
        {
            titleText.text = "GAME OVER";
            titleText.fontStyle = FontStyles.Bold;
            titleText.color = new Color(1f, 0.30f, 0.30f);
        }

        if (restartButton != null)
        {
            Image rImg = restartButton.GetComponent<Image>();
            if (rImg != null) rImg.color = new Color(0.14f, 0.62f, 0.36f);
        }

        if (mainMenuButton != null)
        {
            Image eImg = mainMenuButton.GetComponent<Image>();
            if (eImg != null) eImg.color = new Color(0.72f, 0.20f, 0.24f);
        }

        int finalScore = GameManager.Instance != null ? GameManager.Instance.Score : 0;
        if (scoreText != null)
        {
            scoreText.text = $"Coins: {finalScore}";
            scoreText.color = new Color(1f, 0.85f, 0.18f);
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

    void OnExitClicked()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ExitGame();
        }
        else
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
