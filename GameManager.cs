using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class GameManager : MonoBehaviour
{
    #region Singleton
    public static GameManager Instance { get; private set; }
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    #endregion

    #region Enums & Events
    public enum GamePhase
    {
        Idle,
        Intro,
        Practice,
        LevelTransition,
        MainGame,
        DifficultyUp,
        Ending
    }

    [HideInInspector] public UnityEvent<GamePhase> OnPhaseChanged = new UnityEvent<GamePhase>();
    [HideInInspector] public UnityEvent<int> OnScoreChanged = new UnityEvent<int>();
    [HideInInspector] public UnityEvent OnGameComplete = new UnityEvent();
    [HideInInspector] public UnityEvent<string> OnTransitionStart = new UnityEvent<string>();
    [HideInInspector] public UnityEvent OnTransitionEnd = new UnityEvent();
    [HideInInspector] public UnityEvent OnResetLevel = new UnityEvent();

    // Fired when a big phase-title screen should appear (e.g. "INTRODUCTION", "PRACTICE")
    [HideInInspector] public UnityEvent<string> OnPhaseTitle = new UnityEvent<string>();
    // Fired to hide the phase-title screen and begin the phase
    [HideInInspector] public UnityEvent OnPhaseTitleEnd = new UnityEvent();
    #endregion

    #region Inspector — Durations
    [Header("Phase Durations (seconds)")]
    [SerializeField] float introDuration = 40f;
    [SerializeField] float practiceDuration = 40f;
    [SerializeField] float mainGameDuration = 60f;
    [SerializeField] float difficultyDuration = 60f;
    [SerializeField] float endingDuration = 20f;

    [Header("Phase Title Screen")]
    [Tooltip("How long the big phase title card shows before the phase begins")]
    [SerializeField] float phaseTitleDuration = 3.5f;
    [SerializeField] string introTitle = "INTRODUCTION";
    [SerializeField] string practiceTitle = "PRACTICE";
    [SerializeField] string level1Title = "LEVEL 1";
    [SerializeField] string level2Title = "LEVEL 2\nADVANCED";
    [SerializeField] string endingTitle = "MISSION\nCOMPLETE!";

    [Header("Level Transition")]
    [SerializeField] float transitionDuration = 5f;
    [SerializeField] string introPracticeCompleteText = "Intro & Practice\nComplete!";
    [SerializeField] string level1StartText = "Level 1\nBegin!";
    [SerializeField] string level1CompleteText = "Level 1\nComplete!";
    [SerializeField] string level2StartText = "Advanced Level\nBegin!";

    [Header("Score")]
    [SerializeField] int pointsPerCorrect = 10;
    [SerializeField] int pointsPerWrong = 5;
    #endregion

    #region Inspector — Item Count Per Level
    [Header("─── Item Count Control ───────────────────────")]
    [Tooltip("Max items simultaneously on screen during Practice")]
    public int practiceMaxSimultaneous = 2;
    [Tooltip("Total items that can spawn during Practice (0 = unlimited)")]
    public int practiceTotalItemLimit = 0;

    public int level1MaxSimultaneous = 5;
    public float level1SpawnInterval = 3f;
    public int level1TotalItemLimit = 0;

    public int level2MaxSimultaneous = 8;
    public float level2SpawnInterval = 1.5f;
    public int level2TotalItemLimit = 0;
    #endregion

    #region Private State
    GamePhase _currentPhase = GamePhase.Idle;
    int _score = 0;
    int _totalScore = 0;
    int _correctCount = 0;
    int _wrongCount = 0;
    float _phaseTimer = 0f;
    bool _phaseRunning = false;
    #endregion

    #region Public Properties
    public GamePhase CurrentPhase => _currentPhase;
    public int Score => _score;
    public int TotalScore => _totalScore;
    public int CorrectCount => _correctCount;
    public int WrongCount => _wrongCount;
    public float PhaseProgress => _phaseRunning
        ? Mathf.Clamp01(_phaseTimer / CurrentPhaseDuration()) : 0f;
    #endregion

    void Start()
    {
        Debug.Log("[GameManager] Starting game flow...");
        StartCoroutine(RunGame());
    }

    #region Game Flow
    IEnumerator RunGame()
    {
        // ── INTRODUCTION ─────────────────────────────────────────
        yield return ShowPhaseTitle(introTitle);
        Debug.Log("[GameManager] Phase → Intro");
        SetPhase(GamePhase.Intro);
        OnPhaseChanged.Invoke(GamePhase.Intro);
        yield return WaitPhase(introDuration);

        // ── PRACTICE ─────────────────────────────────────────────
        yield return ShowPhaseTitle(practiceTitle);
        Debug.Log("[GameManager] Phase → Practice");
        SetPhase(GamePhase.Practice);
        OnPhaseChanged.Invoke(GamePhase.Practice);
        yield return WaitPhase(practiceDuration);

        // Transition screen after practice
        yield return StartCoroutine(RunTransition(introPracticeCompleteText, level1StartText));

        // ── RESET score + items after Practice ───────────────────
        ResetAfterPractice();

        // ── LEVEL 1 ──────────────────────────────────────────────
        yield return ShowPhaseTitle(level1Title);
        yield return RunPhase(GamePhase.MainGame, mainGameDuration);

        // Transition to Level 2
        yield return StartCoroutine(RunTransition(level1CompleteText, level2StartText));

        // ── RESET items only after Level 1 (score carries over) ──
        ResetAfterLevel1();

        // ── LEVEL 2 ──────────────────────────────────────────────
        yield return ShowPhaseTitle(level2Title);
        yield return RunPhase(GamePhase.DifficultyUp, difficultyDuration);

        // ── ENDING ───────────────────────────────────────────────
        yield return ShowPhaseTitle(endingTitle);
        yield return RunPhase(GamePhase.Ending, endingDuration);

        Debug.Log("[GameManager] Game complete!");
        OnGameComplete.Invoke();
    }

    IEnumerator ShowPhaseTitle(string title)
    {
        Debug.Log($"[GameManager] Phase title → '{title}'");
        OnPhaseTitle.Invoke(title);
        yield return new WaitForSeconds(phaseTitleDuration);
        OnPhaseTitleEnd.Invoke();
        yield return new WaitForSeconds(0.3f);
    }

    void SetPhase(GamePhase phase)
    {
        _currentPhase = phase;
        _phaseTimer = 0f;
        _phaseRunning = true;
    }

    IEnumerator WaitPhase(float duration)
    {
        while (_phaseTimer < duration)
        {
            _phaseTimer += Time.deltaTime;
            yield return null;
        }
        _phaseRunning = false;
    }

    IEnumerator RunPhase(GamePhase phase, float duration)
    {
        Debug.Log($"[GameManager] Phase → {phase}");
        SetPhase(phase);
        OnPhaseChanged.Invoke(phase);
        yield return WaitPhase(duration);
    }

    IEnumerator RunTransition(string outroText, string introText)
    {
        Debug.Log($"[GameManager] Transition → '{outroText}' then '{introText}'");
        SetPhase(GamePhase.LevelTransition);
        OnPhaseChanged.Invoke(GamePhase.LevelTransition);

        float half = transitionDuration / 2f;

        OnTransitionStart.Invoke(outroText);
        yield return new WaitForSeconds(half);

        OnTransitionStart.Invoke(introText);
        yield return new WaitForSeconds(half);

        OnTransitionEnd.Invoke();
        _phaseRunning = false;
        Debug.Log("[GameManager] Transition complete.");
    }

    void ResetAfterPractice()
    {
        _score = 0;
        _correctCount = 0;
        _wrongCount = 0;
        OnScoreChanged.Invoke(_score);
        OnResetLevel.Invoke();
        Debug.Log("[GameManager] PRACTICE RESET — score + items cleared.");
    }

    void ResetAfterLevel1()
    {
        _totalScore += _score;
        OnResetLevel.Invoke();
        Debug.Log($"[GameManager] LEVEL 1 RESET — items cleared, score banked ({_totalScore}).");
    }

    float CurrentPhaseDuration() => _currentPhase switch
    {
        GamePhase.Intro => introDuration,
        GamePhase.Practice => practiceDuration,
        GamePhase.MainGame => mainGameDuration,
        GamePhase.DifficultyUp => difficultyDuration,
        GamePhase.Ending => endingDuration,
        GamePhase.LevelTransition => transitionDuration,
        _ => 1f
    };
    #endregion

    #region Scoring
    public void RegisterSort(bool correct)
    {
        if (correct) { _score += pointsPerCorrect; _correctCount++; }
        else { _score -= pointsPerWrong; _wrongCount++; }
        _score = Mathf.Max(0, _score);
        OnScoreChanged.Invoke(_score);
        Debug.Log($"[GameManager] Sort correct={correct} → Score={_score}");
    }

    public int GetFinalTotalScore() => _totalScore + _score;
    #endregion
}