using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class KitchenUI
{
    #region Container Sync
    private void SubscribeContainerEvents()
    {
        UnsubscribeContainerEvents();
        if (backpackContainer != null) backpackContainer.OnInventoryChange += OnBackpackInventoryChanged;
    }

    private void UnsubscribeContainerEvents()
    {
        if (backpackContainer != null) backpackContainer.OnInventoryChange -= OnBackpackInventoryChanged;
    }

    private void OnBackpackInventoryChanged()
    {
        if (isInternalUpdating) return;
        RefreshBackpackGrid();
        RefreshRecipeNotebook();
    }
    #endregion

    #region Pot Management
    public void AddToPot(ItemData item)
    {
        if (item == null || backpackContainer == null) return;

        if (currentStation == null) currentStation = KitchenStation.Instance;
        if (currentStation != null && currentStation.hasCompletedFood)
        {
            ShowToast("<color=#9A3D00>Hãy nhận món ăn đã nấu xong trước khi cho thêm nguyên liệu mới!</color>");
            return;
        }

        if (currentStation != null && currentStation.isCooking)
        {
            ShowToast("<color=#9A3D00>Bếp đang nấu! Vui lòng chờ nấu xong trước khi cho thêm nguyên liệu.</color>");
            return;
        }

        if (backpackContainer.GetItemCount(item) <= 0)
        {
            ShowToast($"Hết <color=#9A3D00>{item.itemName}</color> trong Balo!");
            return;
        }

        // Mỗi ô chỉ chứa đúng 1 nguyên liệu, không stack vào ô cũ
        if (potSlots.Count >= MAX_POT_SLOTS)
        {
            ShowToast($"Nồi nấu đã đầy ({MAX_POT_SLOTS}/{MAX_POT_SLOTS} ô)! Nhấp vào ô nấu để lấy bớt ra.");
            return;
        }

        isInternalUpdating = true;
        try
        {
            backpackContainer.RemoveItem(item, 1);
            potSlots.Add(new ItemSlot { itemData = item, amount = 1 });
        }
        finally
        {
            isInternalUpdating = false;
        }

        RefreshUI();
    }

    public void RemoveFromPot(int slotIndex)
    {
        if ((currentStation != null && currentStation.isCooking) || slotIndex < 0 || slotIndex >= potSlots.Count || backpackContainer == null) return;

        isInternalUpdating = true;
        try
        {
            ItemSlot slot = potSlots[slotIndex];
            if (slot != null && slot.itemData != null)
            {
                // Return 1 count of item back to backpack
                ReturnItemSafely(slot.itemData, 1);
                slot.amount -= 1;
                if (slot.amount <= 0)
                {
                    potSlots.RemoveAt(slotIndex);
                }
            }
        }
        finally
        {
            isInternalUpdating = false;
        }

        PlayerStats.Instance?.SaveBackpack(false);
        RefreshUI();
    }

    public void ReturnAllPotItemsToBackpack()
    {
        ReturnAllPotItemsToBackpack(refreshUI: true);
    }

    public void ReturnAllPotItemsToBackpack(bool refreshUI, bool allowWorldDrop = true)
    {
        if (potSlots.Count == 0) return;

        isInternalUpdating = true;
        try
        {
            for (int i = 0; i < potSlots.Count; i++)
            {
                ItemSlot slot = potSlots[i];
                if (slot != null && slot.itemData != null && slot.amount > 0)
                {
                    ReturnItemSafely(slot.itemData, slot.amount, allowWorldDrop);
                }
            }
            potSlots.Clear();
        }
        finally
        {
            isInternalUpdating = false;
        }

        PlayerStats.Instance?.SaveBackpack(false);
        if (refreshUI) RefreshUI();
    }

    private void ReturnItemSafely(ItemData item, int amount, bool allowWorldDrop = true)
    {
        if (item == null || amount <= 0) return;

        if (backpackContainer != null && backpackContainer.CanAddItem(item, amount))
        {
            backpackContainer.AddItem(item, amount);
            return;
        }

        if (chestContainer != null && chestContainer.CanAddItem(item, amount))
        {
            chestContainer.AddItem(item, amount);
            chestContainer.NotifyChange();
            HomeChest.SaveContainer(chestContainer);
            ShowToast($"Balo đầy! Đã chuyển <color=#9A3D00>{item.itemName} x{amount}</color> vào Rương.");
            return;
        }

        // Drop on ground only when scene is active; otherwise keep in backpackContainer if possible
        if (!allowWorldDrop || !gameObject.scene.isLoaded)
        {
            if (backpackContainer != null) backpackContainer.AddItem(item, amount);
            return;
        }

        Vector3 dropPos = currentStation != null ? currentStation.transform.position : transform.position;
        if (PlayerStats.Instance != null) dropPos = PlayerStats.Instance.transform.position;

        if (item.dropPrefab != null)
        {
            for (int i = 0; i < amount; i++)
            {
                Vector3 offset = (Vector3)(Random.insideUnitCircle * 0.4f);
                GameObject dropObj = Instantiate(item.dropPrefab, dropPos + offset, Quaternion.identity);
                ItemDrop drop = dropObj.GetComponent<ItemDrop>();
                if (drop != null)
                {
                    drop.itemData = item;
                    drop.amount = 1;
                    drop.itemContainer = backpackContainer;
                    drop.PlayDropEffect();
                }
            }
            ShowToast($"Balo đầy! <color=#A61C1C>{item.itemName}</color> đã rơi xuống đất.");
        }
        else
        {
            for (int i = 0; i < amount; i++)
            {
                Vector3 offset = (Vector3)(Random.insideUnitCircle * 0.4f);
                ItemDrop.SpawnRuntimeDrop(item, 1, dropPos + offset, backpackContainer);
            }
            ShowToast($"Balo đầy! <color=#A61C1C>{item.itemName}</color> đã rơi xuống đất.");
        }
    }
    #endregion
}
