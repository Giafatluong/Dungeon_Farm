using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grants starter tools (Hoe, WateringCan, Axe, Pickaxe, FishingRod) into the player's backpack
/// when missing, creating runtime ItemData with simple fallback icons if asset files don't exist yet.
/// </summary>
public class StarterToolsBootstrap : MonoBehaviour
{
    private static readonly Dictionary<ItemData.ToolType, ItemData> runtimeTools = new Dictionary<ItemData.ToolType, ItemData>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        runtimeTools.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnAfterSceneLoad()
    {
        // Only register item definitions here. This callback runs BEFORE PlayerStats.Start() loads the saved
        // backpack, so granting (and saving) tools now would overwrite the player's save with an empty bag.
        // PlayerStats.LoadBackpack() grants any missing starter tools right after loading.
        EnsureStarterToolsRegistered();
    }

    public static void EnsureStarterToolsRegistered()
    {
        FishingSpot.RegisterDefaultFishItems();
        CampfireItem.EnsureRegistered();
        ItemData[] existingItems = GameAssetHelper.LoadAll<ItemData>();
        GetOrCreateRuntimeTool(existingItems, ItemData.ToolType.Hoe, "Cuốc", "Dùng để xới đất trước khi gieo hạt.", 4, new Color(0.82f, 0.58f, 0.30f));
        GetOrCreateRuntimeTool(existingItems, ItemData.ToolType.WateringCan, "Bình Tưới", "Múc nước tại giếng/hồ và tưới cây.", 3, new Color(0.30f, 0.78f, 0.95f));
        GetOrCreateRuntimeTool(existingItems, ItemData.ToolType.Axe, "Rìu", "Dùng để chặt cây lấy gỗ.", 5, new Color(0.75f, 0.38f, 0.25f));
        GetOrCreateRuntimeTool(existingItems, ItemData.ToolType.Pickaxe, "Cuốc Chim", "Dùng để đào quặng và đá.", 5, new Color(0.65f, 0.70f, 0.78f));
        GetOrCreateRuntimeTool(existingItems, ItemData.ToolType.FishingRod, "Cần Câu", "Dùng để câu cá tại ao/hồ.", 5, new Color(0.35f, 0.85f, 0.55f));
    }

    public static void EnsureStarterToolsInBackpack()
    {
        PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
        if (ps == null) return;
        if (ps.itemContainer == null) ps.ResolveItemContainer();
        if (ps.itemContainer == null) return;

        ItemData[] existingItems = GameAssetHelper.LoadAll<ItemData>();
        bool addedAny = false;

        addedAny |= EnsureTool(ps.itemContainer, existingItems, ItemData.ToolType.Hoe, "Cuốc", "Dùng để xới đất trước khi gieo hạt.", 4, new Color(0.82f, 0.58f, 0.30f));
        addedAny |= EnsureTool(ps.itemContainer, existingItems, ItemData.ToolType.WateringCan, "Bình Tưới", "Múc nước tại giếng/hồ và tưới cây.", 3, new Color(0.30f, 0.78f, 0.95f));
        addedAny |= EnsureTool(ps.itemContainer, existingItems, ItemData.ToolType.Axe, "Rìu", "Dùng để chặt cây lấy gỗ.", 5, new Color(0.75f, 0.38f, 0.25f));
        addedAny |= EnsureTool(ps.itemContainer, existingItems, ItemData.ToolType.Pickaxe, "Cuốc Chim", "Dùng để đào quặng và đá.", 5, new Color(0.65f, 0.70f, 0.78f));
        addedAny |= EnsureTool(ps.itemContainer, existingItems, ItemData.ToolType.FishingRod, "Cần Câu", "Dùng để câu cá tại ao/hồ.", 5, new Color(0.35f, 0.85f, 0.55f));

        if (addedAny)
        {
            ps.SaveBackpack(false);
            CurrentItemPanel.RefreshHotbar();
        }
    }

    private static bool EnsureTool(
        ItemContainer container,
        ItemData[] existingItems,
        ItemData.ToolType toolType,
        string displayName,
        string desc,
        int staminaCost,
        Color iconColor)
    {
        // 1. Check if player already has any tool of this ToolType in their container or equipped slot
        ItemData equippedTool = PlayerEquipmentManager.GetEquippedTool();
        if (equippedTool != null && equippedTool.itemType == ItemData.ItemType.Tool && equippedTool.toolType == toolType)
        {
            return false;
        }

        if (container.itemSlots != null)
        {
            for (int i = 0; i < container.itemSlots.Length; i++)
            {
                var slot = container.itemSlots[i];
                if (slot != null && slot.itemData != null && slot.amount > 0 &&
                    slot.itemData.itemType == ItemData.ItemType.Tool &&
                    slot.itemData.toolType == toolType)
                {
                    return false;
                }
            }
        }

        // Also check HomeChest so storing a tool at home does not spawn duplicate starter tools
        ItemContainer homeChest = GameSaveManager.GetChestContainer();
        if (homeChest != null && homeChest.itemSlots != null)
        {
            for (int i = 0; i < homeChest.itemSlots.Length; i++)
            {
                var slot = homeChest.itemSlots[i];
                if (slot != null && slot.itemData != null && slot.amount > 0 &&
                    slot.itemData.itemType == ItemData.ItemType.Tool &&
                    slot.itemData.toolType == toolType)
                {
                    return false;
                }
            }
        }

        // Saved chests: HomeChest may not have loaded its contents yet, and player-placed chests can be in another scene
        if (ItemContainerPersistence.HasSavedTool(ItemContainerPersistence.ChestKeyPrefix, toolType) ||
            PlaceableChestManager.HasToolInPlacedChests(toolType))
        {
            return false;
        }

        ItemData toolAsset = GetOrCreateRuntimeTool(existingItems, toolType, displayName, desc, staminaCost, iconColor);
        if (toolAsset == null) return false;

        if (!container.CanAddItem(toolAsset, 1))
        {
            Debug.LogWarning($"[StarterToolsBootstrap] Túi đồ đầy, không thể thêm công cụ '{displayName}'.");
            return false;
        }

        return container.AddItem(toolAsset, 1);
    }

    private static ItemData GetOrCreateRuntimeTool(
        ItemData[] existingItems,
        ItemData.ToolType toolType,
        string displayName,
        string desc,
        int staminaCost,
        Color iconColor)
    {
        // Try finding an existing Tier-1 ItemData asset for this toolType (never grant Tier 2..4 upgrades as starter!)
        if (existingItems != null)
        {
            ItemData tier1Fallback = null;
            for (int i = 0; i < existingItems.Length; i++)
            {
                ItemData it = existingItems[i];
                if (it != null &&
                    it.itemType == ItemData.ItemType.Tool &&
                    it.toolType == toolType &&
                    Mathf.Max(1, it.toolTier) <= 1)
                {
                    if (it.name.EndsWith("_Tier1", System.StringComparison.OrdinalIgnoreCase))
                        return it;
                    if (tier1Fallback == null) tier1Fallback = it;
                }
            }
            if (tier1Fallback != null) return tier1Fallback;
        }

        if (!runtimeTools.TryGetValue(toolType, out ItemData toolAsset) || toolAsset == null)
        {
            toolAsset = ScriptableObject.CreateInstance<ItemData>();
            toolAsset.name = $"Tool_{toolType}_Tier1";
            toolAsset.itemName = displayName;
            toolAsset.description = desc;
            toolAsset.itemType = ItemData.ItemType.Tool;
            toolAsset.toolType = toolType;
            toolAsset.toolTier = 1;
            toolAsset.staminaCost = staminaCost;
            toolAsset.isStackable = false;
            toolAsset.itemIcon = LoadKenmiToolIcon(toolType) ?? CreateSolidIcon(iconColor);
            runtimeTools[toolType] = toolAsset;
            ItemContainerPersistence.RegisterRuntimeItem(toolAsset);
        }
        return toolAsset;
    }

    private const string ToolIconsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Tool_Icons_Outline.png";

    private static Sprite LoadKenmiToolIcon(ItemData.ToolType toolType)
    {
        string targetSpriteName = toolType switch
        {
            ItemData.ToolType.Pickaxe => "Tool_Icons_Outline_2",
            ItemData.ToolType.Axe => "Tool_Icons_Outline_3",
            ItemData.ToolType.Hoe => "Tool_Icons_Outline_5",
            ItemData.ToolType.WateringCan => "Tool_Icons_Outline_6",
            ItemData.ToolType.FishingRod => "Tool_Icons_Outline_7",
            _ => ""
        };
        if (string.IsNullOrEmpty(targetSpriteName)) return null;

        if (RuntimeAssetRegistry.Instance != null && RuntimeAssetRegistry.Instance.kenmiToolSprites != null)
        {
            var arr = RuntimeAssetRegistry.Instance.kenmiToolSprites;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null && arr[i].name == targetSpriteName) return arr[i];
            }
        }

#if UNITY_EDITOR
        Object[] loaded = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(ToolIconsPath);
        if (loaded != null)
        {
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] is Sprite sp && sp.name == targetSpriteName) return sp;
            }
        }
#endif
        return null;
    }

    private static Sprite CreateSolidIcon(Color color)
    {
        Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[32 * 32];
        Color border = color * 0.6f;
        border.a = 1f;
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                bool isBorder = x < 3 || x >= 29 || y < 3 || y >= 29;
                pixels[y * 32 + x] = isBorder ? border : color;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
    }
}
