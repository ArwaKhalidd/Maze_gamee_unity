using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the overall game state: Playing, Win, Lose, and player score.
/// Coordinates with LevelManager for the 10-level progression.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState
    {
        Playing,
        Win,
        Lose
    }

    public GameState CurrentState { get; private set; }

    public int Score { get; private set; }
    public event Action<int> OnScoreChanged;

    [Header("Scenes")]
    [Tooltip("Name of the Main Menu scene added to Build Settings.")]
    public string mainMenuSceneName = "MainMenu";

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
        StartGame();
    }

    /// <summary>Sets state to Playing, resets score, and unfreezes time.</summary>
    public void StartGame()
    {
        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
        Debug.Log("[GameManager] Game started.");
    }

    /// <summary>Increases the score and notifies UI listeners.</summary>
    public void AddScore(int amount)
    {
        if (CurrentState != GameState.Playing) return;

        Score += amount;
        OnScoreChanged?.Invoke(Score);
        Debug.Log($"[GameManager] Score: {Score}");
    }

    /// <summary>Call this when the player reaches the finish zone.</summary>
    public void WinGame()
    {
        if (CurrentState != GameState.Playing) return;

        CurrentState = GameState.Win;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayWinSound();
        }
        Debug.Log("[GameManager] Level Win!");
    }

    /// <summary>Resets state back to Playing for next level without scene reload.</summary>
    public void ResumePlayingNextLevel()
    {
        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
    }

    /// <summary>Call this when the player falls into a trap or time runs out.</summary>
    public void LoseGame()
    {
        if (CurrentState != GameState.Playing) return;

        CurrentState = GameState.Lose;
        Time.timeScale = 0f;         // pause physics
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayLoseSound();
        }
        Debug.Log("[GameManager] You LOSE!");
    }

    /// <summary>Reload the current scene to restart from scratch.</summary>
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Load the Main Menu scene if it is in Build Settings.</summary>
    public void LoadMainMenu()
    {
        Time.timeScale = 1f;

        if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
        else
        {
            Debug.LogWarning($"[GameManager] Main Menu scene '{mainMenuSceneName}' is not in Build Settings yet.");
        }
    }

    public bool IsPlaying => CurrentState == GameState.Playing;
    public bool IsWin     => CurrentState == GameState.Win;
    public bool IsLose    => CurrentState == GameState.Lose;
}
