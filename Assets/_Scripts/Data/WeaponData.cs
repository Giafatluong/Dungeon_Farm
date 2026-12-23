using System;
using UnityEngine;

public enum WeaponCategory
{
    Sword,
    AxeWeapon,
    Spear,
    Bow,
    Staff
}

public enum WeaponSkillEffect
{
    None,
    ArmorBreak,
    Stun,
    Bleed,
    Poison,
    AreaOfEffect,
    Lifesteal
}

[Serializable]
public class WeaponSkillDefinition
{
    public string skillId;
    public string skillName;
    [TextArea(1, 3)]
    public string description;
    public int apCost = 1;
    public int cooldownTurns = 2;
    public float damageMultiplier = 1.35f;
    public WeaponSkillEffect effectType = WeaponSkillEffect.None;
    public int effectValue = 2;
    public int effectDuration = 2;
}

/// <summary>
/// Craftable Weapon ScriptableObject carrying combat stat bonuses and weapon-specific skills.
/// </summary>
[CreateAssetMenu(fileName = "New Weapon", menuName = "Crafting/Weapon Data")]
public class WeaponData : ItemData
{
    [Header("Weapon Identity")]
    public WeaponCategory weaponCategory = WeaponCategory.Sword;
    public int weaponTier = 1;

    [Header("Combat Stat Bonuses")]
    public int attackBonus = 4;
    public int speedBonus = 0;
    [Range(0, 100)]
    public int critChanceBonus = 5;

    [Header("Weapon Skills (Turn-Based Combat)")]
    public WeaponSkillDefinition[] skills = Array.Empty<WeaponSkillDefinition>();
}
