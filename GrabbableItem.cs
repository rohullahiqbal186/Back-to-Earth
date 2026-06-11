using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// FIX: Both correct AND wrong sorts now snap the item to the bin and keep it there.
/// Correct → bin flashes GREEN, score +10, item stays.
/// Wrong   → bin flashes RED,   score -5,  item stays on that bin.
/// The only difference is score and flash colour — the grab behaviour is identical.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
public class GrabbableItem : MonoBehaviour
{
    [Header("Data")]
    public ItemData data;

    [Header("Physics")]
    public bool resetPositionIfDroppedOutOfBounds = true;
    public float outOfBoundsY = -1.0f;

    [Header("Highlight")]
    [SerializeField] Color hoverColor = new Color(1f, 0.9f, 0f, 1f);
    [SerializeField] Color defaultColor = Color.white;

    // ── Public state — read by SortingBin every frame ──────────
    [HideInInspector] public bool isSorted = false;
    [HideInInspector] public bool hasBeenHeld = false;
    [HideInInspector] public bool isBeingHeld = false;

    // ── Private ─────────────────────────────────────────────────
    XRGrabInteractable _grab;
    Rigidbody _rb;
    Renderer[] _renderers;
    Vector3 _spawnPosition;
    Quaternion _spawnRotation;

    void Awake()
    {
        _grab = GetComponent<XRGrabInteractable>();
        _rb = GetComponent<Rigidbody>();
        _renderers = GetComponentsInChildren<Renderer>();
        _spawnPosition = transform.position;
        _spawnRotation = transform.rotation;
    }

    void OnEnable()
    {
        _grab.hoverEntered.AddListener(OnHoverEnter);
        _grab.hoverExited.AddListener(OnHoverExit);
        _grab.selectEntered.AddListener(OnGrabbed);
        _grab.selectExited.AddListener(OnReleased);
    }

    void OnDisable()
    {
        _grab.hoverEntered.RemoveListener(OnHoverEnter);
        _grab.hoverExited.RemoveListener(OnHoverExit);
        _grab.selectEntered.RemoveListener(OnGrabbed);
        _grab.selectExited.RemoveListener(OnReleased);
    }

    void Update()
    {
        if (isSorted || isBeingHeld) return;
        if (resetPositionIfDroppedOutOfBounds && transform.position.y < outOfBoundsY)
        {
            Debug.Log($"[GrabbableItem] {name} out of bounds — resetting.");
            ResetToSpawn();
        }
    }

    // ── Grab events ─────────────────────────────────────────────
    void OnHoverEnter(HoverEnterEventArgs args) => SetHighlight(true);
    void OnHoverExit(HoverExitEventArgs args) => SetHighlight(false);

    void OnGrabbed(SelectEnterEventArgs args)
    {
        isBeingHeld = true;
        hasBeenHeld = true;
        SetHighlight(false);
        AudioManager.Instance?.Play("item_grab");
        Debug.Log($"[GrabbableItem] GRABBED: {name}");
    }

    void OnReleased(SelectExitEventArgs args)
    {
        isBeingHeld = false;
        Debug.Log($"[GrabbableItem] RELEASED: {name} at {transform.position}");
    }

    // ── Called by SortingBin ─────────────────────────────────────
    // Both correct AND wrong → item snaps to bin and stays.
    // Score difference (+10 / -5) is handled by GameManager.
    // Visual difference (green / red flash) is handled by SortingBin.
    public void OnSorted(bool correct)
    {
        if (isSorted) return;
        isSorted = true;
        isBeingHeld = false;
        _grab.enabled = false;   // prevent re-grabbing once sorted

        // Play audio feedback
        if (correct)
        {
            if (data?.correctVFXPrefab != null)
                Instantiate(data.correctVFXPrefab, transform.position, Quaternion.identity);
            AudioManager.Instance?.Play(data?.correctSFXKey ?? "sort_correct");
        }
        else
        {
            AudioManager.Instance?.Play(data?.wrongSFXKey ?? "sort_wrong");
        }

        // ── SAME behaviour for correct AND wrong ──
        // Item snaps to bin top and stays visible either way.
        // The bin's flash colour (green/red) tells the player the result.
        StartCoroutine(SnapAndStay());

        Debug.Log($"[GrabbableItem] {name} sorted — correct:{correct} — snapping to bin.");
    }

    public void ResetToSpawn()
    {
        _rb.velocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
    }

    // ── Snap to bin top — used for BOTH correct and wrong sorts ──
    System.Collections.IEnumerator SnapAndStay()
    {
        // Kill all physics immediately
        _rb.velocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.isKinematic = true;

        // Smoothly rise 0.15m to sit on bin surface
        Vector3 start = transform.position;
        Vector3 target = start + Vector3.up * 0.15f;
        float t = 0f;
        float dur = 0.2f;

        while (t < dur)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(start, target,
                                     Mathf.SmoothStep(0f, 1f, t / dur));
            yield return null;
        }

        transform.position = target;
        // Item stays here on top of bin — not destroyed ✅
    }

    // ── Highlight ────────────────────────────────────────────────
    void SetHighlight(bool on)
    {
        Color c = on ? hoverColor : defaultColor;
        foreach (var r in _renderers)
            if (r != null)
                foreach (var m in r.materials)
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
    }
}