using System.Collections.Generic;
using MazeGenerator;
using UnityEngine;

/// <summary>
/// Wrapper around MazeGeneratorBehaviour.
/// Triggers Generate() on Start, then places the player at the first opening cell.
/// Assign all three references in the Inspector (or let GameBootstrap do it at runtime).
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

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    void Start()
    {
        if (generateOnStart)
            GenerateMazeAndSpawnPlayer();
    }

    // ── Core logic ───────────────────────────────────────────────────────────

    /// <summary>
    /// Generate the maze and move the player to its first opening.
    /// Safe to call from other scripts at runtime.
    /// </summary>
    public void GenerateMazeAndSpawnPlayer()
    {
        if (mazeGenerator == null)
        {
            mazeGenerator = GetComponent<MazeGeneratorBehaviour>();
        }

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

        // --- 2. Fit floor (optional) --------------------------------------
        FitFloorToMaze(grid);

        // --- 3. Spawn player ----------------------------------------------
        StartCell = PickStartCell(grid);
        MovePlayerToCell(StartCell);

        Debug.Log($"[MazeSpawner] Maze {grid.Width}x{grid.Height} generated. " +
                  $"Player spawned at cell ({StartCell.x},{StartCell.y}).");
    }

    /// <summary>
    /// Convert a grid cell (x, y) to world-space position.
    /// </summary>
    public Vector3 CellToWorld(int x, int y, float yOffset = 0f)
    {
        float cs = mazeGenerator.Parameters.CellSize;
        // Cell centre in the generator's local space
        Vector3 local = new Vector3(x * cs + cs * 0.5f, yOffset, y * cs + cs * 0.5f);
        return mazeGenerator.transform.TransformPoint(local);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Pick the first maze opening (exit/entrance cell on the border) as spawn.
    /// Falls back to (0,0) if no openings are found.
    /// </summary>
    Vector2Int PickStartCell(MazeGrid grid)
    {
        List<Vector2Int> openings = MazeOpeningFinder.FindOpenings(grid);
        if (openings != null && openings.Count > 0)
            return openings[0];

        Vector2Int? first = grid.FindFirstActiveCell();
        return first ?? Vector2Int.zero;
    }

    void MovePlayerToCell(Vector2Int cell)
    {
        if (player == null)
        {
            Debug.LogWarning("[MazeSpawner] Player reference is null – cannot place player.", this);
            return;
        }

        // Zero out physics state before teleporting
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity        = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        player.position = CellToWorld(cell.x, cell.y, playerSpawnHeight);
    }

    void FitFloorToMaze(MazeGrid grid)
    {
        if (floor == null) return;

        float cs = mazeGenerator.Parameters.CellSize;
        float wt = mazeGenerator.Parameters.WallThickness;

        float worldW = grid.Width  * cs + wt;
        float worldD = grid.Height * cs + wt;

        // Centre of the maze in generator-local space, slightly below floor level
        Vector3 localCentre = new Vector3(grid.Width * cs * 0.5f, -0.5f, grid.Height * cs * 0.5f);
        floor.position   = mazeGenerator.transform.TransformPoint(localCentre);
        floor.localScale = new Vector3(worldW, 1f, worldD);
    }
}
