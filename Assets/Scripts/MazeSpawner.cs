using System.Collections.Generic;
using MazeGenerator;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    private GameObject boundariesRoot;
    private LockedDoor lockedDoor;

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    void Awake()
    {
        if (IsMainMenuScene()) return;
        EnsureSupportSystems();
    }

    void Start()
    {
        if (IsMainMenuScene()) return;
        if (generateOnStart)
            LoadAndSpawnLevel();
    }

    bool IsMainMenuScene()
    {
        return SceneManager.GetActiveScene().name == "MainMenu" || FindObjectOfType<MainMenu>() != null;
    }

    void EnsureSupportSystems()
    {
        if (LevelManager.Instance == null && FindObjectOfType<LevelManager>() == null)
        {
            GameObject lmGO = new GameObject("LevelManager");
            lmGO.AddComponent<LevelManager>();
        }

        if (LevelUI.Instance == null && FindObjectOfType<LevelUI>() == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
                canvas.gameObject.AddComponent<LevelUI>();
        }

        if (FindObjectOfType<MiniMapController>() == null)
        {
            GameObject mmGO = new GameObject("MiniMapController");
            MiniMapController mm = mmGO.AddComponent<MiniMapController>();
            mm.player = player;
        }
    }

    // ── Core logic ───────────────────────────────────────────────────────────

    /// <summary>
    /// Applies parameters from the current LevelConfig (size, shape, coins, traps)
    /// and generates the level.
    /// </summary>
    public void LoadAndSpawnLevel()
    {
        EnsureSupportSystems();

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

        // --- 3. Fit floor & create invisible boundary walls ----------------
        FitFloorToMaze(grid);
        CreateMazeBoundaries(grid);

        // --- 4. Spawn player & finish & locked door -----------------------
        StartCell = FindClearSpawnCell(grid, PickStartCell(grid));
        FinishCell = PickFinishCell(grid, StartCell);

        MovePlayerToCell(StartCell);
        MoveFinishToCell(FinishCell);
        EnsureLockedDoorAtFinish();

        // --- 5. Spawn coins, traps, key & power-ups -----------------------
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
        FinishZone fz = finishZone.GetComponent<FinishZone>();
        if (fz != null) fz.ResetTrigger();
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

        // Spawn traps (distributed across all 6 trap types by level)
        int spawnedTraps = 0;
        int levelNum = LevelManager.Instance != null ? LevelManager.Instance.currentLevel : 1;
        float speedMult = 1f + (levelNum - 1) * 0.08f;

        if (trapPrefab != null)
        {
            for (int i = 0; i < trapCount && index < availableCells.Count; i++, index++)
            {
                Vector2Int cell = availableCells[index];
                Vector3 pos = CellToWorld(cell.x, cell.y, trapHeight);
                GameObject trapGO = Instantiate(trapPrefab, pos, trapPrefab.transform.rotation, spawnedItemsRoot.transform);
                Trap trapComp = trapGO.GetComponent<Trap>();
                if (trapComp != null)
                {
                    trapComp.Configure(PickTrapTypeForLevel(levelNum, i), speedMult);
                }
                spawnedTraps++;
            }
        }
        else
        {
            Debug.LogWarning("[MazeSpawner] trapPrefab is missing! Run 'Maze Game > Setup Sample Scene' to link it.");
        }

        // Spawn 1 Key (always required to unlock LockedDoor)
        if (index < availableCells.Count)
        {
            SpawnKeyItem(availableCells[index]);
            index++;
        }

        // Spawn Speed Boost Power-Up
        if (index < availableCells.Count)
        {
            SpawnPowerUp(availableCells[index], PowerUp.PowerUpType.SpeedBoost);
            index++;
        }

        // Spawn Coin Magnet Power-Up (from Level 2 onward, or every level)
        if (index < availableCells.Count)
        {
            SpawnPowerUp(availableCells[index], PowerUp.PowerUpType.CoinMagnet);
            index++;
        }

        Debug.Log($"[MazeSpawner] Spawned {spawnedCoins} coins, {spawnedTraps} traps, 1 key, and 2 power-ups.");
    }

    /// <summary>Respawns the player safely at the current level's StartCell.</summary>
    public void RespawnPlayerAtStart()
    {
        MovePlayerToCell(StartCell);
    }

    /// <summary>
    /// Creates invisible BoxCollider walls around the maze perimeter AND seals every
    /// outer opening (e.g. entrances/exits on shaped mazes) so the player can never leave the maze.
    /// </summary>
    void CreateMazeBoundaries(MazeGrid grid)
    {
        if (boundariesRoot != null)
            Destroy(boundariesRoot);

        boundariesRoot = new GameObject("MazeBoundaries");
        float cs = mazeGenerator.Parameters.CellSize;
        float wt = mazeGenerator.Parameters.WallThickness;
        float totalW = grid.Width * cs;
        float totalD = grid.Height * cs;
        float wallH = 6f;
        float wallT = Mathf.Max(0.6f, wt);

        // 1. Seal every opening on active cells that borders an inactive/out-of-bounds cell
        foreach (MazeCell cell in grid.ActiveCells())
        {
            foreach (Direction dir in DirectionUtil.All)
            {
                DirectionUtil.Offset(dir, out int dx, out int dy);
                int nx = cell.X + dx;
                int ny = cell.Y + dy;
                WallFlags wall = DirectionUtil.ToWall(dir);

                if (!cell.HasWall(wall) && !grid.IsActive(nx, ny))
                {
                    Vector3 edgePos = new Vector3(
                        (cell.X + 0.5f + dx * 0.5f) * cs,
                        wallH * 0.5f,
                        (cell.Y + 0.5f + dy * 0.5f) * cs);

                    Vector3 size = dx != 0
                        ? new Vector3(wallT, wallH, cs + wallT)
                        : new Vector3(cs + wallT, wallH, wallT);

                    CreateBoundaryWall($"OpeningSeal_{cell.X}_{cell.Y}_{dir}", edgePos, size);
                }
            }
        }

        // 2. Outer bounding box safety walls around the full grid
        float outerT = Mathf.Max(1f, wt);
        CreateBoundaryWall("Boundary_South", new Vector3(totalW * 0.5f, wallH * 0.5f, -outerT * 0.5f), new Vector3(totalW + outerT * 2f, wallH, outerT));
        CreateBoundaryWall("Boundary_North", new Vector3(totalW * 0.5f, wallH * 0.5f, totalD + outerT * 0.5f), new Vector3(totalW + outerT * 2f, wallH, outerT));
        CreateBoundaryWall("Boundary_West",  new Vector3(-outerT * 0.5f, wallH * 0.5f, totalD * 0.5f), new Vector3(outerT, wallH, totalD + outerT * 2f));
        CreateBoundaryWall("Boundary_East",  new Vector3(totalW + outerT * 0.5f, wallH * 0.5f, totalD * 0.5f), new Vector3(outerT, wallH, totalD + outerT * 2f));
    }

    void CreateBoundaryWall(string wallName, Vector3 localPos, Vector3 size)
    {
        GameObject go = new GameObject(wallName);
        go.transform.SetParent(boundariesRoot.transform, false);
        go.transform.position = mazeGenerator.transform.TransformPoint(localPos);
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.size = size;
        bc.isTrigger = false;
    }

    /// <summary>Places or resets a LockedDoor covering the FinishZone until the key is collected.</summary>
    void EnsureLockedDoorAtFinish()
    {
        if (finishZone == null) return;

        if (lockedDoor == null)
            lockedDoor = FindObjectOfType<LockedDoor>(true);

        if (lockedDoor == null)
        {
            GameObject doorGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorGO.name = "LockedDoor";
            doorGO.transform.localScale = new Vector3(2.3f, 2.5f, 2.3f);

            Renderer r = doorGO.GetComponent<Renderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(sh);
                m.color = new Color(0.85f, 0.55f, 0.1f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.color);
                r.sharedMaterial = m;
            }

            lockedDoor = doorGO.AddComponent<LockedDoor>();
        }

        Vector3 doorPos = CellToWorld(FinishCell.x, FinishCell.y, 1.25f);
        lockedDoor.ResetAtPosition(doorPos);
    }

    Trap.TrapType PickTrapTypeForLevel(int level, int index)
    {
        if (level <= 2) return Trap.TrapType.Spikes;
        if (level <= 4)
        {
            Trap.TrapType[] pool = { Trap.TrapType.Spikes, Trap.TrapType.RotatingBlade };
            return pool[index % pool.Length];
        }
        if (level <= 6)
        {
            Trap.TrapType[] pool = { Trap.TrapType.Spikes, Trap.TrapType.RotatingBlade, Trap.TrapType.Hammer, Trap.TrapType.FireTrap };
            return pool[index % pool.Length];
        }

        Trap.TrapType[] allTypes = {
            Trap.TrapType.Spikes,
            Trap.TrapType.RotatingBlade,
            Trap.TrapType.Hammer,
            Trap.TrapType.MovingWall,
            Trap.TrapType.FireTrap,
            Trap.TrapType.Hole
        };
        return allTypes[index % allTypes.Length];
    }

    void SpawnKeyItem(Vector2Int cell)
    {
        GameObject keyGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
        keyGO.name = "LevelKey";
        keyGO.transform.SetParent(spawnedItemsRoot.transform, false);
        keyGO.transform.position = CellToWorld(cell.x, cell.y, 0.55f);
        keyGO.transform.localScale = new Vector3(0.45f, 0.45f, 0.9f);

        BoxCollider boxCol = keyGO.GetComponent<BoxCollider>();
        if (boxCol != null)
        {
            boxCol.isTrigger = true;
            boxCol.size = new Vector3(2.5f, 2.5f, 1.5f);
        }

        Rigidbody rb = keyGO.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        Renderer r = keyGO.GetComponent<Renderer>();
        if (r != null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            m.color = new Color(1f, 0.9f, 0.1f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.color);
            r.sharedMaterial = m;
        }

        keyGO.AddComponent<KeyItem>();
    }

    void SpawnPowerUp(Vector2Int cell, PowerUp.PowerUpType type)
    {
        GameObject puGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        puGO.name = type == PowerUp.PowerUpType.SpeedBoost ? "PowerUp_SpeedBoost" : "PowerUp_CoinMagnet";
        puGO.transform.SetParent(spawnedItemsRoot.transform, false);
        puGO.transform.position = CellToWorld(cell.x, cell.y, 0.65f);
        puGO.transform.localScale = Vector3.one * 0.65f;

        Collider col = puGO.GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        Rigidbody rb = puGO.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        Renderer r = puGO.GetComponent<Renderer>();
        if (r != null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            m.color = type == PowerUp.PowerUpType.SpeedBoost
                ? new Color(0.15f, 0.85f, 1f)   // Cyan for Speed Boost
                : new Color(0.95f, 0.25f, 0.9f); // Magenta for Coin Magnet
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.color);
            r.sharedMaterial = m;
        }

        PowerUp pu = puGO.AddComponent<PowerUp>();
        pu.powerUpType = type;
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
