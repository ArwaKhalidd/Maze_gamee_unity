#if UNITY_EDITOR
using MazeGenerator;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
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
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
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
            playerGO.tag = "Player";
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

        // ── 6b. AudioManager ────────────────────────────────────────────────
        if (Object.FindObjectOfType<AudioManager>() == null)
        {
            GameObject audioGO = new GameObject("AudioManager");
            audioGO.AddComponent<AudioManager>();
            Undo.RegisterCreatedObjectUndo(audioGO, "Create AudioManager");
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

        // ── 7b. Timer UI ────────────────────────────────────────────────────
        Timer timer = Object.FindObjectOfType<Timer>();
        if (timer == null)
        {
            Canvas canvas = Object.FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                GameObject timerGO = new GameObject("TimerText");
                timerGO.transform.SetParent(canvas.transform, false);

                RectTransform timerRect = timerGO.AddComponent<RectTransform>();
                timerRect.anchorMin = new Vector2(1f, 1f);
                timerRect.anchorMax = new Vector2(1f, 1f);
                timerRect.pivot = new Vector2(1f, 1f);
                timerRect.anchoredPosition = new Vector2(-20f, -20f);
                timerRect.sizeDelta = new Vector2(250f, 50f);

                TextMeshProUGUI timerTMP = timerGO.AddComponent<TextMeshProUGUI>();
                timerTMP.text = "Time: 00:00";
                timerTMP.fontSize = 32f;
                timerTMP.alignment = TextAlignmentOptions.Right;
                timerTMP.color = Color.white;

                timer = timerGO.AddComponent<Timer>();
                timer.timerText = timerTMP;
                Undo.RegisterCreatedObjectUndo(timerGO, "Create TimerText");
            }
        }

        // ── 7c. UIManager on HUDCanvas ──────────────────────────────────────
        Canvas hudRoot = Object.FindObjectOfType<Canvas>();
        if (hudRoot != null)
        {
            UIManager uiManager = hudRoot.GetComponent<UIManager>();
            if (uiManager == null)
            {
                uiManager = hudRoot.gameObject.AddComponent<UIManager>();
            }

            if (scoreUI != null)
            {
                uiManager.scoreText = scoreUI.scoreText;
            }
            if (timer != null)
            {
                uiManager.timer = timer;
                uiManager.timerText = timer.timerText;
            }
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

        // ── 10. EventSystem (needed for UI buttons) ─────────────────────────
        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(esGO, "Create EventSystem");
        }

        // ── 11. Victory & Pause UI Panels ───────────────────────────────────
        Canvas hudCanvas = Object.FindObjectOfType<Canvas>();
        GameObject victoryPanel = null;
        if (hudCanvas != null)
        {
            Transform existingVictory = hudCanvas.transform.Find("VictoryPanel");
            if (existingVictory != null)
            {
                victoryPanel = existingVictory.gameObject;
            }
            else
            {
                victoryPanel = CreateVictoryPanel(hudCanvas.transform, gm);
            }

            if (hudCanvas.GetComponent<PauseMenu>() == null)
            {
                PauseMenu pauseMenu = hudCanvas.gameObject.AddComponent<PauseMenu>();
                Transform existingPause = hudCanvas.transform.Find("PausePanel");
                GameObject pausePanel = existingPause != null
                    ? existingPause.gameObject
                    : CreatePausePanel(hudCanvas.transform, pauseMenu);
                pauseMenu.pausePanel = pausePanel;
            }
        }

        // ── 12. FinishZone Prefab & Scene Instance ──────────────────────────
        string finishPrefabPath = "Assets/Prefabs/FinishZone.prefab";
        GameObject finishPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(finishPrefabPath);
        if (finishPrefab == null)
        {
            GameObject finishTemp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            finishTemp.name = "FinishZone";
            finishTemp.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);

            Collider finishCol = finishTemp.GetComponent<Collider>();
            if (finishCol != null)
            {
                finishCol.isTrigger = true;
            }

            Renderer finishRenderer = finishTemp.GetComponent<Renderer>();
            if (finishRenderer != null)
            {
                Material fmat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                fmat.color = new Color(0.1f, 0.85f, 0.25f);
                AssetDatabase.CreateAsset(fmat, "Assets/FinishZoneMat.mat");
                finishRenderer.sharedMaterial = fmat;
            }

            finishTemp.AddComponent<FinishZone>();
            finishPrefab = PrefabUtility.SaveAsPrefabAsset(finishTemp, finishPrefabPath);
            Object.DestroyImmediate(finishTemp);
        }

        FinishZone sceneFinish = Object.FindObjectOfType<FinishZone>();
        if (sceneFinish == null && finishPrefab != null)
        {
            GameObject finishGO = (GameObject)PrefabUtility.InstantiatePrefab(finishPrefab);
            finishGO.name = "FinishZone";
            finishGO.transform.position = new Vector3(0f, 0.75f, 4f);
            Undo.RegisterCreatedObjectUndo(finishGO, "Create FinishZone");
            sceneFinish = finishGO.GetComponent<FinishZone>();
        }

        if (sceneFinish != null && victoryPanel != null)
        {
            sceneFinish.victoryPanel = victoryPanel;
        }

        if (spawner != null)
        {
            spawner.coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Coin.prefab");
            spawner.trapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Trap.prefab");
            spawner.finishZone = sceneFinish != null ? sceneFinish.transform : null;
        }

        // ── 13. Mark scene dirty ────────────────────────────────────────────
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

    static GameObject CreateVictoryPanel(Transform canvasTransform, GameManager gm)
    {
        GameObject panelGO = new GameObject("VictoryPanel");
        panelGO.transform.SetParent(canvasTransform, false);

        RectTransform panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelBg = panelGO.AddComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.7f);

        GameObject titleGO = new GameObject("VictoryTitle");
        titleGO.transform.SetParent(panelGO.transform, false);
        RectTransform titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0f, 80f);
        titleRect.sizeDelta = new Vector2(400f, 80f);

        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text = "Victory!";
        titleTMP.fontSize = 48f;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color = Color.white;

        Button restartBtn = CreateUIButton("RestartButton", "Restart", panelGO.transform, new Vector2(0f, -10f));
        Button menuBtn = CreateUIButton("MainMenuButton", "Main Menu", panelGO.transform, new Vector2(0f, -80f));

        if (gm != null)
        {
            UnityEventTools.AddPersistentListener(restartBtn.onClick, gm.RestartGame);
            UnityEventTools.AddPersistentListener(menuBtn.onClick, gm.LoadMainMenu);
        }

        panelGO.SetActive(false);
        Undo.RegisterCreatedObjectUndo(panelGO, "Create VictoryPanel");
        return panelGO;
    }

    static GameObject CreatePausePanel(Transform canvasTransform, PauseMenu pauseMenu)
    {
        GameObject panelGO = new GameObject("PausePanel");
        panelGO.transform.SetParent(canvasTransform, false);

        RectTransform panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelBg = panelGO.AddComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.7f);

        GameObject titleGO = new GameObject("PauseTitle");
        titleGO.transform.SetParent(panelGO.transform, false);
        RectTransform titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0f, 110f);
        titleRect.sizeDelta = new Vector2(400f, 80f);

        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text = "Paused";
        titleTMP.fontSize = 48f;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color = Color.white;

        Button resumeBtn = CreateUIButton("ResumeButton", "Resume", panelGO.transform, new Vector2(0f, 20f));
        Button restartBtn = CreateUIButton("RestartButton", "Restart", panelGO.transform, new Vector2(0f, -50f));
        Button menuBtn = CreateUIButton("MainMenuButton", "Main Menu", panelGO.transform, new Vector2(0f, -120f));

        if (pauseMenu != null)
        {
            UnityEventTools.AddPersistentListener(resumeBtn.onClick, pauseMenu.Resume);
            UnityEventTools.AddPersistentListener(restartBtn.onClick, pauseMenu.Restart);
            UnityEventTools.AddPersistentListener(menuBtn.onClick, pauseMenu.MainMenu);
        }

        panelGO.SetActive(false);
        Undo.RegisterCreatedObjectUndo(panelGO, "Create PausePanel");
        return panelGO;
    }

    static Button CreateUIButton(string name, string label, Transform parent, Vector2 anchoredPos)
    {
        GameObject btnGO = new GameObject(name);
        btnGO.transform.SetParent(parent, false);

        RectTransform btnRect = btnGO.AddComponent<RectTransform>();
        btnRect.anchoredPosition = anchoredPos;
        btnRect.sizeDelta = new Vector2(220f, 50f);

        Image btnImage = btnGO.AddComponent<Image>();
        btnImage.color = new Color(0.2f, 0.55f, 0.9f, 1f);

        Button btn = btnGO.AddComponent<Button>();

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(btnGO.transform, false);
        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 24f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        return btn;
    }

    [MenuItem("Maze Game/Create Main Menu Scene")]
    public static void CreateMainMenuScene()
    {
        Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        GameObject esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<StandaloneInputModule>();

        GameObject canvasGO = new GameObject("MainMenuCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        MainMenu menu = canvasGO.AddComponent<MainMenu>();
        menu.gameSceneName = "SampleScene";

        GameObject titleGO = new GameObject("TitleText");
        titleGO.transform.SetParent(canvasGO.transform, false);
        RectTransform titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0f, 100f);
        titleRect.sizeDelta = new Vector2(400f, 80f);

        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text = "3D Maze";
        titleTMP.fontSize = 56f;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color = Color.white;

        Button playBtn = CreateUIButton("PlayButton", "Play", canvasGO.transform, new Vector2(0f, 0f));
        Button exitBtn = CreateUIButton("ExitButton", "Exit", canvasGO.transform, new Vector2(0f, -70f));

        UnityEventTools.AddPersistentListener(playBtn.onClick, menu.PlayGame);
        UnityEventTools.AddPersistentListener(exitBtn.onClick, menu.ExitGame);

        string menuScenePath = "Assets/Scenes/MainMenu.unity";
        EditorSceneManager.SaveScene(menuScene, menuScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(menuScenePath, true),
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
        };

        AssetDatabase.SaveAssets();
        Debug.Log("[MazeSceneSetup] Created MainMenu scene and updated Build Settings.");
        EditorUtility.DisplayDialog(
            "Main Menu Ready",
            "Created Assets/Scenes/MainMenu.unity with Play and Exit buttons,\n" +
            "and added MainMenu + SampleScene to Build Settings.",
            "OK");
    }
}
#endif
