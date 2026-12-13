using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A single item requirement slot inside an Offering Card.
/// Implements IDropHandler so players can drag items from their inventory and drop them here.
/// Also supports clicking to quickly contribute matching items from backpack.
/// </summary>
public class OfferingSlot : MonoBehaviour, IDropHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI References")]
    [SerializeField] private Image slotBackground;
    [SerializeField] private Image itemIcon;
    [SerializeField] private TextMeshProUGUI countText;
    [SerializeField] private TextMeshProUGUI itemNameText;
    [SerializeField] private GameObject checkmarkObj;
    [SerializeField] private Outline outline;

    // Slot Data
    private Offering parentOffering;
    private int reqIndex;
    private ItemData requiredItem;
    private int requiredAmount;
    private int currentContributed;
    private bool isCompleted;

    public bool IsRequirementFulfilled => currentContributed >= requiredAmount;
    public ItemData RequiredItem => requiredItem;
    public int CurrentContributed => currentContributed;
    public int RequiredAmount => requiredAmount;

    public void BindReferences(Image bg, Image icon, TextMeshProUGUI count, GameObject checkmark, Outline slotOutline)
    {
        slotBackground = bg;
        itemIcon = icon;
        countText = count;
        checkmarkObj = checkmark;
        outline = slotOutline;

        if (countText != null)
        {
            countText.enableAutoSizing = true;
            countText.fontSizeMin = 8.5f;
            countText.fontSizeMax = 10.5f;
            countText.textWrappingMode = TextWrappingModes.NoWrap;
            countText.overflowMode = TextOverflowModes.Overflow;
        }
    }

    public void Setup(Offering offering, int requirementIndex, ItemRequirement requirement)
    {
        parentOffering = offering;
        reqIndex = requirementIndex;
        requiredItem = requirement.item;
        requiredAmount = requirement.amount;

        // Check if overall offering is completed (ProgressionManager is authoritative)
        bool offeringDone = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.IsOfferingCompleted(parentOffering.offeringKey)
            : parentOffering.completed;
        parentOffering.completed = offeringDone;

        // Read current contribution progress
        if (offeringDone)
        {
            currentContributed = requiredAmount;
            isCompleted = true;
        }
        else if (ProgressionManager.Instance != null)
        {
            currentContributed = ProgressionManager.Instance.GetOfferingProgress(parentOffering.offeringKey, reqIndex);
            isCompleted = currentContributed >= requiredAmount;
        }
        else
        {
            currentContributed = 0;
            isCompleted = false;
        }

        UpdateVisuals();
    }

    public void UpdateVisuals()
    {
        if (parentOffering != null && ProgressionManager.Instance != null)
        {
            bool offeringDone = parentOffering.completed ||
                ProgressionManager.Instance.IsOfferingCompleted(parentOffering.offeringKey);

            if (offeringDone)
            {
                currentContributed = requiredAmount;
                isCompleted = true;
            }
            else
            {
                currentContributed = ProgressionManager.Instance.GetOfferingProgress(parentOffering.offeringKey, reqIndex);
                isCompleted = currentContributed >= requiredAmount;
            }
        }
        else
        {
            isCompleted = currentContributed >= requiredAmount ||
                (parentOffering != null && parentOffering.completed);
        }

        if (itemIcon != null)
        {
            if (requiredItem != null && requiredItem.itemIcon != null)
            {
                itemIcon.gameObject.SetActive(true);
                itemIcon.sprite = requiredItem.itemIcon;
                itemIcon.color = isCompleted ? Color.white : new Color(1f, 1f, 1f, 0.85f);
            }
            else
            {
                itemIcon.gameObject.SetActive(false);
            }
        }

        bool isLightSlot = slotBackground != null && slotBackground.sprite != null &&
            (slotBackground.sprite.name.StartsWith("UI_Slot") || slotBackground.sprite.name.StartsWith("Comp_"));

        if (countText != null)
        {
            countText.color = isLightSlot ? new Color(0.22f, 0.10f, 0.03f, 1f) : new Color(0.95f, 0.92f, 0.86f, 1f);
            if (isCompleted)
            {
                countText.text = isLightSlot
                    ? $"<color=#166534><b>{requiredAmount}/{requiredAmount}</b></color>"
                    : $"<color=#55FF88>{requiredAmount}/{requiredAmount}</color>";
            }
            else
            {
                string curColor = currentContributed > 0
                    ? (isLightSlot ? "#B45309" : "#FFD700")
                    : (isLightSlot ? "#381A08" : "#FFFFFF");
                string sepReqColor = isLightSlot ? "#381A08" : "#D6D0C4";
                countText.text = $"<color={curColor}><b>{currentContributed}</b></color><color={sepReqColor}>/{requiredAmount}</color>";
            }
        }

        if (itemNameText != null && requiredItem != null)
        {
            string prefix = "";
            itemNameText.text = $"{prefix}{requiredItem.itemName}";
            if (isCompleted)
                itemNameText.color = new Color(0.35f, 1f, 0.55f);
            else if (requiredItem.isRare)
                itemNameText.color = new Color(1f, 0.82f, 0.35f);
            else
                itemNameText.color = new Color(0.85f, 0.88f, 0.95f);
        }

        if (checkmarkObj != null)
        {
            checkmarkObj.SetActive(isCompleted);
        }

        UpdateSlotBackgroundVisual(isHovered: false);
    }

    private void UpdateSlotBackgroundVisual(bool isHovered)
    {
        if (slotBackground != null)
        {
            bool usesGotySlot = slotBackground.sprite != null &&
                (slotBackground.sprite.name.StartsWith("UI_Slot") || slotBackground.sprite.name.StartsWith("Comp_"));
            if (usesGotySlot)
            {
                if (isCompleted)
                    slotBackground.color = new Color(0.84f, 1f, 0.86f, 1f);
                else if (isHovered)
                    slotBackground.color = new Color(1f, 0.96f, 0.80f, 1f);
                else if (currentContributed > 0)
                    slotBackground.color = new Color(1f, 0.95f, 0.82f, 1f);
                else if (requiredItem != null && requiredItem.isRare)
                    slotBackground.color = new Color(1f, 0.92f, 0.78f, 1f);
                else
                    slotBackground.color = Color.white;
            }
            else
            {
                if (isCompleted)
                    slotBackground.color = new Color(0.12f, 0.28f, 0.18f, 0.95f);
                else if (isHovered)
                    slotBackground.color = Color.Lerp(slotBackground.color, new Color(0.35f, 0.38f, 0.50f, 0.98f), 0.5f);
                else if (currentContributed > 0)
                    slotBackground.color = new Color(0.24f, 0.22f, 0.14f, 0.95f);
                else if (requiredItem != null && requiredItem.isRare)
                    slotBackground.color = new Color(0.26f, 0.18f, 0.12f, 0.95f);
                else
                    slotBackground.color = new Color(0.14f, 0.16f, 0.22f, 0.95f);
            }
        }

        if (outline != null)
        {
            if (isCompleted)
                outline.effectColor = new Color(0.3f, 0.9f, 0.4f, 0.8f);
            else if (isHovered)
                outline.effectColor = new Color(1.0f, 0.95f, 0.42f, 1f);
            else if (requiredItem != null && requiredItem.isRare)
                outline.effectColor = new Color(1f, 0.8f, 0.25f, 0.95f);
            else
                outline.effectColor = new Color(0.5f, 0.45f, 0.3f, 0.6f);
            outline.effectDistance = new Vector2(2f, -2f);
        }
    }

    /// <summary>
    /// Drag and Drop item from inventory slot onto this requirement slot.
    /// </summary>
    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        InventoryButton draggedButton = eventData.pointerDrag.GetComponent<InventoryButton>();
        if (draggedButton == null) return;

        TryContributeFromDrag(draggedButton);
    }

    private void TryContributeFromDrag(InventoryButton dragged)
    {
        if (parentOffering == null || requiredItem == null) return;

        if (parentOffering != null && !parentOffering.IsUnlocked())
        {
            StatueUI.Instance?.SetFeedback("<color=#FF6666>Cột mốc này đang bị khóa! Cần hoàn thành cột mốc trước đó.</color>");
            return;
        }

        if (isCompleted)
        {
            StatueUI.Instance?.SetFeedback("<color=#88FF88>Yêu cầu lễ vật này đã hoàn thành!</color>");
            return;
        }

        if (dragged.currentItem == null) return;

        if (!ItemContainer.IsItemMatch(dragged.currentItem, requiredItem))
        {
            StatueUI.Instance?.SetFeedback($"<color=#FF6666>Thần Linh từ chối vật phẩm này! Cần {requiredItem.itemName}.</color>");
            return;
        }

        int needed = requiredAmount - currentContributed;
        if (needed <= 0) return;

        ItemContainer container = dragged.SlotContainer;
        int slotIndex = dragged.SlotIndex;
        if (container == null || slotIndex < 0 || slotIndex >= container.itemSlots.Length) return;

        if (ProgressionManager.Instance == null)
        {
            Debug.LogWarning("[OfferingSlot] ProgressionManager.Instance is null; aborting drag contribution.");
            return;
        }

        ItemSlot sourceSlot = container.itemSlots[slotIndex];
        if (sourceSlot == null || !ItemContainer.IsItemMatch(sourceSlot.itemData, requiredItem) || sourceSlot.amount <= 0) return;

        int deposit = Mathf.Min(sourceSlot.amount, needed);
        if (deposit <= 0) return;

        // Deduct from player container slot
        bool shouldClearSelection = dragged.IsThisSlotSelected() && sourceSlot.amount <= deposit;
        sourceSlot.amount -= deposit;
        if (sourceSlot.amount <= 0)
        {
            sourceSlot.itemData = null;
            sourceSlot.amount = 0;
        }
        if (shouldClearSelection)
        {
            InventoryButton.ClearSelection();
        }
        container.NotifyChange();
        CurrentItemPanel.RefreshHotbar();
        PlayerStats.Instance?.SaveBackpack(false);

        // Apply contribution
        ApplyContribution(deposit);
    }

    /// <summary>
    /// Click directly on the requirement slot to contribute matching items from backpack.
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (isCompleted || parentOffering == null || requiredItem == null) return;
        if (ProgressionManager.Instance == null)
        {
            Debug.LogWarning("[OfferingSlot] ProgressionManager.Instance is null; aborting click contribution.");
            return;
        }

        if (parentOffering != null && !parentOffering.IsUnlocked())
        {
            StatueUI.Instance?.SetFeedback("<color=#FF6666>Cột mốc này đang bị khóa! Cần hoàn thành cột mốc trước đó.</color>");
            return;
        }

        ItemContainer backpack = StatueUI.Instance?.PlayerBackpack;
        if (backpack == null) return;

        int needed = requiredAmount - currentContributed;
        if (needed <= 0) return;

        int available = GetTotalItemCount(backpack, requiredItem);
        int deposit = 0;
        if (available > 0)
        {
            deposit = Mathf.Min(available, needed);
            backpack.RemoveItem(requiredItem, deposit);
            CurrentItemPanel.RefreshHotbar();
            PlayerStats.Instance?.SaveBackpack(false);
        }

        if (deposit < needed && HomeChest.Instance != null && HomeChest.Instance.chestContainer != null)
        {
            int chestAvail = GetTotalItemCount(HomeChest.Instance.chestContainer, requiredItem);
            if (chestAvail > 0)
            {
                int fromChest = Mathf.Min(chestAvail, needed - deposit);
                HomeChest.Instance.chestContainer.RemoveItem(requiredItem, fromChest);
                HomeChest.Instance.SaveChestData();
                deposit += fromChest;
            }
        }

        if (deposit <= 0)
        {
            StatueUI.Instance?.SetFeedback($"<color=#FFAA55>Bạn không có {requiredItem.itemName} trong ba lô hoặc Rương Nhà.</color>");
            return;
        }

        ApplyContribution(deposit);
    }

    public void ApplyContribution(int amount)
    {
        currentContributed += amount;

        if (ProgressionManager.Instance != null && parentOffering != null)
        {
            ProgressionManager.Instance.SetOfferingProgress(parentOffering.offeringKey, reqIndex, currentContributed);
        }

        UpdateVisuals();
        AudioManager.Instance?.PlayTradeSFX();

        if (StatueUI.Instance != null)
        {
            StatueUI.Instance.SetFeedback($"<color=#FFD700>Đã dâng {amount}x {requiredItem.itemName}! ({currentContributed}/{requiredAmount})</color>");
            StatueUI.Instance.CheckOfferingCompletion(parentOffering);
        }
    }

    private int GetTotalItemCount(ItemContainer container, ItemData item)
    {
        if (container == null || item == null || container.itemSlots == null) return 0;
        int count = 0;
        for (int i = 0; i < container.itemSlots.Length; i++)
        {
            if (container.itemSlots[i] != null && ItemContainer.IsItemMatch(container.itemSlots[i].itemData, item))
            {
                count += container.itemSlots[i].amount;
            }
        }
        return count;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isCompleted)
        {
            UpdateSlotBackgroundVisual(isHovered: true);
        }

        if (requiredItem != null)
        {
            ItemTooltipUI.EnsureInstance()?.Show(requiredItem, transform.position);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        UpdateSlotBackgroundVisual(isHovered: false);
        ItemTooltipUI.Instance?.Hide();
    }

    private void OnDisable()
    {
        ItemTooltipUI.Instance?.Hide();
    }
}
