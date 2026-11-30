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
    /// Populates the 10 distinct level configs with escalating difficulty and unique shapes.
    /// </summary>
    void InitializeDefaultLevels()
    {
        if (levels != null && levels.Length == MaxLevels)
        {
            return;
        }

        levels = new LevelConfig[MaxLevels]
        {
            // Level 1: Square Maze (Beginner, small, clear paths)
            new LevelConfig {
                levelName = "Level 1 - Square Maze",
                width = 8, height = 8,
                shape = MazeShape.Rectangle,
                coinCount = 5, trapCount = 2,
                braidFactor = 0f, roomCount = 0, trapRotateSpeed = 60f
            },

            // Level 2: Rectangle Maze (Slightly larger, rectangular layout)
            new LevelConfig {
                levelName = "Level 2 - Rectangle Maze",
                width = 14, height = 8,
                shape = MazeShape.Rectangle,
                coinCount = 7, trapCount = 3,
                braidFactor = 0.05f, roomCount = 0, trapRotateSpeed = 70f
            },

            // Level 3: Circle Maze (Circular boundary)
            new LevelConfig {
                levelName = "Level 3 - Circle Maze",
                width = 12, height = 12,
                shape = MazeShape.Circle,
                coinCount = 8, trapCount = 4,
                braidFactor = 0.08f, roomCount = 0, trapRotateSpeed = 80f
            },

            // Level 4: Triangle Maze (Triangular silhouette via custom mask)
            new LevelConfig {
                levelName = "Level 4 - Triangle Maze",
                width = 14, height = 14,
                shape = MazeShape.CustomMask, maskShape = "triangle",
                coinCount = 10, trapCount = 5,
                braidFactor = 0.1f, roomCount = 1, trapRotateSpeed = 85f
            },

            // Level 5: Hexagon Maze (Hexagonal perimeter)
            new LevelConfig {
                levelName = "Level 5 - Hexagon Maze",
                width = 15, height = 15,
                shape = MazeShape.CustomMask, maskShape = "hexagon",
                coinCount = 12, trapCount = 6,
                braidFactor = 0.12f, roomCount = 1, trapRotateSpeed = 90f
            },

            // Level 6: Diamond Maze (Rhombus shape)
            new LevelConfig {
                levelName = "Level 6 - Diamond Maze",
                width = 16, height = 16,
                shape = MazeShape.CustomMask, maskShape = "diamond",
                coinCount = 14, trapCount = 7,
                braidFactor = 0.15f, roomCount = 2, trapRotateSpeed = 95f
            },

            // Level 7: Spiral Maze (Curved serpentine winding corridors)
            new LevelConfig {
                levelName = "Level 7 - Spiral Maze",
                width = 18, height = 18,
                shape = MazeShape.CustomMask, maskShape = "spiral",
                coinCount = 16, trapCount = 8,
                braidFactor = 0.18f, roomCount = 2, trapRotateSpeed = 100f
            },

            // Level 8: Cross Maze (Greek cross layout)
            new LevelConfig {
                levelName = "Level 8 - Cross Maze",
                width = 18, height = 18,
                shape = MazeShape.CustomMask, maskShape = "cross",
                coinCount = 18, trapCount = 9,
                braidFactor = 0.2f, roomCount = 2, trapRotateSpeed = 110f
            },

            // Level 9: Complex Mixed Maze (Ring & island with open rooms and loops)
            new LevelConfig {
                levelName = "Level 9 - Complex Mixed Maze",
                width = 20, height = 20,
                shape = MazeShape.CustomMask, maskShape = "complex",
                coinCount = 22, trapCount = 11,
                braidFactor = 0.25f, roomCount = 3, trapRotateSpeed = 120f
            },

            // Level 10: Large Final Challenge Maze (Grand square labyrinth)
            new LevelConfig {
                levelName = "Level 10 - Grand Challenge Maze",
                width = 24, height = 24,
                shape = MazeShape.Rectangle,
                coinCount = 25, trapCount = 14,
                braidFactor = 0.28f, roomCount = 4, trapRotateSpeed = 130f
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
    /// Loads saved level from PlayerPrefs.
    /// </summary>
    public void LoadProgress()
    {
        // Check if continue request was set
        int requestedLevel = PlayerPrefs.GetInt(PrefKeyCurrentLevel, 1);
        int highestUnlocked = PlayerPrefs.GetInt(PrefKeyHighestLevel, 1);

        currentLevel = Mathf.Clamp(requestedLevel, 1, highestUnlocked);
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
    /// Sets the target level to continue from (called e.g. from Main Menu Continue).
    /// </summary>
    public static void SetContinueLevel(int level)
    {
        PlayerPrefs.SetInt(PrefKeyCurrentLevel, level);
        PlayerPrefs.Save();
    }

    public static int GetHighestUnlockedLevel()
    {
        return PlayerPrefs.GetInt(PrefKeyHighestLevel, 1);
    }
}
