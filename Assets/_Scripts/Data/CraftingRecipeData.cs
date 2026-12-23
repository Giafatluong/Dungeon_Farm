using UnityEngine;

public enum CraftingCategory
{
    Smelting,
    Tools,
    Weapons,
    Equipment,
    Structures,
    Support
}

/// <summary>
/// Crafting recipe definition for tools, weapons, armor/accessories, placeable chests, smelting, and support items.
/// </summary>
[CreateAssetMenu(fileName = "New Crafting Recipe", menuName = "Crafting/Crafting Recipe")]
public class CraftingRecipeData : ScriptableObject
{
    public string recipeId;
    public string recipeName;
    public CraftingCategory category = CraftingCategory.Tools;

    [TextArea(2, 4)]
    public string description;

    public ItemRequirement[] ingredients;
    public ItemData resultItem;
    public int resultAmount = 1;

    public bool isDefaultUnlocked = true;
    public int sortOrder = 0;

    public string DisplayName => !string.IsNullOrWhiteSpace(recipeName)
        ? recipeName
        : (resultItem != null && !string.IsNullOrWhiteSpace(resultItem.itemName) ? resultItem.itemName : name);

    public string EffectiveId => !string.IsNullOrWhiteSpace(recipeId) ? recipeId : name;
}
