using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main Menu controller with:
/// - Play / New Game (Starts from Level 1)
/// - Continue (Continues from highest unlocked level, saved in PlayerPrefs)
/// - Exit Game
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Scene Settings")]
    [Tooltip("Name of the gameplay scene to load when Play is clicked.")]
    public string gameSceneName = "SampleScene";

    [Header("UI References (Optional)")]
    public Button continueButton;
    public TMP_Text continueButtonText;

    void Start()
    {
        if (continueButton != null)
            continueButton.gameObject.SetActive(false);

        Transform cb = transform.Find("ContinueButton");
        if (cb != null)
            cb.gameObject.SetActive(false);

        ApplyCleanMainMenuStyle();
    }

    void ApplyCleanMainMenuStyle()
    {
        Transform bg = transform.Find("Background");
        if (bg != null)
        {
            Image bgImg = bg.GetComponent<Image>();
            if (bgImg != null) bgImg.color = new Color(0.06f, 0.08f, 0.14f, 1f);
        }

        Transform title = transform.Find("TitleText");
        if (title != null)
        {
            TMP_Text titleTMP = title.GetComponent<TMP_Text>();
            if (titleTMP != null)
            {
                titleTMP.text = "3D MAZE";
                titleTMP.fontStyle = FontStyles.Bold;
                titleTMP.color = new Color(1f, 0.84f, 0.18f);
            }
        }

        StyleMenuButton(transform.Find("PlayButton"), "New Game", new Vector2(0f, 10f), new Color(0.14f, 0.62f, 0.36f));
        StyleMenuButton(transform.Find("ExitButton"), "Exit", new Vector2(0f, -65f), new Color(0.72f, 0.20f, 0.24f));
    }

    void StyleMenuButton(Transform btnTransform, string label, Vector2 anchoredPos, Color bgColor)
    {
        if (btnTransform == null) return;

        RectTransform rt = btnTransform.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(260f, 54f);
        }

        Image img = btnTransform.GetComponent<Image>();
        if (img != null) img.color = bgColor;

        TMP_Text tmp = btnTransform.GetComponentInChildren<TMP_Text>();
        if (tmp != null)
        {
            tmp.text = label;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
        }
    }

    /// <summary>Starts a new game from Level 1.</summary>
    public void PlayGame()
    {
        LevelManager.SetContinueLevel(1);
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>Continues the game from the highest unlocked level.</summary>
    public void ContinueGame()
    {
        int highestUnlocked = LevelManager.GetHighestUnlockedLevel();
        LevelManager.SetContinueLevel(highestUnlocked);
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>Quits the application (also stops Play Mode in the Unity Editor).</summary>
    public void ExitGame()
    {
        Debug.Log("[MainMenu] Exiting game.");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
