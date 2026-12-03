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

    [Header("Level Complete Popup (Victory Menu)")]
    public GameObject levelCompletePanel;
    public TMP_Text levelCompleteText;
    public TMP_Text levelResultsText;
    public Button continueLevelButton;
    public TMP_Text continueLevelText;
    public Button restartLevelButton;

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
                levelCompleteText.text = $"LEVEL {levelNumber} COMPLETE!";

            if (levelResultsText != null)
            {
                levelResultsText.text =
                    $"Stars: {starDisplay} ({stars}/3)\n" +
                    $"Time: {mins:00}:{secs:00}   |   Coins: {coinsCollected}\n" +
                    $"Lives Left: {remainingLives}   |   Score: {finalScore}";
            }

            bool hasNextLevel = levelNumber < LevelManager.MaxLevels;
            if (continueLevelButton != null)
            {
                continueLevelButton.gameObject.SetActive(hasNextLevel);
                if (continueLevelText != null && hasNextLevel)
                    continueLevelText.text = $"Continue (Level {levelNumber + 1})";
            }

            if (restartLevelButton != null)
                restartLevelButton.gameObject.SetActive(true);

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
            rect.sizeDelta = new Vector2(520f, 340f);

            Image bg = panelGO.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.11f, 0.17f, 0.95f);

            levelCompletePanel = panelGO;
        }
        else
        {
            RectTransform rect = levelCompletePanel.GetComponent<RectTransform>();
            if (rect != null && rect.sizeDelta.y < 320f)
                rect.sizeDelta = new Vector2(520f, 340f);

            Image bg = levelCompletePanel.GetComponent<Image>();
            if (bg != null)
                bg.color = new Color(0.08f, 0.11f, 0.17f, 0.95f);
        }

        if (levelCompleteText == null)
        {
            Transform existingTitle = levelCompletePanel.transform.Find("Title");
            if (existingTitle != null) levelCompleteText = existingTitle.GetComponent<TMP_Text>();
        }
        if (levelCompleteText == null)
        {
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(levelCompletePanel.transform, false);
            RectTransform tr = titleGO.AddComponent<RectTransform>();
            tr.anchoredPosition = new Vector2(0f, 115f);
            tr.sizeDelta = new Vector2(480f, 50f);

            levelCompleteText = titleGO.AddComponent<TextMeshProUGUI>();
        }
        if (levelCompleteText != null)
        {
            RectTransform tr = levelCompleteText.GetComponent<RectTransform>();
            if (tr != null)
            {
                tr.anchoredPosition = new Vector2(0f, 115f);
                tr.sizeDelta = new Vector2(480f, 50f);
            }
            levelCompleteText.fontSize = 36f;
            levelCompleteText.fontStyle = FontStyles.Bold;
            levelCompleteText.alignment = TextAlignmentOptions.Center;
            levelCompleteText.color = new Color(0.25f, 0.95f, 0.45f);
        }

        if (levelResultsText == null)
        {
            Transform existingRes = levelCompletePanel.transform.Find("ResultsText");
            if (existingRes != null) levelResultsText = existingRes.GetComponent<TMP_Text>();
        }
        if (levelResultsText == null)
        {
            GameObject resGO = new GameObject("ResultsText");
            resGO.transform.SetParent(levelCompletePanel.transform, false);
            RectTransform rr = resGO.AddComponent<RectTransform>();
            rr.anchoredPosition = new Vector2(0f, 35f);
            rr.sizeDelta = new Vector2(480f, 95f);

            levelResultsText = resGO.AddComponent<TextMeshProUGUI>();
        }
        if (levelResultsText != null)
        {
            RectTransform rr = levelResultsText.GetComponent<RectTransform>();
            if (rr != null)
            {
                rr.anchoredPosition = new Vector2(0f, 35f);
                rr.sizeDelta = new Vector2(480f, 95f);
            }
            levelResultsText.fontSize = 23f;
            levelResultsText.alignment = TextAlignmentOptions.Center;
            levelResultsText.color = new Color(1f, 0.94f, 0.65f);
        }

        if (continueLevelButton == null)
        {
            Transform existing = levelCompletePanel.transform.Find("ContinueLevelButton");
            if (existing != null) continueLevelButton = existing.GetComponent<Button>();
        }
        if (continueLevelButton == null)
        {
            continueLevelButton = CreatePanelButton(
                "ContinueLevelButton",
                "Continue (Level 2)",
                levelCompletePanel.transform,
                new Vector2(0f, -55f),
                new Color(0.14f, 0.62f, 0.36f));
        }
        if (continueLevelButton != null)
        {
            continueLevelText = continueLevelButton.GetComponentInChildren<TMP_Text>();
            continueLevelButton.onClick.RemoveAllListeners();
            continueLevelButton.onClick.AddListener(OnContinueNextLevelClicked);
        }

        if (restartLevelButton == null)
        {
            Transform existing = levelCompletePanel.transform.Find("RestartLevelButton");
            if (existing != null) restartLevelButton = existing.GetComponent<Button>();
        }
        if (restartLevelButton == null)
        {
            restartLevelButton = CreatePanelButton(
                "RestartLevelButton",
                "Restart",
                levelCompletePanel.transform,
                new Vector2(0f, -120f),
                new Color(0.24f, 0.30f, 0.42f));
        }
        if (restartLevelButton != null)
        {
            restartLevelButton.onClick.RemoveAllListeners();
            restartLevelButton.onClick.AddListener(OnRestartCurrentLevelClicked);
        }
    }

    Button CreatePanelButton(string name, string label, Transform parent, Vector2 pos, Color bgColor)
    {
        GameObject btnGO = new GameObject(name);
        btnGO.transform.SetParent(parent, false);

        RectTransform rt = btnGO.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(280f, 50f);

        Image img = btnGO.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnGO.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.88f, 0.88f, 0.88f);
        cb.pressedColor = new Color(0.72f, 0.72f, 0.72f);
        btn.colors = cb;

        GameObject txtGO = new GameObject("Label");
        txtGO.transform.SetParent(btnGO.transform, false);
        RectTransform tr = txtGO.AddComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 24f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        return btn;
    }

    public void OnContinueNextLevelClicked()
    {
        HideLevelComplete();

        if (LevelManager.Instance != null)
            LevelManager.Instance.AdvanceToNextLevel();

        MazeSpawner spawner = FindObjectOfType<MazeSpawner>();
        if (spawner != null)
            spawner.LoadAndSpawnLevel();

        if (GameManager.Instance != null)
            GameManager.Instance.ResumePlayingNextLevel();
    }

    public void OnRestartCurrentLevelClicked()
    {
        HideLevelComplete();

        if (GameManager.Instance != null)
            GameManager.Instance.RestartGame();
        else
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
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
