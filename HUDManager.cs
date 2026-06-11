using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Drives the HUD canvas. Subscribes in Start() so GameManager exists.
/// </summary>
public class HUDManager : MonoBehaviour
{
    [Header("Score")]
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text correctText;
    [SerializeField] TMP_Text wrongText;

    [Header("Phase and Timer")]
    [SerializeField] TMP_Text phaseLabel;
    [SerializeField] Slider phaseProgressBar;

    [Header("Ending Screen")]
    [SerializeField] GameObject endingPanel;
    [SerializeField] TMP_Text finalScoreText;
    [SerializeField] TMP_Text summaryText;

    void Start()
    {
        if (endingPanel != null) endingPanel.SetActive(false);
        UpdateScore(0);
        UpdatePhaseLabel(GameManager.GamePhase.Idle);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged.AddListener(UpdateScore);
            GameManager.Instance.OnPhaseChanged.AddListener(UpdatePhaseLabel);
            GameManager.Instance.OnGameComplete.AddListener(ShowEndScreen);
        }
        else
            Debug.LogWarning("[HUDManager] GameManager not found.");
    }

    void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnScoreChanged.RemoveListener(UpdateScore);
        GameManager.Instance.OnPhaseChanged.RemoveListener(UpdatePhaseLabel);
        GameManager.Instance.OnGameComplete.RemoveListener(ShowEndScreen);
    }

    void Update()
    {
        if (GameManager.Instance == null || phaseProgressBar == null) return;
        phaseProgressBar.value = GameManager.Instance.PhaseProgress;
    }

    void UpdateScore(int score)
    {
        if (scoreText != null) scoreText.text = $"Score: {score}";
        if (correctText != null) correctText.text = $"Correct {GameManager.Instance?.CorrectCount}";
        if (wrongText != null) wrongText.text = $"Wrong {GameManager.Instance?.WrongCount}";
    }

    void UpdatePhaseLabel(GameManager.GamePhase phase)
    {
        if (phaseLabel == null) return;
        phaseLabel.text = phase switch
        {
            GameManager.GamePhase.Intro => "Introduction",
            GameManager.GamePhase.Practice => "Practice Phase",
            GameManager.GamePhase.MainGame => "Level 1",
            GameManager.GamePhase.DifficultyUp => "Level 2: Advanced Sort!",
            GameManager.GamePhase.Ending => "Mission Completed!",
            _ => ""
        };
    }

    void ShowEndScreen()
    {
        if (endingPanel != null) endingPanel.SetActive(true);

        int total = GameManager.Instance?.GetFinalTotalScore() ?? 0;
        if (finalScoreText != null) finalScoreText.text = $"Total Score: {total}";

        if (summaryText != null)
        {
            int c = GameManager.Instance?.CorrectCount ?? 0;
            int w = GameManager.Instance?.WrongCount ?? 0;
            summaryText.text = c >= w * 2 ? "Excellent! 🌟" : "Good Try! 💫";
        }
    }
}