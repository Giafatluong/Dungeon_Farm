using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using System;

public class InventoryButton : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IDropHandler,
    IPointerClickHandler,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [SerializeField] private Image itemIcon;
    [SerializeField] private TextMeshProUGUI itemAmount;
    [SerializeField] private Image slotBackground;

    [Header("Slot References (Serialized for Prefab Compatibility)")]
    [SerializeField] private Sprite emptySlotSprite;
    [SerializeField] private Sprite selectedSlotSprite;
    [SerializeField] private Sprite hoverSlotSprite;
    [SerializeField] private Sprite lockedSlotSprite;

    public ItemData currentItem;

    // Slot-specific selection tracking to prevent duplicate item conflicts
    public static InventoryButton selectedButton { get; private set; }
    public static ItemContainer selectedContainer { get; private set; }
    public static int selectedSlotIndex { get; private set; } = -1;

    private static ItemData _selectedItem;
    public static ItemData selectedItem
    {
        get => _selectedItem;
        set
        {
            _selectedItem = value;
            if (value == null)
            {
                selectedButton = null;
                selectedContainer = null;
                selectedSlotIndex = -1;
                OnItemSelected?.Invoke(null);
            }
        }
    }

    public static event Action<ItemData> OnItemSelected;

    private ItemContainer itemContainer;
    private int slotIndex = -1;
    private bool isHovered = false;
    private bool isLocked = false;

    private GameObject dragIcon;
    private RectTransform dragIconRect;
    private Canvas dragIconCanvas;
    private static readonly Vector3[] _dragCornerBuffer = new Vector3[4];
    private Canvas canvas;
    private Color defaultBgColor = Color.white;
    private bool defaultColorSaved = false;
    private Outline slotOutline;

    private GameObject waterBarRoot;
    private RectTransform waterFillRT;
    private Image waterFillImg;

    private static float lastGlobalSelectTime = -1f;

    // Accessible externally (ChestUI uses container/index for cross-container drops)
    public ItemContainer SlotContainer => itemContainer;
    public int SlotIndex => slotIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        selectedButton = null;
        selectedContainer = null;
        selectedSlotIndex = -1;
        _selectedItem = null;
        OnItemSelected = null;
        lastGlobalSelectTime = -1f;
    }

    private void Awake()
    {
        EnsureComponents();

        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            // Transition.None prevents Unity Selectable from fighting with our custom hover/selection colors
            btn.transition = Selectable.Transition.None;
            // OnPointerClick already handles click events (including Shift+Click for transfers).
            // Removing btn.onClick listener prevents double-invocation that causes instant deselection!
            btn.onClick.RemoveAllListeners();
        }

        FixTextLayout();

        if (currentItem == null)
        {
            if (itemIcon != null)
            {
                itemIcon.sprite = null;
                itemIcon.gameObject.SetActive(false);
            }
            if (itemAmount != null)
            {
                itemAmount.gameObject.SetActive(false);
            }
        }
    }

    private void OnEnable()
    {
        EnsureComponents();
        OnItemSelected += HandleItemSelected;
        PlayerStats.OnAnyWaterChanged += HandleWaterChanged;
        UpdateHighlight();
        UpdateWaterBar();
    }

    private void OnDisable()
    {
        OnItemSelected -= HandleItemSelected;
        PlayerStats.OnAnyWaterChanged -= HandleWaterChanged;
        isHovered = false;
        transform.localScale = Vector3.one;
        if (slotOutline != null)
        {
            slotOutline.enabled = false;
        }
        ItemTooltipUI.Instance?.Hide();
        if (dragIcon != null)
        {
            Destroy(dragIcon);
            dragIcon = null;
            dragIconRect = null;
            dragIconCanvas = null;
        }
    }

    private void EnsureComponents()
    {
        EnsureIcon();
        if (itemAmount == null)
        {
            itemAmount = GetComponentInChildren<TextMeshProUGUI>(true);
        }
        if (slotBackground == null)
        {
            slotBackground = GetComponent<Image>();
            if (slotBackground == null)
            {
                Transform bgT = transform.Find("Background");
                if (bgT != null) slotBackground = bgT.GetComponent<Image>();
            }
            if (slotBackground == null)
            {
                slotBackground = GetComponentInChildren<Image>(true);
            }
        }

        EnsureDefaultColor();
        EnsureOutline();

        // Clean up any lingering selection frames from previous versions
        Transform oldFrame = transform.Find("Selection_Border_Highlight");
        if (oldFrame != null)
        {
            Destroy(oldFrame.gameObject);
        }
    }

    private void EnsureDefaultColor()
    {
        if (!defaultColorSaved && slotBackground != null)
        {
            defaultBgColor = slotBackground.color;
            if (defaultBgColor.a < 0.05f) defaultBgColor = Color.white;
            defaultColorSaved = true;
        }
    }

    private void EnsureOutline()
    {
        if (slotOutline == null && slotBackground != null)
        {
            slotOutline = slotBackground.GetComponent<Outline>();
            if (slotOutline != null)
            {
                slotOutline.useGraphicAlpha = true;
                slotOutline.effectDistance = new Vector2(3f, -3f);
                slotOutline.enabled = false;
            }
        }
    }

    private void EnsureIcon()
    {
        if (itemIcon != null) return;
        Transform iconT = transform.Find("Icon");
        if (iconT == null) iconT = transform.Find("ItemIcon");
        if (iconT == null) iconT = transform.Find("Image");
        if (iconT != null) itemIcon = iconT.GetComponent<Image>();
    }

    private void FixTextLayout()
    {
        if (itemAmount != null)
        {
            itemAmount.transform.SetAsLastSibling();
        }
    }

    public void SetSlotData(ItemContainer container, int index)
    {
        itemContainer = container;
        slotIndex = index;
        UpdateHighlight();
    }

    public void SetCanvas(Canvas targetCanvas)
    {
        canvas = targetCanvas;
    }

    private void HandleItemSelected(ItemData selected)
    {
        UpdateHighlight();
    }

    public void SetLocked(bool locked)
    {
        isLocked = locked;
        UpdateHighlight();
    }

    public bool IsThisSlotSelected()
    {
        if (currentItem == null) return false;
        if (selectedButton != null && selectedButton == this) return true;
        if (selectedContainer != null && itemContainer != null &&
            selectedContainer == itemContainer && selectedSlotIndex == slotIndex && selectedSlotIndex >= 0)
        {
            return true;
        }
        return false;
    }

    /// <summary>
    /// Updates visuals purely via Outline and background tint (similar to OfferingSlot).
    /// Does NOT swap sprites or use separate hover assets, keeping size and inner cavity identical.
    /// </summary>
    public void UpdateHighlight()
    {
        EnsureComponents();
        if (slotBackground == null) return;

        bool isSelected = IsThisSlotSelected();

        // Kích thước 1.0x cố định tuyệt đối, không đổi kích thước khi hover hay click
        transform.localScale = Vector3.one;
        if (itemIcon != null)
        {
            itemIcon.transform.localScale = Vector3.one;
        }

        if (isLocked)
        {
            if (lockedSlotSprite != null) { slotBackground.sprite = lockedSlotSprite; slotBackground.type = Image.Type.Sliced; }
            if (slotOutline != null) slotOutline.enabled = false;
            slotBackground.color = lockedSlotSprite != null ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.85f);
            return;
        }

        if (isSelected)
        {
            if (selectedSlotSprite != null) { slotBackground.sprite = selectedSlotSprite; slotBackground.type = Image.Type.Sliced; }
            // Trạng thái Đang Chọn: Viền vàng hổ phách nổi bật (3.5px) + nền ánh vàng ấm nhẹ
            if (slotOutline != null)
            {
                slotOutline.enabled = selectedSlotSprite == null;
                slotOutline.effectColor = isHovered 
                    ? new Color(1.0f, 1.0f, 0.50f, 1.0f)   // Hover khi đang chọn: vàng sáng chói
                    : new Color(1.0f, 0.82f, 0.25f, 1.0f);  // Đang chọn: vàng hổ phách
                slotOutline.effectDistance = new Vector2(3.5f, -3.5f);
            }
            slotBackground.color = selectedSlotSprite != null
                ? Color.white
                : (isHovered ? new Color(1.0f, 0.98f, 0.82f, 1.0f) : new Color(1.0f, 0.95f, 0.78f, 1.0f));
        }
        else if (isHovered)
        {
            if (hoverSlotSprite != null) { slotBackground.sprite = hoverSlotSprite; slotBackground.type = Image.Type.Sliced; }
            // Trạng thái Hover: Viền vàng kim rực rỡ (3px) + Nền slot sáng bừng lên rõ rệt tạo cảm giác chuột đang ở đó
            if (slotOutline != null)
            {
                slotOutline.enabled = hoverSlotSprite == null;
                slotOutline.effectColor = new Color(1.0f, 0.95f, 0.42f, 1.0f); // Vàng kim sáng rực rõ nét
                slotOutline.effectDistance = new Vector2(3f, -3f);
            }
            Color brightBg = new Color(
                Mathf.Min(1f, defaultBgColor.r * 1.25f + 0.15f),
                Mathf.Min(1f, defaultBgColor.g * 1.25f + 0.15f),
                Mathf.Min(1f, defaultBgColor.b * 1.25f + 0.10f),
                defaultBgColor.a
            );
            slotBackground.color = hoverSlotSprite != null ? Color.white : Color.Lerp(defaultBgColor, brightBg, 0.85f);
        }
        else
        {
            if (emptySlotSprite != null) { slotBackground.sprite = emptySlotSprite; slotBackground.type = Image.Type.Sliced; }
            // Trạng thái Bình thường: Tắt viền, màu nền gốc mặc định
            if (slotOutline != null)
            {
                slotOutline.enabled = false;
            }
            slotBackground.color = defaultBgColor;
        }
    }

    public void BindComponents(Image icon, TextMeshProUGUI amount)
    {
        itemIcon = icon;
        itemAmount = amount;
        FixTextLayout();
    }

    public void SetItem(ItemData itemData, int amount)
    {
        currentItem = itemData;

        EnsureIcon();

        if (itemAmount == null)
        {
            itemAmount = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (itemIcon != null)
        {
            itemIcon.gameObject.SetActive(true);
            itemIcon.sprite = itemData.itemIcon;
            itemIcon.type = Image.Type.Simple;
            itemIcon.preserveAspect = true;
            itemIcon.color = Color.white;
        }

        if (itemAmount != null)
        {
            if (itemData.isStackable)
            {
                FixTextLayout();
                itemAmount.gameObject.SetActive(true);
                itemAmount.text = amount.ToString();
            }
            else
            {
                itemAmount.gameObject.SetActive(false);
            }
        }

        if (IsThisSlotSelected())
        {
            _selectedItem = itemData;
        }

        UpdateWaterBar();
        UpdateHighlight();
    }

    public void ClearItem()
    {
        if (IsThisSlotSelected())
        {
            ClearSelection();
        }

        currentItem = null;
        ItemTooltipUI.Instance?.Hide();
        UpdateWaterBar();

        EnsureIcon();
        if (itemAmount == null)
        {
            itemAmount = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (itemIcon != null)
        {
            itemIcon.sprite = null;
            itemIcon.gameObject.SetActive(false);
        }

        if (itemAmount != null)
        {
            itemAmount.gameObject.SetActive(false);
        }

        UpdateHighlight();
    }

    private void HandleWaterChanged(int _, int __)
    {
        UpdateWaterBar();
    }

    public void UpdateWaterBar()
    {
        UpdateWaterMeter(transform, ref waterBarRoot, ref waterFillRT, ref waterFillImg, currentItem, yOffset: 8f, height: 5.5f, horizontalMarginPercent: 0.14f);
    }

    /// <summary>
    /// Shared helper rendering a crisp slim blue water meter bar beneath a WateringCan icon.
    /// Lazily instantiates the UI bar only on slots holding a WateringCan.
    /// </summary>
    public static void UpdateWaterMeter(
        Transform parent,
        ref GameObject barRoot,
        ref RectTransform fillRT,
        ref Image fillImg,
        ItemData item,
        float yOffset = 8f,
        float height = 5.5f,
        float horizontalMarginPercent = 0.14f)
    {
        bool isWateringCan = item != null && item.itemType == ItemData.ItemType.Tool && item.toolType == ItemData.ToolType.WateringCan;
        if (!isWateringCan)
        {
            if (barRoot != null && barRoot.activeSelf) barRoot.SetActive(false);
            return;
        }

        if (barRoot == null && parent != null)
        {
            barRoot = new GameObject("WaterMeterBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            barRoot.layer = parent.gameObject.layer;
            barRoot.transform.SetParent(parent, false);

            RectTransform barRT = barRoot.GetComponent<RectTransform>();
            barRT.anchorMin = new Vector2(horizontalMarginPercent, 0f);
            barRT.anchorMax = new Vector2(1f - horizontalMarginPercent, 0f);
            barRT.pivot = new Vector2(0.5f, 0f);
            barRT.anchoredPosition = new Vector2(0f, yOffset);
            barRT.sizeDelta = new Vector2(0f, height);

            Image trackImg = barRoot.GetComponent<Image>();
            trackImg.color = new Color(0.06f, 0.10f, 0.18f, 0.92f);
            trackImg.raycastTarget = false;

            GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.layer = parent.gameObject.layer;
            fillArea.transform.SetParent(barRoot.transform, false);
            RectTransform areaRT = fillArea.GetComponent<RectTransform>();
            areaRT.anchorMin = Vector2.zero;
            areaRT.anchorMax = Vector2.one;
            areaRT.offsetMin = new Vector2(1f, 1f);
            areaRT.offsetMax = new Vector2(-1f, -1f);

            GameObject fillGO = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGO.layer = parent.gameObject.layer;
            fillGO.transform.SetParent(fillArea.transform, false);
            fillRT = fillGO.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = Vector2.one;
            fillRT.offsetMin = Vector2.zero;
            fillRT.offsetMax = Vector2.zero;

            fillImg = fillGO.GetComponent<Image>();
            fillImg.raycastTarget = false;
        }

        if (barRoot == null) return;
        barRoot.SetActive(true);
        barRoot.transform.SetAsLastSibling();

        PlayerStats ps = PlayerStats.Instance;
        int cur = ps != null ? ps.currentWater : 0;
        int cap = item is ToolData td
            ? td.GetEffectiveWaterCapacity()
            : (ps != null ? Mathf.Max(1, ps.maxWater) : Mathf.Max(20, 20 * Mathf.Max(1, item.toolTier)));
        float ratio = cap > 0 ? Mathf.Clamp01((float)cur / cap) : 0f;

        if (fillRT != null)
        {
            fillRT.anchorMax = new Vector2(ratio, 1f);
            fillRT.gameObject.SetActive(ratio > 0.001f);
        }
        if (fillImg != null)
        {
            fillImg.color = ratio <= 0.25f
                ? new Color(0.20f, 0.58f, 0.96f, 1f)
                : new Color(0.22f, 0.80f, 1.0f, 1f);
        }
    }

    public static void ClearSelection()
    {
        selectedButton = null;
        selectedContainer = null;
        selectedSlotIndex = -1;
        _selectedItem = null;
        OnItemSelected?.Invoke(null);
    }

    public void SelectItem()
    {
        if (currentItem == null)
        {
            // Clicking an empty slot clears active selection
            if (selectedButton != null || selectedSlotIndex >= 0 || _selectedItem != null)
            {
                ClearSelection();
            }
            return;
        }

        if (Time.unscaledTime - lastGlobalSelectTime < 0.08f)
            return;
        lastGlobalSelectTime = Time.unscaledTime;

        if (IsThisSlotSelected())
        {
            // Click already selected slot again -> Deselect
            ClearSelection();
        }
        else
        {
            // Select this specific slot instance
            selectedButton = this;
            selectedContainer = itemContainer;
            selectedSlotIndex = slotIndex;
            _selectedItem = currentItem;
            OnItemSelected?.Invoke(currentItem);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            // Shift + LeftClick quick transfer to Chest or Loot UI (standard muscle memory)
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                if (ChestUI.Instance != null && ChestUI.Instance.IsOpen && itemContainer != null)
                {
                    ChestUI.QuickTransfer(itemContainer, slotIndex);
                    return;
                }
                else if (LootUI.Instance != null && LootUI.Instance.IsOpen && itemContainer != null)
                {
                    LootUI.QuickTransfer(itemContainer, slotIndex);
                    return;
                }
            }

            SelectItem();
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (ChestUI.Instance != null && ChestUI.Instance.IsOpen && itemContainer != null)
            {
                ChestUI.QuickTransfer(itemContainer, slotIndex);
            }
            else if (LootUI.Instance != null && LootUI.Instance.IsOpen && itemContainer != null)
            {
                LootUI.QuickTransfer(itemContainer, slotIndex);
            }
            else if (InventoryPanel.Instance != null && InventoryPanel.Instance.gameObject.activeInHierarchy && itemContainer != null && currentItem != null)
            {
                if (PlayerEquipmentManager.CanEquip(currentItem, out _))
                {
                    bool ok = PlayerEquipmentManager.TryEquipFromContainer(itemContainer, slotIndex, out string msg);
                    InventoryPanel.Instance.ShowCharacterSheetFeedback(msg, !ok);
                    InventoryPanel.Instance.RefreshCharacterSheet();
                }
                else if (currentItem is FoodData || currentItem.itemType == ItemData.ItemType.Food || currentItem.itemType == ItemData.ItemType.Produce)
                {
                    if (PlayerStats.Instance != null && PlayerStats.Instance.Eat(currentItem))
                    {
                        InventoryPanel.Instance.ShowCharacterSheetFeedback($"Đã ăn: {currentItem.itemName}");
                        InventoryPanel.Instance.RefreshCharacterSheet();
                    }
                    else
                    {
                        InventoryPanel.Instance.ShowCharacterSheetFeedback("Đã no & đầy máu/thể lực!", isError: true);
                    }
                }
            }
            else if (!InventoryController.IsAnyModalOpen() && itemContainer != null && currentItem != null)
            {
                // Quick-equip or quick-eat directly from Hotbar outside combat/modals
                if (PlayerEquipmentManager.CanEquip(currentItem, out _))
                {
                    if (PlayerEquipmentManager.TryEquipFromContainer(itemContainer, slotIndex, out string msg) && PlayerStats.Instance != null)
                    {
                        DamagePopupManager.ShowText(PlayerStats.Instance.transform.position + Vector3.up * 1.1f, msg, new Color(0.55f, 0.95f, 0.65f), 1.8f);
                    }
                }
                else if (currentItem is FoodData || currentItem.itemType == ItemData.ItemType.Food)
                {
                    if (PlayerStats.Instance != null && PlayerStats.Instance.Eat(currentItem))
                    {
                        DamagePopupManager.ShowText(PlayerStats.Instance.transform.position + Vector3.up * 1.1f, $"Đã ăn: {currentItem.itemName}", new Color(0.45f, 0.95f, 0.60f), 1.8f);
                    }
                }
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateHighlight();
        if (currentItem != null && dragIcon == null)
        {
            ItemTooltipUI.EnsureInstance()?.Show(currentItem, transform.position);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        UpdateHighlight();
        ItemTooltipUI.Instance?.Hide();
    }

    private ScrollRect parentScrollRect;

    public void OnBeginDrag(PointerEventData eventData)
    {
        ItemTooltipUI.Instance?.Hide();

        if (currentItem == null || itemIcon == null || itemIcon.sprite == null)
        {
            if (parentScrollRect == null) parentScrollRect = GetComponentInParent<ScrollRect>();
            if (parentScrollRect != null) parentScrollRect.OnBeginDrag(eventData);
            return;
        }

        if (dragIcon != null)
        {
            Destroy(dragIcon);
            dragIcon = null;
            dragIconRect = null;
            dragIconCanvas = null;
        }

        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
            canvas = DungeonUIAssetHelper.GetMainScreenCanvas();

        if (canvas == null)
            return;

        Canvas targetCanvas = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;

        dragIcon = new GameObject("DragIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dragIcon.layer = targetCanvas.gameObject.layer;
        dragIcon.transform.SetParent(targetCanvas.transform, false);
        dragIcon.transform.SetAsLastSibling();

        Image image = dragIcon.GetComponent<Image>();
        image.sprite = itemIcon.sprite;
        image.color = new Color(itemIcon.color.r, itemIcon.color.g, itemIcon.color.b, 0.92f);
        image.preserveAspect = true;
        image.raycastTarget = false;

        dragIconRect = dragIcon.GetComponent<RectTransform>();
        dragIconRect.anchorMin = new Vector2(0.5f, 0.5f);
        dragIconRect.anchorMax = new Vector2(0.5f, 0.5f);
        dragIconRect.pivot = new Vector2(0.5f, 0.5f);
        dragIconRect.localScale = Vector3.one;
        dragIconRect.localRotation = Quaternion.identity;

        Vector2 targetSize = new Vector2(48f, 48f);
        RectTransform iconRect = itemIcon.rectTransform;
        RectTransform canvasRect = targetCanvas.transform as RectTransform;
        if (iconRect != null && canvasRect != null)
        {
            iconRect.GetWorldCorners(_dragCornerBuffer);
            Vector3 bottomLeft = canvasRect.InverseTransformPoint(_dragCornerBuffer[0]);
            Vector3 topRight = canvasRect.InverseTransformPoint(_dragCornerBuffer[2]);
            float w = Mathf.Abs(topRight.x - bottomLeft.x);
            float h = Mathf.Abs(topRight.y - bottomLeft.y);
            if (w > 1f && h > 1f)
            {
                targetSize = new Vector2(Mathf.Clamp(w, 24f, 96f), Mathf.Clamp(h, 24f, 96f));
            }
            else if (iconRect.rect.width > 1f && iconRect.rect.height > 1f)
            {
                targetSize = new Vector2(Mathf.Clamp(iconRect.rect.width, 24f, 96f), Mathf.Clamp(iconRect.rect.height, 24f, 96f));
            }
        }
        else if (iconRect != null && iconRect.rect.width > 1f && iconRect.rect.height > 1f)
        {
            targetSize = new Vector2(Mathf.Clamp(iconRect.rect.width, 24f, 96f), Mathf.Clamp(iconRect.rect.height, 24f, 96f));
        }

        dragIconRect.sizeDelta = targetSize;
        dragIconCanvas = targetCanvas;
        UpdateDragIconPosition(eventData);
    }

    private void UpdateDragIconPosition(PointerEventData eventData)
    {
        if (dragIcon == null) return;

        RectTransform canvasRect = dragIconCanvas != null ? dragIconCanvas.transform as RectTransform : null;
        Camera cam = (dragIconCanvas != null && dragIconCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? dragIconCanvas.worldCamera
            : null;

        if (dragIconRect != null && canvasRect != null &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, eventData.position, cam, out Vector2 localPoint))
        {
            dragIconRect.anchoredPosition = localPoint;
        }
        else
        {
            dragIcon.transform.position = eventData.position;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (dragIcon == null)
        {
            if (parentScrollRect != null) parentScrollRect.OnDrag(eventData);
            return;
        }

        UpdateDragIconPosition(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (dragIcon != null)
        {
            Destroy(dragIcon);
            dragIcon = null;
            dragIconRect = null;
            dragIconCanvas = null;
        }
        else if (parentScrollRect != null)
        {
            parentScrollRect.OnEndDrag(eventData);
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        InventoryButton draggedButton =
            eventData.pointerDrag?.GetComponent<InventoryButton>();

        if (draggedButton == null || draggedButton == this)
            return;

        if (draggedButton.SlotContainer == null || itemContainer == null)
            return;

        // Same container -> swap or merge stack
        if (draggedButton.SlotContainer == itemContainer)
        {
            bool wasDraggedSelected = draggedButton.IsThisSlotSelected();
            bool wasTargetSelected = this.IsThisSlotSelected();

            itemContainer.SwapSlots(draggedButton.SlotIndex, slotIndex);

            // Follow selection smoothly across swap vs stack merge
            ItemSlot targetAfter = (itemContainer.itemSlots != null && slotIndex >= 0 && slotIndex < itemContainer.itemSlots.Length) ? itemContainer.itemSlots[slotIndex] : null;
            ItemSlot dragAfter = (itemContainer.itemSlots != null && draggedButton.SlotIndex >= 0 && draggedButton.SlotIndex < itemContainer.itemSlots.Length) ? itemContainer.itemSlots[draggedButton.SlotIndex] : null;
            bool mergedIntoTarget = dragAfter == null || dragAfter.itemData == null || dragAfter.amount <= 0;

            if (wasDraggedSelected)
            {
                if (targetAfter != null && targetAfter.itemData != null)
                {
                    _selectedItem = targetAfter.itemData;
                    selectedContainer = itemContainer;
                    selectedSlotIndex = slotIndex;
                    selectedButton = this;
                }
                else
                {
                    ClearSelection();
                }
            }
            else if (wasTargetSelected)
            {
                if (mergedIntoTarget)
                {
                    _selectedItem = targetAfter != null ? targetAfter.itemData : null;
                    selectedContainer = _selectedItem != null ? itemContainer : null;
                    selectedSlotIndex = _selectedItem != null ? slotIndex : -1;
                    selectedButton = _selectedItem != null ? this : null;
                }
                else
                {
                    _selectedItem = dragAfter != null ? dragAfter.itemData : null;
                    selectedContainer = _selectedItem != null ? itemContainer : null;
                    selectedSlotIndex = _selectedItem != null ? draggedButton.SlotIndex : -1;
                    selectedButton = _selectedItem != null ? draggedButton : null;
                }
            }
            UpdateHighlight();
            draggedButton.UpdateHighlight();
            OnItemSelected?.Invoke(_selectedItem);

            if (HomeChest.Instance != null && itemContainer == HomeChest.Instance.chestContainer)
            {
                HomeChest.Instance.SaveChestData();
            }
            else if (PlacedChest.ActiveOpenChest != null && itemContainer == PlacedChest.ActiveOpenChest.chestContainer)
            {
                PlacedChest.ActiveOpenChest.SaveChestData();
            }
            else
            {
                PlayerStats.Instance?.SaveBackpack(false);
            }
        }
        else
        {
            // Different container -> cross-container transfer (Chest <-> Backpack)
            ChestUI.TransferItem(
                draggedButton.SlotContainer, draggedButton.SlotIndex,
                itemContainer, slotIndex
            );
        }
    }
}
