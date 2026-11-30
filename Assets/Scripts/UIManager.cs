using TMPro;
using UnityEngine;

/// <summary>
/// Manages the top HUD: Level (1 / 10), Coins Collected, and Timer.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("HUD Elements")]
    public TMP_Text levelText;
    public TMP_Text scoreText;
    public TMP_Text timerText;

    [Header("References")]
    public Timer timer;

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged += UpdateScore;
            UpdateScore(GameManager.Instance.Score);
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

    public void UpdateTimer(float timeInSeconds)
    {
        if (timerText == null) return;

        int totalSeconds = Mathf.FloorToInt(timeInSeconds);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timerText.text = $"Time: {minutes:00}:{seconds:00}";
    }
}
