using UnityEngine;

/// <summary>
/// ScriptableObject that describes a single sortable item.
/// Create via: Assets → Create → BackToEarth → ItemData
/// </summary>
[CreateAssetMenu(fileName = "New Item", menuName = "BackToEarth/ItemData")]
public class ItemData : ScriptableObject
{
    // ──────────────────────────────────────────────
    #region Enums
    public enum ItemCategory
    {
        Crystals,       // star crystals, gems
        MachineParts,   // wrenches, batteries, robot parts, gears, screws
        Food            // apples, space snacks, health food
    }

    /// <summary>Phase 3 sub-category for DifficultyUp phase.</summary>
    public enum ItemSubCategory
    {
        None,
        HealthyFood,
        SpaceSnack,
        LargePart,
        SmallScrew
    }
    #endregion

    // ──────────────────────────────────────────────
    #region Fields
    [Header("Identity")]
    public string         itemName        = "New Item";
    public Sprite         icon;               // 2D icon (used on HUD)
    public GameObject     prefab;             // the 3D grabbable prefab

    [Header("Categorisation")]
    public ItemCategory    category;
    public ItemSubCategory subCategory     = ItemSubCategory.None;

    [Header("Difficulty")]
    [Tooltip("Phase where this item can appear. 0 = always, 1 = MainGame+, 2 = DifficultyUp only")]
    [Range(0, 2)]
    public int             minPhaseLevel   = 0;

    [Header("VFX / SFX Keys")]
    [Tooltip("AudioManager key played when correctly sorted")]
    public string          correctSFXKey   = "sort_correct";
    [Tooltip("AudioManager key played when incorrectly sorted")]
    public string          wrongSFXKey     = "sort_wrong";
    [Tooltip("Particle system prefab spawned on correct sort")]
    public GameObject      correctVFXPrefab;
    #endregion
}
