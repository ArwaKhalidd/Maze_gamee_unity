using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles Level Complete results (with Star Rating saved to PlayerPrefs)
/// and Game Complete (final celebration) screen.
/// </summary>
public class LevelUI : MonoBehaviour
{
    public static LevelUI Instance { get; private set; }

    [Header("Level Complete Popup")]
    public GameObject levelCompletePanel;
    public TMP_Text levelCompleteText;
    public TMP_Text levelResultsText;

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
    /// Calculates star rating (1 to 3), saves best rating to PlayerPrefs,
    /// and displays the Level Complete results panel.
    /// </summary>
    public void ShowLevelResults(int levelNumber, float completionTime, int coinsCollected, int remainingLives)
    {
        int timeBonus = Mathf.Max(0, Mathf.RoundToInt(300f - completionTime * 4f));
        int finalScore = coinsCollected * 100 + remainingLives * 50 + timeBonus;

        // Calculate 1-3 stars based on performance
        int stars = 1;
        if (completionTime <= 45f && remainingLives >= 2 && coinsCollected >= 2)
            stars = 3;
        else if (remainingLives >= 2 || coinsCollected >= 2)
            stars = 2;

        // Save best star rating for this level
        string key = $"MazeGame_Stars_Lvl_{levelNumber}";
        int bestStars = PlayerPrefs.GetInt(key, 0);
        if (stars > bestStars)
        {
            PlayerPrefs.SetInt(key, stars);
            PlayerPrefs.Save();
        }

        EnsureRuntimeResultsUI();

        if (levelCompletePanel != null)
        {
            int mins = Mathf.FloorToInt(completionTime) / 60;
            int secs = Mathf.FloorToInt(completionTime) % 60;
            string starDisplay = new string('*', stars); // Crisp in all fonts

            if (levelCompleteText != null)
                levelCompleteText.text = $"Level {levelNumber} Complete!  [{stars}/3 Stars]";

            if (levelResultsText != null)
            {
                levelResultsText.text =
                    $"Stars: {starDisplay} ({stars}/3)\n" +
                    $"Time: {mins:00}:{secs:00}   |   Coins: {coinsCollected}\n" +
                    $"Lives Left: {remainingLives}   |   Score: {finalScore}";
            }

            levelCompletePanel.SetActive(true);
        }
    }

    /// <summary>Legacy overload.</summary>
    public void ShowLevelComplete(int levelNumber)
    {
        ShowLevelResults(levelNumber, 0f, 0, 3);
    }

    public void HideLevelComplete()
    {
        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(false);
    }

    void EnsureRuntimeResultsUI()
    {
        if (levelCompletePanel == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            GameObject panelGO = new GameObject("LevelCompletePanel");
            panelGO.transform.SetParent(canvas.transform, false);
            RectTransform rect = panelGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(520f, 220f);

            Image bg = panelGO.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.45f, 0.18f, 0.94f);

            levelCompletePanel = panelGO;
        }

        if (levelCompleteText == null)
        {
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(levelCompletePanel.transform, false);
            RectTransform tr = titleGO.AddComponent<RectTransform>();
            tr.anchoredPosition = new Vector2(0f, 55f);
            tr.sizeDelta = new Vector2(480f, 50f);

            levelCompleteText = titleGO.AddComponent<TextMeshProUGUI>();
            levelCompleteText.fontSize = 34f;
            levelCompleteText.fontStyle = FontStyles.Bold;
            levelCompleteText.alignment = TextAlignmentOptions.Center;
            levelCompleteText.color = Color.white;
        }

        if (levelResultsText == null)
        {
            GameObject resGO = new GameObject("ResultsText");
            resGO.transform.SetParent(levelCompletePanel.transform, false);
            RectTransform rr = resGO.AddComponent<RectTransform>();
            rr.anchoredPosition = new Vector2(0f, -25f);
            rr.sizeDelta = new Vector2(480f, 110f);

            levelResultsText = resGO.AddComponent<TextMeshProUGUI>();
            levelResultsText.fontSize = 24f;
            levelResultsText.alignment = TextAlignmentOptions.Center;
            levelResultsText.color = new Color(1f, 0.95f, 0.6f);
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
                finalCoinsText.text = $"Total Coins Collected: {totalCoins}";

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
            LevelManager.Instance.ResetToFirstLevel();

        if (GameManager.Instance != null)
            GameManager.Instance.RestartGame();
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
            GameManager.Instance.LoadMainMenu();
    }
}
