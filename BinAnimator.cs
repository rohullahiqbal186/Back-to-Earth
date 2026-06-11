using System.Collections;
using UnityEngine;
using TMPro;

public class BinAnimator : MonoBehaviour
{
    [Header("Easy Bins — appear at Intro phase")]
    [Tooltip("Assign: Bin_Crystals, BinMachineParts, Bin_Food")]
    public GameObject[] easyBins;

    [Header("Hard Bins — appear at DifficultyUp phase")]
    [Tooltip("Assign: Bin_SmallScrews, Bin_HealthyFood, Bin_SpaceSnack")]
    public GameObject[] hardBins;

    [Header("Animation")]
    [SerializeField] float delayBetweenBins = 0.4f;
    [SerializeField] float popDuration = 0.35f;
    [SerializeField]
    AnimationCurve popCurve
        = AnimationCurve.EaseInOut(0, 0, 1, 1);

    // ────────────────────────────────────────────
    void Start()
    {
        // ── Hide ALL bins at start ────────────────
        HideAll(easyBins);
        HideAll(hardBins);

        // Hard bins also fully hidden
        // SetActive false so they don't interfere
        // with XR raycasts or distance checks
        SetActiveAll(hardBins, false);

        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged
                .AddListener(OnPhaseChanged);
        else
        {
            Debug.LogWarning("[BinAnimator] No GameManager — " +
                             "showing easy bins immediately.");
            ShowAllImmediate(easyBins);
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged
                .RemoveListener(OnPhaseChanged);
    }

    // ────────────────────────────────────────────
    void OnPhaseChanged(GameManager.GamePhase phase)
    {
        if (phase == GameManager.GamePhase.Intro)
            StartCoroutine(AnimateBinsIn(easyBins));

        if (phase == GameManager.GamePhase.DifficultyUp)
            StartCoroutine(ShowHardBins());
    }

    // ────────────────────────────────────────────
    // Hard bins were invisible — now make them
    // visible and animate in
    // ────────────────────────────────────────────
    IEnumerator ShowHardBins()
    {
        Debug.Log("[BinAnimator] DifficultyUp — showing hard bins.");

        // Small delay so phase-change dialogue can start first
        yield return new WaitForSeconds(0.5f);

        // Enable them (they were SetActive false)
        SetActiveAll(hardBins, true);

        // Make sure scale is zero before animating
        HideAll(hardBins);

        // Animate in one by one
        yield return StartCoroutine(AnimateBinsIn(hardBins));
    }

    // ────────────────────────────────────────────
    IEnumerator AnimateBinsIn(GameObject[] bins)
    {
        foreach (var bin in bins)
        {
            if (bin == null) continue;

            // Force label to show (TMP mesh issue fix)
            var label = bin.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.enabled = true;
                label.ForceMeshUpdate();
            }

            AudioManager.Instance?.Play("bin_appear");
            StartCoroutine(PopIn(bin));
            yield return new WaitForSeconds(delayBetweenBins);
        }
    }

    // ────────────────────────────────────────────
    IEnumerator PopIn(GameObject bin)
    {
        bin.SetActive(true);
        float t = 0f;
        while (t < popDuration)
        {
            t += Time.deltaTime;
            float s = popCurve.Evaluate(t / popDuration);
            bin.transform.localScale = Vector3.one * s;
            yield return null;
        }
        bin.transform.localScale = Vector3.one;
    }

    // ────────────────────────────────────────────
    void HideAll(GameObject[] bins)
    {
        foreach (var b in bins)
            if (b != null)
                b.transform.localScale = Vector3.zero;
    }

    void ShowAllImmediate(GameObject[] bins)
    {
        foreach (var b in bins)
            if (b != null)
            {
                b.SetActive(true);
                b.transform.localScale = Vector3.one;
            }
    }

    void SetActiveAll(GameObject[] bins, bool active)
    {
        foreach (var b in bins)
            if (b != null)
                b.SetActive(active);
    }
}