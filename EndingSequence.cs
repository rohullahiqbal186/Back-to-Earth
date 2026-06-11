using System.Collections;
using UnityEngine;
using TMPro;

public class EndingSequence : MonoBehaviour
{
    [Header("Score Display")]
    [SerializeField] TMP_Text highScoreText;
    [SerializeField] GameObject highScorePanel;
    [SerializeField] float highScoreDisplayDuration = 5f;
    [SerializeField] string scorePrefixText = "TOTAL SCORE";

    [Header("VFX — disable these GameObjects in the scene at start")]
    public GameObject confettiVFX;
    public GameObject sparkleVFX;

    [Header("Missile / Space Shuttle")]
    public GameObject missileObject;
    public Transform missileTarget;
    [SerializeField] float missileSpeed = 2f;
    [SerializeField] float missileLaunchDelay = 1f;

    [Header("Earth")]
    public GameObject earthObject;

    [Header("Spaceship Shake")]
    public Transform spaceshipTransform;
    [SerializeField] float shakeIntensity = 0.02f;
    [SerializeField] float shakeDuration = 3f;

    [Header("Countdown UI")]
    [SerializeField] TMP_Text countdownText;
    [SerializeField] AudioClip countdownClip;
    [SerializeField] float countdownFontSize = 0.15f;

    [Header("Audio Keys")]
    [SerializeField] string confettiSFX = "confetti";
    [SerializeField] string countdownSFX = "countdown_beep";
    [SerializeField] string launchSFX = "launch_rocket";

    [Header("Camera Follow")]
    public CameraFollowShuttle cameraFollow;

    [Header("Game Exit")]
    [Tooltip("Seconds after shuttle arrives before the application quits")]
    [SerializeField] float exitDelay = 3f;

    void Start()
    {
        if (confettiVFX != null) confettiVFX.SetActive(false);
        if (sparkleVFX != null) sparkleVFX.SetActive(false);
        if (missileObject != null) missileObject.SetActive(false);
        if (earthObject != null) earthObject.SetActive(false);
        if (highScorePanel != null) highScorePanel.SetActive(false);
        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(false);
            countdownText.fontSize = countdownFontSize;
        }

        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged.AddListener(OnPhaseChanged);
        else
            Debug.LogWarning("[EndingSequence] GameManager not found.");
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged.RemoveListener(OnPhaseChanged);
    }

    void OnPhaseChanged(GameManager.GamePhase phase)
    {
        if (phase == GameManager.GamePhase.Ending)
            StartCoroutine(RunEndingSequence());
    }

    IEnumerator RunEndingSequence()
    {
        // 1. Show total score
        yield return StartCoroutine(ShowHighScore());

        // 2. Confetti + sparkle
        PlayVFX(confettiVFX);
        PlayVFX(sparkleVFX);
        AudioManager.Instance?.Play(confettiSFX);

        yield return new WaitForSeconds(1.5f);

        // 3. Countdown 3-2-1-Blast Off!
        yield return StartCoroutine(PlayCountdown());

        // 4. Shake spaceship
        AudioManager.Instance?.Play(launchSFX);
        yield return StartCoroutine(ShakeShip(shakeDuration));

        // 5. Launch shuttle + camera follows
        if (missileObject != null)
        {
            yield return new WaitForSeconds(missileLaunchDelay);
            yield return StartCoroutine(LaunchMissile());
        }

        // 6. Reveal Earth
        if (earthObject != null) earthObject.SetActive(true);

        // 7. Fire complete event then exit
        yield return new WaitForSeconds(2f);
        GameManager.Instance?.OnGameComplete.Invoke();

        yield return new WaitForSeconds(exitDelay);
        Debug.Log("[EndingSequence] Quitting application.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    IEnumerator ShowHighScore()
    {
        int score = GameManager.Instance?.GetFinalTotalScore() ?? 0;
        if (highScorePanel != null) highScorePanel.SetActive(true);
        if (highScoreText != null) highScoreText.text = $"{scorePrefixText}\n{score}";
        yield return new WaitForSeconds(highScoreDisplayDuration);
        if (highScorePanel != null) highScorePanel.SetActive(false);
    }

    IEnumerator PlayCountdown()
    {
        if (countdownText != null) countdownText.gameObject.SetActive(true);

        string[] steps = { "3", "2", "1", "Blast Off!" };
        foreach (var s in steps)
        {
            if (countdownText != null)
            {
                countdownText.text = s;
                StartCoroutine(PunchScale(countdownText.transform));
            }
            if (countdownClip != null)
                AudioSource.PlayClipAtPoint(countdownClip, GetCameraPosition());
            else
                AudioManager.Instance?.Play(countdownSFX);

            yield return new WaitForSeconds(1f);
        }

        if (countdownText != null) countdownText.gameObject.SetActive(false);
    }

    IEnumerator PunchScale(Transform t)
    {
        Vector3 orig = t.localScale;
        t.localScale = orig * 1.4f;
        float timer = 0f;
        while (timer < 0.3f)
        {
            timer += Time.deltaTime;
            t.localScale = Vector3.Lerp(orig * 1.4f, orig, timer / 0.3f);
            yield return null;
        }
        t.localScale = orig;
    }

    IEnumerator LaunchMissile()
    {
        if (missileObject == null) yield break;
        missileObject.SetActive(true);
        cameraFollow?.StartCameraFollow();

        if (missileTarget == null)
        {
            float elapsed = 0f;
            Vector3 dir = missileObject.transform.forward;
            while (elapsed < 4f)
            {
                elapsed += Time.deltaTime;
                missileObject.transform.position += dir * missileSpeed * Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            while (missileObject.activeSelf)
            {
                float dist = Vector3.Distance(missileObject.transform.position, missileTarget.position);
                if (dist < 0.1f) { missileObject.SetActive(false); break; }

                Vector3 dir = (missileTarget.position - missileObject.transform.position).normalized;
                missileObject.transform.rotation = Quaternion.Slerp(
                    missileObject.transform.rotation,
                    Quaternion.LookRotation(dir),
                    Time.deltaTime * 5f
                );
                missileObject.transform.position = Vector3.MoveTowards(
                    missileObject.transform.position,
                    missileTarget.position,
                    missileSpeed * Time.deltaTime
                );
                yield return null;
            }
        }
    }

    IEnumerator ShakeShip(float duration)
    {
        if (spaceshipTransform == null) yield break;
        Vector3 origin = spaceshipTransform.position;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            spaceshipTransform.position = origin + (Vector3)Random.insideUnitCircle * shakeIntensity;
            yield return null;
        }
        spaceshipTransform.position = origin;
    }

    void PlayVFX(GameObject vfxRoot)
    {
        if (vfxRoot == null) return;
        vfxRoot.SetActive(true);
        var ps = vfxRoot.GetComponent<ParticleSystem>();
        if (ps != null) ps.Play();
        foreach (var child in vfxRoot.GetComponentsInChildren<ParticleSystem>())
            child.Play();
    }

    Vector3 GetCameraPosition() =>
        Camera.main != null ? Camera.main.transform.position : Vector3.zero;
}