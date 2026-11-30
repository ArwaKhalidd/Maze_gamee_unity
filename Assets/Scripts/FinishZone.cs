using System.Collections;
using UnityEngine;

/// <summary>
/// Finish area trigger.
/// When the player enters:
/// - Stops player movement.
/// - Triggers Win state and audio.
/// - If more levels remain, displays "Level Complete!" for 2 seconds and automatically loads the next level.
/// - If Level 10 was completed, displays the Grand Congratulations (Game Complete) screen.
/// </summary>
public class FinishZone : MonoBehaviour
{
    [Header("Victory UI")]
    [Tooltip("Legacy Victory UI panel fallback.")]
    public GameObject victoryPanel;

    private bool triggered = false;

    void Awake()
    {
        if (victoryPanel == null)
            victoryPanel = FindVictoryPanel();
    }

    void OnTriggerEnter(Collider other)
    {
        TryTrigger(other.gameObject);
    }

    void OnCollisionEnter(Collision collision)
    {
        TryTrigger(collision.gameObject);
    }

    void TryTrigger(GameObject hitObject)
    {
        if (triggered) return;
        if (!IsPlayer(hitObject)) return;

        triggered = true;
        StopPlayer(hitObject);

        if (GameManager.Instance != null)
            GameManager.Instance.WinGame();

        StartCoroutine(LevelTransitionSequence());
    }

    IEnumerator LevelTransitionSequence()
    {
        int currentLvl = LevelManager.Instance != null ? LevelManager.Instance.currentLevel : 1;
        float levelTime = GameManager.Instance != null ? GameManager.Instance.GetLevelElapsedTime() : 0f;
        int levelCoins = GameManager.Instance != null ? GameManager.Instance.LevelCoins : 0;
        int livesLeft = GameManager.Instance != null ? GameManager.Instance.CurrentLives : 3;

        if (currentLvl >= LevelManager.MaxLevels)
        {
            // Completed all 10 levels!
            Time.timeScale = 0f;
            int totalScore = GameManager.Instance != null ? GameManager.Instance.Score : 0;
            float totalTime = 0f;
            Timer timer = FindObjectOfType<Timer>();
            if (timer != null) totalTime = timer.CurrentTime;

            if (LevelUI.Instance != null)
            {
                LevelUI.Instance.ShowLevelResults(currentLvl, levelTime, levelCoins, livesLeft);
                LevelUI.Instance.ShowGameComplete(totalScore, totalTime);
            }
            else if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
            }
            yield break;
        }

        // Show "Level Complete" results panel with Star Rating for 2.5 seconds
        if (LevelUI.Instance != null)
        {
            LevelUI.Instance.ShowLevelResults(currentLvl, levelTime, levelCoins, livesLeft);
        }

        yield return new WaitForSecondsRealtime(2.5f);

        if (LevelUI.Instance != null)
        {
            LevelUI.Instance.HideLevelComplete();
        }

        // Advance level in LevelManager and regenerate maze
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.AdvanceToNextLevel();
        }

        MazeSpawner spawner = FindObjectOfType<MazeSpawner>();
        if (spawner != null)
        {
            spawner.LoadAndSpawnLevel();
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResumePlayingNextLevel();
        }

        // Reset trigger flag for the new level
        triggered = false;
    }

    void StopPlayer(GameObject playerObj)
    {
        PlayerMovement movement = playerObj.GetComponent<PlayerMovement>();
        if (movement != null)
            movement.enabled = false;

        Rigidbody rb = playerObj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity        = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic     = true;
        }
    }

    static bool IsPlayer(GameObject go)
    {
        return go.CompareTag("Player")
            || go.GetComponent<PlayerMovement>() != null;
    }

    static GameObject FindVictoryPanel()
    {
        foreach (Canvas canvas in FindObjectsOfType<Canvas>(true))
        {
            Transform vp = canvas.transform.Find("VictoryPanel");
            if (vp != null)
                return vp.gameObject;
        }
        return null;
    }

    /// <summary>Resets trigger state when a new level is spawned.</summary>
    public void ResetTrigger()
    {
        triggered = false;
    }
}
