using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// UI for the Treasure Vault / Reward Chest room in the Dungeon.
/// Displays unlocked procedural loot, allows individual or batch claiming,
/// and displays real-time backpack inventory status.
/// Styled using project fantasy pixel art assets (UI_Frame, UI_Slot, Golden Chest).
/// </summary>
public class RewardUI : MonoBehaviour
{
    #region Singleton & References
    private static RewardUI _instance;
    public static RewardUI Instance => _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static RewardUI EnsureInstance()
    {
        if (_instance != null) return _instance;

        RewardUI found = FindFirstObjectByType<RewardUI>(FindObjectsInactive.Include);
        if (found != null)
        {
            _instance = found;
            return _instance;
        }

        return null;
    }

    [Header("UI Panels")]
    [SerializeField] public GameObject rewardPanel;
    [SerializeField] public RectTransform chestItemsContainer;
    [SerializeField] public RectTransform backpackSlotsParent;
    [SerializeField] public Canvas canvas;
    [SerializeField] public GameObject slotPrefab;

    [Header("Header Graphics & Labels")]
    [SerializeField] public Image chestHeaderIcon;
    [SerializeField] public TextMeshProUGUI titleText;
    [SerializeField] public TextMeshProUGUI subtitleText;
    [SerializeField] public TextMeshProUGUI leftHeaderTitle;
    [SerializeField] public TextMeshProUGUI backpackHeaderTitle;
    [SerializeField] public TextMeshProUGUI hintText;

    [Header("Action Buttons")]
    [SerializeField] public Button lootAllButton;
    [SerializeField] public Button continueButton;

    private RewardChest currentChest;
    private ItemContainer backpackContainer;
    private System.Action onCompleteCallback;

    private readonly List<GameObject> activeRewardRows = new();
    private readonly List<InventoryButton> backpackSlots = new();
    private GameObject emptyNoticeGO;

    public bool IsOpen => rewardPanel != null && rewardPanel.activeInHierarchy;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        if (rewardPanel != null)
        {
            rewardPanel.SetActive(false);
        }

        if (lootAllButton != null)
        {
            lootAllButton.onClick.RemoveListener(OnLootAllClicked);
            lootAllButton.onClick.AddListener(OnLootAllClicked);
        }
        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(OnContinueClicked);
            continueButton.onClick.AddListener(OnContinueClicked);
        }
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            UIEscapeManager.ConsumeEscape();
            OnContinueClicked();
        }
    }

    private void OnDestroy()
    {
        if (backpackContainer != null)
        {
            backpackContainer.OnInventoryChange -= RefreshBackpackSlots;
        }
        if (_instance == this)
        {
            _instance = null;
        }
    }
    #endregion

    #region Open & Close
    public void Open(RewardChest chest, List<ItemSlot> loot, ItemContainer backpack, System.Action onComplete, string customTitle = null, string customSubtitle = null)
    {
        if (titleText != null)
        {
            titleText.text = !string.IsNullOrEmpty(customTitle) ? customTitle : "PHÒNG KHO BÁU - PHẦN THƯỞNG CHẶNG";
        }
        if (subtitleText != null)
        {
            subtitleText.text = !string.IsNullOrEmpty(customSubtitle) ? customSubtitle : "Rương kho báu cổ xưa đã được mở khóa! Hãy nhận hạt giống, nông sản quý và quân lương.";
        }
        if (leftHeaderTitle != null)
        {
            leftHeaderTitle.text = !string.IsNullOrEmpty(customTitle) ? customTitle.ToUpper() : "VẬT PHẨM TRONG RƯƠNG";
        }

        currentChest = chest;
        if (currentChest == null)
        {
            currentChest = GetComponent<RewardChest>();
            if (currentChest == null) currentChest = gameObject.AddComponent<RewardChest>();
        }

        if (loot != null && loot.Count > 0)
        {
            currentChest.currentChestLoot = new List<ItemSlot>(loot);
        }
        else if (currentChest.currentChestLoot == null)
        {
            currentChest.currentChestLoot = new List<ItemSlot>();
        }

        backpackContainer = backpack;
        onCompleteCallback = onComplete;

        if (backpackContainer != null)
        {
            backpackContainer.OnInventoryChange -= RefreshBackpackSlots;
            backpackContainer.OnInventoryChange += RefreshBackpackSlots;
        }

        if (rewardPanel != null)
        {
            DungeonUIAssetHelper.EnsureParentCanvasActive(rewardPanel);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            rewardPanel.SetActive(true);
            rewardPanel.transform.SetAsLastSibling();

            Image bgImg = rewardPanel.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.sprite = null;
                bgImg.color = new Color(0f, 0f, 0f, 0.65f);
            }
        }

        UIEscapeManager.NotifyModalOpened("Reward");
        lootCountWarnedAbout = 0;

        RefreshAll();

        SetHint("Nhấp <b>[Nhận]</b> để lấy từng món hoặc <b>[NHẬN TẤT CẢ]</b> để cất hết vào ba lô.");
        Debug.Log("[RewardUI] Reward/Loot room opened successfully.");
    }

    public void Close()
    {
        if (!IsOpen && onCompleteCallback == null) return;
        PlayerStats.Instance?.SaveBackpack(false);
        if (backpackContainer != null)
        {
            backpackContainer.OnInventoryChange -= RefreshBackpackSlots;
        }

        if (rewardPanel != null)
        {
            rewardPanel.SetActive(false);
        }

        DungeonTutorialController.Instance?.HideBanner();
        DungeonTutorialController.Instance?.HidePointer();

        UIEscapeManager.NotifyModalClosed("Reward");
        CurrentItemPanel.RefreshHotbar();

        System.Action cb = onCompleteCallback;
        onCompleteCallback = null;
        cb?.Invoke();
    }
    #endregion

    #region UI Refresh & Rendering
    public void RefreshAll()
    {
        RefreshChestItems();
        BuildBackpackSlots(backpackContainer);
        UpdateBackpackHeader();
        UpdateControlsState();
    }

    private void UpdateBackpackHeader()
    {
        if (backpackHeaderTitle == null || backpackContainer == null || backpackContainer.itemSlots == null) return;
        int occupied = 0;
        int maxSlots = backpackContainer.maxSlots;
        for (int i = 0; i < backpackContainer.itemSlots.Length; i++)
        {
            if (backpackContainer.itemSlots[i] != null && backpackContainer.itemSlots[i].itemData != null)
            {
                occupied++;
            }
        }
        backpackHeaderTitle.text = $"BA LÔ CỦA BẠN <size=11><color=#155E75>({occupied}/{maxSlots} Ô)</color></size>";
    }

    private void RefreshChestItems()
    {
        if (chestItemsContainer == null) return;

        VerticalLayoutGroup vlg = chestItemsContainer.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
        }

        // Clean out previous children to avoid overlapping or ghost rows while preserving templates
        for (int i = chestItemsContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = chestItemsContainer.GetChild(i);
            if (child == null) continue;
            if (child.name == "EmptyNotice")
            {
                emptyNoticeGO = child.gameObject;
                emptyNoticeGO.SetActive(false);
                continue;
            }
            if (emptyNoticeGO != null && child.gameObject == emptyNoticeGO) continue;
            if (child.name == "RewardRowTemplate")
            {
                child.gameObject.SetActive(false);
                continue;
            }
            child.SetParent(null);
            Destroy(child.gameObject);
        }
        activeRewardRows.Clear();

        if (currentChest == null || currentChest.currentChestLoot == null || currentChest.currentChestLoot.Count == 0)
        {
            ShowEmptyChestNotice();
            return;
        }

        if (emptyNoticeGO != null)
        {
            emptyNoticeGO.SetActive(false);
        }

        int validCount = 0;
        for (int i = 0; i < currentChest.currentChestLoot.Count; i++)
        {
            ItemSlot slot = currentChest.currentChestLoot[i];
            if (slot == null || slot.itemData == null || slot.amount <= 0) continue;

            CreateRewardRow(slot, validCount);
            validCount++;
        }

        if (validCount == 0)
        {
            ShowEmptyChestNotice();
        }
        else
        {
            chestItemsContainer.sizeDelta = new Vector2(0, validCount * (52f + 6f) + 12f);
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(chestItemsContainer);

        ScrollRect chestSR = chestItemsContainer.GetComponentInParent<ScrollRect>();
        if (chestSR != null)
        {
            chestSR.verticalNormalizedPosition = 1f;
            chestSR.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }
    }

    private void ShowEmptyChestNotice()
    {
        if (chestItemsContainer == null) return;

        if (emptyNoticeGO == null)
        {
            Transform t = chestItemsContainer.Find("EmptyNotice");
            if (t != null) emptyNoticeGO = t.gameObject;
        }

        if (emptyNoticeGO != null)
        {
            emptyNoticeGO.transform.SetParent(chestItemsContainer, false);
            emptyNoticeGO.SetActive(true);
            emptyNoticeGO.transform.SetAsLastSibling();
        }
    }

    private void CreateRewardRow(ItemSlot slot, int slotIndex)
    {
        if (slot == null || slot.itemData == null || slot.amount <= 0 || chestItemsContainer == null) return;
        ItemData item = slot.itemData;

        Transform template = chestItemsContainer.Find("RewardRowTemplate");
        GameObject rowGO = template != null 
            ? Instantiate(template.gameObject, chestItemsContainer) 
            : null;

        if (rowGO == null) return;

        rowGO.name = $"RewardItem_{slotIndex}_{item.itemName}";
        rowGO.SetActive(true);

        Transform slotBoxTrans = rowGO.transform.Find("SlotBox");
        if (slotBoxTrans != null)
        {
            Transform iconTrans = slotBoxTrans.Find("Icon");
            if (iconTrans != null)
            {
                Image iconImg = iconTrans.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.preserveAspect = true;
                    iconImg.sprite = item.itemIcon;
                }
            }
        }

        Transform infoTrans = rowGO.transform.Find("Info");
        if (infoTrans != null)
        {
            TextMeshProUGUI infoTMP = infoTrans.GetComponent<TextMeshProUGUI>();
            if (infoTMP != null)
            {
                
                infoTMP.fontSize = 11.5f;
                infoTMP.alignment = TextAlignmentOptions.MidlineLeft;
                string tag = GetItemTag(item);
                infoTMP.text = $"<b>{item.itemName}</b> <color=#9A3D00>x{slot.amount}</color> {tag}\n<size=10.5>{GetItemDescription(item)}</size>";
            }
        }

        Transform btnTrans = rowGO.transform.Find("TakeBtn");
        if (btnTrans != null)
        {
            Button btn = btnTrans.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                ItemSlot slotRef = slot;
                btn.onClick.AddListener(() =>
                {
                    btn.interactable = false;
                    OnTakeItemClicked(slotRef);
                });
            }
        }

        activeRewardRows.Add(rowGO);
    }

    private string GetItemTag(ItemData item)
    {
        if (item == null) return "";
        string nameLower = item.name.ToLower();
        string itemNameLower = !string.IsNullOrEmpty(item.itemName) ? item.itemName.ToLower() : "";
        if (item.itemType == ItemData.ItemType.Seed || nameLower.Contains("seed") || itemNameLower.Contains("seed") || itemNameLower.Contains("hạt giống"))
        {
            return "<color=#166534>[HẠT GIỐNG]</color>";
        }
        if (RewardChest.IsAdvancedComboFood(item))
        {
            return "<color=#B45309>[MÓN ĂN]</color>";
        }
        return "<color=#1D4ED8>[NÔNG SẢN]</color>";
    }

    private string GetItemDescription(ItemData item)
    {
        if (item == null) return "";
        if (item is FoodData food)
        {
            return $"<color=#991B1B><b>+{food.healthValue} HP</b></color> <color=#64748B>|</color> <color=#9A3D00><b>+{food.hungerValue} Độ No</b></color>";
        }
        string itemNameLower = !string.IsNullOrEmpty(item.itemName) ? item.itemName.ToLower() : "";
        if (item.itemType == ItemData.ItemType.Seed || item.name.ToLower().Contains("seed") || itemNameLower.Contains("seed") || itemNameLower.Contains("hạt giống"))
        {
            return "<color=#166534>Trồng tại nông trại để thu hoạch</color>";
        }
        return "<color=#4A2511>Tài nguyên quý giá</color>";
    }

    private void UpdateControlsState()
    {
        bool hasItems = currentChest != null && currentChest.currentChestLoot != null && currentChest.currentChestLoot.Count > 0;
        if (lootAllButton != null)
        {
            lootAllButton.interactable = hasItems;
        }
    }
    #endregion

    #region Action Handlers
    private void OnTakeItemClicked(ItemSlot targetSlot)
    {
        if (currentChest == null || backpackContainer == null || targetSlot == null) return;

        // Find the item in the current loot list by reference (safe after RemoveAt shifts indices)
        int foundIndex = -1;
        for (int i = 0; i < currentChest.currentChestLoot.Count; i++)
        {
            if (currentChest.currentChestLoot[i] == targetSlot)
            {
                foundIndex = i;
                break;
            }
        }

        if (foundIndex < 0)
        {
            // Already claimed (double-click race), just refresh
            RefreshAll();
            return;
        }

        bool success = currentChest.ClaimSingleItem(foundIndex, backpackContainer, out string message);
        if (success)
        {
            SetHint($"<color=#166534>Đã nhận:</color> {message}");
        }
        else
        {
            SetHint($"<color=#991B1B>{message}</color>");
        }
        RefreshAll();
    }

    public void OnLootAllClicked()
    {
        if (currentChest == null || backpackContainer == null) return;

        int claimed = currentChest.ClaimAllLoot(backpackContainer, out bool isFull);
        if (claimed > 0)
        {
            string msg = $"<color=#166534>Đã thu thập {claimed} xấp vật phẩm vào ba lô!</color>";
            if (isFull)
            {
                msg += " <color=#B45309>(Ba lô hiện đã đầy!)</color>";
            }
            SetHint(msg);
            RefreshAll();
        }
        else if (isFull)
        {
            SetHint("<color=#991B1B>Ba lô đã đầy! Hãy dọn bớt ô trống trước.</color>");
        }
    }

    private int lootCountWarnedAbout = 0;

    /// <summary>
    /// Leaving takes everything that still fits. If the backpack is full, warns once before leaving items behind.
    /// </summary>
    public void OnContinueClicked()
    {
        OnLootAllClicked();

        int remaining = currentChest != null && currentChest.currentChestLoot != null ? currentChest.currentChestLoot.Count : 0;
        if (remaining > 0 && remaining != lootCountWarnedAbout)
        {
            lootCountWarnedAbout = remaining;
            SetHint($"<color=#991B1B>Ba lô đầy! Còn {remaining} món sẽ bị BỎ LẠI. Bấm lần nữa để bỏ, hoặc dọn bớt ba lô.</color>");
            return;
        }
        Close();
    }

    private void SetHint(string message)
    {
        if (hintText != null)
        {
            hintText.text = message;
        }
    }
    #endregion

    #region Backpack UI Integration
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

        foreach (var slot in backpackSlots)
        {
            if (slot != null) Destroy(slot.gameObject);
        }
        backpackSlots.Clear();

        if (slotPrefab == null)
        {
            Debug.LogWarning("[RewardUI] slotPrefab is null, cannot build backpack slots!");
            return;
        }

        for (int i = 0; i < container.maxSlots; i++)
        {
            GameObject slotObj = Instantiate(slotPrefab, backpackSlotsParent);
            slotObj.name = $"BackpackSlot_{i}";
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
        Canvas.ForceUpdateCanvases();
        if (backpackSlotsParent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(backpackSlotsParent);
        }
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
    #endregion
}
