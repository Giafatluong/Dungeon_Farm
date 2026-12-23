using UnityEngine;

/// <summary>
/// Upgraded Tool ScriptableObject (inherits ItemData so existing Tier 1 ItemData tools and
/// upgraded ToolData assets share one unified tool pipeline).
/// </summary>
[CreateAssetMenu(fileName = "New Tool", menuName = "Crafting/Tool Data")]
public class ToolData : ItemData
{
    [Header("Upgraded Tool Bonuses")]
    [Tooltip("Extra water capacity for WateringCan (0 uses default 20 * toolTier).")]
    public int waterCapacityOverride = 0;

    [Tooltip("Bonus chance (0..1) to yield +1 extra resource when chopping/mining/fishing.")]
    [Range(0f, 1f)]
    public float bonusYieldChance = 0f;

    [Tooltip("Chance (0..1) to save stamina when using this tool.")]
    [Range(0f, 1f)]
    public float staminaSaveChance = 0f;

    public int GetEffectiveWaterCapacity()
    {
        if (waterCapacityOverride > 0) return waterCapacityOverride;
        return Mathf.Max(20, 20 * Mathf.Max(1, toolTier));
    }
}
