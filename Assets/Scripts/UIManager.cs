using TMPro;
using UnityEngine;

/// <summary>
/// Manages the simple gameplay HUD (Score and Timer).
/// Attach to HUDCanvas and assign the Score and Timer TMP_Text elements.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("HUD Elements")]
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
    }

    void Update()
    {
        if (timer != null && timerText != null)
        {
            UpdateTimer(timer.CurrentTime);
        }
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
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
