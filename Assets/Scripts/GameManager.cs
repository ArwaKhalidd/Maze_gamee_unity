using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the overall game state: Playing, Win, Lose, and player score.
/// Attach this to a single empty GameObject called "GameManager" in the scene.
/// </summary>
public class GameManager : MonoBehaviour
{
    // ── Singleton ────────────────────────────────────────────────────────────
    public static GameManager Instance { get; private set; }

    // ── Game States ──────────────────────────────────────────────────────────
    public enum GameState
    {
        Playing,
        Win,
        Lose
    }

    public GameState CurrentState { get; private set; }

    // ── Score ────────────────────────────────────────────────────────────────
    public int Score { get; private set; }
    public event Action<int> OnScoreChanged;

    [Header("Scenes")]
    [Tooltip("Name of the Main Menu scene added to Build Settings.")]
    public string mainMenuSceneName = "MainMenu";

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    void Awake()
    {
        // Simple singleton: only one GameManager exists at a time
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

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>Sets state to Playing, resets score, and unfreezes time.</summary>
    public void StartGame()
    {
        CurrentState = GameState.Playing;
        Score = 0;
        OnScoreChanged?.Invoke(Score);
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
        Time.timeScale = 0f;         // pause physics
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayWinSound();
        }
        Debug.Log("[GameManager] You WIN!");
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
        Time.timeScale = 1f;         // always restore time before loading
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

    // ── Convenience helpers ──────────────────────────────────────────────────

    public bool IsPlaying => CurrentState == GameState.Playing;
    public bool IsWin     => CurrentState == GameState.Win;
    public bool IsLose    => CurrentState == GameState.Lose;
}
