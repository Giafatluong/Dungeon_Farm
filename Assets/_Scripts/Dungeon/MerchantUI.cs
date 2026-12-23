using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UI for the Wandering Merchant encounter in the Dungeon.
/// Allows players to trade rare recipes, barter seeds, and buy travel rations,
/// while viewing their real-time backpack inventory.
/// Styled using project fantasy pixel art assets (UI_Frame, UI_Slot, inventorySlot).
/// </summary>
public class MerchantUI : MonoBehaviour
{
    private static MerchantUI _instance;
    public static MerchantUI Instance => _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static MerchantUI EnsureInstance()
    {
        if (_instance != null) return _instance;

        MerchantUI found = FindFirstObjectByType<MerchantUI>(FindObjectsInactive.Include);
        if (found != null)
        {
            _instance = found;
            return _instance;
        }

        return null;
    }

    [Header("Panels")]
    [SerializeField] public GameObject merchantPanel;
    [SerializeField] public Transform waresContainer;
    [SerializeField] public Transform backpackSlotsParent;

    [Header("References")]
    [SerializeField] public Canvas canvas;
    [SerializeField] public GameObject slotPrefab;

    [Header("Labels & Buttons")]
    [SerializeField] public TextMeshProUGUI titleText;
    [SerializeField] public TextMeshProUGUI subtitleText;
    [SerializeField] public TextMeshProUGUI feedbackText;
    [SerializeField] public TextMeshProUGUI backpackHeaderTitle;
    [SerializeField] public Button continueButton;
    [SerializeField] public Button closeButton;

    private MerchantEvent currentMerchant;
    private ItemContainer backpackContainer;
    private System.Action onContinueCallback;

    private readonly List<InventoryButton> backpackSlots = new List<InventoryButton>();

    private bool isExplicitlyOpened = false;
    public bool IsOpen => isExplicitlyOpened && merchantPanel != null && merchantPanel.activeInHierarchy;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        if (merchantPanel != null)
        {
            merchantPanel.SetActive(false);
        }

        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(Close);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Close);
        }
    }

    private void Start()
    {
        if (!isExplicitlyOpened && merchantPanel != null)
        {
            merchantPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            UIEscapeManager.ConsumeEscape();
            Close();
        }
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
        if (isExplicitlyOpened)
        {
            isExplicitlyOpened = false;
            onContinueCallback = null;
            UIEscapeManager.NotifyModalClosed("Merchant");
        }
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void SubscribeEvents()
    {
        UnsubscribeEvents();
        if (backpackContainer != null)
        {
            backpackContainer.OnInventoryChange += HandleInventoryChanged;
        }
    }

    private void UnsubscribeEvents()
    {
        if (backpackContainer != null)
        {
            backpackContainer.OnInventoryChange -= HandleInventoryChanged;
        }
    }

    private void HandleInventoryChanged()
    {
        RefreshBackpackSlots();
        BuildWaresList(); // Refresh trade buttons state based on current inventory
        UpdateBackpackHeader();
    }

    private void UpdateBackpackHeader()
    {
        if (backpackHeaderTitle == null || backpackContainer == null) return;
        int occupied = 0;
        for (int i = 0; i < backpackContainer.itemSlots.Length; i++)
        {
            if (backpackContainer.itemSlots[i] != null && backpackContainer.itemSlots[i].itemData != null)
            {
                occupied++;
            }
        }
        backpackHeaderTitle.text = $"BA LÔ CỦA BẠN <size=11><color=#155E75>({occupied}/{backpackContainer.maxSlots} Ô)</color></size>";
    }

    public void Open(MerchantEvent merchant, ItemContainer backpack, System.Action onContinue)
    {
        if (merchant == null)
        {
            merchant = FindFirstObjectByType<MerchantEvent>(FindObjectsInactive.Include);
        }

        isExplicitlyOpened = true;
        currentMerchant = merchant;
        backpackContainer = backpack;
        onContinueCallback = onContinue;

        if (merchantPanel != null)
        {
            DungeonUIAssetHelper.EnsureParentCanvasActive(merchantPanel);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            merchantPanel.SetActive(true);
            merchantPanel.transform.SetAsLastSibling();
        }

        UIEscapeManager.NotifyModalOpened("Merchant");

        int floorNum = ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor >= 0
            ? ProgressionManager.Instance.currentFloor
            : 1;

        if (floorNum > 0)
        {
            MerchantEvent.RecordMerchantEncounter(floorNum);
        }

        SubscribeEvents();

        BuildWaresList();
        BuildBackpackSlots(backpackContainer);
        bool isMerchantActive = MerchantEvent.IsMerchantActiveForFloor(floorNum);
        int daysLeft = MerchantEvent.GetRemainingDaysForFloor(floorNum);
        int cdLeft = MerchantEvent.GetCooldownForFloor(floorNum);

        if (isMerchantActive)
        {
            if (subtitleText != null)
            {
                subtitleText.text = floorNum == 0
                    ? "Thương Nhân Du Mục (Hướng Dẫn) | Trao đổi hạt giống & lương thảo"
                    : $"Thương Nhân Du Mục Tầng {floorNum} | Thời gian ghé thăm còn: {daysLeft} ngày";
                subtitleText.color = new Color(0.78f, 0.82f, 0.92f);
            }
            SetFeedback("Chào mừng nhà thám hiểm dũng cảm! Hãy xem qua các công thức hiếm, đổi hạt giống hoặc mua lương khô nóng hổi mang theo.");
        }
        else
        {
            if (subtitleText != null)
            {
                subtitleText.text = cdLeft > 0
                    ? $"<color=#FF7777>Thương nhân Tầng {floorNum} đã rời đi! Sẽ quay lại sau {cdLeft} ngày.</color>"
                    : $"<color=#FF7777>Quầy hàng của Thương nhân Tầng {floorNum} tạm thời đóng cửa.</color>";
            }
            SetFeedback("Đoàn thương buôn đã dọn hàng chuyển sang vùng đất mới. Bạn có thể nghỉ chân chốc lát rồi tiếp tục hành trình.");
        }
    }

    public void Close()
    {
        if (!isExplicitlyOpened && !IsOpen && onContinueCallback == null) return;
        isExplicitlyOpened = false;
        UnsubscribeEvents();

        if (merchantPanel != null)
        {
            merchantPanel.SetActive(false);
        }

        DungeonTutorialController.Instance?.HideBanner();
        DungeonTutorialController.Instance?.HidePointer();

        UIEscapeManager.NotifyModalClosed("Merchant");
        CurrentItemPanel.RefreshHotbar();
        PlayerStats.Instance?.SaveBackpack(false);

        System.Action cb = onContinueCallback;
        onContinueCallback = null;
        cb?.Invoke();
    }

    public void SetFeedback(string message)
    {
        if (feedbackText != null)
        {
            feedbackText.text = message;
        }
    }

    private void BuildWaresList()
    {
        if (waresContainer == null || currentMerchant == null) return;

        // Immediately detach and destroy existing spawned cards while preserving scene templates
        for (int i = waresContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = waresContainer.GetChild(i);
            if (child.name == "WaresHeaderBar" || child.name == "SectionHeaderTemplate" || child.name == "DepartedRestCard" || child.name == "TradeRowTemplate")
            {
                child.gameObject.SetActive(false);
                continue;
            }
            child.SetParent(null);
            Destroy(child.gameObject);
        }

        // Configure VerticalLayoutGroup for clean non-overlapping display of all items
        VerticalLayoutGroup vlg = waresContainer.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
        }

        float currentY = 4f;

        bool isMerchantActive = currentMerchant == null || (currentMerchant.merchantActive && currentMerchant.remainingDays > 0 && currentMerchant.merchantCooldown <= 0);
        if (!isMerchantActive)
        {
            CreateSectionHeader("TRẠM DỪNG CHÂN - THƯƠNG NHÂN ĐÃ RỜI ĐI", new Color(0.6f, 0.8f, 1f), ref currentY);
            CreateDepartedRestCard(ref currentY);
        }
        else
        {
            currentMerchant?.EnsureDefaultTrades();

            // Header for 2 main columns and trade button
            CreateWaresHeaderBar(ref currentY);

            // 1. Seed Barter Section
            if (currentMerchant.seedTrades != null && currentMerchant.seedTrades.Length > 0)
            {
                CreateSectionHeader("GIAO THƯƠNG HẠT GIỐNG", new Color(0.45f, 0.9f, 0.55f), ref currentY);
                for (int i = 0; i < currentMerchant.seedTrades.Length; i++)
                {
                    SeedTrade trade = currentMerchant.seedTrades[i];
                    if (trade != null)
                    {
                        CreateSeedTradeCard(trade, ref currentY);
                    }
                }
            }

            // 1b. Blueprint Section (Special Event Merchant)
            if (currentMerchant.blueprintTrades != null && currentMerchant.blueprintTrades.Length > 0)
            {
                CreateSectionHeader("BẢN VẼ CHẾ TẠO ĐỘC QUYỀN", new Color(1f, 0.78f, 0.35f), ref currentY);
                for (int i = 0; i < currentMerchant.blueprintTrades.Length; i++)
                {
                    BlueprintTrade bp = currentMerchant.blueprintTrades[i];
                    if (bp != null && bp.recipe != null)
                    {
                        CreateBlueprintTradeCard(bp, ref currentY);
                    }
                }
            }

            // 1c. General / Ecosystem Seed / Sell Excess Section
            if (currentMerchant.generalTrades != null && currentMerchant.generalTrades.Length > 0)
            {
                string secTitle = currentMerchant.currentMode == MerchantEvent.MerchantMode.FixedHub
                    ? "MUA HẠT GIỐNG CƠ BẢN & BÁN NÔNG SẢN DƯ"
                    : "HẠT GIỐNG HIẾM & VẬT PHẨM ĐẶC BIỆT";
                CreateSectionHeader(secTitle, new Color(0.55f, 0.95f, 0.75f), ref currentY);
                for (int i = 0; i < currentMerchant.generalTrades.Length; i++)
                {
                    GeneralBarterTrade gt = currentMerchant.generalTrades[i];
                    if (gt != null)
                    {
                        CreateGeneralTradeCard(gt, ref currentY);
                    }
                }
            }

            // 2. Survival Rations Section
            if (currentMerchant.rationTrades != null && currentMerchant.rationTrades.Length > 0)
            {
                CreateSectionHeader("LƯƠNG KHÔ & VẬT PHẨM HÀNH TRÌNH", new Color(0.45f, 0.8f, 1f), ref currentY);
                for (int i = 0; i < currentMerchant.rationTrades.Length; i++)
                {
                    RationTrade trade = currentMerchant.rationTrades[i];
                    if (trade != null)
                    {
                        CreateRationTradeCard(trade, ref currentY);
                    }
                }
            }
        }

        // Force layout rebuild and size setting so all rows render cleanly
        if (waresContainer is RectTransform rt)
        {
            rt.sizeDelta = new Vector2(0, currentY + 16f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            if (rt.parent is RectTransform parentRT)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRT);
            }
            Canvas.ForceUpdateCanvases();
        }

        ScrollRect sr = waresContainer.GetComponentInParent<ScrollRect>();
        if (sr != null)
        {
            sr.verticalNormalizedPosition = 1f;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }
    }

    private void CreateDepartedRestCard(ref float currentY)
    {
        Transform template = waresContainer.Find("DepartedRestCard");
        if (template == null) return;

        GameObject cardGO = Instantiate(template.gameObject, waresContainer, false);
        cardGO.name = "DepartedRestCard_Active";
        cardGO.SetActive(true);
        cardGO.transform.SetAsLastSibling();

        RectTransform cardRT = cardGO.GetComponent<RectTransform>();
        if (cardRT != null) cardRT.anchoredPosition = new Vector2(0, -currentY);
        currentY += 110f + 6f;

        Image bg = cardGO.GetComponent<Image>();
        if (bg != null && !DungeonUIAssetHelper.ApplyCompSprite(bg, "Comp_Merchant_TradeRowBase"))
        {
            bg.color = new Color(0.18f, 0.13f, 0.10f, 0.95f);
        }

        TextMeshProUGUI textTMP = cardGO.transform.Find("Text")?.GetComponent<TextMeshProUGUI>();
        if (textTMP != null)
        {
            
            textTMP.color = new Color(0.85f, 0.9f, 0.95f);
            textTMP.text = "Đoàn thương buôn đã dọn dẹp hàng quán và rời đi sau kỳ hạn lưu trú tại hầm ngục.\nHọ đã để lại một ít than hồng ấm áp và nước suối tinh khiết cho khách bộ hành đi ngang qua.";
        }

        Transform btnTrans = cardGO.transform.Find("BtnRest");
        if (btnTrans != null)
        {
            Image btnBg = btnTrans.GetComponent<Image>();
            Button btn = btnTrans.GetComponent<Button>();
            if (btn != null && !DungeonUIAssetHelper.ApplyCompButton(btn, btnBg, "Comp_Merchant_TradeBtn"))
            {
                DungeonUIAssetHelper.StyleButton(btn, btnBg, new Color(0.20f, 0.55f, 0.28f, 1f));
            }
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
                    if (ps != null)
                    {
                        ps.Heal(20);
                        ps.AddHunger(10);
                        CombatUI.Instance?.RefreshAll();
                    }
                    Close();
                });
            }

            TextMeshProUGUI btnTMP = btnTrans.GetComponentInChildren<TextMeshProUGUI>(true);
            if (btnTMP != null)
            {
                
                btnTMP.text = "[Nghỉ ngơi hồi phục 20 HP -> Tiếp tục]";
            }
        }
    }

    private void CreateSectionHeader(string title, Color color, ref float currentY)
    {
        Transform template = waresContainer.Find("SectionHeaderTemplate");
        if (template == null) return;

        GameObject headerGO = Instantiate(template.gameObject, waresContainer, false);
        headerGO.name = "SectionHeader";
        headerGO.SetActive(true);
        headerGO.transform.SetAsLastSibling();

        RectTransform rt = headerGO.GetComponent<RectTransform>();
        if (rt != null) rt.anchoredPosition = new Vector2(0, -currentY);
        currentY += 26f + 6f;

        Image bannerImg = headerGO.GetComponent<Image>();
        if (bannerImg != null && !DungeonUIAssetHelper.ApplyCompSprite(bannerImg, "Comp_Merchant_SectionBanner"))
        {
            bannerImg.color = new Color(0.14f, 0.10f, 0.08f, 0.92f);
        }

        TextMeshProUGUI tmp = headerGO.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            
            tmp.color = color;
            tmp.text = $"[ {title} ]";
        }
    }

    private void CreateWaresHeaderBar(ref float currentY)
    {
        Transform template = waresContainer.Find("WaresHeaderBar");
        if (template == null) return;

        GameObject barGO = Instantiate(template.gameObject, waresContainer, false);
        barGO.name = "WaresHeaderBar_Active";
        barGO.SetActive(true);
        barGO.transform.SetAsLastSibling();

        RectTransform barRT = barGO.GetComponent<RectTransform>();
        if (barRT != null) barRT.anchoredPosition = new Vector2(0, -currentY);
        currentY += 26f + 6f;

        Image barBg = barGO.GetComponent<Image>();
        if (barBg != null && !DungeonUIAssetHelper.ApplyCompSprite(barBg, "Comp_Merchant_HeaderPlaque"))
        {
            barBg.color = new Color(0.24f, 0.16f, 0.12f, 0.95f);
        }

        TextMeshProUGUI[] labels = barGO.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            
        }
    }

    private void CreateTradeRow(string tradeId, ItemData outItem, int outAmount, string outCategory, ItemData inItem, int inAmount, bool canAfford, System.Action onTradeClicked, ref float currentY)
    {
        Transform template = waresContainer.Find("TradeRowTemplate");
        if (template == null) return;

        int haveInput = inItem != null ? GetItemCount(backpackContainer, inItem) : 0;

        GameObject cardGO = Instantiate(template.gameObject, waresContainer, false);
        cardGO.name = $"TradeRow_{tradeId}";
        cardGO.SetActive(true);
        cardGO.transform.SetAsLastSibling();

        RectTransform cardRT = cardGO.GetComponent<RectTransform>();
        if (cardRT != null) cardRT.anchoredPosition = new Vector2(0, -currentY);
        currentY += 60f + 6f;

        Image cardBg = cardGO.GetComponent<Image>();
        if (cardBg != null && !DungeonUIAssetHelper.ApplyCompSprite(cardBg, "Comp_Merchant_TradeRowBase"))
        {
            cardBg.color = new Color(0.18f, 0.13f, 0.10f, 0.95f);
        }

        Transform outCol = cardGO.transform.Find("OutputCol");
        if (outCol != null)
        {
            Transform outSlot = outCol.Find("OutSlot");
            if (outSlot != null)
            {
                Image outSlotImg = outSlot.GetComponent<Image>();
                if (outSlotImg != null && !DungeonUIAssetHelper.ApplyCompSprite(outSlotImg, "Comp_Merchant_ItemSlot"))
                {
                    outSlotImg.color = new Color(0.10f, 0.07f, 0.05f, 0.95f);
                }
                Image outIcon = outSlot.Find("OutIcon")?.GetComponent<Image>();
                if (outIcon != null)
                {
                    outIcon.preserveAspect = true;
                    outIcon.sprite = outItem != null ? outItem.itemIcon : null;
                }
            }

            TextMeshProUGUI outDescTMP = outCol.Find("OutDesc")?.GetComponent<TextMeshProUGUI>();
            if (outDescTMP != null)
            {
                
                string outName = outItem != null ? outItem.itemName : "Vật phẩm";
                string outSub = outItem is FoodData fdOut
                    ? $"<color=#FF6B6B>+{fdOut.healthValue} HP</color> | <color=#FFD043>+{fdOut.hungerValue} No</color>"
                    : $"<color=#CBD5E1>{outCategory}</color>";
                outDescTMP.text = $"<color=#FFD700><b>{outAmount}x {outName}</b></color>\n<size=9.5>{outSub}</size>";
            }
        }

        Transform arrowBg = cardGO.transform.Find("ArrowBadge");
        if (arrowBg != null)
        {
            Image arrowBgImg = arrowBg.GetComponent<Image>();
            if (arrowBgImg != null && !DungeonUIAssetHelper.ApplyCompSprite(arrowBgImg, "Comp_Merchant_ArrowBadge"))
            {
                arrowBgImg.color = new Color(0.18f, 0.12f, 0.08f, 0.9f);
            }
            TextMeshProUGUI arrowTMP = arrowBg.GetComponentInChildren<TextMeshProUGUI>(true);
            if (arrowTMP != null)
            {
                
                arrowTMP.color = new Color(1f, 0.88f, 0.51f);
            }
        }

        Transform inCol = cardGO.transform.Find("InputCol");
        if (inCol != null)
        {
            Transform inSlot = inCol.Find("InSlot");
            if (inSlot != null)
            {
                Image inSlotImg = inSlot.GetComponent<Image>();
                if (inSlotImg != null && !DungeonUIAssetHelper.ApplyCompSprite(inSlotImg, "Comp_Merchant_ItemSlot"))
                {
                    inSlotImg.color = new Color(0.10f, 0.07f, 0.05f, 0.95f);
                }
                Image inIcon = inSlot.Find("InIcon")?.GetComponent<Image>();
                if (inIcon != null)
                {
                    inIcon.preserveAspect = true;
                    inIcon.sprite = inItem != null ? inItem.itemIcon : null;
                }
            }

            TextMeshProUGUI inDescTMP = inCol.Find("InDesc")?.GetComponent<TextMeshProUGUI>();
            if (inDescTMP != null)
            {
                
                string inColor = haveInput >= inAmount ? "#4ADE80" : "#FF6B6B";
                string inName = inItem != null ? inItem.itemName : "Nguyên liệu";
                inDescTMP.text = $"<b>{inAmount}x {inName}</b>\n<size=10><color=#CBD5E1>Cần:</color> {inAmount} (<color={inColor}>Có: {haveInput}</color>)</size>";
            }
        }

        Transform btnTrans = cardGO.transform.Find("BtnTrade");
        if (btnTrans != null)
        {
            Image btnBg = btnTrans.GetComponent<Image>();
            Button btn = btnTrans.GetComponent<Button>();
            Color btnTint = canAfford ? Color.white : new Color(0.55f, 0.55f, 0.58f, 0.85f);
            if (btn != null && !DungeonUIAssetHelper.ApplyCompButton(btn, btnBg, "Comp_Merchant_TradeBtn", btnTint))
            {
                Color fallbackBtn = canAfford ? new Color(0.20f, 0.55f, 0.28f, 1f) : new Color(0.32f, 0.28f, 0.26f, 0.85f);
                DungeonUIAssetHelper.StyleButton(btn, btnBg, fallbackBtn);
            }
            if (btn != null)
            {
                btn.interactable = canAfford;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => onTradeClicked?.Invoke());
            }

            TextMeshProUGUI btnTMP = btnTrans.GetComponentInChildren<TextMeshProUGUI>(true);
            if (btnTMP != null)
            {
                
                btnTMP.text = canAfford ? "ĐỔI" : "THIẾU";
                btnTMP.color = canAfford ? Color.white : new Color(0.72f, 0.72f, 0.72f);
            }
        }
    }

    private void CreateSeedTradeCard(SeedTrade trade, ref float currentY)
    {
        bool canAfford = currentMerchant.CanTradeSeed(trade, backpackContainer);
        CreateTradeRow(
            trade.tradeName,
            trade.outputSeed,
            trade.outputAmount,
            "Hạt giống",
            trade.inputSeed,
            trade.inputAmount,
            canAfford,
            () =>
            {
                bool success = currentMerchant.TradeSeed(trade, backpackContainer);
                if (success)
                {
                    AudioManager.Instance?.PlayTradeSFX();
                    string outName = trade.outputSeed != null ? trade.outputSeed.itemName : "Hạt giống";
                    SetFeedback($"<color=#55FF88>Đổi thành công {trade.outputAmount}x {outName}!</color>");
                }
            },
            ref currentY
        );
    }

    private void CreateRationTradeCard(RationTrade trade, ref float currentY)
    {
        bool canAfford = currentMerchant.CanTradeRation(trade, backpackContainer);
        CreateTradeRow(
            trade.tradeName,
            trade.outputFood,
            trade.outputAmount,
            "Lương thực",
            trade.inputProduce,
            trade.inputAmount,
            canAfford,
            () =>
            {
                bool success = currentMerchant.TradeRation(trade, backpackContainer);
                if (success)
                {
                    AudioManager.Instance?.PlayTradeSFX();
                    string outName = trade.outputFood != null ? trade.outputFood.itemName : "Lương thực";
                    SetFeedback($"<color=#77CCFF>Đổi thành công {trade.outputAmount}x {outName}!</color>");
                }
            },
            ref currentY
        );
    }

    private void CreateGeneralTradeCard(GeneralBarterTrade trade, ref float currentY)
    {
        bool canAfford = currentMerchant.CanTradeGeneral(trade, backpackContainer);
        CreateTradeRow(
            trade.tradeName,
            trade.outputItem,
            trade.outputAmount,
            trade.categoryLabel,
            trade.inputItem,
            trade.inputAmount,
            canAfford,
            () =>
            {
                if (currentMerchant.TradeGeneral(trade, backpackContainer))
                {
                    AudioManager.Instance?.PlayTradeSFX();
                    string outName = trade.outputItem != null ? trade.outputItem.itemName : "Vật phẩm";
                    SetFeedback($"<color=#55FF88>Giao dịch thành công: {trade.outputAmount}x {outName}!</color>");
                    RefreshBackpackSlots();
                    BuildWaresList();
                }
            },
            ref currentY
        );
    }

    private void CreateBlueprintTradeCard(BlueprintTrade trade, ref float currentY)
    {
        bool alreadyUnlocked = CraftingManager.Instance != null && CraftingManager.Instance.IsRecipeUnlocked(trade.recipe);
        bool canAfford = !alreadyUnlocked && currentMerchant.CanTradeBlueprint(trade, backpackContainer);
        string label = alreadyUnlocked ? "ĐÃ MỞ KHÓA" : "Bản vẽ Chế tạo";
        CreateTradeRow(
            "BP_" + trade.recipe.EffectiveId,
            trade.recipe.resultItem,
            1,
            label,
            trade.inputItem,
            trade.inputAmount,
            canAfford,
            () =>
            {
                if (currentMerchant.TradeBlueprint(trade, backpackContainer))
                {
                    AudioManager.Instance?.PlayTradeSFX();
                    SetFeedback($"<color=#FFD700>Đã học Bản Vẽ: {trade.recipe.DisplayName}!</color>");
                    RefreshBackpackSlots();
                    BuildWaresList();
                }
            },
            ref currentY
        );
    }

    private void BuildBackpackSlots(ItemContainer container)
    {
        if (backpackSlotsParent == null || container == null) return;

        EnsureSlotPrefab();
        Canvas currentCanvas = GetCanvas();

        bool allSlotsValid = backpackSlots.Count == container.maxSlots;
        if (allSlotsValid)
        {
            for (int i = 0; i < backpackSlots.Count; i++)
            {
                if (backpackSlots[i] == null)
                {
                    allSlotsValid = false;
                    break;
                }
            }
        }

        if (allSlotsValid)
        {
            for (int i = 0; i < backpackSlots.Count; i++)
            {
                backpackSlots[i].gameObject.SetActive(true);
                backpackSlots[i].SetSlotData(container, i);
                backpackSlots[i].SetCanvas(currentCanvas);
            }
            RefreshBackpackSlots();
            return;
        }

        InventoryButton[] existing = backpackSlotsParent.GetComponentsInChildren<InventoryButton>(true);
        if (existing != null && existing.Length >= container.maxSlots)
        {
            backpackSlots.Clear();
            for (int i = 0; i < container.maxSlots; i++)
            {
                existing[i].gameObject.SetActive(true);
                existing[i].SetSlotData(container, i);
                existing[i].SetCanvas(currentCanvas);
                backpackSlots.Add(existing[i]);
            }
            for (int i = container.maxSlots; i < existing.Length; i++)
            {
                existing[i].gameObject.SetActive(false);
            }
            RefreshBackpackSlots();
            return;
        }

        foreach (InventoryButton slot in backpackSlots)
        {
            if (slot != null) Destroy(slot.gameObject);
        }
        backpackSlots.Clear();

        if (slotPrefab == null)
        {
            Debug.LogWarning("[MerchantUI] slotPrefab is null, cannot build backpack slots!");
            return;
        }

        for (int i = 0; i < container.maxSlots; i++)
        {
            GameObject slotObj = Instantiate(slotPrefab, backpackSlotsParent);
            slotObj.name = $"Slot_{i}";
            InventoryButton btn = slotObj.GetComponent<InventoryButton>();

            if (btn == null)
            {
                Destroy(slotObj);
                continue;
            }

            btn.SetSlotData(container, i);
            btn.SetCanvas(currentCanvas);
            backpackSlots.Add(btn);
        }

        RefreshBackpackSlots();
    }

    private void RefreshBackpackSlots()
    {
        if (backpackContainer == null) return;

        for (int i = 0; i < backpackSlots.Count; i++)
        {
            if (i < backpackContainer.itemSlots.Length &&
                backpackContainer.itemSlots[i] != null &&
                backpackContainer.itemSlots[i].itemData != null)
            {
                backpackSlots[i].SetItem(
                    backpackContainer.itemSlots[i].itemData,
                    backpackContainer.itemSlots[i].amount
                );
            }
            else
            {
                backpackSlots[i].ClearItem();
            }
        }

        UpdateBackpackHeader();
    }

    private void EnsureSlotPrefab()
    {
        if (slotPrefab != null) return;
        slotPrefab = DungeonUIAssetHelper.GetSlotPrefab();
    }

    private Canvas GetCanvas()
    {
        if (canvas == null || canvas.renderMode == RenderMode.WorldSpace)
        {
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null || canvas.renderMode == RenderMode.WorldSpace)
            {
                canvas = DungeonUIAssetHelper.GetMainScreenCanvas();
            }
        }
        return canvas;
    }

    private int GetItemCount(ItemContainer container, ItemData item)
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
}
