using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New Resource Node", menuName = "Farming/Resource Node Data")]
public class ResourceNodeData : ScriptableObject
{
    public enum ResourceCategory
    {
        Tree,
        Ore
    }

    [Serializable]
    public struct DropEntry
    {
        public ItemData item;
        public int minAmount;
        public int maxAmount;
        [Range(0f, 1f)]
        public float dropChance;
    }

    [Header("Identity")]
    public string resourceName;
    public ResourceCategory category = ResourceCategory.Tree;

    [Header("Tool & Hardness")]
    public ItemData.ToolType requiredTool = ItemData.ToolType.Axe;
    [Tooltip("Minimum toolTier required to damage this node.")]
    public int requiredToolTier = 1;
    public int maxHealth = 3;
    public int staminaCostPerHit = 4;

    [Header("Respawn")]
    [Tooltip("Days until this node respawns (0 = does not respawn automatically).")]
    public int respawnDays = 2;

    [Header("Drops")]
    public DropEntry[] drops;

    public int GetEffectiveDamage(ItemData tool)
    {
        if (tool == null || tool.itemType != ItemData.ItemType.Tool || tool.toolType != requiredTool)
            return 0;

        if (tool.toolTier < requiredToolTier)
            return 0;

        // Higher tier tools break nodes faster
        return 1 + (tool.toolTier - requiredToolTier);
    }
}
