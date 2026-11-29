using TMPro;
using UnityEngine;

/// <summary>
/// Displays the current score on a TextMeshProUGUI text element.
/// Automatically listens to GameManager.OnScoreChanged.
/// </summary>
public class ScoreUI : MonoBehaviour
{
    [Header("UI Reference")]
    public TMP_Text scoreText;

    [Header("Formatting")]
    public string prefix = "Score: ";

    void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged += UpdateScoreText;
            UpdateScoreText(GameManager.Instance.Score);
        }
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            // Ensure subscription even if GameManager initialized in Awake after OnEnable
            GameManager.Instance.OnScoreChanged -= UpdateScoreText;
            GameManager.Instance.OnScoreChanged += UpdateScoreText;
            UpdateScoreText(GameManager.Instance.Score);
        }
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged -= UpdateScoreText;
        }
    }

    public void UpdateScoreText(int newScore)
    {
        if (scoreText != null)
        {
            scoreText.text = prefix + newScore;
        }
    }
}
