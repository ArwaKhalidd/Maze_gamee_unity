using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Simple trap component.
/// Works with either a Trigger collider (Is Trigger = true) or a solid collider.
/// Shows a "You Lose!" panel when triggered, then auto-restarts after a delay.
/// </summary>
public class Trap : MonoBehaviour
{
    [Header("Optional Rotation (for rotating obstacles)")]
    [Tooltip("Enable to spin this trap continuously.")]
    public bool rotate = false;
    public Vector3 rotateAxis = Vector3.up;
    public float rotateSpeed = 90f;

    [Header("Lose & Restart")]
    [Tooltip("Automatically restart the level after touching the trap.")]
    public bool autoRestart = true;

    [Tooltip("Delay in seconds (real time) before restarting.")]
    public float restartDelay = 2f;

    private bool triggered = false;

    void Update()
    {
        if (rotate)
        {
            transform.Rotate(rotateAxis, rotateSpeed * Time.deltaTime);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        TryTriggerTrap(other.gameObject);
    }

    void OnCollisionEnter(Collision collision)
    {
        TryTriggerTrap(collision.gameObject);
    }

    void TryTriggerTrap(GameObject hitObject)
    {
        if (triggered) return;

        if (hitObject.CompareTag("Player") || hitObject.GetComponent<PlayerMovement>() != null)
        {
            triggered = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoseGame();
            }

            // Show lose panel
            ShowLosePanel();

            if (autoRestart)
            {
                StartCoroutine(RestartAfterDelay());
            }
        }
    }

    void ShowLosePanel()
    {
        // Find LosePanel in any canvas
        foreach (Canvas canvas in FindObjectsOfType<Canvas>(true))
        {
            Transform lp = canvas.transform.Find("LosePanel");
            if (lp != null)
            {
                lp.gameObject.SetActive(true);
                return;
            }
        }
        Debug.LogWarning("[Trap] LosePanel not found in any Canvas.");
    }

    IEnumerator RestartAfterDelay()
    {
        if (restartDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(restartDelay);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
