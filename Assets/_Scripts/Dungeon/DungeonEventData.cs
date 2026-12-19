using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class DungeonEventChoice
{
    [Header("Choice Presentation")]
    [Tooltip("Label displayed on button, e.g. '[Trade] Barter Crops'")]
    public string choiceLabel = "[Lựa chọn]";
    [Tooltip("Details of cost and gain, e.g. 'Give 2x Carrot -> Receive 1x Spicy Corn & 10 HP'")]
    public string choiceDetails = "";

    [Header("Requirements / Costs")]
    public ItemData requiredItem;
    public int requiredItemAmount = 0;
    public bool acceptAnyProduce = false;
    public int hpCost = 0;
    public int hungerCost = 0;

    [Header("Guaranteed Rewards")]
    public ItemData rewardItem;
    public int rewardItemAmount = 0;
    public int hpRecovery = 0;
    public int hungerRecovery = 0;
    public int atkBuff = 0;
    public int defBuff = 0;
    public int speedBuff = 0;
    public int buffDuration = 4;

    [Header("Blessing Rewards")]
    public BlessingType grantedBlessing = BlessingType.None;
    public bool grantRandomBlessing = false;

    [Header("Gamble / Risk Option")]
    [Tooltip("0 = no gamble (100% guaranteed). 0.7 = 70% success chance.")]
    [Range(0f, 1f)] public float gambleSuccessChance = 0f;
    public int failureDamage = 0;
    [TextArea(2, 3)]
    public string failureNarrative = "";

    [Header("Outcome Feedback")]
    [TextArea(2, 4)]
    public string outcomeNarrative = "Bạn đã hoàn thành sự kiện.";
    public bool isLeaveChoice = false;
    public bool opensMerchantShop = false;

    public int GetEffectiveHpCost(PlayerStats player)
    {
        if (hpCost <= 0) return 0;
        if (player == null) return hpCost;
        return Mathf.Max(hpCost, Mathf.RoundToInt(player.maxHealth * 0.16f));
    }

    public int GetEffectiveFailureDamage(PlayerStats player)
    {
        if (failureDamage <= 0) return 0;
        if (player == null) return failureDamage;
        return Mathf.Max(failureDamage, Mathf.RoundToInt(player.maxHealth * 0.20f));
    }

    public int GetEffectiveHpRecovery(PlayerStats player)
    {
        if (hpRecovery <= 0) return 0;
        if (player == null) return hpRecovery;
        float pct = hpRecovery >= 40 ? 0.45f : (hpRecovery >= 30 ? 0.35f : 0.22f);
        return Mathf.Max(hpRecovery, Mathf.RoundToInt(player.maxHealth * pct));
    }

    public bool CanPlayerSelect(PlayerStats player, ItemContainer backpack, out string reason)
    {
        reason = string.Empty;

        if (player == null) return false;

        // Check HP cost (uses scaled effective HP cost so UI & execution always match)
        int effectiveHpCost = GetEffectiveHpCost(player);
        if (effectiveHpCost > 0 && player.currentHealth <= effectiveHpCost)
        {
            reason = $"Cần > {effectiveHpCost} Máu (Quá nguy hiểm)";
            return false;
        }

        // Check Hunger cost
        if (hungerCost > 0 && player.currentHunger < hungerCost)
        {
            reason = $"Cần {hungerCost} Độ No (Quá đói)";
            return false;
        }

        // Check Item requirement (accept any Produce or a specific item)
        if (requiredItemAmount > 0)
        {
            if (acceptAnyProduce)
            {
                int currentCount = GetTotalProduceCount(backpack);
                if (currentCount < requiredItemAmount)
                {
                    reason = $"Nông Sản ({currentCount}/{requiredItemAmount})";
                    return false;
                }
            }
            else if (requiredItem != null)
            {
                int currentCount = GetItemCount(backpack, requiredItem);
                if (currentCount < requiredItemAmount)
                {
                    reason = $"{requiredItem.itemName} ({currentCount}/{requiredItemAmount})";
                    return false;
                }
            }
        }

        return true;
    }

    public static int GetTotalProduceCount(ItemContainer container)
    {
        if (container == null || container.itemSlots == null) return 0;
        int total = 0;
        for (int i = 0; i < container.itemSlots.Length; i++)
        {
            ItemSlot slot = container.itemSlots[i];
            if (slot != null && slot.itemData != null && slot.amount > 0 && slot.itemData.itemType == ItemData.ItemType.Produce)
            {
                total += slot.amount;
            }
        }
        return total;
    }

    private int GetItemCount(ItemContainer container, ItemData item)
    {
        if (container == null || item == null) return 0;
        return container.GetItemCount(item);
    }
}

[System.Serializable]
public class DungeonEvent
{
    public string eventID = "Event";
    public string eventTitle = "Sự Kiện Bí Ẩn";
    public string eventCategory = "SỰ KIỆN"; // MERCHANT, SHRINE, FOUNTAIN, MYSTERY, NPC
    [TextArea(3, 6)]
    public string narrativeStory = "";
    public List<DungeonEventChoice> choices = new();
}
