using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dungeon Expedition Summary UI.
/// Automatically shown when player leaves the Dungeon (Victory, Safe Retreat at Camp, or Defeat).
/// - Detailed statistics on floor, stages cleared, Boss status, active blessing, HP/Fullness.
/// - Displays all loot secured in backpack with clean scrollview.
/// - Clear notice regarding protection (Divine Protection / Starter Protection) or lost loot.
/// - "Return to Farm" button completes the run and transitions back to Base.
/// </summary>
public class DungeonSummaryUI : MonoBehaviour
{
    public enum ExpeditionResult
    {
        Victory,    // Defeated Boss or cleared floor
        Retreat,    // Safely retreated at Camp
        Defeat      // Depleted HP / Fallen in battle
    }

    #region Singleton & Factory
    private static DungeonSummaryUI _instance;
    public static DungeonSummaryUI Instance => _instance;
    public static bool HasConfirmedReturn { get; set; } = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        HasConfirmedReturn = false;
    }

    public static DungeonSummaryUI EnsureInstance()
    {
        if (_instance != null)
        {
            return _instance;
        }

        DungeonSummaryUI found = FindFirstObjectByType<DungeonSummaryUI>(FindObjectsInactive.Include);
        if (found != null)
        {
            _instance = found;
            return _instance;
        }

        return null;
    }
    #endregion

    #region UI Elements
    [Header("Panels")]
    [SerializeField] public GameObject summaryPanel;
    [SerializeField] public Canvas canvas;
    [SerializeField] public Transform itemsGridContainer;
    [SerializeField] public ScrollRect itemsScrollRect;

    [Header("Header Elements")]
    [SerializeField] public Image headerBannerImg;
    [SerializeField] public Image headerIcon;
    [SerializeField] public TextMeshProUGUI titleText;
    [SerializeField] public TextMeshProUGUI subtitleText;

    [Header("Left Stats Elements")]
    [SerializeField] public TextMeshProUGUI statFloorText;
    [SerializeField] public TextMeshProUGUI statStagesText;
    [SerializeField] public TextMeshProUGUI statBossText;
    [SerializeField] public TextMeshProUGUI statHealthText;
    [SerializeField] public TextMeshProUGUI statBlessingText;
    [SerializeField] public TextMeshProUGUI statDayTransitionText;
    [SerializeField] public TextMeshProUGUI specialNoticeText;

    [Header("Right Loot Header")]
    [SerializeField] public TextMeshProUGUI lootHeaderTitle;

    [Header("Controls")]
    [SerializeField] public Button returnToBaseButton;
    [SerializeField] public TextMeshProUGUI returnButtonText;

    private readonly List<GameObject> activeItemCards = new();
    private GameObject emptyLootNoticeGO;
    private Action onConfirmedReturnCallback;
    private ExpeditionResult currentResult = ExpeditionResult.Retreat;
    private int calculatedDaysToAdvance = 1;

    public bool IsOpen => summaryPanel != null && summaryPanel.activeSelf;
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

        if (summaryPanel != null)
        {
            summaryPanel.SetActive(false);
        }

        if (returnToBaseButton != null)
        {
            returnToBaseButton.onClick.RemoveListener(OnReturnClicked);
            returnToBaseButton.onClick.AddListener(OnReturnClicked);
        }
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private int openedFrame = -1;

    private void Update()
    {
        if (IsOpen)
        {
            if (Time.frameCount <= openedFrame) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                UIEscapeManager.ConsumeEscape();
                OnReturnClicked();
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                OnReturnClicked();
            }
        }
    }
    #endregion

    #region Public API
    /// <summary>
    /// Shows the expedition summary modal with corresponding result.
    /// </summary>
    public void Show(ExpeditionResult result, Action onConfirmReturn = null)
    {
        if (summaryPanel == null)
        {
            onConfirmReturn?.Invoke();
            return;
        }

        HasConfirmedReturn = false;
        openedFrame = Time.frameCount;
        currentResult = result;
        onConfirmedReturnCallback = onConfirmReturn;

        summaryPanel.SetActive(true);
        summaryPanel.transform.SetAsLastSibling();
        UIEscapeManager.NotifyModalOpened("DungeonSummary");

        if (CombatUI.Instance != null && CombatUI.Instance.gameObject != null)
        {
            if (CombatUI.Instance.GetComponent<Canvas>() == null && (canvas == null || CombatUI.Instance.gameObject != canvas.gameObject))
            {
                CombatUI.Instance.gameObject.SetActive(false);
            }
            else
            {
                if (CombatUI.Instance.targetInfoPanel != null) CombatUI.Instance.targetInfoPanel.SetActive(false);
                if (CombatUI.Instance.foodPanel != null) CombatUI.Instance.foodPanel.SetActive(false);
                if (CombatUI.Instance.victoryPanel != null) CombatUI.Instance.victoryPanel.SetActive(false);
                if (CombatUI.Instance.defeatPanel != null) CombatUI.Instance.defeatPanel.SetActive(false);
                if (CombatUI.Instance.rewardPanel != null) CombatUI.Instance.rewardPanel.SetActive(false);
                CombatUI.Instance.enabled = false;
            }
        }
        if (CampUI.Instance != null)
        {
            CampUI.Instance.HideCampScreen();
        }
        if (FloorVictoryUI.Instance != null)
        {
            FloorVictoryUI.Instance.Close();
        }

        PopulateExpeditionData(result);

        if (itemsScrollRect != null)
        {
            itemsScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    public void Close()
    {
        if (summaryPanel != null)
        {
            summaryPanel.SetActive(false);
        }
        UIEscapeManager.NotifyModalClosed("DungeonSummary");
    }
    #endregion

    #region Data Population
    private void PopulateExpeditionData(ExpeditionResult result)
    {
        // 1. Gather Systems Data
        int floorNum = 1;
        int stagesCleared = 0;
        int totalStages = 5;
        bool bossDefeated = false;

        WaveManager wm = WaveManager.Instance != null ? WaveManager.Instance : FindFirstObjectByType<WaveManager>();
        ProgressionManager pm = ProgressionManager.Instance;
        PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();

        if (wm != null)
        {
            FloorData activeFloor = wm.GetActiveFloor();
            floorNum = activeFloor != null ? activeFloor.floorNumber : (pm != null ? pm.currentFloor : 1);
            stagesCleared = Mathf.Max(0, wm.GetCurrentWaveIndex());
            totalStages = wm.GetTotalStages();
        }
        else if (pm != null)
        {
            floorNum = pm.currentFloor;
        }

        if (pm != null)
        {
            bossDefeated = pm.IsBossDefeated(floorNum);
        }

        if (result == ExpeditionResult.Victory)
        {
            bossDefeated = true;
            stagesCleared = totalStages;
        }

        // Calculate DaysAdvanced = max(1, floor(W / 2) + (bossDefeated ? 1 : 0))
        if (floorNum == 0)
        {
            calculatedDaysToAdvance = 1; // Tutorial floor always advances exactly 1 day
        }
        else
        {
            int bossBonus = bossDefeated ? 1 : 0;
            calculatedDaysToAdvance = Mathf.Max(1, (stagesCleared / 2) + bossBonus);
        }

        // 2. Style Header
        ApplyHeaderTheme(result, floorNum);

        // 3. Stats Column
        if (statFloorText != null)
        {
            statFloorText.text = $"<b>[Tầng Khám Phá]</b> <color=#FFE066>Tầng {floorNum}</color>";
        }

        if (statStagesText != null)
        {
            bool isTopDown = wm != null && wm.useTopDownDungeonMode;
            if (isTopDown)
            {
                var desc = DungeonFloorCatalog.GetFloorDescriptor(floorNum);
                string zoneLabel = DungeonFloorCatalog.GetFloorTypeDisplayName(desc.floorType);
                if (floorNum == DungeonFloorCatalog.MineHubFloor && DungeonTopDownManager.Instance != null)
                {
                    zoneLabel += $" (Độ sâu {DungeonTopDownManager.Instance.currentMineDepth})";
                }
                statStagesText.text = $"<b>[Khu Vực]</b> <color=#A0E8AF>{zoneLabel}</color>";
            }
            else
            {
                statStagesText.text = $"<b>[Chặng Đã Vượt]</b> <color=#A0E8AF>{stagesCleared}/{totalStages} Chặng</color>";
            }
        }

        if (statBossText != null)
        {
            if (bossDefeated)
            {
                statBossText.text = "<b>[Thủ Lĩnh]</b> <color=#FFD700>ĐÃ ĐÁNH BẠI</color>";
            }
            else if (result == ExpeditionResult.Retreat)
            {
                statBossText.text = "<b>[Thủ Lĩnh]</b> <color=#88CCFF>Rút Lui An Toàn</color>";
            }
            else
            {
                statBossText.text = "<b>[Thủ Lĩnh]</b> <color=#FF7777>Chưa Đánh Bại</color>";
            }
        }

        if (statHealthText != null && ps != null)
        {
            statHealthText.text = $"<b>[Sinh Lực]</b> {ps.currentHealth}/{ps.maxHealth} HP   |   <b>[Độ No]</b> {ps.currentHunger}/{ps.maxHunger}";
        }
        else if (statHealthText != null)
        {
            statHealthText.text = "<b>[Sinh Lực]</b> Khỏe mạnh";
        }

        if (statBlessingText != null)
        {
            if (pm != null && pm.activeBlessing != BlessingType.None)
            {
                BlessingInfo info = BlessingDatabase.GetBlessingInfo(pm.activeBlessing);
                string bName = info != null ? info.title : pm.activeBlessing.ToString();
                statBlessingText.text = $"<b>[Phước Lành]</b> <color=#88FFDD>{bName}</color>";
            }
            else
            {
                statBlessingText.text = "<b>[Phước Lành]</b> <color=#AAAAAA>Không kích hoạt</color>";
            }
        }

        // 4. Real-Time Clock Notice (continuous DayManager clock — no artificial +1 day jump on teleport/return)
        if (statDayTransitionText != null)
        {
            DayManager dm = DayManager.Instance;
            int curDay = dm != null ? dm.GetCurrentDay() : PlayerPrefs.GetInt("Farm_CurrentDay", 1);
            string timeStr = dm != null ? $"{dm.GetFormattedTime()} ({dm.GetPhaseDisplayName()})" : "06:00";
            statDayTransitionText.text = $"<b>[Thời Gian Hiện Tại]</b> <color=#FFE066>Ngày {curDay} • {timeStr}</color>\n<color=#88FF88><i>(Thời gian thực trôi liên tục; về ngủ tại Giường để qua ngày mới)</i></color>";
        }

        // 4. Special Protection Notice
        if (specialNoticeText != null)
        {
            bool hasKeepLoot = (pm != null && pm.HasBlessing(BlessingType.KeepLootOnDefeat)) || ProgressionManager.LastDefeatKeepLootTriggered;
            bool isStarter = pm != null && pm.IsStarterProtectionActive();

            if (result == ExpeditionResult.Victory)
            {
                specialNoticeText.text = "<color=#66FF88>[CHUYẾN ĐI XUẤT SẮC!]</color>\nToàn bộ chiến lợi phẩm đã được mang về nông trại an toàn.";
            }
            else if (result == ExpeditionResult.Retreat)
            {
                specialNoticeText.text = "<color=#66E0FF>[RÚT LUI AN TOÀN]</color>\nBạn đã trở về nhà an toàn và giữ nguyên 100% vật phẩm trong ba lô.";
            }
            else // Defeat
            {
                if (hasKeepLoot || isStarter)
                {
                    string reason = isStarter ? "Bảo Hộ Tân Thủ" : "Phước Lành Bảo Hộ";
                    specialNoticeText.text = $"<color=#66FF88>[{reason.ToUpper()}]</color>\nDù gục ngã, phước lành đã giúp bạn <b>giữ lại 100% vật phẩm ba lô</b>.";
                }
                else
                {
                    if (ProgressionManager.LastLostItems.Count > 0)
                    {
                        var lostList = new List<string>();
                        int showCount = Mathf.Min(3, ProgressionManager.LastLostItems.Count);
                        for (int l = 0; l < showCount; l++)
                        {
                            var ls = ProgressionManager.LastLostItems[l];
                            if (ls != null && ls.itemData != null)
                                lostList.Add($"{ls.itemData.itemName} x{ls.amount}");
                        }
                        string moreStr = ProgressionManager.LastLostItems.Count > showCount
                            ? $" (+{ProgressionManager.LastLostItems.Count - showCount} loại khác)"
                            : "";
                        specialNoticeText.text =
                            "<color=#FF8866>[ĐÃ GỤC NGÃ TRONG HẦM NGỤC]</color>\n" +
                            "Công cụ, Trang bị & Thức ăn được bảo toàn; bạn bị rơi mất một phần (~35%) tài nguyên chuyến đi:\n" +
                            $"<color=#FFD0A0>{string.Join(", ", lostList)}{moreStr}</color>";
                    }
                    else
                    {
                        specialNoticeText.text =
                            "<color=#FFCC66>[ĐÃ GỤC NGÃ TRONG HẦM NGỤC]</color>\n" +
                            "Toàn bộ Công cụ, Trang bị & Thức ăn trong ba lô đã được giữ an toàn.";
                    }
                }
            }
        }

        // 5. Populate Loot Grid
        PopulateLootGrid(ps != null ? ps.itemContainer : null);
    }

    private void ApplyHeaderTheme(ExpeditionResult result, int floor)
    {
        Color bannerColor;
        string t;
        string sub;
        Sprite iconSp = null;
        Color titleColor;

        switch (result)
        {
            case ExpeditionResult.Victory:
                bannerColor = new Color(0.24f, 0.18f, 0.10f, 1f); // Dark rich mahogany/gold
                t = $"TỔNG KẾT: CHIẾN THẮNG TẦNG {floor}!";
                sub = "Bạn đã đánh bại toàn bộ quái vật và Boss Hầm Ngục!";
                iconSp = DungeonUIAssetHelper.GetChestSprite();
                titleColor = new Color(1f, 0.88f, 0.35f, 1f); // Radiant Gold
                break;

            case ExpeditionResult.Retreat:
                bannerColor = new Color(0.10f, 0.20f, 0.26f, 1f); // Deep Twilight Slate
                t = $"TỔNG KẾT: RÚT LUI AN TOÀN - TẦNG {floor}";
                sub = "Bạn đã rút lui an toàn và bảo toàn toàn bộ chiến lợi phẩm.";
                iconSp = DungeonUIAssetHelper.GetTentSprite();
                titleColor = new Color(0.55f, 0.90f, 1f, 1f); // Radiant Cyan
                break;

            case ExpeditionResult.Defeat:
            default:
                bannerColor = new Color(0.26f, 0.10f, 0.10f, 1f); // Deep Crimson Wine
                t = $"TỔNG KẾT: THẤT BẠI TẠI TẦNG {floor}";
                sub = "Chuyến thám hiểm phải dừng lại trước hiểm nguy hầm ngục. Hãy chuẩn bị kỹ lưỡng và trở lại mạnh mẽ hơn!";
                iconSp = DungeonUIAssetHelper.GetBossSprite();
                titleColor = new Color(1f, 0.65f, 0.65f, 1f); // Radiant Coral
                break;
        }

        if (headerBannerImg != null) { headerBannerImg.color = bannerColor; }

        if (titleText != null)
        {
            titleText.text = t;
            titleText.color = titleColor;
        }

        if (subtitleText != null)
        {
            subtitleText.text = sub;
            subtitleText.color = new Color(0.85f, 0.88f, 0.95f, 1f);
        }

        if (headerIcon != null)
        {
            if (iconSp != null)
            {
                headerIcon.sprite = iconSp;
                headerIcon.gameObject.SetActive(true);
            }
            else
            {
                headerIcon.gameObject.SetActive(false);
            }
        }
    }

    private void PopulateLootGrid(ItemContainer container)
    {
        for (int i = 0; i < activeItemCards.Count; i++)
        {
            if (activeItemCards[i] != null) Destroy(activeItemCards[i]);
        }
        activeItemCards.Clear();

        if (itemsGridContainer == null) return;

        ProgressionManager pm = ProgressionManager.Instance;
        bool hasProtection = ProgressionManager.LastDefeatKeepLootTriggered ||
                             (pm != null && (pm.HasBlessing(BlessingType.KeepLootOnDefeat) || pm.IsStarterProtectionActive()));
        bool isUnprotectedDefeat = currentResult == ExpeditionResult.Defeat && !hasProtection;

        if (isUnprotectedDefeat)
        {
            List<ItemSlot> lostSlots = ProgressionManager.LastLostItems;
            int lostCount = (lostSlots != null) ? lostSlots.Count : 0;

            if (lootHeaderTitle != null)
            {
                lootHeaderTitle.text = $"<color=#FF5252>TÀI NGUYÊN BỊ RƠI MẤT (KHOẢNG 35%) - {lostCount} LOẠI</color>";
            }

            if (lostSlots == null || lostSlots.Count == 0)
            {
                ShowEmptyNotice("<i>Bạn không bị rơi mất vật phẩm nào.</i>");
                return;
            }

            if (emptyLootNoticeGO != null)
            {
                emptyLootNoticeGO.SetActive(false);
            }

            for (int i = 0; i < lostSlots.Count; i++)
            {
                ItemSlot slot = lostSlots[i];
                if (slot == null || slot.itemData == null || slot.amount <= 0) continue;
                GameObject card = CreateLootCard(slot.itemData, slot.amount, isLost: true);
                if (card != null)
                {
                    activeItemCards.Add(card);
                }
            }
            return;
        }

        List<ItemSlot> validSlots = new();
        if (container != null && container.itemSlots != null)
        {
            for (int i = 0; i < container.itemSlots.Length; i++)
            {
                ItemSlot slot = container.itemSlots[i];
                if (slot != null && slot.itemData != null && slot.amount > 0)
                {
                    validSlots.Add(slot);
                }
            }
        }

        if (lootHeaderTitle != null)
        {
            lootHeaderTitle.text = $"CHIẾN LỢI PHẨM THU ĐƯỢC ({validSlots.Count} VẬT PHẨM)";
        }

        if (validSlots.Count == 0)
        {
            ShowEmptyNotice("<i>Không có vật phẩm nào trong ba lô chuyến đi này.</i>");
            return;
        }

        if (emptyLootNoticeGO != null)
        {
            emptyLootNoticeGO.SetActive(false);
        }

        for (int i = 0; i < validSlots.Count; i++)
        {
            ItemSlot slot = validSlots[i];
            GameObject card = CreateLootCard(slot.itemData, slot.amount, isLost: false);
            if (card != null)
            {
                activeItemCards.Add(card);
            }
        }
    }

    private void ShowEmptyNotice(string message)
    {
        if (emptyLootNoticeGO == null && itemsGridContainer != null)
        {
            Transform t = itemsGridContainer.Find("EmptyLootNotice");
            if (t != null) emptyLootNoticeGO = t.gameObject;
        }

        if (emptyLootNoticeGO != null)
        {
            TextMeshProUGUI tmp = emptyLootNoticeGO.GetComponent<TextMeshProUGUI>();
            if (tmp != null) tmp.text = message;
            emptyLootNoticeGO.SetActive(true);
        }
    }

    private GameObject CreateLootCard(ItemData item, int amount, bool isLost = false)
    {
        if (item == null || itemsGridContainer == null) return null;

        Transform template = itemsGridContainer.Find("LootCardTemplate");
        GameObject cardGO = template != null 
            ? Instantiate(template.gameObject, itemsGridContainer) 
            : null;

        if (cardGO == null) return null;

        cardGO.name = $"Item_{item.itemName}";
        cardGO.SetActive(true);

        Image bg = cardGO.GetComponent<Image>();
        if (bg != null)
        {
            if (isLost)
            {
                bg.color = new Color(0.40f, 0.12f, 0.12f, 0.95f);
            }
            else if (!DungeonUIAssetHelper.ApplyCompSprite(bg, "Comp_Merchant_TradeRowBase"))
            {
                bg.color = new Color(0.18f, 0.13f, 0.10f, 0.95f);
            }
        }

        Transform slotFrameTrans = cardGO.transform.Find("IconSlot");
        if (slotFrameTrans != null)
        {
            Image sfImg = slotFrameTrans.GetComponent<Image>();
            if (sfImg != null)
            {
                if (isLost)
                {
                    sfImg.color = new Color(0.55f, 0.25f, 0.25f, 1f);
                }
                else if (!DungeonUIAssetHelper.ApplyCompSprite(sfImg, "Comp_Merchant_ItemSlot"))
                {
                    sfImg.color = new Color(0.10f, 0.07f, 0.05f, 0.95f);
                }
            }

            Transform iconTrans = slotFrameTrans.Find("Icon");
            if (iconTrans != null)
            {
                Image iconImg = iconTrans.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.sprite = item.itemIcon;
                    iconImg.preserveAspect = true;
                    if (isLost) iconImg.color = new Color(0.95f, 0.55f, 0.55f, 0.85f);
                    iconImg.gameObject.SetActive(item.itemIcon != null);
                }
            }
        }

        Transform labelTrans = cardGO.transform.Find("NameText");
        TextMeshProUGUI labelTMP = labelTrans != null ? labelTrans.GetComponent<TextMeshProUGUI>() : cardGO.GetComponentInChildren<TextMeshProUGUI>();
        if (labelTMP != null)
        {
            
            if (isLost)
            {
                labelTMP.text = $"<s><color=#FFAAAA>{item.itemName}</color></s>\n<color=#FF5555>[ĐÃ MẤT]</color> <color=#FF8888>x{amount}</color>";
            }
            else
            {
                string tag = item.itemType switch
                {
                    ItemData.ItemType.Produce => "<color=#88CCFF>[Nông Sản]</color>",
                    ItemData.ItemType.Seed => "<color=#88FF88>[Hạt Giống]</color>",
                    ItemData.ItemType.Food => "<color=#FFAA44>[Món Ăn]</color>",
                    _ => "<color=#E0E0E0>[Vật Phẩm]</color>"
                };
                labelTMP.text = $"<b>{item.itemName}</b>\n{tag} <color=#FFDD44>x{amount}</color>";
            }
        }

        return cardGO;
    }
    #endregion

    #region Action Handlers
    public void OnReturnClicked()
    {
        if (!IsOpen) return;
        HasConfirmedReturn = true;
        Close();

        // Automatically advance calculated days and update farm crops based on expedition progress
        AdvanceDayOnReturnStatic(calculatedDaysToAdvance);

        if (onConfirmedReturnCallback != null)
        {
            onConfirmedReturnCallback.Invoke();
            onConfirmedReturnCallback = null;
            return;
        }

        // Fallback default: load Base scene
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadBase();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
        }
    }

    /// <summary>
    /// Finalizes returning from Dungeon to Base under the continuous real-time DayManager clock.
    /// Preserves current Day, Clock, SleepDeprived, Stamina & Water (does NOT force-skip a day or grant free sleep).
    /// Restores baseline 50% HP only if the player was knocked out in combat.
    /// </summary>
    public static void AdvanceDayOnReturnStatic(int days = 1)
    {
        DungeonEntrance.SetReturnToEntranceFlag();
        PlayerPrefs.DeleteKey(GameSaveManager.ActiveDungeonFloorKey);

        // 1. Mark run inactive before saving
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.runActive = false;
            ProgressionManager.Instance.ClearRunBlessing();
        }

        // 2. If player was knocked out (HP <= 0), restore baseline recovery HP/Hunger so Base starts alive
        PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
        if (ps != null)
        {
            if (ps.currentHealth <= 0)
            {
                ps.currentHealth = Mathf.Max(1, Mathf.RoundToInt(ps.maxHealth * 0.5f));
                ps.healthBar?.SetHealthBar(ps.currentHealth, ps.maxHealth);
            }
            if (ps.currentHunger < 35)
            {
                ps.currentHunger = 35;
            }

            ps.ClearTemporaryBuffs();
            ps.SaveBackpack(false);
            ps.SaveVitals();
            ps.SaveStamina();
            ps.SaveWater();
        }

        DayManager.Instance?.SaveTimeState(flush: false);
        PlayerPrefs.Save();
        Debug.Log("[DungeonSummaryUI] Expedition return finalized (preserving real-time DayManager clock & Stamina).");
    }
    #endregion
}
