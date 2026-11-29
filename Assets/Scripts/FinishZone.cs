using UnityEngine;

/// <summary>
/// Finish area trigger.
/// When the player enters: stops player movement, triggers Win state, and shows the Victory UI.
/// Works with both trigger and solid colliders.
/// </summary>
public class FinishZone : MonoBehaviour
{
    [Header("Victory UI")]
    [Tooltip("The Victory UI panel to show when the player reaches the finish.")]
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

        if (victoryPanel == null)
            victoryPanel = FindVictoryPanel();

        if (victoryPanel != null)
            victoryPanel.SetActive(true);
        else
            Debug.LogWarning("[FinishZone] victoryPanel is not assigned and could not be found!");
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
}
