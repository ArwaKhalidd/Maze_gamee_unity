using System.Collections.Generic;
using MazeGenerator;
using UnityEngine;

/// <summary>
/// Wrapper around MazeGeneratorBehaviour.
/// Triggers Generate() on Start, adds colliders to maze walls,
/// places the player at the start cell, moves FinishZone to the exit,
/// and spawns collectible coins and traps inside the maze.
/// </summary>
public class MazeSpawner : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The scene object that has MazeGeneratorBehaviour on it.")]
    public MazeGeneratorBehaviour mazeGenerator;

    [Tooltip("The player Transform (sphere). Will be moved to the spawn point after generation.")]
    public Transform player;

    [Tooltip("Optional flat floor plane. Will be resized to fit the maze.")]
    public Transform floor;

    [Tooltip("Optional FinishZone Transform. Will be moved to the exit cell after generation.")]
    public Transform finishZone;

    [Header("Coins & Traps")]
    public GameObject coinPrefab;
    public GameObject trapPrefab;
    public int coinCount = 10;
    public int trapCount = 5;
    public float coinHeight = 0.6f;
    public float trapHeight = 0.25f;
    public float finishHeight = 0.75f;

    [Header("Settings")]
    [Tooltip("Generate and spawn automatically when the scene starts.")]
    public bool generateOnStart = true;

    [Tooltip("Pick a new random seed each time you press Play.")]
    public bool randomSeedOnPlay = false;

    [Tooltip("How high above the floor the player ball appears (should be ~radius + small buffer).")]
    public float playerSpawnHeight = 0.6f;

    // ── Public API ──────────────────────────────────────────────────────────

    /// <summary>Grid-cell position of the player's spawn point.</summary>
    public Vector2Int StartCell { get; private set; }

    /// <summary>Grid-cell position of the finish zone.</summary>
    public Vector2Int FinishCell { get; private set; }

    private GameObject spawnedItemsRoot;

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    void Awake()
    {
        EnsureLevelManager();
    }

    void Start()
    {
        if (generateOnStart)
            LoadAndSpawnLevel();
    }

    void EnsureLevelManager()
    {
        if (LevelManager.Instance != null) return;

        LevelManager existing = FindObjectOfType<LevelManager>();
        if (existing == null)
        {
            GameObject lmGO = new GameObject("LevelManager");
            lmGO.AddComponent<LevelManager>();
        }
    }

    // ── Core logic ───────────────────────────────────────────────────────────

    /// <summary>
    /// Applies parameters from the current LevelConfig (size, shape, coins, traps)
    /// and generates the level.
    /// </summary>
    public void LoadAndSpawnLevel()
    {
        EnsureLevelManager();

        if (LevelManager.Instance != null)
        {
            ApplyLevelConfig(LevelManager.Instance.GetCurrentConfig());
        }

        GenerateMazeAndSpawnPlayer();
    }

    void ApplyLevelConfig(LevelConfig config)
    {
        if (config == null || mazeGenerator == null) return;

        var p = mazeGenerator.Parameters;
        p.Width = config.width;
        p.Height = config.height;
        p.Shape = config.shape;
        p.BraidFactor = config.braidFactor;
        p.RoomCount = config.roomCount;
        p.Seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);

        if (config.shape == MazeShape.CustomMask && !string.IsNullOrEmpty(config.maskShape))
        {
            p.CustomMaskTexture = MazeShapeMaskGenerator.CreateShapeMask(config.maskShape, 64);
        }
        else
        {
            p.CustomMaskTexture = null;
        }

        // Assign unique 3D wall mesh & visual material model for this specific level
        int levelNum = LevelManager.Instance != null ? LevelManager.Instance.currentLevel : 1;
        GameObject levelWallPrefab = MazeWallThemeFactory.GetOrCreateWallForLevel(levelNum);
        if (levelWallPrefab != null && mazeGenerator.Prefabs != null)
        {
            mazeGenerator.Prefabs.WallPrefab = levelWallPrefab;
            mazeGenerator.Prefabs.WallPercent = 100;
            mazeGenerator.Prefabs.SecondaryWallPrefab1 = null;
            mazeGenerator.Prefabs.SecondaryWallPrefab2 = null;
            mazeGenerator.Prefabs.SecondaryWall1Percent = 0;
            mazeGenerator.Prefabs.SecondaryWall2Percent = 0;
        }

        coinCount = config.coinCount;
        trapCount = config.trapCount;

        Debug.Log($"[MazeSpawner] Loaded {config.levelName}: {config.width}x{config.height}, Shape={config.shape}, WallTheme={levelWallPrefab?.name}, Coins={coinCount}, Traps={trapCount}");
    }

    /// <summary>
    /// Generate the maze, add wall colliders, and spawn player, finish, coins, and traps.
    /// </summary>
    public void GenerateMazeAndSpawnPlayer()
    {
        if (mazeGenerator == null)
            mazeGenerator = GetComponent<MazeGeneratorBehaviour>();

        if (mazeGenerator == null)
        {
            Debug.LogError("[MazeSpawner] MazeGeneratorBehaviour reference is missing!", this);
            return;
        }

        // --- 0. Clear any stale MazeBuild children immediately ------------
        Transform oldBuild = mazeGenerator.transform.Find("MazeBuild");
        if (oldBuild != null)
        {
            for (int i = oldBuild.childCount - 1; i >= 0; i--)
                DestroyImmediate(oldBuild.GetChild(i).gameObject);
        }

        // --- 1. Generate --------------------------------------------------
        if (randomSeedOnPlay)
            mazeGenerator.ReseedAndGenerate();
        else
            mazeGenerator.Generate();

        MazeGrid grid = mazeGenerator.CurrentGrid;
        if (grid == null)
        {
            Debug.LogError("[MazeSpawner] CurrentGrid is null after Generate() – check prefab config.", this);
            return;
        }

        // --- 2. Add MeshColliders to generated wall pieces ----------------
        EnsureWallColliders();
        Physics.SyncTransforms();

        // --- 3. Fit floor (with padding outside maze openings) ------------
        FitFloorToMaze(grid);

        // --- 4. Spawn player & finish -------------------------------------
        StartCell = FindClearSpawnCell(grid, PickStartCell(grid));
        FinishCell = PickFinishCell(grid, StartCell);

        MovePlayerToCell(StartCell);
        MoveFinishToCell(FinishCell);

        // --- 5. Spawn coins & traps ---------------------------------------
        SpawnCoinsAndTraps(grid);

        Debug.Log($"[MazeSpawner] Maze {grid.Width}x{grid.Height} generated. " +
                  $"Start=({StartCell.x},{StartCell.y}), Finish=({FinishCell.x},{FinishCell.y}).");
    }

    /// <summary>
    /// Convert a grid cell (x, y) to world-space position.
    /// </summary>
    public Vector3 CellToWorld(int x, int y, float yOffset = 0f)
    {
        float cs = mazeGenerator.Parameters.CellSize;
        Vector3 local = new Vector3(x * cs + cs * 0.5f, yOffset, y * cs + cs * 0.5f);
        return mazeGenerator.transform.TransformPoint(local);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    void EnsureWallColliders()
    {
        Transform buildRoot = mazeGenerator.transform.Find("MazeBuild");
        if (buildRoot == null)
        {
            Debug.LogWarning("[MazeSpawner] MazeBuild root not found – walls may have no colliders.");
            return;
        }

        int added = 0;
        foreach (MeshFilter mf in buildRoot.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            if (mf.GetComponent<Collider>() != null) continue;

            MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = false;
            added++;
        }

        Debug.Log($"[MazeSpawner] Added MeshCollider to {added} wall pieces.");
    }

    Vector2Int PickStartCell(MazeGrid grid)
    {
        List<Vector2Int> openings = MazeOpeningFinder.FindOpenings(grid);
        if (openings != null && openings.Count > 0)
            return openings[0];

        Vector2Int? first = grid.FindFirstActiveCell();
        return first ?? Vector2Int.zero;
    }

    Vector2Int PickFinishCell(MazeGrid grid, Vector2Int start)
    {
        List<Vector2Int> openings = MazeOpeningFinder.FindOpenings(grid);
        if (openings != null && openings.Count > 1)
        {
            for (int i = openings.Count - 1; i >= 0; i--)
            {
                if (openings[i] != start)
                    return openings[i];
            }
        }

        // Fallback: pick the active cell farthest from StartCell
        Vector2Int best = start;
        int bestDist = -1;
        foreach (MazeCell cell in grid.ActiveCells())
        {
            int dist = Mathf.Abs(cell.X - start.x) + Mathf.Abs(cell.Y - start.y);
            if (dist > bestDist)
            {
                bestDist = dist;
                best = new Vector2Int(cell.X, cell.Y);
            }
        }
        return best;
    }

    void MovePlayerToCell(Vector2Int cell)
    {
        if (player == null)
        {
            Debug.LogWarning("[MazeSpawner] Player reference is null – cannot place player.", this);
            return;
        }

        Vector3 targetPos = CellToWorld(cell.x, cell.y, playerSpawnHeight);
        player.position = targetPos;

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic     = false;
            rb.position        = targetPos;
            rb.velocity        = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.enabled = true;
        }

        Physics.SyncTransforms();
    }

    void MoveFinishToCell(Vector2Int cell)
    {
        if (finishZone == null) return;
        finishZone.position = CellToWorld(cell.x, cell.y, finishHeight);
    }

    void SpawnCoinsAndTraps(MazeGrid grid)
    {
        if (spawnedItemsRoot != null)
            Destroy(spawnedItemsRoot);

        spawnedItemsRoot = new GameObject("SpawnedItems");

        // Fallbacks if prefabs were somehow unlinked in the inspector
        if (coinPrefab == null)
            coinPrefab = Resources.Load<GameObject>("Prefabs/Coin") ?? Resources.Load<GameObject>("Coin");
        if (trapPrefab == null)
            trapPrefab = Resources.Load<GameObject>("Prefabs/Trap") ?? Resources.Load<GameObject>("Trap");

#if UNITY_EDITOR
        if (coinPrefab == null)
            coinPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Coin.prefab");
        if (trapPrefab == null)
            trapPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Trap.prefab");
#endif

        // Collect all valid cells except Start and Finish
        List<Vector2Int> availableCells = new List<Vector2Int>();
        foreach (MazeCell cell in grid.ActiveCells())
        {
            Vector2Int pos = new Vector2Int(cell.X, cell.Y);
            if (pos != StartCell && pos != FinishCell)
                availableCells.Add(pos);
        }

        // Shuffle cells
        for (int i = 0; i < availableCells.Count; i++)
        {
            int randIndex = Random.Range(i, availableCells.Count);
            Vector2Int temp = availableCells[i];
            availableCells[i] = availableCells[randIndex];
            availableCells[randIndex] = temp;
        }

        int index = 0;

        // Spawn coins
        int spawnedCoins = 0;
        if (coinPrefab != null)
        {
            for (int i = 0; i < coinCount && index < availableCells.Count; i++, index++)
            {
                Vector2Int cell = availableCells[index];
                Vector3 pos = CellToWorld(cell.x, cell.y, coinHeight);
                Instantiate(coinPrefab, pos, coinPrefab.transform.rotation, spawnedItemsRoot.transform);
                spawnedCoins++;
            }
        }
        else
        {
            Debug.LogWarning("[MazeSpawner] coinPrefab is missing! Run 'Maze Game > Setup Sample Scene' to link it.");
        }

        // Spawn traps
        int spawnedTraps = 0;
        if (trapPrefab != null)
        {
            for (int i = 0; i < trapCount && index < availableCells.Count; i++, index++)
            {
                Vector2Int cell = availableCells[index];
                Vector3 pos = CellToWorld(cell.x, cell.y, trapHeight);
                Instantiate(trapPrefab, pos, trapPrefab.transform.rotation, spawnedItemsRoot.transform);
                spawnedTraps++;
            }
        }
        else
        {
            Debug.LogWarning("[MazeSpawner] trapPrefab is missing! Run 'Maze Game > Setup Sample Scene' to link it.");
        }

        Debug.Log($"[MazeSpawner] Spawned {spawnedCoins} coins and {spawnedTraps} traps.");
    }

    Vector2Int FindClearSpawnCell(MazeGrid grid, Vector2Int preferred)
    {
        if (!IsCellBlocked(preferred))
            return preferred;

        foreach (MazeCell cell in grid.ActiveCells())
        {
            Vector2Int candidate = new Vector2Int(cell.X, cell.Y);
            if (!IsCellBlocked(candidate))
                return candidate;
        }

        return preferred;
    }

    bool IsCellBlocked(Vector2Int cell)
    {
        Vector3 checkPos = CellToWorld(cell.x, cell.y, playerSpawnHeight);
        return Physics.CheckSphere(checkPos, 0.3f, ~0, QueryTriggerInteraction.Ignore);
    }

    void FitFloorToMaze(MazeGrid grid)
    {
        if (floor == null) return;

        float cs = mazeGenerator.Parameters.CellSize;
        float wt = mazeGenerator.Parameters.WallThickness;
        float padding = cs * 4f; // extra margin outside maze openings so the ball never falls off

        float worldW = grid.Width  * cs + wt + padding;
        float worldD = grid.Height * cs + wt + padding;

        // Unity's default Plane mesh is 10 m × 10 m at localScale (1,1,1),
        // so we divide by 10 to convert world metres to scale units.
        Vector3 localCentre = new Vector3(grid.Width * cs * 0.5f, 0f, grid.Height * cs * 0.5f);
        floor.position   = mazeGenerator.transform.TransformPoint(localCentre);
        floor.localScale = new Vector3(worldW / 10f, 1f, worldD / 10f);
    }
}
