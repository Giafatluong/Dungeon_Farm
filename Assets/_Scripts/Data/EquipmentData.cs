using UnityEngine;

public enum EquipmentSlotType
{
    Armor,
    Accessory
}

/// <summary>
/// Craftable Armor or Accessory ScriptableObject equipped in InventoryPanel.
/// </summary>
[CreateAssetMenu(fileName = "New Equipment", menuName = "Crafting/Equipment Data")]
public class EquipmentData : ItemData
{
    [Header("Equipment Slot")]
    public EquipmentSlotType slotType = EquipmentSlotType.Armor;
    public int equipmentTier = 1;

    [Header("Stat Bonuses")]
    public int maxHpBonus = 0;
    public int defBonus = 0;
    public int atkBonus = 0;
    public int speedBonus = 0;
    public int maxStaminaBonus = 0;

    [Header("Utility & Gathering Bonuses (%)")]
    [Range(0, 100)]
    public int oreDropBonusPercent = 0;
    [Range(0, 100)]
    public int statusResistPercent = 0;
}
