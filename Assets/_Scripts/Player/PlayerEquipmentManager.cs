using System;
using UnityEngine;

public enum EquipmentSlotKind
{
    Weapon,
    Tool,
    Armor,
    Accessory
}

/// <summary>
/// Manages the 4 player equipment slots (Weapon, Tool, Armor, Accessory),
/// persists equipped items across scenes and sessions, and computes total gear bonuses.
/// </summary>
public static class PlayerEquipmentManager
{
    private const string KeyWeapon = "PlayerEquip_Weapon";
    private const string KeyTool = "PlayerEquip_Tool";
    private const string KeyArmor = "PlayerEquip_Armor";
    private const string KeyAccessory = "PlayerEquip_Accessory";

    private static WeaponData _equippedWeapon;
    private static ItemData _equippedTool;
    private static EquipmentData _equippedArmor;
    private static EquipmentData _equippedAccessory;
    private static bool _loaded = false;

    public static event Action OnEquipmentChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _equippedWeapon = null;
        _equippedTool = null;
        _equippedArmor = null;
        _equippedAccessory = null;
        _loaded = false;
        OnEquipmentChanged = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitAfterLoad()
    {
        EnsureLoaded();
    }

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;

        _equippedWeapon = LoadSlotItem<WeaponData>(KeyWeapon);
        _equippedTool = LoadSlotItem<ItemData>(KeyTool);
        if (_equippedTool != null && _equippedTool.itemType != ItemData.ItemType.Tool)
            _equippedTool = null;
        _equippedArmor = LoadSlotItem<EquipmentData>(KeyArmor);
        if (_equippedArmor != null && _equippedArmor.slotType != EquipmentSlotType.Armor)
            _equippedArmor = null;
        _equippedAccessory = LoadSlotItem<EquipmentData>(KeyAccessory);
        if (_equippedAccessory != null && _equippedAccessory.slotType != EquipmentSlotType.Accessory)
            _equippedAccessory = null;
    }

    private static T LoadSlotItem<T>(string key) where T : ItemData
    {
        string id = PlayerPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(id)) return null;
        return ItemContainerPersistence.FindItemByName(id) as T;
    }

    public static void SaveEquipment(bool flush = true)
    {
        SetOrDeleteKey(KeyWeapon, _equippedWeapon != null ? _equippedWeapon.name : null);
        SetOrDeleteKey(KeyTool, _equippedTool != null ? _equippedTool.name : null);
        SetOrDeleteKey(KeyArmor, _equippedArmor != null ? _equippedArmor.name : null);
        SetOrDeleteKey(KeyAccessory, _equippedAccessory != null ? _equippedAccessory.name : null);

        if (flush) PlayerPrefs.Save();
        else GameSaveManager.RequestDeferredPrefsFlush();
    }

    private static void SetOrDeleteKey(string key, string value)
    {
        if (string.IsNullOrEmpty(value)) PlayerPrefs.DeleteKey(key);
        else PlayerPrefs.SetString(key, value);
    }

    public static void ClearAllEquipment()
    {
        _equippedWeapon = null;
        _equippedTool = null;
        _equippedArmor = null;
        _equippedAccessory = null;
        _loaded = true;
        PlayerPrefs.DeleteKey(KeyWeapon);
        PlayerPrefs.DeleteKey(KeyTool);
        PlayerPrefs.DeleteKey(KeyArmor);
        PlayerPrefs.DeleteKey(KeyAccessory);
        NotifyEquipmentChanged();
    }

    public static WeaponData GetEquippedWeapon()
    {
        EnsureLoaded();
        return _equippedWeapon;
    }

    public static ItemData GetEquippedTool()
    {
        EnsureLoaded();
        return _equippedTool;
    }

    public static EquipmentData GetEquippedArmor()
    {
        EnsureLoaded();
        return _equippedArmor;
    }

    public static EquipmentData GetEquippedAccessory()
    {
        EnsureLoaded();
        return _equippedAccessory;
    }

    public static ItemData GetEquippedItem(EquipmentSlotKind slotKind)
    {
        return slotKind switch
        {
            EquipmentSlotKind.Weapon => GetEquippedWeapon(),
            EquipmentSlotKind.Tool => GetEquippedTool(),
            EquipmentSlotKind.Armor => GetEquippedArmor(),
            EquipmentSlotKind.Accessory => GetEquippedAccessory(),
            _ => null
        };
    }

    public static bool CanEquip(ItemData item, out EquipmentSlotKind slotKind)
    {
        slotKind = EquipmentSlotKind.Weapon;
        if (item == null) return false;

        if (item is WeaponData || item.itemType == ItemData.ItemType.Weapon)
        {
            slotKind = EquipmentSlotKind.Weapon;
            return item is WeaponData;
        }

        if (item.itemType == ItemData.ItemType.Tool)
        {
            slotKind = EquipmentSlotKind.Tool;
            return true;
        }

        if (item is EquipmentData eq)
        {
            slotKind = eq.slotType == EquipmentSlotType.Armor
                ? EquipmentSlotKind.Armor
                : EquipmentSlotKind.Accessory;
            return true;
        }

        return false;
    }

    public static bool TryEquipFromContainer(ItemContainer container, int slotIndex, out string message)
    {
        message = "";
        EnsureLoaded();
        if (container == null || container.itemSlots == null || slotIndex < 0 || slotIndex >= container.itemSlots.Length)
        {
            message = "Không tìm thấy ô túi đồ.";
            return false;
        }

        ItemSlot slot = container.itemSlots[slotIndex];
        if (slot == null || slot.itemData == null || slot.amount <= 0)
        {
            message = "Ô trống.";
            return false;
        }

        if (!CanEquip(slot.itemData, out EquipmentSlotKind targetSlot))
        {
            message = "Vật phẩm này không thể trang bị.";
            return false;
        }

        ItemData newItem = slot.itemData;
        ItemData oldItem = GetEquippedItem(targetSlot);

        // If swapping into a stack of >1 (rare, but safe), require an empty slot for oldItem
        if (slot.amount > 1)
        {
            if (oldItem != null && !container.CanAddItem(oldItem, 1))
            {
                message = "Túi đồ đầy, không thể đổi trang bị!";
                return false;
            }
            slot.amount -= 1;
            if (oldItem != null) container.AddItem(oldItem, 1);
        }
        else
        {
            slot.itemData = oldItem;
            slot.amount = oldItem != null ? 1 : 0;
        }

        SetSlotInternal(targetSlot, newItem);
        container.NotifyChange();
        SaveEquipment(flush: false);
        PlayerStats.Instance?.SaveBackpack(false);
        NotifyEquipmentChanged();

        message = $"Đã trang bị: {newItem.itemName}";
        return true;
    }

    public static bool TryUnequipToContainer(EquipmentSlotKind slotKind, ItemContainer container, out string message)
    {
        message = "";
        EnsureLoaded();
        ItemData current = GetEquippedItem(slotKind);
        if (current == null)
        {
            message = "Ô trang bị đang trống.";
            return false;
        }

        if (container == null || !container.CanAddItem(current, 1))
        {
            message = "Túi đồ đã đầy, không thể tháo trang bị!";
            return false;
        }

        container.AddItem(current, 1);
        SetSlotInternal(slotKind, null);
        SaveEquipment(flush: false);
        PlayerStats.Instance?.SaveBackpack(false);
        NotifyEquipmentChanged();

        message = $"Đã tháo: {current.itemName}";
        return true;
    }

    private static void SetSlotInternal(EquipmentSlotKind slotKind, ItemData item)
    {
        switch (slotKind)
        {
            case EquipmentSlotKind.Weapon:
                _equippedWeapon = item as WeaponData;
                break;
            case EquipmentSlotKind.Tool:
                _equippedTool = item;
                break;
            case EquipmentSlotKind.Armor:
                _equippedArmor = item as EquipmentData;
                break;
            case EquipmentSlotKind.Accessory:
                _equippedAccessory = item as EquipmentData;
                break;
        }
    }

    private static void NotifyEquipmentChanged()
    {
        PlayerStats.Instance?.RefreshStatsFromProgression();
        OnEquipmentChanged?.Invoke();
    }

    public static int GetTotalAttackBonus()
    {
        EnsureLoaded();
        int total = 0;
        if (_equippedWeapon != null) total += _equippedWeapon.attackBonus;
        if (_equippedArmor != null) total += _equippedArmor.atkBonus;
        if (_equippedAccessory != null) total += _equippedAccessory.atkBonus;
        return total;
    }

    public static int GetTotalDefenseBonus()
    {
        EnsureLoaded();
        int total = 0;
        if (_equippedArmor != null) total += _equippedArmor.defBonus;
        if (_equippedAccessory != null) total += _equippedAccessory.defBonus;
        return total;
    }

    public static int GetTotalSpeedBonus()
    {
        EnsureLoaded();
        int total = 0;
        if (_equippedWeapon != null) total += _equippedWeapon.speedBonus;
        if (_equippedArmor != null) total += _equippedArmor.speedBonus;
        if (_equippedAccessory != null) total += _equippedAccessory.speedBonus;
        return total;
    }

    public static int GetTotalMaxHpBonus()
    {
        EnsureLoaded();
        int total = 0;
        if (_equippedArmor != null) total += _equippedArmor.maxHpBonus;
        if (_equippedAccessory != null) total += _equippedAccessory.maxHpBonus;
        return total;
    }

    public static int GetTotalMaxStaminaBonus()
    {
        EnsureLoaded();
        int total = 0;
        if (_equippedArmor != null) total += _equippedArmor.maxStaminaBonus;
        if (_equippedAccessory != null) total += _equippedAccessory.maxStaminaBonus;
        return total;
    }

    public static int GetTotalCritChanceBonus()
    {
        EnsureLoaded();
        int total = 0;
        if (_equippedWeapon != null) total += _equippedWeapon.critChanceBonus;
        return total;
    }

    public static int GetTotalOreDropBonusPercent()
    {
        EnsureLoaded();
        int total = 0;
        if (_equippedArmor != null) total += _equippedArmor.oreDropBonusPercent;
        if (_equippedAccessory != null) total += _equippedAccessory.oreDropBonusPercent;
        return total;
    }

    public static int GetTotalStatusResistPercent()
    {
        EnsureLoaded();
        int total = 0;
        if (_equippedArmor != null) total += _equippedArmor.statusResistPercent;
        if (_equippedAccessory != null) total += _equippedAccessory.statusResistPercent;
        return Mathf.Clamp(total, 0, 100);
    }

    public static bool HasEquippedToolMatching(ItemData.ToolType toolType)
    {
        EnsureLoaded();
        return _equippedTool != null && _equippedTool.itemType == ItemData.ItemType.Tool && _equippedTool.toolType == toolType;
    }

    /// <summary>
    /// Resolves a usable tool of the requested ToolType in priority order:
    /// 1) Currently selected Hotbar item (if matching)
    /// 2) Equipped Tool slot in Character Sheet (if matching)
    /// 3) Highest-tier matching tool in the player's Backpack (when includeBackpack is true).
    /// </summary>
    public static ItemData ResolveUsableTool(ItemData.ToolType toolType, bool includeBackpack = false)
    {
        ItemData sel = InventoryButton.selectedItem;
        if (sel != null && sel.itemType == ItemData.ItemType.Tool && sel.toolType == toolType)
        {
            return sel;
        }

        EnsureLoaded();
        if (_equippedTool != null && _equippedTool.itemType == ItemData.ItemType.Tool && _equippedTool.toolType == toolType)
        {
            return _equippedTool;
        }

        if (includeBackpack && PlayerStats.Instance != null && PlayerStats.Instance.itemContainer != null)
        {
            var slots = PlayerStats.Instance.itemContainer.itemSlots;
            if (slots != null)
            {
                ItemData best = null;
                int bestTier = -1;
                for (int i = 0; i < slots.Length; i++)
                {
                    var s = slots[i];
                    if (s == null || s.itemData == null || s.amount <= 0) continue;
                    if (s.itemData.itemType == ItemData.ItemType.Tool && s.itemData.toolType == toolType)
                    {
                        int t = Mathf.Max(1, s.itemData.toolTier);
                        if (best == null || t > bestTier)
                        {
                            best = s.itemData;
                            bestTier = t;
                        }
                    }
                }
                if (best != null) return best;
            }
        }

        return null;
    }

    public static float GetToolMasteryBonusYieldChance(ItemData.ToolType toolType)
    {
        EnsureLoaded();
        if (!HasEquippedToolMatching(toolType)) return 0f;
        float baseBonus = 0.15f + 0.05f * Mathf.Max(0, _equippedTool.toolTier - 1);
        if (_equippedTool is ToolData td)
            return Mathf.Clamp01(Mathf.Max(baseBonus, td.bonusYieldChance + 0.10f));
        return Mathf.Clamp01(baseBonus);
    }

    public static float GetToolMasteryStaminaSaveChance(ItemData.ToolType toolType)
    {
        EnsureLoaded();
        if (!HasEquippedToolMatching(toolType)) return 0f;
        float baseSave = 0.20f + 0.05f * Mathf.Max(0, _equippedTool.toolTier - 1);
        if (_equippedTool is ToolData td)
            return Mathf.Clamp01(Mathf.Max(baseSave, td.staminaSaveChance + 0.15f));
        return Mathf.Clamp01(baseSave);
    }
}
