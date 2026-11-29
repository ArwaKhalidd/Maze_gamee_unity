using UnityEngine;

/// <summary>
/// Finish area trigger.
/// When the player enters: stops player movement, triggers Win state, and shows the Victory UI.
/// Requires a Collider with "Is Trigger" enabled.
/// </summary>
public class FinishZone : MonoBehaviour
{
    [Header("Victory UI")]
    [Tooltip("The Victory UI panel to show when the player reaches the finish.")]
    public GameObject victoryPanel;

    private bool triggered = false;

    void OnTriggerEnter(Collider other)
    {
        if (triggered) return;

        if (other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null)
        {
            triggered = true;
            StopPlayer(other.gameObject);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.WinGame();
            }

            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
            }
        }
    }

    void StopPlayer(GameObject playerObj)
    {
        PlayerMovement movement = playerObj.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.enabled = false;
        }

        Rigidbody rb = playerObj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
    }
}
