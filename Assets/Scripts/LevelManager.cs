using System;
using System.Collections;
using MazeGenerator;
using UnityEngine;

/// <summary>
/// Configuration data for a single level in the 10-level progression.
/// </summary>
[Serializable]
public class LevelConfig
{
    public string levelName;
    public int width;
    public int height;
    public MazeShape shape;
    public string maskShape; // Used when shape == MazeShape.CustomMask ("triangle", "hexagon", "diamond", "spiral", "cross", "complex")
    public int coinCount;
    public int trapCount;
    public float braidFactor; // 0 = tree maze (many dead ends), 0.3+ = braided paths
    public int roomCount;
    public float trapRotateSpeed; // Optional trap speed progression
}

/// <summary>
/// Manages progression across all 10 levels in the game.
/// Handles PlayerPrefs saving/loading of highest unlocked level,
/// auto-advances level on victory, and triggers the final congratulations screen.
/// </summary>
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    public const int MaxLevels = 10;
    private const string PrefKeyHighestLevel = "MazeGame_HighestLevel";
    private const string PrefKeyCurrentLevel = "MazeGame_CurrentLevel";
    private static bool useContinueLevelOnLoad = false;

    [Header("Current Progress")]
    [Range(1, MaxLevels)]
    public int currentLevel = 1;

    [Header("Level Configurations")]
    public LevelConfig[] levels;

    public event Action<int> OnLevelChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializeDefaultLevels();
        LoadProgress();
    }

    void Start()
    {
        OnLevelChanged?.Invoke(currentLevel);
    }

    /// <summary>
    /// Populates the 10 distinct level configs with compact sizes and simple, accessible layouts.
    /// Much smaller and straightforward for a fun, stress-free student game.
    /// </summary>
    void InitializeDefaultLevels()
    {
        levels = new LevelConfig[MaxLevels]
        {
            // Level 1: Tiny tutorial square (quick and very easy to solve)
            new LevelConfig {
                levelName = "Level 1 - Mini Square",
                width = 5, height = 5,
                shape = MazeShape.Rectangle,
                coinCount = 3, trapCount = 0,
                braidFactor = 0.2f, roomCount = 0, trapRotateSpeed = 40f
            },

            // Level 2: Compact rectangle
            new LevelConfig {
                levelName = "Level 2 - Small Rectangle",
                width = 7, height = 5,
                shape = MazeShape.Rectangle,
                coinCount = 4, trapCount = 1,
                braidFactor = 0.2f, roomCount = 0, trapRotateSpeed = 45f
            },

            // Level 3: Small square with 1 trap
            new LevelConfig {
                levelName = "Level 3 - Classic Square",
                width = 6, height = 6,
                shape = MazeShape.Rectangle,
                coinCount = 4, trapCount = 1,
                braidFactor = 0.2f, roomCount = 0, trapRotateSpeed = 50f
            },

            // Level 4: Small circle maze
            new LevelConfig {
                levelName = "Level 4 - Circle Maze",
                width = 7, height = 7,
                shape = MazeShape.Circle,
                coinCount = 5, trapCount = 2,
                braidFactor = 0.25f, roomCount = 0, trapRotateSpeed = 50f
            },

            // Level 5: Triangle maze
            new LevelConfig {
                levelName = "Level 5 - Triangle Maze",
                width = 8, height = 8,
                shape = MazeShape.CustomMask, maskShape = "triangle",
                coinCount = 5, trapCount = 2,
                braidFactor = 0.25f, roomCount = 0, trapRotateSpeed = 55f
            },

            // Level 6: Diamond maze
            new LevelConfig {
                levelName = "Level 6 - Diamond Maze",
                width = 8, height = 8,
                shape = MazeShape.CustomMask, maskShape = "diamond",
                coinCount = 6, trapCount = 2,
                braidFactor = 0.25f, roomCount = 0, trapRotateSpeed = 55f
            },

            // Level 7: Hexagon maze
            new LevelConfig {
                levelName = "Level 7 - Hexagon Maze",
                width = 9, height = 9,
                shape = MazeShape.CustomMask, maskShape = "hexagon",
                coinCount = 6, trapCount = 3,
                braidFactor = 0.3f, roomCount = 0, trapRotateSpeed = 60f
            },

            // Level 8: Cross maze
            new LevelConfig {
                levelName = "Level 8 - Cross Maze",
                width = 9, height = 9,
                shape = MazeShape.CustomMask, maskShape = "cross",
                coinCount = 7, trapCount = 3,
                braidFactor = 0.3f, roomCount = 1, trapRotateSpeed = 60f
            },

            // Level 9: Medium Rectangle
            new LevelConfig {
                levelName = "Level 9 - Medium Maze",
                width = 10, height = 8,
                shape = MazeShape.Rectangle,
                coinCount = 8, trapCount = 4,
                braidFactor = 0.3f, roomCount = 1, trapRotateSpeed = 65f
            },

            // Level 10: Final Challenge (still compact and easy to navigate)
            new LevelConfig {
                levelName = "Level 10 - Final Maze",
                width = 11, height = 11,
                shape = MazeShape.Rectangle,
                coinCount = 10, trapCount = 4,
                braidFactor = 0.35f, roomCount = 1, trapRotateSpeed = 70f
            }
        };
    }

    /// <summary>
    /// Gets the configuration for the active level.
    /// </summary>
    public LevelConfig GetCurrentConfig()
    {
        int index = Mathf.Clamp(currentLevel - 1, 0, MaxLevels - 1);
        return levels[index];
    }

    /// <summary>
    /// Loads saved level from PlayerPrefs only when explicitly continuing (e.g. from Main Menu Continue or Game Over Restart).
    /// Pressing Play directly in Unity always starts at Level 1.
    /// </summary>
    public void LoadProgress()
    {
        int highestUnlocked = PlayerPrefs.GetInt(PrefKeyHighestLevel, 1);

        if (useContinueLevelOnLoad)
        {
            int requestedLevel = PlayerPrefs.GetInt(PrefKeyCurrentLevel, 1);
            currentLevel = Mathf.Clamp(requestedLevel, 1, highestUnlocked);
            useContinueLevelOnLoad = false;
        }
        else
        {
            currentLevel = 1;
        }

        Debug.Log($"[LevelManager] Loaded progress: Current Level = {currentLevel}, Highest Unlocked = {highestUnlocked}");
    }

    /// <summary>
    /// Saves current and highest unlocked levels to PlayerPrefs.
    /// </summary>
    public void SaveProgress()
    {
        int highestUnlocked = PlayerPrefs.GetInt(PrefKeyHighestLevel, 1);
        if (currentLevel > highestUnlocked)
        {
            PlayerPrefs.SetInt(PrefKeyHighestLevel, currentLevel);
        }
        PlayerPrefs.SetInt(PrefKeyCurrentLevel, currentLevel);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Called when the player finishes the current level.
    /// Returns true if advanced to next level, or false if game completed (finished Level 10).
    /// </summary>
    public bool AdvanceToNextLevel()
    {
        if (currentLevel >= MaxLevels)
        {
            Debug.Log("[LevelManager] Player completed all 10 levels!");
            return false;
        }

        currentLevel++;
        SaveProgress();
        OnLevelChanged?.Invoke(currentLevel);
        return true;
    }

    /// <summary>
    /// Resets progress to Level 1.
    /// </summary>
    public void ResetToFirstLevel()
    {
        currentLevel = 1;
        PlayerPrefs.SetInt(PrefKeyCurrentLevel, 1);
        PlayerPrefs.Save();
        OnLevelChanged?.Invoke(currentLevel);
    }

    /// <summary>
    /// Sets the target level to continue from (called e.g. from Main Menu Continue or Restart).
    /// </summary>
    public static void SetContinueLevel(int level)
    {
        useContinueLevelOnLoad = level > 1;
        PlayerPrefs.SetInt(PrefKeyCurrentLevel, level);
        PlayerPrefs.Save();
    }

    public static int GetHighestUnlockedLevel()
    {
        return PlayerPrefs.GetInt(PrefKeyHighestLevel, 1);
    }
}
