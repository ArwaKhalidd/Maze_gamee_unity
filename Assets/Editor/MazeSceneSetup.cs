#if UNITY_EDITOR
using MazeGenerator;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click scene bootstrap: "Maze Game > Setup Sample Scene".
/// Adds MazeGenerator, Player, Floor, and wires MazeSpawner + CameraFollow.
/// Safe to run multiple times – existing tagged objects are reused.
/// </summary>
public static class MazeSceneSetup
{
    [MenuItem("Maze Game/Setup Sample Scene")]
    public static void SetupScene()
    {
        // ── 1. MazeGenerator prefab ─────────────────────────────────────────
        string prefabPath = "Assets/MazeGenerator/MazeGenerator.prefab";
        GameObject mazePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (mazePrefab == null)
        {
            Debug.LogError("[MazeSceneSetup] Could not find MazeGenerator.prefab at: " + prefabPath);
            return;
        }

        // Find or create the MazeGenerator instance
        MazeGeneratorBehaviour existingGen = Object.FindObjectOfType<MazeGeneratorBehaviour>();
        GameObject mazeGO;
        if (existingGen != null)
        {
            mazeGO = existingGen.gameObject;
            Debug.Log("[MazeSceneSetup] Reusing existing MazeGeneratorBehaviour.");
        }
        else
        {
            mazeGO = (GameObject)PrefabUtility.InstantiatePrefab(mazePrefab);
            mazeGO.name = "MazeGenerator";
            mazeGO.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(mazeGO, "Create MazeGenerator");
        }
        MazeGeneratorBehaviour gen = mazeGO.GetComponent<MazeGeneratorBehaviour>();

        // ── 2. Floor plane ──────────────────────────────────────────────────
        GameObject floorGO = GameObject.Find("MazeFloor");
        if (floorGO == null)
        {
            floorGO = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floorGO.name = "MazeFloor";
            floorGO.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(floorGO, "Create MazeFloor");

            // Give it a simple grey material so it's visible
            Renderer r = floorGO.GetComponent<Renderer>();
            if (r != null)
            {
                Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.3f, 0.3f, 0.3f);
                r.sharedMaterial = mat;
                // Save material to avoid leak warning
                AssetDatabase.CreateAsset(mat, "Assets/MazeFloorMat.mat");
            }
        }

        // ── 3. Player sphere ────────────────────────────────────────────────
        GameObject playerGO = GameObject.Find("Player");
        if (playerGO == null)
        {
            playerGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            playerGO.name = "Player";
            playerGO.tag = "Player";
            playerGO.transform.localScale = Vector3.one * 0.5f;
            playerGO.transform.position = new Vector3(0f, 1f, 0f);
            Undo.RegisterCreatedObjectUndo(playerGO, "Create Player");

            // Rigidbody
            Rigidbody rb = playerGO.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.drag = 0.5f;
            rb.angularDrag = 0.5f;
            rb.constraints = RigidbodyConstraints.None;

            // PlayerMovement
            playerGO.AddComponent<PlayerMovement>();

            // Player material
            Renderer pr = playerGO.GetComponent<Renderer>();
            if (pr != null)
            {
                Material pmat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                pmat.color = new Color(0.1f, 0.6f, 1f);
                pr.sharedMaterial = pmat;
                AssetDatabase.CreateAsset(pmat, "Assets/PlayerMat.mat");
            }
        }
        else
        {
            // Ensure required components exist even on a pre-existing player
            if (playerGO.GetComponent<Rigidbody>() == null)
                playerGO.AddComponent<Rigidbody>();
            if (playerGO.GetComponent<PlayerMovement>() == null)
                playerGO.AddComponent<PlayerMovement>();
        }

        // ── 4. MazeSpawner ──────────────────────────────────────────────────
        MazeSpawner spawner = mazeGO.GetComponent<MazeSpawner>();
        if (spawner == null)
            spawner = mazeGO.AddComponent<MazeSpawner>();

        spawner.mazeGenerator     = gen;
        spawner.player            = playerGO.transform;
        spawner.floor             = floorGO.transform;
        spawner.generateOnStart   = true;
        spawner.randomSeedOnPlay  = false;
        spawner.playerSpawnHeight = 0.6f;

        // ── 5. Camera ───────────────────────────────────────────────────────
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            cam = camGO.AddComponent<Camera>();
            Undo.RegisterCreatedObjectUndo(camGO, "Create Main Camera");
        }

        CameraFollow follow = cam.GetComponent<CameraFollow>();
        if (follow == null)
            follow = cam.gameObject.AddComponent<CameraFollow>();

        follow.target      = playerGO.transform;
        follow.offset      = new Vector3(0f, 10f, -6f);
        follow.smoothSpeed = 8f;
        follow.lookAtTarget = true;

        // ── 6. GameManager ──────────────────────────────────────────────────
        GameManager gm = Object.FindObjectOfType<GameManager>();
        if (gm == null)
        {
            GameObject gmGO = new GameObject("GameManager");
            gm = gmGO.AddComponent<GameManager>();
            Undo.RegisterCreatedObjectUndo(gmGO, "Create GameManager");
        }

        // ── 7. Score UI Canvas ──────────────────────────────────────────────
        ScoreUI scoreUI = Object.FindObjectOfType<ScoreUI>();
        if (scoreUI == null)
        {
            Canvas canvas = Object.FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGO = new GameObject("HUDCanvas");
                canvas = canvasGO.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasGO.AddComponent<CanvasScaler>();
                canvasGO.AddComponent<GraphicRaycaster>();
                Undo.RegisterCreatedObjectUndo(canvasGO, "Create HUDCanvas");
            }

            GameObject scoreGO = new GameObject("ScoreText");
            scoreGO.transform.SetParent(canvas.transform, false);

            RectTransform rect = scoreGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(20f, -20f);
            rect.sizeDelta = new Vector2(250f, 50f);

            TextMeshProUGUI tmp = scoreGO.AddComponent<TextMeshProUGUI>();
            tmp.text = "Score: 0";
            tmp.fontSize = 32f;
            tmp.color = Color.white;

            scoreUI = scoreGO.AddComponent<ScoreUI>();
            scoreUI.scoreText = tmp;
            Undo.RegisterCreatedObjectUndo(scoreGO, "Create ScoreText");
        }

        // ── 8. Coin Prefab ──────────────────────────────────────────────────
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        string coinPrefabPath = "Assets/Prefabs/Coin.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(coinPrefabPath) == null)
        {
            GameObject coinTemp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coinTemp.name = "Coin";
            coinTemp.transform.localScale = new Vector3(0.5f, 0.08f, 0.5f);
            coinTemp.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            Collider col = coinTemp.GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            Renderer coinRenderer = coinTemp.GetComponent<Renderer>();
            if (coinRenderer != null)
            {
                Material cmat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                cmat.color = new Color(1f, 0.84f, 0f);
                AssetDatabase.CreateAsset(cmat, "Assets/CoinMat.mat");
                coinRenderer.sharedMaterial = cmat;
            }

            coinTemp.AddComponent<Coin>();
            PrefabUtility.SaveAsPrefabAsset(coinTemp, coinPrefabPath);
            Object.DestroyImmediate(coinTemp);
        }

        // ── 9. Trap Prefab ──────────────────────────────────────────────────
        string trapPrefabPath = "Assets/Prefabs/Trap.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(trapPrefabPath) == null)
        {
            GameObject trapTemp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trapTemp.name = "Trap";
            trapTemp.transform.localScale = new Vector3(0.8f, 0.3f, 0.8f);

            Collider trapCol = trapTemp.GetComponent<Collider>();
            if (trapCol != null)
            {
                trapCol.isTrigger = true;
            }

            Renderer trapRenderer = trapTemp.GetComponent<Renderer>();
            if (trapRenderer != null)
            {
                Material tmat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                tmat.color = new Color(0.85f, 0.15f, 0.15f);
                AssetDatabase.CreateAsset(tmat, "Assets/TrapMat.mat");
                trapRenderer.sharedMaterial = tmat;
            }

            trapTemp.AddComponent<Trap>();
            PrefabUtility.SaveAsPrefabAsset(trapTemp, trapPrefabPath);
            Object.DestroyImmediate(trapTemp);
        }

        // ── 10. Mark scene dirty ────────────────────────────────────────────
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        Debug.Log("[MazeSceneSetup] Scene setup complete! Press Play to generate the maze.");
        EditorUtility.DisplayDialog(
            "Maze Game – Scene Ready",
            "Setup complete!\n\n" +
            "• MazeGenerator  → generates maze on Play\n" +
            "• Player         → sphere with WASD movement\n" +
            "• MazeFloor      → fitted to maze at runtime\n" +
            "• CameraFollow   → smooth camera on player\n\n" +
            "Press Save (Ctrl+S) then Play.",
            "OK");
    }
}
#endif
