using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Manages the gameplay HUD: Level (1 / 10), Coins Collected, Timer, Lives, and Toast Messages.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("HUD Elements")]
    public TMP_Text levelText;
    public TMP_Text scoreText;
    public TMP_Text timerText;
    public TMP_Text livesText;
    public TMP_Text messageText;

    [Header("References")]
    public Timer timer;

    private Coroutine messageRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        EnsureRuntimeHUDElements();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged += UpdateScore;
            GameManager.Instance.OnLivesChanged += UpdateLives;
            UpdateScore(GameManager.Instance.Score);
            UpdateLives(GameManager.Instance.CurrentLives);
        }

        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.OnLevelChanged += UpdateLevel;
            UpdateLevel(LevelManager.Instance.currentLevel);
        }

        if (timer == null)
        {
            timer = FindObjectOfType<Timer>();
        }
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged -= UpdateScore;
            GameManager.Instance.OnLivesChanged -= UpdateLives;
        }

        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.OnLevelChanged -= UpdateLevel;
        }
    }

    void Update()
    {
        if (timer != null && timerText != null)
        {
            UpdateTimer(timer.CurrentTime);
        }
    }

    void EnsureRuntimeHUDElements()
    {
        if (livesText == null)
        {
            GameObject livesGO = new GameObject("LivesText");
            livesGO.transform.SetParent(transform, false);
            RectTransform rect = livesGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(20f, -65f);
            rect.sizeDelta = new Vector2(260f, 45f);

            livesText = livesGO.AddComponent<TextMeshProUGUI>();
            livesText.fontSize = 28f;
            livesText.fontStyle = FontStyles.Bold;
            livesText.color = new Color(1f, 0.35f, 0.45f);
        }

        if (messageText == null)
        {
            GameObject msgGO = new GameObject("ToastMessageText");
            msgGO.transform.SetParent(transform, false);
            RectTransform rect = msgGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -75f);
            rect.sizeDelta = new Vector2(520f, 50f);

            messageText = msgGO.AddComponent<TextMeshProUGUI>();
            messageText.fontSize = 32f;
            messageText.fontStyle = FontStyles.Bold;
            messageText.alignment = TextAlignmentOptions.Center;
            messageText.color = new Color(1f, 0.92f, 0.25f);
            msgGO.SetActive(false);
        }
    }

    public void UpdateLevel(int currentLevel)
    {
        if (levelText != null)
        {
            levelText.text = $"Level: {currentLevel} / {LevelManager.MaxLevels}";
        }
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = $"Coins: {score}";
        }
    }

    public void UpdateLives(int lives)
    {
        if (livesText != null)
        {
            int max = GameManager.Instance != null ? GameManager.Instance.maxLives : 3;
            livesText.text = $"Lives: {lives} / {max}";
        }
    }

    public void UpdateTimer(float timeInSeconds)
    {
        if (timerText == null) return;

        int totalSeconds = Mathf.FloorToInt(timeInSeconds);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timerText.text = $"Time: {minutes:00}:{seconds:00}";
    }

    /// <summary>Displays a temporary banner message such as "Key Collected!" or "Speed Boost!".</summary>
    public void ShowMessage(string message, float duration = 2f)
    {
        EnsureRuntimeHUDElements();
        if (messageText == null) return;

        if (messageRoutine != null)
            StopCoroutine(messageRoutine);

        messageRoutine = StartCoroutine(ShowMessageRoutine(message, duration));
    }

    IEnumerator ShowMessageRoutine(string message, float duration)
    {
        messageText.text = message;
        messageText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(duration);
        messageText.gameObject.SetActive(false);
        messageRoutine = null;
    }
}
