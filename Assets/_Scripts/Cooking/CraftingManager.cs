using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central crafting manager for Smelting, Tools, Weapons, Armor/Accessories, Placeable Chests, and Support Items.
/// Supports unlocking blueprint recipes via ProgressionManager and atomic crafting across Backpack + HomeChest.
/// </summary>
public class CraftingManager : MonoBehaviour
{
    private const string UnlockedCraftKey = "Crafting_UnlockedRecipes";

    private static CraftingManager _instance;
    public static CraftingManager Instance
    {
        get
        {
            if (_instance == null && Application.isPlaying)
            {
                _instance = FindFirstObjectByType<CraftingManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("CraftingManager_Runtime");
                    _instance = go.AddComponent<CraftingManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    [Header("Recipes")]
    public List<CraftingRecipeData> recipes = new List<CraftingRecipeData>();

    private readonly HashSet<string> unlockedRecipeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private bool loadedUnlocks = false;

    public event Action<CraftingRecipeData> OnCraftSuccess;
    public event Action<string> OnCraftFailed;
    public event Action OnRecipesChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        LoadUnlockedRecipes();
        EnsureRecipesLoaded();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    public void EnsureRecipesLoaded()
    {
        if (recipes == null) recipes = new List<CraftingRecipeData>();

        CraftingRecipeData[] found = GameAssetHelper.LoadAll<CraftingRecipeData>();
        if (found != null)
        {
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && !recipes.Contains(found[i]))
                {
                    recipes.Add(found[i]);
                }
            }
        }

        if (RuntimeAssetRegistry.Instance != null && RuntimeAssetRegistry.Instance.craftingRecipes != null)
        {
            var regRecipes = RuntimeAssetRegistry.Instance.craftingRecipes;
            for (int i = 0; i < regRecipes.Length; i++)
            {
                if (regRecipes[i] != null && !recipes.Contains(regRecipes[i]))
                {
                    recipes.Add(regRecipes[i]);
                }
            }
        }

        CampfireItem.AddRecipeTo(recipes);

        recipes.RemoveAll(r => r == null || r.resultItem == null);
        recipes.Sort((a, b) =>
        {
            int catCmp = a.category.CompareTo(b.category);
            if (catCmp != 0) return catCmp;
            int orderCmp = a.sortOrder.CompareTo(b.sortOrder);
            if (orderCmp != 0) return orderCmp;
            return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
        });
    }

    public List<CraftingRecipeData> GetAllRecipes()
    {
        EnsureRecipesLoaded();
        return recipes;
    }

    public bool IsRecipeUnlocked(CraftingRecipeData recipe)
    {
        if (recipe == null) return false;
        if (recipe.isDefaultUnlocked) return true;
        LoadUnlockedRecipes();
        return unlockedRecipeIds.Contains(recipe.EffectiveId);
    }

    public void UnlockRecipe(CraftingRecipeData recipe)
    {
        if (recipe == null) return;
        LoadUnlockedRecipes();
        if (unlockedRecipeIds.Add(recipe.EffectiveId))
        {
            SaveUnlockedRecipes();
            OnRecipesChanged?.Invoke();
        }
    }

    public void ResetUnlockedRecipes()
    {
        unlockedRecipeIds.Clear();
        PlayerPrefs.DeleteKey(UnlockedCraftKey);
        loadedUnlocks = true;
        OnRecipesChanged?.Invoke();
    }

    private void LoadUnlockedRecipes()
    {
        if (loadedUnlocks) return;
        loadedUnlocks = true;
        unlockedRecipeIds.Clear();
        string raw = PlayerPrefs.GetString(UnlockedCraftKey, "");
        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string id = parts[i].Trim();
                if (!string.IsNullOrEmpty(id)) unlockedRecipeIds.Add(id);
            }
        }
    }

    private void SaveUnlockedRecipes()
    {
        PlayerPrefs.SetString(UnlockedCraftKey, string.Join(";", unlockedRecipeIds));
        GameSaveManager.RequestDeferredPrefsFlush();
    }

    public static int GetTotalItemCount(ItemData item, params ItemContainer[] containers)
    {
        if (item == null || containers == null) return 0;
        int total = 0;
        for (int i = 0; i < containers.Length; i++)
        {
            if (containers[i] != null)
            {
                total += containers[i].GetItemCount(item);
            }
        }
        return total;
    }

    /// <summary>
    /// Chests and support items can be crafted anywhere; smelting, tools, weapons and equipment need the anvil.
    /// </summary>
    public static bool RequiresAnvil(CraftingRecipeData recipe)
    {
        return recipe != null
            && recipe.category != CraftingCategory.Structures
            && recipe.category != CraftingCategory.Support;
    }

    public static bool IsMissingAnvil(CraftingRecipeData recipe)
    {
        if (!RequiresAnvil(recipe)) return false;
        CraftingStation station = CraftingStation.Instance;
        return station == null || !station.playerInRange;
    }

    public bool CanCraft(CraftingRecipeData recipe, ItemContainer primaryResultContainer, params ItemContainer[] sourceContainers)
    {
        if (recipe == null || recipe.resultItem == null || !IsRecipeUnlocked(recipe) || IsMissingAnvil(recipe))
            return false;

        if (sourceContainers == null || sourceContainers.Length == 0)
        {
            if (primaryResultContainer == null) return false;
            sourceContainers = new[] { primaryResultContainer };
        }

        if (recipe.ingredients == null || recipe.ingredients.Length == 0)
            return false;

        bool hasValidIng = false;
        for (int i = 0; i < recipe.ingredients.Length; i++)
        {
            ItemRequirement req = recipe.ingredients[i];
            if (req == null || req.item == null || req.amount <= 0) continue;
            hasValidIng = true;

            if (GetTotalItemCount(req.item, sourceContainers) < req.amount)
                return false;
        }

        return hasValidIng;
    }

    public bool TryCraft(CraftingRecipeData recipe, ItemContainer primaryResultContainer, params ItemContainer[] sourceContainers)
    {
        return TryCraft(recipe, primaryResultContainer, out _, sourceContainers);
    }

    public bool TryCraft(CraftingRecipeData recipe, ItemContainer primaryResultContainer, out string feedbackMessage, params ItemContainer[] sourceContainers)
    {
        feedbackMessage = "";
        if (recipe == null || recipe.resultItem == null)
        {
            feedbackMessage = "Công thức không hợp lệ.";
            OnCraftFailed?.Invoke(feedbackMessage);
            return false;
        }

        if (!IsRecipeUnlocked(recipe))
        {
            feedbackMessage = "Công thức này chưa được mở khóa bản vẽ!";
            OnCraftFailed?.Invoke(feedbackMessage);
            return false;
        }

        if (IsMissingAnvil(recipe))
        {
            feedbackMessage = "Hãy đứng cạnh Đe Chế Tạo ở nông trại để làm món này!";
            OnCraftFailed?.Invoke(feedbackMessage);
            return false;
        }

        if (primaryResultContainer == null)
        {
            feedbackMessage = "Không tìm thấy túi đồ.";
            OnCraftFailed?.Invoke(feedbackMessage);
            return false;
        }

        if (sourceContainers == null || sourceContainers.Length == 0)
        {
            sourceContainers = new[] { primaryResultContainer };
        }

        if (!CanCraft(recipe, primaryResultContainer, sourceContainers))
        {
            feedbackMessage = $"Không đủ nguyên liệu chế tạo {recipe.DisplayName}.";
            OnCraftFailed?.Invoke(feedbackMessage);
            return false;
        }

        int outAmount = Mathf.Max(1, recipe.resultAmount);

        // Atomic deduct across source containers with rollback safety
        var deductions = new List<(ItemContainer container, ItemData item, int amount)>();
        bool allDeducted = true;

        for (int i = 0; i < recipe.ingredients.Length; i++)
        {
            ItemRequirement req = recipe.ingredients[i];
            if (req == null || req.item == null || req.amount <= 0) continue;

            int remaining = req.amount;
            for (int c = 0; c < sourceContainers.Length && remaining > 0; c++)
            {
                ItemContainer cont = sourceContainers[c];
                if (cont == null) continue;

                int has = cont.GetItemCount(req.item);
                if (has > 0)
                {
                    int take = Mathf.Min(remaining, has);
                    cont.RemoveItem(req.item, take);
                    deductions.Add((cont, req.item, take));
                    remaining -= take;
                }
            }

            if (remaining > 0)
            {
                allDeducted = false;
                break;
            }
        }

        if (!allDeducted || !primaryResultContainer.CanAddItem(recipe.resultItem, outAmount))
        {
            for (int d = 0; d < deductions.Count; d++)
            {
                deductions[d].container.AddItem(deductions[d].item, deductions[d].amount);
            }

            feedbackMessage = !allDeducted
                ? $"Không đủ nguyên liệu chế tạo {recipe.DisplayName}."
                : "Ba lô đã đầy! Hãy dọn chỗ trống trước khi chế tạo.";
            OnCraftFailed?.Invoke(feedbackMessage);
            return false;
        }

        primaryResultContainer.AddItem(recipe.resultItem, outAmount);

        // Save all affected containers
        PlayerStats.Instance?.SaveBackpack(false);
        if (HomeChest.Instance != null && HomeChest.Instance.chestContainer != null)
        {
            HomeChest.SaveContainer(HomeChest.Instance.chestContainer, flush: false);
        }
        GameSaveManager.RequestDeferredPrefsFlush();

        AudioManager.Instance?.PlayCookCompleteSFX();
        feedbackMessage = $"Đã chế tạo thành công: {recipe.resultItem.itemName} x{outAmount}!";
        OnCraftSuccess?.Invoke(recipe);
        return true;
    }
}
