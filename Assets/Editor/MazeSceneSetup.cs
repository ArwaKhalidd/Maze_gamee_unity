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
/// Safe to run multiple times – existing tagged objects are reused and re-wired.
/// </summary>
public static class MazeSceneSetup
{
    // ── Prefab paths ────────────────────────────────────────────────────────
    const string CoinPrefabPath    = "Assets/Prefabs/Coin.prefab";
    const string TrapPrefabPath    = "Assets/Prefabs/Trap.prefab";
    const string FinishPrefabPath  = "Assets/Prefabs/FinishZone.prefab";
    const string SampleScenePath   = "Assets/Scenes/SampleScene.unity";
    const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

    // ═══════════════════════════════════════════════════════════════════════
    //  MENU: Setup Sample Scene
    // ═══════════════════════════════════════════════════════════════════════
    [MenuItem("Maze Game/Setup Sample Scene")]
    public static void SetupScene()
    {
        if (SceneManager.GetActiveScene().path != SampleScenePath && System.IO.File.Exists(SampleScenePath))
        {
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
        }

        // ── 1. MazeGenerator ────────────────────────────────────────────────
        string mazePrefabPath = "Assets/MazeGenerator/MazeGenerator.prefab";
        GameObject mazePrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(mazePrefabPath);
        if (mazePrefabAsset == null)
        {
            Debug.LogError("[MazeSceneSetup] Cannot find MazeGenerator.prefab at: " + mazePrefabPath);
            return;
        }

        MazeGeneratorBehaviour existingGen = Object.FindObjectOfType<MazeGeneratorBehaviour>();
        GameObject mazeGO;
        if (existingGen != null)
        {
            mazeGO = existingGen.gameObject;
        }
        else
        {
            mazeGO = (GameObject)PrefabUtility.InstantiatePrefab(mazePrefabAsset);
            mazeGO.name = "MazeGenerator";
            mazeGO.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(mazeGO, "Create MazeGenerator");
        }
        MazeGeneratorBehaviour gen = mazeGO.GetComponent<MazeGeneratorBehaviour>();

        // ── 2. Floor (large flat plane, correctly scaled) ────────────────────
        // Unity's default Plane mesh is 10×10 world units at scale (1,1,1).
        // The maze default is 10×10 cells × 2 m/cell = 20 m wide.
        // We set localScale = (2, 1, 2) so the plane is 20×20 m.
        // MazeSpawner.FitFloorToMaze will re-scale it at runtime.
        GameObject floorGO = GameObject.Find("MazeFloor");
        if (floorGO == null)
        {
            floorGO = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floorGO.name = "MazeFloor";
            floorGO.transform.position = new Vector3(0f, 0f, 0f);
            floorGO.transform.localScale = new Vector3(2f, 1f, 2f);  // 20×20 m
            Undo.RegisterCreatedObjectUndo(floorGO, "Create MazeFloor");

            if (!System.IO.File.Exists("Assets/MazeFloorMat.mat"))
            {
                Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.3f, 0.3f, 0.3f);
                AssetDatabase.CreateAsset(mat, "Assets/MazeFloorMat.mat");
                floorGO.GetComponent<Renderer>().sharedMaterial = mat;
            }
            else
            {
                floorGO.GetComponent<Renderer>().sharedMaterial =
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/MazeFloorMat.mat");
            }
        }

        // ── 3. Player sphere ─────────────────────────────────────────────────
        GameObject playerGO = GameObject.Find("Player");
        if (playerGO == null)
        {
            playerGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            playerGO.name = "Player";
            playerGO.transform.localScale = Vector3.one * 0.5f;
            playerGO.transform.position = new Vector3(0f, 1f, 0f);
            Undo.RegisterCreatedObjectUndo(playerGO, "Create Player");

            if (!System.IO.File.Exists("Assets/PlayerMat.mat"))
            {
                Material pmat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                pmat.color = new Color(0.1f, 0.6f, 1f);
                AssetDatabase.CreateAsset(pmat, "Assets/PlayerMat.mat");
                playerGO.GetComponent<Renderer>().sharedMaterial = pmat;
            }
            else
            {
                playerGO.GetComponent<Renderer>().sharedMaterial =
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/PlayerMat.mat");
            }
        }

        // Always ensure tag and components are correct
        playerGO.tag = "Player";

        Rigidbody rb = playerGO.GetComponent<Rigidbody>();
        if (rb == null) rb = playerGO.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.drag = 0.5f;
        rb.angularDrag = 0.5f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        // Lock Y rotation and Y position tilt to keep ball on the floor
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        if (playerGO.GetComponent<PlayerMovement>() == null)
            playerGO.AddComponent<PlayerMovement>();

        // SphereCollider must NOT be trigger
        SphereCollider sc = playerGO.GetComponent<SphereCollider>();
        if (sc != null) sc.isTrigger = false;

        // ── 4. Camera ────────────────────────────────────────────────────────
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            cam = camGO.AddComponent<Camera>();
            Undo.RegisterCreatedObjectUndo(camGO, "Create Main Camera");
        }

        CameraFollow follow = cam.GetComponent<CameraFollow>();
        if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.target       = playerGO.transform;
        follow.offset       = new Vector3(0f, 10f, -6f);
        follow.smoothSpeed  = 8f;
        follow.lookAtTarget = true;
        follow.playIntro    = true;
        follow.overviewDuration = 2.5f;
        follow.transitionSpeed  = 1.5f;

        // ── 5. GameManager & LevelManager ───────────────────────────────────
        GameManager gm = Object.FindObjectOfType<GameManager>();
        if (gm == null)
        {
            GameObject gmGO = new GameObject("GameManager");
            gm = gmGO.AddComponent<GameManager>();
            Undo.RegisterCreatedObjectUndo(gmGO, "Create GameManager");
        }
        gm.mainMenuSceneName = "MainMenu";

        LevelManager lm = Object.FindObjectOfType<LevelManager>();
        if (lm == null)
        {
            GameObject lmGO = new GameObject("LevelManager");
            lm = lmGO.AddComponent<LevelManager>();
            Undo.RegisterCreatedObjectUndo(lmGO, "Create LevelManager");
        }

        // ── 6. AudioManager ──────────────────────────────────────────────────
        if (Object.FindObjectOfType<AudioManager>() == null)
        {
            GameObject audioGO = new GameObject("AudioManager");
            audioGO.AddComponent<AudioManager>();
            Undo.RegisterCreatedObjectUndo(audioGO, "Create AudioManager");
        }

        // ── 7. EventSystem ───────────────────────────────────────────────────
        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(esGO, "Create EventSystem");
        }

        // ── 8. HUD Canvas ────────────────────────────────────────────────────
        GameObject hudCanvasGO = GameObject.Find("HUDCanvas");
        Canvas hudCanvas;
        if (hudCanvasGO == null)
        {
            hudCanvasGO = new GameObject("HUDCanvas");
            hudCanvas = hudCanvasGO.AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 0;
            hudCanvasGO.AddComponent<CanvasScaler>();
            hudCanvasGO.AddComponent<GraphicRaycaster>();
            Undo.RegisterCreatedObjectUndo(hudCanvasGO, "Create HUDCanvas");
        }
        else
        {
            hudCanvas = hudCanvasGO.GetComponent<Canvas>();
        }

        // ── 8a. Level Text ───────────────────────────────────────────────────
        TMP_Text levelTMP = null;
        Transform existingLevelGO = hudCanvas.transform.Find("LevelText");
        if (existingLevelGO == null)
        {
            GameObject levelGO = new GameObject("LevelText");
            levelGO.transform.SetParent(hudCanvas.transform, false);
            RectTransform levelRect = levelGO.AddComponent<RectTransform>();
            levelRect.anchorMin       = new Vector2(0.5f, 1f);
            levelRect.anchorMax       = new Vector2(0.5f, 1f);
            levelRect.pivot           = new Vector2(0.5f, 1f);
            levelRect.anchoredPosition = new Vector2(0f, -20f);
            levelRect.sizeDelta       = new Vector2(300f, 55f);
            levelTMP = levelGO.AddComponent<TextMeshProUGUI>();
            levelTMP.text      = "Level: 1 / 10";
            levelTMP.fontSize  = 34f;
            levelTMP.fontStyle = FontStyles.Bold;
            levelTMP.alignment = TextAlignmentOptions.Center;
            levelTMP.color     = new Color(1f, 0.9f, 0.2f);
            Undo.RegisterCreatedObjectUndo(levelGO, "Create LevelText");
        }
        else
        {
            levelTMP = existingLevelGO.GetComponent<TMP_Text>();
        }

        // ── 8b. Score text ───────────────────────────────────────────────────
        TMP_Text scoreTMP = null;
        ScoreUI scoreUI = Object.FindObjectOfType<ScoreUI>();
        if (scoreUI == null)
        {
            GameObject scoreGO = new GameObject("ScoreText");
            scoreGO.transform.SetParent(hudCanvas.transform, false);
            RectTransform scoreRect = scoreGO.AddComponent<RectTransform>();
            scoreRect.anchorMin       = new Vector2(0f, 1f);
            scoreRect.anchorMax       = new Vector2(0f, 1f);
            scoreRect.pivot           = new Vector2(0f, 1f);
            scoreRect.anchoredPosition = new Vector2(20f, -20f);
            scoreRect.sizeDelta       = new Vector2(260f, 55f);
            scoreTMP = scoreGO.AddComponent<TextMeshProUGUI>();
            scoreTMP.text      = "Coins: 0";
            scoreTMP.fontSize  = 32f;
            scoreTMP.color     = Color.white;
            scoreUI = scoreGO.AddComponent<ScoreUI>();
            scoreUI.scoreText  = scoreTMP;
            Undo.RegisterCreatedObjectUndo(scoreGO, "Create ScoreText");
        }
        else
        {
            scoreTMP = scoreUI.scoreText as TextMeshProUGUI;
        }

        // ── 8c. Timer text ───────────────────────────────────────────────────
        TMP_Text timerTMP = null;
        Timer timer = Object.FindObjectOfType<Timer>();
        if (timer == null)
        {
            GameObject timerGO = new GameObject("TimerText");
            timerGO.transform.SetParent(hudCanvas.transform, false);
            RectTransform timerRect = timerGO.AddComponent<RectTransform>();
            timerRect.anchorMin       = new Vector2(1f, 1f);
            timerRect.anchorMax       = new Vector2(1f, 1f);
            timerRect.pivot           = new Vector2(1f, 1f);
            timerRect.anchoredPosition = new Vector2(-20f, -20f);
            timerRect.sizeDelta       = new Vector2(260f, 55f);
            timerTMP = timerGO.AddComponent<TextMeshProUGUI>();
            timerTMP.text      = "Time: 00:00";
            timerTMP.fontSize  = 32f;
            timerTMP.alignment = TextAlignmentOptions.Right;
            timerTMP.color     = Color.white;
            timer = timerGO.AddComponent<Timer>();
            timer.timerText    = timerTMP;
            Undo.RegisterCreatedObjectUndo(timerGO, "Create TimerText");
        }
        else
        {
            timerTMP = timer.timerText;
        }

        // ── 8d. UIManager ────────────────────────────────────────────────────
        UIManager uiMgr = hudCanvasGO.GetComponent<UIManager>();
        if (uiMgr == null) uiMgr = hudCanvasGO.AddComponent<UIManager>();
        uiMgr.levelText = levelTMP;
        uiMgr.scoreText = scoreTMP;
        uiMgr.timer     = timer;
        uiMgr.timerText = timerTMP;

        // ── 8e. LevelUI (Level Complete banner & Game Complete screen) ────────
        LevelUI levelUI = hudCanvasGO.GetComponent<LevelUI>();
        if (levelUI == null) levelUI = hudCanvasGO.AddComponent<LevelUI>();

        Transform existingLCP = hudCanvas.transform.Find("LevelCompletePanel");
        if (existingLCP != null) Object.DestroyImmediate(existingLCP.gameObject);
        GameObject lcpGO = CreateLevelCompletePanel(hudCanvas.transform);
        levelUI.levelCompletePanel = lcpGO;
        foreach (var t in lcpGO.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.gameObject.name == "Title" || t.gameObject.name == "Text") levelUI.levelCompleteText = t;
            if (t.gameObject.name == "ResultsText") levelUI.levelResultsText = t;
        }

        Transform existingGCP = hudCanvas.transform.Find("GameCompletePanel");
        GameObject gcpGO = existingGCP != null ? existingGCP.gameObject : CreateGameCompletePanel(hudCanvas.transform, gm);
        levelUI.gameCompletePanel = gcpGO;
        TMP_Text[] gcpTexts = gcpGO.GetComponentsInChildren<TMP_Text>(true);
        foreach (var t in gcpTexts)
        {
            if (t.gameObject.name == "FinalCoins") levelUI.finalCoinsText = t;
            if (t.gameObject.name == "FinalTime") levelUI.finalTimeText = t;
        }
        Button[] gcpBtns = gcpGO.GetComponentsInChildren<Button>(true);
        foreach (var b in gcpBtns)
        {
            if (b.gameObject.name == "ReplayButton") levelUI.replayButton = b;
            if (b.gameObject.name == "MainMenuButton") levelUI.mainMenuButton = b;
        }

        // ── 9. Victory Panel ─────────────────────────────────────────────────
        GameObject victoryPanel;
        Transform existingVP = hudCanvas.transform.Find("VictoryPanel");
        if (existingVP != null)
            victoryPanel = existingVP.gameObject;
        else
            victoryPanel = CreateVictoryPanel(hudCanvas.transform, gm);

        // ── 10. Pause Menu ───────────────────────────────────────────────────
        PauseMenu pauseMenu = hudCanvasGO.GetComponent<PauseMenu>();
        if (pauseMenu == null) pauseMenu = hudCanvasGO.AddComponent<PauseMenu>();

        Transform existingPP = hudCanvas.transform.Find("PausePanel");
        GameObject pausePanel;
        if (existingPP != null)
            pausePanel = existingPP.gameObject;
        else
            pausePanel = CreatePausePanel(hudCanvas.transform, pauseMenu);
        pauseMenu.pausePanel = pausePanel;

        // ── 10b. Lose Panel ──────────────────────────────────────────────────
        Transform existingLP = hudCanvas.transform.Find("LosePanel");
        if (existingLP == null)
            CreateLosePanel(hudCanvas.transform, gm);

        // ── 11. Prefabs (always overwrite so settings are fresh) ─────────────
        EnsurePrefabsFolder();

        GameObject coinPrefabGO   = CreateCoinPrefab();
        GameObject trapPrefabGO   = CreateTrapPrefab();
        GameObject finishPrefabGO = CreateFinishPrefab();

        // ── 12. FinishZone scene instance ────────────────────────────────────
        FinishZone sceneFinish = Object.FindObjectOfType<FinishZone>();
        if (sceneFinish == null)
        {
            GameObject fgo = (GameObject)PrefabUtility.InstantiatePrefab(finishPrefabGO);
            fgo.name = "FinishZone";
            fgo.transform.position = new Vector3(0f, 0.75f, 4f);
            Undo.RegisterCreatedObjectUndo(fgo, "Create FinishZone");
            sceneFinish = fgo.GetComponent<FinishZone>();
        }

        // Always re-wire victoryPanel – this is the most common missing link
        if (sceneFinish != null && victoryPanel != null)
        {
            sceneFinish.victoryPanel = victoryPanel;
            EditorUtility.SetDirty(sceneFinish);
            PrefabUtility.RecordPrefabInstancePropertyModifications(sceneFinish);
        }

        // ── 13. MazeSpawner (on MazeGenerator GO) ────────────────────────────
        MazeSpawner spawner = mazeGO.GetComponent<MazeSpawner>();
        if (spawner == null) spawner = mazeGO.AddComponent<MazeSpawner>();

        spawner.mazeGenerator    = gen;
        spawner.player           = playerGO.transform;
        spawner.floor            = floorGO.transform;
        spawner.finishZone       = sceneFinish != null ? sceneFinish.transform : null;
        spawner.coinPrefab       = coinPrefabGO;
        spawner.trapPrefab       = trapPrefabGO;
        spawner.generateOnStart  = true;
        spawner.randomSeedOnPlay = true;   // different maze each play
        spawner.playerSpawnHeight = 0.6f;
        spawner.coinCount        = 10;
        spawner.trapCount        = 5;

        // ── 14. Build Settings ───────────────────────────────────────────────
        bool mainMenuExists = System.IO.File.Exists(MainMenuScenePath);
        if (mainMenuExists)
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(SampleScenePath,   true)
            };
        }
        else
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SampleScenePath, true)
            };
        }

        // ── 15. Mark dirty & save ────────────────────────────────────────────
        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        Debug.Log("[MazeSceneSetup] Scene setup complete! Press Ctrl+S then Play.");
        EditorUtility.DisplayDialog(
            "Setup Complete",
            "Scene setup done!\n\n" +
            "Steps:\n" +
            "1. Press Ctrl+S to save the scene\n" +
            "2. Run 'Maze Game > Create Main Menu Scene' (first time)\n" +
            "3. Press Play",
            "OK");
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  MENU: Create Main Menu Scene
    // ═══════════════════════════════════════════════════════════════════════
    [MenuItem("Maze Game/Create Main Menu Scene")]
    public static void CreateMainMenuScene()
    {
        // Save current scene first
        EditorSceneManager.SaveOpenScenes();

        Scene menuScene = EditorSceneManager.NewScene(
            NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // EventSystem
        GameObject esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<StandaloneInputModule>();

        // Canvas
        GameObject canvasGO = new GameObject("MainMenuCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        MainMenu menu = canvasGO.AddComponent<MainMenu>();
        menu.gameSceneName = "SampleScene";

        // Background panel
        GameObject bgGO = new GameObject("Background");
        bgGO.transform.SetParent(canvasGO.transform, false);
        RectTransform bgRect = bgGO.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        Image bgImg = bgGO.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.08f, 0.15f, 1f);

        // Title
        GameObject titleGO = new GameObject("TitleText");
        titleGO.transform.SetParent(canvasGO.transform, false);
        RectTransform titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchorMin       = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax       = new Vector2(0.5f, 0.5f);
        titleRect.pivot           = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = new Vector2(0f, 120f);
        titleRect.sizeDelta       = new Vector2(500f, 100f);
        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text      = "3D Maze";
        titleTMP.fontSize  = 72f;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color     = new Color(0.9f, 0.85f, 0.1f);

        // Buttons: New Game, Exit
        Button playBtn = CreateUIButton("PlayButton", "New Game", canvasGO.transform, new Vector2(0f, 10f));
        Button exitBtn = CreateUIButton("ExitButton", "Exit", canvasGO.transform, new Vector2(0f, -65f));

        Image playImg = playBtn.GetComponent<Image>();
        if (playImg != null) playImg.color = new Color(0.14f, 0.62f, 0.36f);
        Image exitImg = exitBtn.GetComponent<Image>();
        if (exitImg != null) exitImg.color = new Color(0.72f, 0.20f, 0.24f);

        UnityEventTools.AddPersistentListener(playBtn.onClick, menu.PlayGame);
        UnityEventTools.AddPersistentListener(exitBtn.onClick, menu.ExitGame);

        // Save
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuScenePath, true),
            new EditorBuildSettingsScene(SampleScenePath,   true)
        };

        AssetDatabase.SaveAssets();

        // Re-open SampleScene
        EditorSceneManager.OpenScene(SampleScenePath);

        Debug.Log("[MazeSceneSetup] MainMenu scene created.");
        EditorUtility.DisplayDialog(
            "Main Menu Created",
            "MainMenu.unity created and added to Build Settings (index 0).\n" +
            "SampleScene is index 1.\n\n" +
            "Press Play from the MainMenu scene to start the game, " +
            "or press Play from SampleScene to test gameplay directly.",
            "OK");
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  HELPERS – Prefab creation
    // ═══════════════════════════════════════════════════════════════════════

    static void EnsurePrefabsFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
    }

    /// <summary>Coin – thin cylinder, gold, isTrigger, kinematic Rigidbody.</summary>
    static GameObject CreateCoinPrefab()
    {
        // Always recreate so settings are guaranteed correct
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CoinPrefabPath) != null)
            AssetDatabase.DeleteAsset(CoinPrefabPath);

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Coin";
        go.transform.localScale = new Vector3(0.6f, 0.1f, 0.6f);  // flat disk
        go.transform.rotation   = Quaternion.Euler(90f, 0f, 0f);

        // Collider – trigger so OnTriggerEnter fires
        CapsuleCollider col = go.GetComponent<CapsuleCollider>();
        if (col != null) { col.isTrigger = true; col.radius = 0.5f; }

        // Kinematic Rigidbody – required for OnTriggerEnter to fire reliably
        // (Unity needs at least one Rigidbody in the pair)
        Rigidbody crb = go.AddComponent<Rigidbody>();
        crb.isKinematic = true;
        crb.useGravity  = false;

        // Material
        Material cmat;
        if (System.IO.File.Exists("Assets/CoinMat.mat"))
            cmat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CoinMat.mat");
        else
        {
            cmat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            cmat.color = new Color(1f, 0.84f, 0f);
            AssetDatabase.CreateAsset(cmat, "Assets/CoinMat.mat");
        }
        go.GetComponent<Renderer>().sharedMaterial = cmat;

        go.AddComponent<Coin>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, CoinPrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    /// <summary>Trap – flat red cube, isTrigger, kinematic Rigidbody.</summary>
    static GameObject CreateTrapPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TrapPrefabPath) != null)
            AssetDatabase.DeleteAsset(TrapPrefabPath);

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Trap";
        go.transform.localScale = new Vector3(1.2f, 0.15f, 1.2f);

        BoxCollider bc = go.GetComponent<BoxCollider>();
        if (bc != null) bc.isTrigger = true;

        Rigidbody trb = go.AddComponent<Rigidbody>();
        trb.isKinematic = true;
        trb.useGravity  = false;

        Material tmat;
        if (System.IO.File.Exists("Assets/TrapMat.mat"))
            tmat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TrapMat.mat");
        else
        {
            tmat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            tmat.color = new Color(0.85f, 0.1f, 0.1f);
            AssetDatabase.CreateAsset(tmat, "Assets/TrapMat.mat");
        }
        go.GetComponent<Renderer>().sharedMaterial = tmat;

        go.AddComponent<Trap>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, TrapPrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    /// <summary>FinishZone – green cube, isTrigger. victoryPanel wired in scene.</summary>
    static GameObject CreateFinishPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(FinishPrefabPath) != null)
            AssetDatabase.DeleteAsset(FinishPrefabPath);

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "FinishZone";
        go.transform.localScale = new Vector3(1.8f, 1.8f, 1.8f);

        BoxCollider fbc = go.GetComponent<BoxCollider>();
        if (fbc != null) fbc.isTrigger = true;

        // No Rigidbody needed – player (Rigidbody) hitting trigger is enough
        Material fmat;
        if (System.IO.File.Exists("Assets/FinishZoneMat.mat"))
            fmat = AssetDatabase.LoadAssetAtPath<Material>("Assets/FinishZoneMat.mat");
        else
        {
            fmat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            fmat.color = new Color(0.1f, 0.85f, 0.25f);
            AssetDatabase.CreateAsset(fmat, "Assets/FinishZoneMat.mat");
        }
        go.GetComponent<Renderer>().sharedMaterial = fmat;

        go.AddComponent<FinishZone>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, FinishPrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  HELPERS – UI Panel creation
    // ═══════════════════════════════════════════════════════════════════════

    static GameObject CreateVictoryPanel(Transform parent, GameManager gm)
    {
        GameObject panelGO = new GameObject("VictoryPanel");
        panelGO.transform.SetParent(parent, false);

        RectTransform panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin       = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax       = new Vector2(0.5f, 0.5f);
        panelRect.pivot           = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta       = new Vector2(400f, 300f);

        Image bg = panelGO.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.8f);

        // Title
        GameObject titleGO = new GameObject("VictoryTitle");
        titleGO.transform.SetParent(panelGO.transform, false);
        RectTransform titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0f, 100f);
        titleRect.sizeDelta        = new Vector2(380f, 80f);
        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text      = "You Win!";
        titleTMP.fontSize  = 52f;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color     = new Color(0.2f, 1f, 0.2f);

        Button restartBtn = CreateUIButton("RestartButton", "Play Again", panelGO.transform, new Vector2(0f, 10f));
        Button menuBtn    = CreateUIButton("MainMenuButton", "Main Menu", panelGO.transform, new Vector2(0f, -60f));

        if (gm != null)
        {
            UnityEventTools.AddPersistentListener(restartBtn.onClick, gm.RestartGame);
            UnityEventTools.AddPersistentListener(menuBtn.onClick,    gm.LoadMainMenu);
        }

        panelGO.SetActive(false);
        Undo.RegisterCreatedObjectUndo(panelGO, "Create VictoryPanel");
        return panelGO;
    }

    static GameObject CreatePausePanel(Transform parent, PauseMenu pauseMenu)
    {
        GameObject panelGO = new GameObject("PausePanel");
        panelGO.transform.SetParent(parent, false);

        RectTransform panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin       = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax       = new Vector2(0.5f, 0.5f);
        panelRect.pivot           = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta       = new Vector2(380f, 320f);

        Image bg = panelGO.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.8f);

        // Title
        GameObject titleGO = new GameObject("PausedTitle");
        titleGO.transform.SetParent(panelGO.transform, false);
        RectTransform titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0f, 115f);
        titleRect.sizeDelta        = new Vector2(380f, 70f);
        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text      = "Paused";
        titleTMP.fontSize  = 48f;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color     = Color.white;

        Button resumeBtn  = CreateUIButton("ResumeButton",   "Resume",    panelGO.transform, new Vector2(0f,  30f));
        Button restartBtn = CreateUIButton("RestartButton",  "Restart",   panelGO.transform, new Vector2(0f, -40f));
        Button menuBtn    = CreateUIButton("MainMenuButton", "Main Menu", panelGO.transform, new Vector2(0f, -110f));

        if (pauseMenu != null)
        {
            UnityEventTools.AddPersistentListener(resumeBtn.onClick,  pauseMenu.Resume);
            UnityEventTools.AddPersistentListener(restartBtn.onClick, pauseMenu.Restart);
            UnityEventTools.AddPersistentListener(menuBtn.onClick,    pauseMenu.MainMenu);
        }

        panelGO.SetActive(false);
        Undo.RegisterCreatedObjectUndo(panelGO, "Create PausePanel");
        return panelGO;
    }

    static Button CreateUIButton(string objName, string label, Transform parent, Vector2 pos)
    {
        GameObject btnGO = new GameObject(objName);
        btnGO.transform.SetParent(parent, false);

        RectTransform btnRect = btnGO.AddComponent<RectTransform>();
        btnRect.anchoredPosition = pos;
        btnRect.sizeDelta        = new Vector2(240f, 55f);

        Image btnImage = btnGO.AddComponent<Image>();
        btnImage.color = new Color(0.15f, 0.5f, 0.9f, 1f);

        Button btn = btnGO.AddComponent<Button>();

        // Label child
        GameObject textGO = new GameObject("Label");
        textGO.transform.SetParent(btnGO.transform, false);
        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = 26f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = Color.white;

        return btn;
    }

    static GameObject CreateLosePanel(Transform parent, GameManager gm)
    {
        GameObject panelGO = new GameObject("LosePanel");
        panelGO.transform.SetParent(parent, false);

        RectTransform panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin       = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax       = new Vector2(0.5f, 0.5f);
        panelRect.pivot           = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta       = new Vector2(420f, 340f);

        Image bg = panelGO.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.10f, 0.16f, 0.95f);

        // Title: Game Over
        GameObject titleGO = new GameObject("LoseTitle");
        titleGO.transform.SetParent(panelGO.transform, false);
        RectTransform titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0f, 110f);
        titleRect.sizeDelta        = new Vector2(380f, 60f);
        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text      = "GAME OVER";
        titleTMP.fontSize  = 48f;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color     = new Color(1f, 0.30f, 0.30f);

        // Score of Coins
        GameObject scoreGO = new GameObject("ScoreText");
        scoreGO.transform.SetParent(panelGO.transform, false);
        RectTransform scoreRect = scoreGO.AddComponent<RectTransform>();
        scoreRect.anchoredPosition = new Vector2(0f, 50f);
        scoreRect.sizeDelta        = new Vector2(380f, 45f);
        TextMeshProUGUI scoreTMP = scoreGO.AddComponent<TextMeshProUGUI>();
        scoreTMP.text      = "Coins: 0";
        scoreTMP.fontSize  = 28f;
        scoreTMP.alignment = TextAlignmentOptions.Center;
        scoreTMP.color     = new Color(1f, 0.85f, 0.18f);

        // Buttons: Restart, Exit
        Button restartBtn = CreateUIButton("RestartButton", "Restart", panelGO.transform, new Vector2(0f, -20f));
        Button exitBtn    = CreateUIButton("ExitButton",    "Exit",    panelGO.transform, new Vector2(0f, -85f));

        Image restartImg = restartBtn.GetComponent<Image>();
        if (restartImg != null) restartImg.color = new Color(0.14f, 0.62f, 0.36f);
        Image exitImg = exitBtn.GetComponent<Image>();
        if (exitImg != null) exitImg.color = new Color(0.72f, 0.20f, 0.24f);

        GameOverUI gameOverUI = panelGO.AddComponent<GameOverUI>();
        gameOverUI.titleText = titleTMP;
        gameOverUI.scoreText = scoreTMP;
        gameOverUI.restartButton = restartBtn;
        gameOverUI.mainMenuButton = exitBtn;

        if (gm != null)
        {
            UnityEventTools.AddPersistentListener(restartBtn.onClick, gm.RestartGame);
            UnityEventTools.AddPersistentListener(exitBtn.onClick,    gm.ExitGame);
        }

        panelGO.SetActive(false);
        Undo.RegisterCreatedObjectUndo(panelGO, "Create LosePanel");
        return panelGO;
    }

    static GameObject CreateLevelCompletePanel(Transform parent)
    {
        GameObject bannerGO = new GameObject("LevelCompletePanel");
        bannerGO.transform.SetParent(parent, false);

        RectTransform bannerRect = bannerGO.AddComponent<RectTransform>();
        bannerRect.anchorMin        = new Vector2(0.5f, 0.5f);
        bannerRect.anchorMax        = new Vector2(0.5f, 0.5f);
        bannerRect.pivot            = new Vector2(0.5f, 0.5f);
        bannerRect.anchoredPosition = Vector2.zero;
        bannerRect.sizeDelta        = new Vector2(520f, 220f);

        Image bg = bannerGO.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.45f, 0.18f, 0.94f);

        GameObject textGO = new GameObject("Title");
        textGO.transform.SetParent(bannerGO.transform, false);
        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchoredPosition = new Vector2(0f, 55f);
        textRect.sizeDelta        = new Vector2(480f, 50f);

        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = "Level Complete!";
        tmp.fontSize  = 34f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = Color.white;

        GameObject resGO = new GameObject("ResultsText");
        resGO.transform.SetParent(bannerGO.transform, false);
        RectTransform resRect = resGO.AddComponent<RectTransform>();
        resRect.anchoredPosition = new Vector2(0f, -25f);
        resRect.sizeDelta        = new Vector2(480f, 110f);

        TextMeshProUGUI resTMP = resGO.AddComponent<TextMeshProUGUI>();
        resTMP.text      = "Stars: *** (3/3)\nTime: 00:00   |   Coins: 0\nLives Left: 3   |   Score: 0";
        resTMP.fontSize  = 24f;
        resTMP.alignment = TextAlignmentOptions.Center;
        resTMP.color     = new Color(1f, 0.95f, 0.6f);

        bannerGO.SetActive(false);
        Undo.RegisterCreatedObjectUndo(bannerGO, "Create LevelCompletePanel");
        return bannerGO;
    }

    static GameObject CreateGameCompletePanel(Transform parent, GameManager gm)
    {
        GameObject panelGO = new GameObject("GameCompletePanel");
        panelGO.transform.SetParent(parent, false);

        RectTransform panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin        = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax        = new Vector2(0.5f, 0.5f);
        panelRect.pivot            = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta        = new Vector2(500f, 380f);

        Image bg = panelGO.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.05f, 0.12f, 0.95f);

        // Congratulations Title
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(panelGO.transform, false);
        RectTransform titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0f, 130f);
        titleRect.sizeDelta        = new Vector2(460f, 60f);
        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text      = "Congratulations!";
        titleTMP.fontSize  = 46f;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color     = new Color(1f, 0.85f, 0.2f);

        // Subtitle
        GameObject subGO = new GameObject("Subtitle");
        subGO.transform.SetParent(panelGO.transform, false);
        RectTransform subRect = subGO.AddComponent<RectTransform>();
        subRect.anchoredPosition = new Vector2(0f, 85f);
        subRect.sizeDelta        = new Vector2(460f, 40f);
        TextMeshProUGUI subTMP = subGO.AddComponent<TextMeshProUGUI>();
        subTMP.text      = "You completed all 10 levels!";
        subTMP.fontSize  = 24f;
        subTMP.alignment = TextAlignmentOptions.Center;
        subTMP.color     = Color.white;

        // Final Coins
        GameObject coinsGO = new GameObject("FinalCoins");
        coinsGO.transform.SetParent(panelGO.transform, false);
        RectTransform coinsRect = coinsGO.AddComponent<RectTransform>();
        coinsRect.anchoredPosition = new Vector2(0f, 35f);
        coinsRect.sizeDelta        = new Vector2(440f, 40f);
        TextMeshProUGUI coinsTMP = coinsGO.AddComponent<TextMeshProUGUI>();
        coinsTMP.text      = "Total Coins Collected: 0";
        coinsTMP.fontSize  = 26f;
        coinsTMP.alignment = TextAlignmentOptions.Center;
        coinsTMP.color     = new Color(1f, 0.9f, 0.3f);

        // Final Time
        GameObject timeGO = new GameObject("FinalTime");
        timeGO.transform.SetParent(panelGO.transform, false);
        RectTransform timeRect = timeGO.AddComponent<RectTransform>();
        timeRect.anchoredPosition = new Vector2(0f, -5f);
        timeRect.sizeDelta        = new Vector2(440f, 40f);
        TextMeshProUGUI timeTMP = timeGO.AddComponent<TextMeshProUGUI>();
        timeTMP.text      = "Total Time: 00:00";
        timeTMP.fontSize  = 26f;
        timeTMP.alignment = TextAlignmentOptions.Center;
        timeTMP.color     = Color.white;

        // Buttons
        Button replayBtn = CreateUIButton("ReplayButton", "Play Again", panelGO.transform, new Vector2(0f, -65f));
        Button menuBtn   = CreateUIButton("MainMenuButton", "Main Menu", panelGO.transform, new Vector2(0f, -125f));

        panelGO.SetActive(false);
        Undo.RegisterCreatedObjectUndo(panelGO, "Create GameCompletePanel");
        return panelGO;
    }
}
#endif
