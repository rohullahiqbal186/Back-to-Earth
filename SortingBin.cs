using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Sorting bin with MAGNETIC SNAP detection.
/// Checks distance every frame — when a held item gets close enough
/// it snaps in and scores automatically.
/// Now subscribes to OnResetLevel to clear its scored-items list between levels.
/// </summary>
public class SortingBin : MonoBehaviour
{
    [Header("Identity")]
    public ItemData.ItemCategory acceptedCategory;
    public ItemData.ItemSubCategory acceptedSubCategory = ItemData.ItemSubCategory.None;

    [Header("Label")]
    [SerializeField] TMP_Text labelText;
    [SerializeField] string binLabel = "Crystals";

    [Header("Snap Detection")]
    [Tooltip("How close the item needs to be to snap in (metres). 0.6 = generous, 0.3 = tight")]
    [SerializeField] float snapRadius = 0.6f;
    [Tooltip("Item snaps when released within this radius — OR when held this close")]
    [SerializeField] bool snapWhileHeld = true;

    [Header("Visual Feedback")]
    [SerializeField] Renderer binRenderer;
    [SerializeField] Color correctFlashColor = Color.green;
    [SerializeField] Color wrongFlashColor = Color.red;
    [SerializeField] Color nearHighlightColor = new Color(1f, 1f, 0f, 1f);
    [SerializeField] float flashDuration = 0.6f;

    [Header("Particles (optional)")]
    [SerializeField] ParticleSystem correctParticles;
    [SerializeField] ParticleSystem wrongParticles;

    Color _defaultColor;
    bool _flashActive = false;
    bool _isHighlighted = false;
    Material _binMat;

    System.Collections.Generic.HashSet<GrabbableItem> _scoredItems
        = new System.Collections.Generic.HashSet<GrabbableItem>();

    void Start()
    {
        if (labelText != null) labelText.text = binLabel;

        if (binRenderer == null)
        {
            var mesh = transform.parent?.Find("BinMesh");
            if (mesh != null) binRenderer = mesh.GetComponent<Renderer>();
        }

        if (binRenderer != null)
        {
            _binMat = binRenderer.material;
            _defaultColor = _binMat.HasProperty("_BaseColor")
                ? _binMat.GetColor("_BaseColor")
                : _binMat.color;
        }

        if (GameManager.Instance != null)
            GameManager.Instance.OnResetLevel.AddListener(OnResetLevel);
        else
            Debug.LogWarning("[SortingBin] GameManager not found.");
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnResetLevel.RemoveListener(OnResetLevel);
    }

    void OnResetLevel()
    {
        _scoredItems.Clear();
        StopAllCoroutines();
        _flashActive = false;
        _isHighlighted = false;
        if (_binMat != null) SetBinColor(_defaultColor);
        Debug.Log($"[SortingBin] '{binLabel}' reset.");
    }

    void Update()
    {
        var items = FindObjectsOfType<GrabbableItem>();
        bool anyNear = false;

        foreach (var item in items)
        {
            if (item.isSorted) continue;
            if (_scoredItems.Contains(item)) continue;

            float dist = Vector3.Distance(transform.position, item.transform.position);
            bool near = dist <= snapRadius;

            if (near) anyNear = true;

            bool justReleased = item.hasBeenHeld && !item.isBeingHeld && near;
            bool heldClose = snapWhileHeld && item.isBeingHeld && dist <= snapRadius * 0.6f;

            if (justReleased || heldClose)
                AcceptItem(item);
        }

        SetNearHighlight(anyNear);
    }

    void AcceptItem(GrabbableItem item)
    {
        if (_scoredItems.Contains(item)) return;
        _scoredItems.Add(item);

        bool categoryMatch = item.data != null && item.data.category == acceptedCategory;

        bool isDifficultyPhase = GameManager.Instance != null &&
                                 GameManager.Instance.CurrentPhase == GameManager.GamePhase.DifficultyUp;

        bool subMatch = acceptedSubCategory == ItemData.ItemSubCategory.None
                     || (item.data != null && item.data.subCategory == acceptedSubCategory);

        bool correct = isDifficultyPhase ? categoryMatch && subMatch : categoryMatch;

        Debug.Log($"[SortingBin] '{item.data?.itemName}' → '{acceptedCategory}' | Correct:{correct}");

        GameManager.Instance?.RegisterSort(correct);
        item.OnSorted(correct);

        StartCoroutine(FlashBin(correct));
        if (correct && correctParticles != null) correctParticles.Play();
        if (!correct && wrongParticles != null) wrongParticles.Play();
    }

    void SetNearHighlight(bool near)
    {
        if (_binMat == null) return;
        if (near == _isHighlighted) return;
        if (_flashActive) return;

        _isHighlighted = near;
        SetBinColor(near ? nearHighlightColor : _defaultColor);
    }

    IEnumerator FlashBin(bool correct)
    {
        _flashActive = true;
        _isHighlighted = false;

        Color target = correct ? correctFlashColor : wrongFlashColor;
        SetBinColor(target);
        yield return new WaitForSeconds(flashDuration);
        SetBinColor(_defaultColor);

        _flashActive = false;
    }

    void SetBinColor(Color c)
    {
        if (_binMat == null) return;
        if (_binMat.HasProperty("_BaseColor")) _binMat.SetColor("_BaseColor", c);
        else _binMat.color = c;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, snapRadius);
        Gizmos.color = new Color(1f, 1f, 0f, 0.1f);
        Gizmos.DrawSphere(transform.position, snapRadius * 0.6f);
    }
}