using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Simple Pause Menu controller toggled with Escape.
/// Provides Resume, Restart, and Main Menu button handlers using Time.timeScale.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("The Pause Menu panel to show/hide.")]
    public GameObject pausePanel;

    [Header("Input")]
    public KeyCode pauseKey = KeyCode.Escape;

    public bool IsPaused { get; private set; }

    void Start()
    {
        IsPaused = false;
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(pauseKey))
        {
            // Do not allow pausing after Win or Lose
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying && !IsPaused)
            {
                return;
            }

            if (IsPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    /// <summary>Pauses the game and shows the Pause Menu.</summary>
    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }
    }

    /// <summary>Resumes the game and hides the Pause Menu.</summary>
    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    /// <summary>Restarts the current level.</summary>
    public void Restart()
    {
        Time.timeScale = 1f;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    /// <summary>Returns to the Main Menu scene.</summary>
    public void MainMenu()
    {
        Time.timeScale = 1f;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadMainMenu();
        }
        else
        {
            SceneManager.LoadScene("MainMenu");
        }
    }
}
