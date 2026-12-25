using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The craftable, consumable Campfire item. Selecting it on the Hotbar and clicking in the dungeon opens the
/// camp screen (rest once, eat, cook, exercise) and uses up one item.
/// The item and its recipe are created at runtime, like the starter tools, so no asset files are required.
/// </summary>
public static class CampfireItem
{
    private const string ItemAssetName = "Item_Campfire";
    private const string RecipeAssetName = "Craft_Support_Campfire";
    private const string WoodItemName = "Res_Wood";
    private const string StoneItemName = "Res_Stone";

    // Balance values
    private const int WoodCost = 5;
    private const int StoneCost = 3;
    private const int RestsPerCampfire = 1;

    private static ItemData _item;
    private static CraftingRecipeData _recipe;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _item = null;
        _recipe = null;
    }

    public static bool IsCampfire(ItemData item)
    {
        return item != null && item.name == ItemAssetName;
    }

    /// <summary>
    /// Registers the item so saved backpacks and chests can load it. Must run before containers are loaded.
    /// </summary>
    public static ItemData EnsureRegistered()
    {
        if (_item == null)
        {
            _item = ScriptableObject.CreateInstance<ItemData>();
            _item.name = ItemAssetName;
            _item.itemName = "Lửa Trại";
            _item.description = "Chọn trên Hotbar rồi bấm chuột trong hầm ngục để dựng trại: nghỉ 1 lần, ăn uống và nấu ăn.";
            _item.itemType = ItemData.ItemType.Placeable;
            _item.isStackable = true;
        }
        if (_item.itemIcon == null && RuntimeAssetRegistry.Instance != null)
        {
            _item.itemIcon = RuntimeAssetRegistry.Instance.FindSprite("Campfire_Anim_0")
                ?? RuntimeAssetRegistry.Instance.FindSprite("Campfire_Anim_1");
        }
        ItemContainerPersistence.RegisterRuntimeItem(_item);
        return _item;
    }

    public static void AddRecipeTo(List<CraftingRecipeData> recipes)
    {
        if (recipes == null) return;

        if (_recipe == null)
        {
            ItemData wood = ItemContainerPersistence.FindItemByName(WoodItemName);
            ItemData stone = ItemContainerPersistence.FindItemByName(StoneItemName);
            if (wood == null || stone == null)
            {
                Debug.LogWarning("[CampfireItem] Wood or Stone item not found, Campfire recipe is unavailable.");
                return;
            }

            _recipe = ScriptableObject.CreateInstance<CraftingRecipeData>();
            _recipe.name = RecipeAssetName;
            _recipe.recipeId = RecipeAssetName;
            _recipe.recipeName = "Lửa Trại";
            _recipe.category = CraftingCategory.Support;
            _recipe.description = "Mang theo để dựng trại nghỉ chân trong hầm ngục. Mỗi cái dùng được 1 lần.";
            _recipe.resultItem = EnsureRegistered();
            _recipe.resultAmount = 1;
            _recipe.isDefaultUnlocked = true;
            _recipe.sortOrder = 0;
            _recipe.ingredients = new[]
            {
                new ItemRequirement { item = wood, amount = WoodCost },
                new ItemRequirement { item = stone, amount = StoneCost }
            };
        }

        if (!recipes.Contains(_recipe)) recipes.Add(_recipe);
    }

    public static bool TryUse(ItemData item)
    {
        PlayerStats ps = PlayerStats.Instance;
        if (ps == null || ps.itemContainer == null || !IsCampfire(item)) return false;
        if (!ps.itemContainer.HasItem(item)) return false;

        if (DungeonTopDownManager.Instance == null)
        {
            DamagePopupManager.ShowText(ps.transform.position + Vector3.up, "Lửa Trại chỉ dùng được trong hầm ngục!", new Color(1f, 0.72f, 0.35f), 2f);
            return false;
        }

        if (!OpenCamp(ps, ps.itemContainer)) return false;

        ps.itemContainer.RemoveItem(item, 1);
        ps.SaveBackpack(false);
        CurrentItemPanel.RefreshHotbar();
        return true;
    }

    public static bool OpenCamp(PlayerStats ps, ItemContainer backpack)
    {
        Camp camp = Object.FindFirstObjectByType<Camp>(FindObjectsInactive.Include);
        if (camp == null)
        {
            camp = new GameObject("Camp").AddComponent<Camp>();
        }

        CampUI campUI = CampUI.EnsureInstance();
        if (campUI == null)
        {
            Debug.LogWarning("[CampfireItem] CampUI not found in scene, cannot open camp.");
            return false;
        }

        camp.isSafeHubCamp = true;
        camp.restsRemaining = RestsPerCampfire;
        camp.OpenCamp(ps, backpack, null);
        campUI.ShowCampScreen();
        return true;
    }
}
