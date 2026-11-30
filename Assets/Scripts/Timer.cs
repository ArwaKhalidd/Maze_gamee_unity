using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Simple game timer that starts automatically and stops on victory (or game over).
/// Optionally displays formatted MM:SS time on a TMP_Text element.
/// </summary>
public class Timer : MonoBehaviour
{
    [Header("UI Reference")]
    public TMP_Text timerText;
    public string prefix = "Time: ";

    [Header("Mode")]
    [Tooltip("Leave unchecked to count up from 0. Check to count down from startSeconds.")]
    public bool countDown = false;
    public float startSeconds = 60f;

    public float CurrentTime { get; private set; }
    public bool IsRunning { get; private set; }

    void Start()
    {
        if (SceneManager.GetActiveScene().name == "MainMenu" || FindObjectOfType<MainMenu>() != null)
        {
            IsRunning = false;
            return;
        }

        ResetTimer();

        // Wait until the cinematic camera intro finishes before starting the timer.
        CameraFollow cam = FindObjectOfType<CameraFollow>();
        if (cam == null || !cam.playIntro)
        {
            IsRunning = true;
        }
    }

    void Update()
    {
        if (!IsRunning) return;

        // Stop automatically when the game is won or lost
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            IsRunning = false;
            return;
        }

        if (countDown)
        {
            CurrentTime -= Time.deltaTime;
            if (CurrentTime <= 0f)
            {
                CurrentTime = 0f;
                IsRunning = false;
                UpdateTimerText();

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.LoseGame();
                }
                return;
            }
        }
        else
        {
            CurrentTime += Time.deltaTime;
        }

        UpdateTimerText();
    }

    public void StartTimer()
    {
        IsRunning = true;
    }

    public void StopTimer()
    {
        IsRunning = false;
    }

    public void ResetTimer()
    {
        CurrentTime = countDown ? startSeconds : 0f;
        UpdateTimerText();
    }

    void UpdateTimerText()
    {
        if (timerText == null) return;

        int totalSeconds = Mathf.FloorToInt(CurrentTime);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timerText.text = $"{prefix}{minutes:00}:{seconds:00}";
    }
}
