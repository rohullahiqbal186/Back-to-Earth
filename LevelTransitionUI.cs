using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles TWO kinds of full-screen displays:
///
/// 1. PHASE TITLE CARD  (big centred text like "INTRODUCTION", "PRACTICE", "LEVEL 1")
///    Triggered by GameManager.OnPhaseTitle / dismissed by GameManager.OnPhaseTitleEnd
///
/// 2. LEVEL TRANSITION  (between phases, e.g. "Level 1 Complete!" -> "Level 2 Begin!")
///    Triggered by GameManager.OnTransitionStart / dismissed by GameManager.OnTransitionEnd
/// </summary>
public class LevelTransitionUI : MonoBehaviour
{
    [Header("Shared References")]
    [SerializeField] Image overlayImage;
    [SerializeField] TMP_Text transitionText;

    [Header("Phase Title Style  (big centre card)")]
    [SerializeField] Color titleOverlayColor = new Color(0.05f, 0.05f, 0.2f, 1f);
    [SerializeField] Color titleTextColor = Color.white;
    [SerializeField] float titleFontSize = 120f;
    [SerializeField] float titlePunchScale = 1.25f;
    [SerializeField] float titleFadeDuration = 0.6f;

    [Header("Level Transition Style  (between phases)")]
    [SerializeField] Color transOverlayColor = Color.black;
    [SerializeField] Color transTextColor = Color.white;
    [SerializeField] float transFontSize = 72f;
    [SerializeField] float transPunchScale = 1.3f;
    [SerializeField] float transFadeDuration = 0.5f;

    void Start()
    {
        gameObject.SetActive(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseTitle.AddListener(ShowPhaseTitle);
            GameManager.Instance.OnPhaseTitleEnd.AddListener(HidePhaseTitleCard);
            GameManager.Instance.OnTransitionStart.AddListener(ShowTransition);
            GameManager.Instance.OnTransitionEnd.AddListener(HideTransition);
        }
        else
            Debug.LogWarning("[LevelTransitionUI] GameManager not found.");
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseTitle.RemoveListener(ShowPhaseTitle);
            GameManager.Instance.OnPhaseTitleEnd.RemoveListener(HidePhaseTitleCard);
            GameManager.Instance.OnTransitionStart.RemoveListener(ShowTransition);
            GameManager.Instance.OnTransitionEnd.RemoveListener(HideTransition);
        }
    }

    // ── Phase Title Card ─────────────────────────────────────────
    void ShowPhaseTitle(string title)
    {
        StopAllCoroutines();
        gameObject.SetActive(true);
        StartCoroutine(AnimateIn(title, titleOverlayColor, titleTextColor,
                                 titleFontSize, titlePunchScale, titleFadeDuration));
    }

    void HidePhaseTitleCard()
    {
        StopAllCoroutines();
        StartCoroutine(AnimateOut(titleFadeDuration));
    }

    // ── Level Transition ─────────────────────────────────────────
    void ShowTransition(string message)
    {
        StopAllCoroutines();
        gameObject.SetActive(true);
        StartCoroutine(AnimateIn(message, transOverlayColor, transTextColor,
                                 transFontSize, transPunchScale, transFadeDuration));
    }

    void HideTransition()
    {
        StopAllCoroutines();
        StartCoroutine(AnimateOut(transFadeDuration));
    }

    // ── Shared Animations ────────────────────────────────────────
    IEnumerator AnimateIn(string message, Color overlayCol, Color textCol,
                          float fontSize, float punchScale, float fadeDur)
    {
        if (transitionText != null)
        {
            transitionText.text = message;
            transitionText.fontSize = fontSize;
            transitionText.color = new Color(textCol.r, textCol.g, textCol.b, 0f);
            transitionText.transform.localScale = Vector3.one * 0.7f;
        }

        if (overlayImage != null)
            overlayImage.color = new Color(overlayCol.r, overlayCol.g, overlayCol.b, 0f);

        // Fade overlay in
        float t = 0f;
        while (t < fadeDur)
        {
            t += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, t / fadeDur);
            if (overlayImage != null)
                overlayImage.color = new Color(overlayCol.r, overlayCol.g, overlayCol.b, p);
            yield return null;
        }

        // Punch text in
        if (transitionText != null)
            yield return StartCoroutine(PunchTextIn(textCol, punchScale));
    }

    IEnumerator PunchTextIn(Color textCol, float punchScale)
    {
        if (transitionText == null) yield break;

        // Scale up + fade in
        float t = 0f, dur = 0.45f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, t / dur);
            transitionText.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, punchScale, p);
            transitionText.color = new Color(textCol.r, textCol.g, textCol.b, p);
            yield return null;
        }

        // Settle to 1x
        t = 0f; dur = 0.25f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float s = Mathf.Lerp(punchScale, 1f, Mathf.SmoothStep(0f, 1f, t / dur));
            transitionText.transform.localScale = Vector3.one * s;
            yield return null;
        }

        transitionText.transform.localScale = Vector3.one;
    }

    IEnumerator AnimateOut(float fadeDur)
    {
        // Fade text out first
        if (transitionText != null)
        {
            float t = 0f;
            Color start = transitionText.color;
            while (t < fadeDur * 0.6f)
            {
                t += Time.deltaTime;
                transitionText.color = Color.Lerp(start,
                    new Color(start.r, start.g, start.b, 0f), t / (fadeDur * 0.6f));
                yield return null;
            }
        }

        // Then fade overlay out
        if (overlayImage != null)
        {
            float t = 0f;
            Color start = overlayImage.color;
            while (t < fadeDur)
            {
                t += Time.deltaTime;
                overlayImage.color = Color.Lerp(start,
                    new Color(start.r, start.g, start.b, 0f),
                    Mathf.SmoothStep(0f, 1f, t / fadeDur));
                yield return null;
            }
        }

        gameObject.SetActive(false);
    }
}