using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Simple trap component for spikes, holes, or rotating obstacles.
/// Works with either a Trigger collider (Is Trigger = true) or a solid collider.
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
    public float restartDelay = 1f;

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

            if (autoRestart)
            {
                StartCoroutine(RestartAfterDelay());
            }
        }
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
