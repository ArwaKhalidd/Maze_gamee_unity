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
    public float coinHeight = 0.5f;
    public float trapHeight = 0.2f;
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

    void Start()
    {
        if (generateOnStart)
            GenerateMazeAndSpawnPlayer();
    }

    // ── Core logic ───────────────────────────────────────────────────────────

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

        // --- 2. Add BoxColliders to generated wall pieces -----------------
        EnsureWallColliders();

        // --- 3. Fit floor (optional) --------------------------------------
        FitFloorToMaze(grid);

        // --- 4. Spawn player & finish -------------------------------------
        StartCell = PickStartCell(grid);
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

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity        = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        player.position = CellToWorld(cell.x, cell.y, playerSpawnHeight);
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
        if (coinPrefab != null)
        {
            for (int i = 0; i < coinCount && index < availableCells.Count; i++, index++)
            {
                Vector2Int cell = availableCells[index];
                Vector3 pos = CellToWorld(cell.x, cell.y, coinHeight);
                Instantiate(coinPrefab, pos, coinPrefab.transform.rotation, spawnedItemsRoot.transform);
            }
        }

        // Spawn traps
        if (trapPrefab != null)
        {
            for (int i = 0; i < trapCount && index < availableCells.Count; i++, index++)
            {
                Vector2Int cell = availableCells[index];
                Vector3 pos = CellToWorld(cell.x, cell.y, trapHeight);
                Instantiate(trapPrefab, pos, trapPrefab.transform.rotation, spawnedItemsRoot.transform);
            }
        }
    }

    void FitFloorToMaze(MazeGrid grid)
    {
        if (floor == null) return;

        float cs = mazeGenerator.Parameters.CellSize;
        float wt = mazeGenerator.Parameters.WallThickness;

        float worldW = grid.Width  * cs + wt;
        float worldD = grid.Height * cs + wt;

        // Unity's default Plane mesh is 10 m × 10 m at localScale (1,1,1),
        // so we divide by 10 to convert world metres to scale units.
        Vector3 localCentre = new Vector3(grid.Width * cs * 0.5f, 0f, grid.Height * cs * 0.5f);
        floor.position   = mazeGenerator.transform.TransformPoint(localCentre);
        floor.localScale = new Vector3(worldW / 10f, 1f, worldD / 10f);
    }
}
