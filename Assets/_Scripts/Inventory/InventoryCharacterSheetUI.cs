using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Attached to InventoryPanel at runtime to display the Character Sheet,
/// live PlayerStats breakdown, 4 Equipment Slots (Weapon, Tool, Armor, Accessory),
/// and quick Crafting / Sort buttons cleanly above the Hotbar & Backpack grids.
/// </summary>
public class InventoryCharacterSheetUI : MonoBehaviour
{
    private InventoryPanel ownerPanel;
    private RectTransform panelRT;
    private RectTransform bodyRT;
    private RectTransform sheetRootRT;

    private TMP_FontAsset uiFont;
    private TextMeshProUGUI headerBadgeText;
    private TextMeshProUGUI statsLeftText;
    private TextMeshProUGUI statsRightText;
    private TextMeshProUGUI feedbackText;

    private readonly Dictionary<EquipmentSlotKind, EquipSlotWidget> slotWidgets = new Dictionary<EquipmentSlotKind, EquipSlotWidget>();
    private float feedbackClearTime;
    private bool layoutInitialized = false;

    private class EquipSlotWidget
    {
        public EquipmentSlotKind kind;
        public string label;
        public Image bgImage;
        public Image iconImage;
        public TextMeshProUGUI titleText;
        public Button button;
        public GameObject waterBarRoot;
        public RectTransform waterFillRT;
        public Image waterFillImg;
    }

    public void Initialize(InventoryPanel panel)
    {
        ownerPanel = panel;
        if (!layoutInitialized)
        {
            BuildCharacterSheetLayout();
        }
        Refresh();
    }

    private void OnEnable()
    {
        PlayerEquipmentManager.OnEquipmentChanged += Refresh;
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.OnStaminaChanged += OnStaminaChanged;
            PlayerStats.Instance.OnWaterChanged += OnWaterChanged;
        }
        Refresh();
    }

    private void OnDisable()
    {
        PlayerEquipmentManager.OnEquipmentChanged -= Refresh;
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.OnStaminaChanged -= OnStaminaChanged;
            PlayerStats.Instance.OnWaterChanged -= OnWaterChanged;
        }
    }

    private void Update()
    {
        FitPanelToCanvasBounds();
        if (feedbackText != null && !string.IsNullOrEmpty(feedbackText.text) && Time.unscaledTime >= feedbackClearTime)
        {
            feedbackText.text = "";
        }
    }

    private void FitPanelToCanvasBounds()
    {
        if (panelRT == null) return;
        Canvas rootCanvas = ownerPanel != null ? ownerPanel.GetComponentInParent<Canvas>() : null;
        if (rootCanvas == null) return;
        RectTransform cRT = rootCanvas.GetComponent<RectTransform>();
        if (cRT == null || cRT.rect.width < 100f || cRT.rect.height < 100f) return;

        float sx = (cRT.rect.width - 36f) / 1320f;
        float sy = (cRT.rect.height - 36f) / 680f;
        float s = Mathf.Clamp(Mathf.Min(sx, sy), 0.68f, 1f);
        if (Mathf.Abs(panelRT.localScale.x - s) > 0.005f)
        {
            panelRT.localScale = new Vector3(s, s, 1f);
        }
    }

    private void OnStaminaChanged(int cur, int max) => Refresh();
    private void OnWaterChanged(int cur, int max) => Refresh();

    public void ShowFeedback(string message, bool isError = false)
    {
        if (feedbackText == null) return;
        feedbackText.color = isError ? new Color(0.82f, 0.22f, 0.18f) : new Color(0.14f, 0.62f, 0.24f);
        feedbackText.text = message;
        feedbackClearTime = Time.unscaledTime + 2.6f;
    }

    private void BuildCharacterSheetLayout()
    {
        layoutInitialized = true;
        uiFont = FindFont();
        panelRT = ownerPanel.GetComponent<RectTransform>();

        // Expand InventoryPanel vertically to host Top Title + Character Sheet + Equipment cleanly above the 11-column grid
        if (panelRT != null)
        {
            panelRT.sizeDelta = new Vector2(1320f, 680f);
        }

        // Shift Inventory_Body into the lower 380px so HotbarGrid + BackpackGrid keep exact 1264px width
        Transform bodyTrans = ownerPanel.transform.Find("Inventory_Body");
        if (bodyTrans != null)
        {
            bodyRT = bodyTrans.GetComponent<RectTransform>();
            if (bodyRT != null)
            {
                bodyRT.anchorMin = Vector2.zero;
                bodyRT.anchorMax = Vector2.one;
                bodyRT.offsetMin = new Vector2(28f, 20f);
                bodyRT.offsetMax = new Vector2(-28f, -280f);
            }
        }

        // Wire existing UtilityCard_Craft if present, though we also show an explicit Craft button in CharacterSheet
        Transform craftCard = ownerPanel.transform.Find("Inventory_Body/Inventory_Utility_Bar/UtilityList/UtilityCard_Craft");
        if (craftCard != null)
        {
            Button cb = craftCard.GetComponent<Button>();
            if (cb != null)
            {
                cb.onClick.RemoveAllListeners();
                cb.onClick.AddListener(OpenCraftingFromInventory);
            }
        }

        // Unify header bar: hide any duplicate scene header title text if present, and build a crisp dark-wood header plaque
        Transform oldHeaderTitle = ownerPanel.transform.Find("TopHeaderBar/HeaderTitle") ?? ownerPanel.transform.Find("TopHeaderBar/Title");
        if (oldHeaderTitle != null) oldHeaderTitle.gameObject.SetActive(false);

        GameObject headerPlaque = CreateUIObject("SheetHeaderPlaque", ownerPanel.transform);
        RectTransform hpRT = headerPlaque.GetComponent<RectTransform>();
        hpRT.anchorMin = new Vector2(0f, 1f);
        hpRT.anchorMax = new Vector2(1f, 1f);
        hpRT.pivot = new Vector2(0.5f, 1f);
        hpRT.anchoredPosition = new Vector2(-24f, -10f);
        hpRT.sizeDelta = new Vector2(-104f, 38f);
        Image hpBg = headerPlaque.AddComponent<Image>();
        ApplySpriteOrColor(hpBg, "Panel_WoodDark_9Slice", Color.white);
        hpBg.raycastTarget = false;

        TextMeshProUGUI topTitle = CreateText("SheetTopTitle", headerPlaque.transform, "TÚI ĐỒ & TRANG BỊ NHÂN VẬT", 18.5f, FontStyles.Bold, new Color(1f, 0.92f, 0.72f), TextAlignmentOptions.MidlineLeft);
        RectTransform ttRT = topTitle.GetComponent<RectTransform>();
        ttRT.anchorMin = Vector2.zero;
        ttRT.anchorMax = Vector2.one;
        ttRT.offsetMin = new Vector2(18f, 2f);
        ttRT.offsetMax = new Vector2(-18f, -2f);

        // Build CharacterSheetPanel below Header Plaque (y: -54, height: 220)
        GameObject sheetGO = CreateUIObject("CharacterSheetPanel", ownerPanel.transform);
        sheetRootRT = sheetGO.GetComponent<RectTransform>();
        sheetRootRT.anchorMin = new Vector2(0f, 1f);
        sheetRootRT.anchorMax = new Vector2(1f, 1f);
        sheetRootRT.pivot = new Vector2(0.5f, 1f);
        sheetRootRT.anchoredPosition = new Vector2(0f, -54f);
        sheetRootRT.sizeDelta = new Vector2(-56f, 220f);

        // 1. Left Card: Character Portrait & 4 Equipment Slots (width 536)
        GameObject equipCard = CreateUIObject("EquipmentCard", sheetGO.transform);
        RectTransform eqRT = equipCard.GetComponent<RectTransform>();
        eqRT.anchorMin = new Vector2(0f, 0f);
        eqRT.anchorMax = new Vector2(0f, 1f);
        eqRT.pivot = new Vector2(0f, 0.5f);
        eqRT.anchoredPosition = Vector2.zero;
        eqRT.sizeDelta = new Vector2(536f, 0f);
        Image eqBg = equipCard.AddComponent<Image>();
        ApplySpriteOrColor(eqBg, "Panel_WoodDark_9Slice", Color.white);

        // Portrait Frame
        GameObject portraitBox = CreateUIObject("PortraitBox", equipCard.transform);
        RectTransform pBoxRT = portraitBox.GetComponent<RectTransform>();
        pBoxRT.anchorMin = new Vector2(0f, 0.5f);
        pBoxRT.anchorMax = new Vector2(0f, 0.5f);
        pBoxRT.anchoredPosition = new Vector2(68f, 14f);
        pBoxRT.sizeDelta = new Vector2(102f, 110f);
        Image pBoxBg = portraitBox.AddComponent<Image>();
        ApplySpriteOrColor(pBoxBg, "Panel_Parchment_9Slice", Color.white);

        GameObject portraitImgGO = CreateUIObject("Avatar", portraitBox.transform);
        RectTransform pImgRT = portraitImgGO.GetComponent<RectTransform>();
        pImgRT.anchorMin = Vector2.zero;
        pImgRT.anchorMax = Vector2.one;
        pImgRT.offsetMin = new Vector2(8f, 8f);
        pImgRT.offsetMax = new Vector2(-8f, -8f);
        Image pImg = portraitImgGO.AddComponent<Image>();
        pImg.preserveAspect = true;
        Sprite avatarSp = DungeonUIAssetHelper.FindSprite("Avatar_SproutSpirit") ?? DungeonUIAssetHelper.FindSprite("Player_6");
        if (avatarSp != null) pImg.sprite = avatarSp;

        headerBadgeText = CreateText("RoleBadge", equipCard.transform, "Ngày 1", 12.5f, FontStyles.Bold, new Color(1f, 0.92f, 0.72f), TextAlignmentOptions.Center);
        RectTransform hbRT = headerBadgeText.GetComponent<RectTransform>();
        hbRT.anchorMin = new Vector2(0f, 0f);
        hbRT.anchorMax = new Vector2(0f, 0f);
        hbRT.anchoredPosition = new Vector2(68f, 28f);
        hbRT.sizeDelta = new Vector2(114f, 40f);

        TextMeshProUGUI eqHeader = CreateText("EquipHeader", equipCard.transform, "TRANG BỊ", 14f, FontStyles.Bold, new Color(1f, 0.90f, 0.62f), TextAlignmentOptions.MidlineLeft);
        RectTransform ehRT = eqHeader.GetComponent<RectTransform>();
        ehRT.anchorMin = new Vector2(0f, 1f);
        ehRT.anchorMax = new Vector2(1f, 1f);
        ehRT.pivot = new Vector2(0.5f, 1f);
        ehRT.anchoredPosition = new Vector2(58f, -14f);
        ehRT.sizeDelta = new Vector2(-156f, 22f);

        GameObject eqRow = CreateUIObject("EquipRow", equipCard.transform);
        RectTransform eqRowRT = eqRow.GetComponent<RectTransform>();
        eqRowRT.anchorMin = new Vector2(0f, 0f);
        eqRowRT.anchorMax = new Vector2(1f, 1f);
        eqRowRT.offsetMin = new Vector2(134f, 36f);
        eqRowRT.offsetMax = new Vector2(-18f, -44f);
        HorizontalLayoutGroup eqHlg = eqRow.AddComponent<HorizontalLayoutGroup>();
        eqHlg.spacing = 10f;
        eqHlg.childControlWidth = true;
        eqHlg.childControlHeight = true;
        eqHlg.childForceExpandWidth = true;
        eqHlg.childForceExpandHeight = true;

        CreateEquipmentSlot(eqRow.transform, EquipmentSlotKind.Weapon, "Vũ Khí");
        CreateEquipmentSlot(eqRow.transform, EquipmentSlotKind.Tool, "Công Cụ");
        CreateEquipmentSlot(eqRow.transform, EquipmentSlotKind.Armor, "Giáp");
        CreateEquipmentSlot(eqRow.transform, EquipmentSlotKind.Accessory, "Phụ Kiện");

        feedbackText = CreateText("EquipFeedback", equipCard.transform, "", 12f, FontStyles.Bold, new Color(0.55f, 0.95f, 0.58f), TextAlignmentOptions.Center);
        feedbackText.textWrappingMode = TextWrappingModes.NoWrap;
        feedbackText.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform fbRT = feedbackText.GetComponent<RectTransform>();
        fbRT.anchorMin = new Vector2(0f, 0f);
        fbRT.anchorMax = new Vector2(1f, 0f);
        fbRT.pivot = new Vector2(0.5f, 0f);
        fbRT.anchoredPosition = new Vector2(58f, 12f);
        fbRT.sizeDelta = new Vector2(-156f, 20f);

        // 2. Middle Card: Concise Live PlayerStats (18px parchment padding)
        GameObject statsCard = CreateUIObject("StatsCard", sheetGO.transform);
        RectTransform scRT = statsCard.GetComponent<RectTransform>();
        scRT.anchorMin = new Vector2(0f, 0f);
        scRT.anchorMax = new Vector2(1f, 1f);
        scRT.offsetMin = new Vector2(548f, 0f);
        scRT.offsetMax = new Vector2(-224f, 0f);
        Image scBg = statsCard.AddComponent<Image>();
        ApplySpriteOrColor(scBg, "Panel_Parchment_9Slice", Color.white);

        TextMeshProUGUI statsTitle = CreateText("StatsTitle", statsCard.transform, "CHỈ SỐ NHÂN VẬT", 14.5f, FontStyles.Bold, new Color(0.24f, 0.12f, 0.04f), TextAlignmentOptions.MidlineLeft);
        RectTransform sttRT = statsTitle.GetComponent<RectTransform>();
        sttRT.anchorMin = new Vector2(0f, 1f);
        sttRT.anchorMax = new Vector2(1f, 1f);
        sttRT.pivot = new Vector2(0.5f, 1f);
        sttRT.anchoredPosition = new Vector2(0f, -14f);
        sttRT.sizeDelta = new Vector2(-36f, 24f);

        statsLeftText = CreateText("StatsLeft", statsCard.transform, "", 14f, FontStyles.Normal, new Color(0.16f, 0.10f, 0.05f), TextAlignmentOptions.TopLeft);
        statsLeftText.lineSpacing = 8f;
        statsLeftText.enableAutoSizing = true;
        statsLeftText.fontSizeMin = 11f;
        statsLeftText.fontSizeMax = 14f;
        statsLeftText.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform slRT = statsLeftText.GetComponent<RectTransform>();
        slRT.anchorMin = new Vector2(0f, 0f);
        slRT.anchorMax = new Vector2(0.48f, 1f);
        slRT.offsetMin = new Vector2(18f, 16f);
        slRT.offsetMax = new Vector2(-6f, -44f);

        statsRightText = CreateText("StatsRight", statsCard.transform, "", 14f, FontStyles.Normal, new Color(0.16f, 0.10f, 0.05f), TextAlignmentOptions.TopLeft);
        statsRightText.lineSpacing = 8f;
        statsRightText.enableAutoSizing = true;
        statsRightText.fontSizeMin = 11f;
        statsRightText.fontSizeMax = 14f;
        statsRightText.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform srRT = statsRightText.GetComponent<RectTransform>();
        srRT.anchorMin = new Vector2(0.48f, 0f);
        srRT.anchorMax = new Vector2(1f, 1f);
        srRT.offsetMin = new Vector2(6f, 16f);
        srRT.offsetMax = new Vector2(-18f, -44f);

        // 3. Right Card: Utility Buttons (16px wood padding)
        GameObject utilCard = CreateUIObject("UtilityCard", sheetGO.transform);
        RectTransform ucRT = utilCard.GetComponent<RectTransform>();
        ucRT.anchorMin = new Vector2(1f, 0f);
        ucRT.anchorMax = new Vector2(1f, 1f);
        ucRT.pivot = new Vector2(1f, 0.5f);
        ucRT.anchoredPosition = Vector2.zero;
        ucRT.sizeDelta = new Vector2(212f, 0f);
        Image ucBg = utilCard.AddComponent<Image>();
        ApplySpriteOrColor(ucBg, "Panel_WoodDark_9Slice", Color.white);

        GameObject btnStack = CreateUIObject("Buttons", utilCard.transform);
        RectTransform bsRT = btnStack.GetComponent<RectTransform>();
        bsRT.anchorMin = Vector2.zero;
        bsRT.anchorMax = Vector2.one;
        bsRT.offsetMin = new Vector2(16f, 16f);
        bsRT.offsetMax = new Vector2(-16f, -16f);
        VerticalLayoutGroup bVlg = btnStack.AddComponent<VerticalLayoutGroup>();
        bVlg.spacing = 8f;
        bVlg.childControlWidth = true;
        bVlg.childControlHeight = true;
        bVlg.childForceExpandWidth = true;
        bVlg.childForceExpandHeight = true;

        Button craftBtn = CreateButton("BtnCraft", btnStack.transform, "RÈN ĐỒ [C]", new Color(0.76f, 0.48f, 0.16f), new Color(1f, 0.96f, 0.88f), 14.5f);
        craftBtn.onClick.AddListener(OpenCraftingFromInventory);

        Button sortBtn = CreateButton("BtnSort", btnStack.transform, "SẮP XẾP", new Color(0.28f, 0.48f, 0.34f), Color.white, 14f);
        sortBtn.onClick.AddListener(SortBackpackItems);

        Button closeBtn = CreateButton("BtnClose", btnStack.transform, "ĐÓNG [ESC]", new Color(0.55f, 0.22f, 0.20f), Color.white, 14f);
        closeBtn.onClick.AddListener(() => InventoryController.Instance?.CloseInventoryPanel());

        TextMeshProUGUI hintTxt = CreateText("Hint", btnStack.transform, "Chuột phải: Mặc / Ăn", 11.5f, FontStyles.Italic, new Color(0.95f, 0.88f, 0.72f), TextAlignmentOptions.Center);
        hintTxt.textWrappingMode = TextWrappingModes.NoWrap;
        LayoutElement hintLE = hintTxt.gameObject.AddComponent<LayoutElement>();
        hintLE.preferredHeight = 18f;
    }

    private void CreateEquipmentSlot(Transform parent, EquipmentSlotKind kind, string label)
    {
        GameObject slotGO = CreateUIObject($"EquipSlot_{kind}", parent);
        Image bg = slotGO.AddComponent<Image>();
        ApplySpriteOrColor(bg, "Slot_Light_Empty", new Color(0.36f, 0.26f, 0.18f, 1f));

        Button btn = slotGO.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.onClick.AddListener(() => OnEquipmentSlotClicked(kind));

        GameObject iconGO = CreateUIObject("Icon", slotGO.transform);
        RectTransform iRT = iconGO.GetComponent<RectTransform>();
        iRT.anchorMin = new Vector2(0.5f, 0.5f);
        iRT.anchorMax = new Vector2(0.5f, 0.5f);
        iRT.anchoredPosition = new Vector2(0f, 10f);
        iRT.sizeDelta = new Vector2(46f, 46f);
        Image iconImg = iconGO.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        TextMeshProUGUI lbl = CreateText("Label", slotGO.transform, label, 11f, FontStyles.Bold, new Color(0.22f, 0.12f, 0.04f), TextAlignmentOptions.Center);
        lbl.textWrappingMode = TextWrappingModes.NoWrap;
        lbl.enableAutoSizing = true;
        lbl.fontSizeMin = 8.5f;
        lbl.fontSizeMax = 11f;
        lbl.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform lRT = lbl.GetComponent<RectTransform>();
        lRT.anchorMin = new Vector2(0f, 0f);
        lRT.anchorMax = new Vector2(1f, 0f);
        lRT.pivot = new Vector2(0.5f, 0f);
        lRT.anchoredPosition = new Vector2(0f, 8f);
        lRT.sizeDelta = new Vector2(-14f, 20f);

        // Hover tooltip trigger
        EventTrigger trigger = slotGO.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            ItemData eq = PlayerEquipmentManager.GetEquippedItem(kind);
            if (eq != null) ItemTooltipUI.EnsureInstance()?.Show(eq, slotGO.transform.position);
        });
        trigger.triggers.Add(enter);

        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => ItemTooltipUI.Instance?.Hide());
        trigger.triggers.Add(exit);

        slotWidgets[kind] = new EquipSlotWidget
        {
            kind = kind,
            label = label,
            bgImage = bg,
            iconImage = iconImg,
            titleText = lbl,
            button = btn
        };
    }

    private void OnEquipmentSlotClicked(EquipmentSlotKind kind)
    {
        ItemContainer container = ownerPanel != null ? ownerPanel.ItemContainer : null;
        if (PlayerEquipmentManager.TryUnequipToContainer(kind, container, out string msg))
        {
            ShowFeedback(msg, isError: false);
            Refresh();
        }
        else if (PlayerEquipmentManager.GetEquippedItem(kind) != null)
        {
            ShowFeedback(msg, isError: true);
        }
    }

    private void OpenCraftingFromInventory()
    {
        InventoryController.Instance?.CloseInventoryPanel();
        CraftingUI.EnsureInstance()?.Open();
    }

    private void SortBackpackItems()
    {
        ItemContainer container = ownerPanel != null ? ownerPanel.ItemContainer : null;
        if (container == null || container.itemSlots == null) return;

        // Sort backpack slots (indices 11..end), merging stackables and leaving Hotbar (0..10) intact
        int start = Mathf.Min(11, container.itemSlots.Length);
        var items = new List<(ItemData item, int amount)>();
        for (int i = start; i < container.itemSlots.Length; i++)
        {
            var s = container.itemSlots[i];
            if (s == null || s.itemData == null || s.amount <= 0) continue;

            if (s.itemData.isStackable)
            {
                bool merged = false;
                for (int k = 0; k < items.Count; k++)
                {
                    if (ItemContainer.IsItemMatch(items[k].item, s.itemData))
                    {
                        items[k] = (items[k].item, items[k].amount + s.amount);
                        merged = true;
                        break;
                    }
                }
                if (merged) continue;
            }
            items.Add((s.itemData, s.amount));
        }

        items.Sort((a, b) =>
        {
            int t = a.item.itemType.CompareTo(b.item.itemType);
            if (t != 0) return t;
            int nameCmp = string.Compare(a.item.itemName, b.item.itemName, System.StringComparison.OrdinalIgnoreCase);
            if (nameCmp != 0) return nameCmp;
            return b.amount.CompareTo(a.amount);
        });

        for (int i = start; i < container.itemSlots.Length; i++)
        {
            if (container.itemSlots[i] == null) container.itemSlots[i] = new ItemSlot();
            int idx = i - start;
            if (idx < items.Count)
            {
                container.itemSlots[i].itemData = items[idx].item;
                container.itemSlots[i].amount = items[idx].amount;
            }
            else
            {
                container.itemSlots[i].itemData = null;
                container.itemSlots[i].amount = 0;
            }
        }

        container.NotifyChange();
        PlayerStats.Instance?.SaveBackpack(false);
        ShowFeedback("Đã sắp xếp gọn gàng Ba lô!", isError: false);
    }

    public void Refresh()
    {
        if (!layoutInitialized) return;

        foreach (var kvp in slotWidgets)
        {
            EquipSlotWidget w = kvp.Value;
            ItemData equipped = PlayerEquipmentManager.GetEquippedItem(kvp.Key);
            if (equipped != null)
            {
                w.iconImage.gameObject.SetActive(true);
                w.iconImage.sprite = equipped.itemIcon;
                w.titleText.text = equipped.itemName;
                w.titleText.color = equipped.GetRarity() == ItemData.ItemRarity.Epic
                    ? new Color(0.62f, 0.34f, 0.02f)
                    : (equipped.GetRarity() == ItemData.ItemRarity.Rare ? new Color(0.08f, 0.32f, 0.65f) : new Color(0.18f, 0.10f, 0.04f));
                ApplySpriteOrColor(w.bgImage, "Slot_Light_Selected", Color.white);
            }
            else
            {
                w.iconImage.gameObject.SetActive(false);
                w.iconImage.sprite = null;
                w.titleText.text = $"[{w.label}]";
                w.titleText.color = new Color(0.32f, 0.20f, 0.10f);
                ApplySpriteOrColor(w.bgImage, "Slot_Light_Empty", Color.white);
            }

            if (w.bgImage != null)
            {
                InventoryButton.UpdateWaterMeter(w.bgImage.transform, ref w.waterBarRoot, ref w.waterFillRT, ref w.waterFillImg, equipped, yOffset: 45f, height: 5.5f, horizontalMarginPercent: 0.16f);
            }
        }

        PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
        if (ps != null)
        {
            int day = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : 1;
            bool tired = DayManager.Instance != null && DayManager.Instance.IsSleepDeprived();
            if (headerBadgeText != null)
            {
                headerBadgeText.text = $"Ngày {day}" + (tired ? "\n<color=#FCA5A5>Mệt</color>" : "");
            }

            int atkBonus = PlayerEquipmentManager.GetTotalAttackBonus();
            int defBonus = PlayerEquipmentManager.GetTotalDefenseBonus();
            string atkExtra = atkBonus != 0 ? $" <size=12><color=#57534E>({(atkBonus > 0 ? "+" : "")}{atkBonus})</color></size>" : "";
            string defExtra = defBonus != 0 ? $" <size=12><color=#57534E>({(defBonus > 0 ? "+" : "")}{defBonus})</color></size>" : "";

            StringBuilder left = new StringBuilder();
            left.AppendLine($"<b>Máu:</b> <color=#B91C1C>{ps.currentHealth}/{ps.maxHealth}</color>");
            left.AppendLine($"<b>Thể lực:</b> <color=#0369A1>{ps.currentStamina}/{ps.maxStamina}</color>");
            left.AppendLine($"<b>Công:</b> <color=#9A3412>{ps.GetCurrentATK()}</color>{atkExtra}");
            left.AppendLine($"<b>Thủ:</b> <color=#1D4ED8>{ps.GetCurrentDEF()}</color>{defExtra}  •  <b>Tốc:</b> <color=#15803D>{ps.GetCurrentSpeed()}</color>");
            statsLeftText.text = left.ToString().TrimEnd();

            int hungerPct = ps.maxHunger > 0 ? Mathf.RoundToInt((float)ps.currentHunger / ps.maxHunger * 100f) : 100;
            StringBuilder right = new StringBuilder();
            right.AppendLine($"<b>Độ no:</b> {hungerPct}% ({ps.GetFullnessTierDisplayName()})");
            string orePart = ps.GetOreDropBonusPercent() > 0 ? $"  •  <b>Quặng:</b> <color=#A16207>+{ps.GetOreDropBonusPercent()}%</color>" : "";
            right.AppendLine($"<b>Chí mạng:</b> <color=#B45309>{ps.GetCritChancePercent()}%</color>{orePart}");

            ItemData eqTool = PlayerEquipmentManager.GetEquippedTool();
            ItemData selTool = InventoryButton.selectedItem;
            ToolData activeWaterCan = (eqTool as ToolData != null && ((ToolData)eqTool).toolType == ItemData.ToolType.WateringCan)
                ? (ToolData)eqTool
                : (selTool as ToolData != null && ((ToolData)selTool).toolType == ItemData.ToolType.WateringCan ? (ToolData)selTool : null);
            if (activeWaterCan != null)
            {
                int displayMaxWater = Mathf.Max(ps.maxWater, activeWaterCan.GetEffectiveWaterCapacity());
                right.AppendLine($"<b>Nước tưới:</b> <color=#0284C7>{ps.currentWater}/{displayMaxWater}</color>");
            }
            else if (ps.GetStatusResistPercent() > 0)
            {
                right.AppendLine($"<b>Kháng hiệu ứng:</b> <color=#047857>{ps.GetStatusResistPercent()}%</color>");
            }

            WeaponData eqWpn = PlayerEquipmentManager.GetEquippedWeapon();
            if (eqWpn != null && eqWpn.skills != null && eqWpn.skills.Length > 0 && eqWpn.skills[0] != null)
            {
                string skSummary = eqWpn.skills.Length >= 2 && eqWpn.skills[1] != null
                    ? $"[Q] {eqWpn.skills[0].skillName} • [R] {eqWpn.skills[1].skillName}"
                    : $"[Q] {eqWpn.skills[0].skillName}";
                right.AppendLine($"<b>Kỹ năng:</b> <color=#7C2D12>{skSummary}</color>");
            }
            statsRightText.text = right.ToString().TrimEnd();
        }
    }

    #region UI Helpers
    private TMP_FontAsset FindFont()
    {
        var existing = ownerPanel != null ? ownerPanel.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        if (existing != null && existing.font != null) return existing.font;
        return TMP_Settings.defaultFontAsset;
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject go = CreateUIObject(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CreateButton(string name, Transform parent, string label, Color bgCol, Color textCol, float fontSize)
    {
        GameObject go = CreateUIObject(name, parent);
        Image img = go.AddComponent<Image>();
        ApplySpriteOrColor(img, "Btn_Wood_Normal", bgCol);
        if (img.sprite != null && img.type == Image.Type.Sliced)
        {
            img.pixelsPerUnitMultiplier = 1.6f;
        }

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        TextMeshProUGUI txt = CreateText("Label", go.transform, label, fontSize, FontStyles.Bold, textCol, TextAlignmentOptions.Center);
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.overflowMode = TextOverflowModes.Ellipsis;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 10f;
        txt.fontSizeMax = fontSize;
        RectTransform lRT = txt.GetComponent<RectTransform>();
        lRT.anchorMin = Vector2.zero;
        lRT.anchorMax = Vector2.one;
        lRT.offsetMin = new Vector2(14f, 3f);
        lRT.offsetMax = new Vector2(-14f, -3f);
        return btn;
    }

    private void ApplySpriteOrColor(Image img, string spriteName, Color fallbackColor)
    {
        if (img == null) return;
        Sprite sp = DungeonUIAssetHelper.FindSprite(spriteName);
        if (sp != null)
        {
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.color = fallbackColor == Color.white ? Color.white : Color.Lerp(Color.white, fallbackColor, 0.35f);
        }
        else
        {
            img.color = fallbackColor;
        }
    }
    #endregion
}
