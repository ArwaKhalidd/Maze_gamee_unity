using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the overall game state: Playing, Win, Lose.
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

    /// <summary>Sets state to Playing and unfreezes time.</summary>
    public void StartGame()
    {
        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
        Debug.Log("[GameManager] Game started.");
    }

    /// <summary>Call this when the player reaches the finish zone.</summary>
    public void WinGame()
    {
        if (CurrentState != GameState.Playing) return;

        CurrentState = GameState.Win;
        Time.timeScale = 0f;         // pause physics
        Debug.Log("[GameManager] You WIN!");
    }

    /// <summary>Call this when the player falls into a trap or time runs out.</summary>
    public void LoseGame()
    {
        if (CurrentState != GameState.Playing) return;

        CurrentState = GameState.Lose;
        Time.timeScale = 0f;         // pause physics
        Debug.Log("[GameManager] You LOSE!");
    }

    /// <summary>Reload the current scene to restart from scratch.</summary>
    public void RestartGame()
    {
        Time.timeScale = 1f;         // always restore time before loading
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ── Convenience helpers ──────────────────────────────────────────────────

    public bool IsPlaying => CurrentState == GameState.Playing;
    public bool IsWin     => CurrentState == GameState.Win;
    public bool IsLose    => CurrentState == GameState.Lose;
}
