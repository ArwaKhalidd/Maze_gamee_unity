using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the overall game state: Playing, Win, Lose, Score, and Three Lives System.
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

    [Header("Lives System")]
    public int maxLives = 3;
    public float invulnerabilityDuration = 1.5f;
    public int CurrentLives { get; private set; }
    public event Action<int> OnLivesChanged;

    public int Score { get; private set; }
    public int LevelCoins { get; private set; }
    public event Action<int> OnScoreChanged;

    [Header("Scenes")]
    [Tooltip("Name of the Main Menu scene added to Build Settings.")]
    public string mainMenuSceneName = "MainMenu";

    private float lastDamageTime = -10f;
    private float levelStartTime;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        CurrentLives = maxLives;
    }

    void Start()
    {
        if (SceneManager.GetActiveScene().name == "MainMenu" || FindObjectOfType<MainMenu>() != null)
            return;

        StartGame();
    }

    /// <summary>Sets state to Playing, resets lives for the level, and unfreezes time.</summary>
    public void StartGame()
    {
        CurrentState = GameState.Playing;
        ResetLives();
        ResetLevelStats();
        Time.timeScale = 1f;
        Debug.Log("[GameManager] Game started.");
    }

    /// <summary>Resets lives back to 3 and notifies UI.</summary>
    public void ResetLives()
    {
        CurrentLives = maxLives;
        lastDamageTime = -10f;
        OnLivesChanged?.Invoke(CurrentLives);
    }

    /// <summary>Resets per-level coin & time tracking for Star Rating.</summary>
    public void ResetLevelStats()
    {
        LevelCoins = 0;
        levelStartTime = Time.time;
    }

    public float GetLevelElapsedTime()
    {
        return Mathf.Max(0f, Time.time - levelStartTime);
    }

    /// <summary>Increases the score and notifies UI listeners.</summary>
    public void AddScore(int amount)
    {
        if (CurrentState != GameState.Playing) return;

        Score += amount;
        LevelCoins += amount;
        OnScoreChanged?.Invoke(Score);
        Debug.Log($"[GameManager] Score: {Score}");
    }

    /// <summary>
    /// Removes one heart. If all hearts are lost, triggers Game Over.
    /// Otherwise plays hit sound and optionally respawns the player.
    /// </summary>
    public void LoseLife(bool respawnPlayer = false)
    {
        if (CurrentState != GameState.Playing) return;
        if (Time.unscaledTime - lastDamageTime < invulnerabilityDuration) return;

        lastDamageTime = Time.unscaledTime;
        CurrentLives = Mathf.Max(0, CurrentLives - 1);
        OnLivesChanged?.Invoke(CurrentLives);

        if (CurrentLives <= 0)
        {
            LoseGame();
            ShowGameOverUI();
            return;
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayTrapHitSound();

        if (UIManager.Instance != null)
            UIManager.Instance.ShowMessage($"Ouch! Lives left: {CurrentLives}", 1.5f);

        if (respawnPlayer)
        {
            MazeSpawner spawner = FindObjectOfType<MazeSpawner>();
            if (spawner != null)
                spawner.RespawnPlayerAtStart();
        }
    }

    void ShowGameOverUI()
    {
        GameOverUI gameOverUI = FindObjectOfType<GameOverUI>(true);
        if (gameOverUI != null)
        {
            gameOverUI.ShowGameOver();
            return;
        }

        foreach (Canvas canvas in FindObjectsOfType<Canvas>(true))
        {
            Transform lp = canvas.transform.Find("LosePanel");
            if (lp != null)
            {
                lp.gameObject.SetActive(true);
                return;
            }
        }
    }

    /// <summary>Call this when the player reaches the finish zone.</summary>
    public void WinGame()
    {
        if (CurrentState != GameState.Playing) return;

        CurrentState = GameState.Win;

        Timer timer = FindObjectOfType<Timer>();
        if (timer != null) timer.StopTimer();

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
        ResetLives();
        ResetLevelStats();
        Time.timeScale = 1f;

        Timer timer = FindObjectOfType<Timer>();
        if (timer != null)
        {
            timer.ResetTimer();
            timer.StartTimer();
        }
    }

    /// <summary>Call this when the player loses all lives.</summary>
    public void LoseGame()
    {
        if (CurrentState != GameState.Playing) return;

        CurrentState = GameState.Lose;

        Timer timer = FindObjectOfType<Timer>();
        if (timer != null) timer.StopTimer();

        Time.timeScale = 0f;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayLoseSound();
        }
        Debug.Log("[GameManager] You LOSE!");
    }

    /// <summary>Reload the current scene to restart the current level.</summary>
    public void RestartGame()
    {
        if (LevelManager.Instance != null)
            LevelManager.SetContinueLevel(LevelManager.Instance.currentLevel);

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

    /// <summary>Quits the application (also stops Play Mode in the Unity Editor).</summary>
    public void ExitGame()
    {
        Time.timeScale = 1f;
        Debug.Log("[GameManager] Exiting game.");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public bool IsPlaying => CurrentState == GameState.Playing;
    public bool IsWin     => CurrentState == GameState.Win;
    public bool IsLose    => CurrentState == GameState.Lose;
}
