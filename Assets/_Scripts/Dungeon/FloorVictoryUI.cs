using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Grand Floor Victory UI modal.
/// Displayed when the player clears all waves of a Floor and slays the Floor Boss.
/// - Permanent Stats are awarded ONCE upon the first clear of each floor.
/// - Both Left and Right columns feature responsive ScrollRects and sleek vertical scrollbars.
/// </summary>
public class FloorVictoryUI : MonoBehaviour
{
    #region Singleton & References
    private static FloorVictoryUI _instance;
    public static FloorVictoryUI Instance => _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static FloorVictoryUI EnsureInstance()
    {
        if (_instance != null) return _instance;

        FloorVictoryUI found = FindFirstObjectByType<FloorVictoryUI>(FindObjectsInactive.Include);
        if (found != null)
        {
            _instance = found;
            return _instance;
        }

        return null;
    }

    [Header("UI Panels")]
    [SerializeField] public GameObject victoryPanel;
    [SerializeField] public Canvas canvas;
    [SerializeField] public RectTransform rewardItemsContainer;
    [SerializeField] public ScrollRect rightRewardScrollRect;
    [SerializeField] public ScrollRect leftOverviewScrollRect;

    [Header("Header Elements")]
    [SerializeField] public TextMeshProUGUI titleText;
    [SerializeField] public TextMeshProUGUI subtitleText;

    [Header("Permanent Stats Section")]
    [SerializeField] public GameObject statsSectionGO;
    [SerializeField] public TextMeshProUGUI statsBadgesText;

    [Header("Blessing Section")]
    [SerializeField] public GameObject blessingSectionGO;
    [SerializeField] public TextMeshProUGUI blessingDetailsText;

    [Header("Action Buttons")]
    [SerializeField] public Button lootAllButton;
    [SerializeField] public Button returnToBaseButton;
    [SerializeField] public Button nextFloorButton;
    [SerializeField] public TextMeshProUGUI statusHintText;

    private FloorData currentFloor;
    private int currentFloorNum;
    private ItemContainer backpackContainer;
    private ItemContainer homeChestContainer;
    private bool isFirstClearOfThisFloor = false;
    private bool isLootOncePerFloor = false;
    private System.Action onReturnCallback;
    private System.Action onNextFloorCallback;

    private readonly List<ItemSlot> currentRewardLoot = new();
    private readonly List<GameObject> activeRewardRows = new();
    private GameObject emptyNoticeGO;

    public bool IsOpen => victoryPanel != null && victoryPanel.activeInHierarchy;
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

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }

        if (lootAllButton != null)
        {
            lootAllButton.onClick.RemoveListener(OnLootAllClicked);
            lootAllButton.onClick.AddListener(OnLootAllClicked);
        }
        if (returnToBaseButton != null)
        {
            returnToBaseButton.onClick.RemoveListener(OnReturnToBaseClicked);
            returnToBaseButton.onClick.AddListener(OnReturnToBaseClicked);
        }
        if (nextFloorButton != null)
        {
            nextFloorButton.onClick.RemoveListener(OnNextFloorClicked);
            nextFloorButton.onClick.AddListener(OnNextFloorClicked);
        }
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            UIEscapeManager.ConsumeEscape();
            SetHint("<color=#FFD700>Hãy chọn <b>[VỀ NÔNG TRẠI]</b> hoặc <b>[TẦNG KẾ TIẾP]</b> để tiếp tục.</color>");
        }
    }
    #endregion

    #region Open & Flow
    public void Open(FloorData floorData, int floorNumber, ItemContainer backpack, System.Action onReturnToBase, System.Action onNextFloor)
    {
        bool isFirst = ProgressionManager.Instance != null && !ProgressionManager.Instance.HasClaimedFirstClearStats(floorNumber >= 0 ? floorNumber : 1);
        Open(floorData, floorNumber, backpack, isFirst, onReturnToBase, onNextFloor);
    }

    public void Open(FloorData floorData, int floorNumber, ItemContainer backpack, bool isFirstClear, System.Action onReturnToBase, System.Action onNextFloor, bool lootOncePerFloor = false)
    {
        CloseConflictingPanels();

        currentFloor = floorData;
        currentFloorNum = floorNumber >= 0 ? floorNumber : (floorData != null ? floorData.floorNumber : 1);
        backpackContainer = backpack;
        isFirstClearOfThisFloor = isFirstClear;
        isLootOncePerFloor = lootOncePerFloor;
        onReturnCallback = onReturnToBase;
        onNextFloorCallback = onNextFloor;

        LoadHomeChestContainer();

        if (victoryPanel != null)
        {
            DungeonUIAssetHelper.EnsureParentCanvasActive(victoryPanel);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            victoryPanel.SetActive(true);
            victoryPanel.transform.SetAsLastSibling();
        }
        UIEscapeManager.NotifyModalOpened("FloorVictory");

        AudioManager.Instance?.PlayVictoryJingle(resumeDungeonAfter: false);

        DungeonFloorDescriptor desc = currentFloorNum > 0 ? DungeonFloorCatalog.GetFloorDescriptor(currentFloorNum) : null;
        string floorName = !string.IsNullOrEmpty(currentFloor?.floorName)
            ? currentFloor.floorName
            : (currentFloorNum == 0 ? "TẦNG HƯỚNG DẪN" : (desc != null ? desc.floorName : $"Tầng {currentFloorNum}"));
        string bossName = !string.IsNullOrEmpty(currentFloor?.bossName)
            ? currentFloor.bossName
            : (desc != null && !string.IsNullOrEmpty(desc.bossName) ? desc.bossName : "Trùm Hầm Ngục");

        if (titleText != null)
        {
            if (currentFloorNum == 0)
            {
                titleText.text = "HOÀN THÀNH HƯỚNG DẪN HẦM NGỤC!";
            }
            else if (currentFloorNum >= DungeonFloorCatalog.MaxFloor)
            {
                titleText.text = "BẠN ĐÃ CHINH PHỤC HẦM NGỤC!";
            }
            else if (desc != null && desc.floorType == DungeonFloorType.EcosystemFarm)
            {
                titleText.text = $"THÔNG QUA KHU SINH THÁI TẦNG {currentFloorNum}!";
            }
            else if (desc != null && desc.unlockCondition == FloorUnlockConditionType.ResourceOffering)
            {
                titleText.text = $"DÂNG LỄ VẬT MỞ CỔNG TẦNG {currentFloorNum}!";
            }
            else if (desc != null && DungeonFloorCatalog.IsSafeHubFloor(currentFloorNum))
            {
                titleText.text = $"ĐÃ QUA TRẠM TẦNG {currentFloorNum}: {floorName.ToUpper()}!";
            }
            else
            {
                titleText.text = $"CHIẾN THẮNG TẦNG {currentFloorNum}: {floorName.ToUpper()}!";
            }
        }
        if (subtitleText != null)
        {
            if (currentFloorNum == 0)
            {
                subtitleText.text = "BẠN ĐÃ LÀM QUEN THÀNH CÔNG VỚI CHIẾN ĐẤU, RƯƠNG VÀ TRẠI NGHỈ CHÂN!";
            }
            else if (currentFloorNum >= DungeonFloorCatalog.MaxFloor)
            {
                subtitleText.text = "ĐÂY LÀ TẦNG CUỐI HIỆN TẠI. BẠN VẪN CÓ THỂ QUAY LẠI KHAI THÁC BẤT CỨ LÚC NÀO.";
            }
            else if (desc != null && desc.floorType == DungeonFloorType.EcosystemFarm)
            {
                subtitleText.text = $"KHU CANH TÁC HẦM NGỤC [{floorName.ToUpper()}] ĐÃ MỞ CỔNG!";
            }
            else if (desc != null && desc.unlockCondition == FloorUnlockConditionType.ResourceOffering)
            {
                subtitleText.text = $"CỔNG DỊCH CHUYỂN [{floorName.ToUpper()}] ĐÃ ĐƯỢC KHAI MỞ!";
            }
            else if (desc != null && DungeonFloorCatalog.IsSafeHubFloor(currentFloorNum))
            {
                subtitleText.text = "BẠN CÓ THỂ TIẾP TỤC XUỐNG TẦNG SÂU HƠN HOẶC TRỞ VỀ NÔNG TRẠI!";
            }
            else
            {
                subtitleText.text = $"THỦ LĨNH HẦM NGỤC [{bossName.ToUpper()}] ĐÃ BỊ TIÊU DIỆT!";
            }
        }

        // Setup stats & blessings
        SetupPermanentStats();
        SetupBlessingUnlockDisplay();
        SetupFloorLoot();

        if (statusHintText != null)
        {
            statusHintText.text = currentRewardLoot.Count > 0
                ? "Bấm <b>[NHẬN TẤT CẢ]</b> để nhận đồ vào túi (quá tải sẽ tự động chuyển về Rương Nhà)."
                : "Bạn đã nhận hết phần thưởng của tầng này. Hãy chọn đi tiếp hoặc về nông trại.";
        }

        // Reset scroll position to top
        if (leftOverviewScrollRect != null) leftOverviewScrollRect.verticalNormalizedPosition = 1f;
        if (rightRewardScrollRect != null) rightRewardScrollRect.verticalNormalizedPosition = 1f;

        RefreshRewardItems();
        SetupButtonsState();

        // Rebuild left overview column (RefreshRewardItems already rebuilt canvases & rewardItemsContainer)
        if (leftOverviewScrollRect != null && leftOverviewScrollRect.content != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(leftOverviewScrollRect.content);
        }

        Debug.Log($"[FloorVictoryUI] Floor {currentFloorNum} victory opened cleanly (FirstClear: {isFirstClearOfThisFloor}). Rewards: {currentRewardLoot.Count}");
    }

    /// <summary>
    /// Opens the modal when player enters an empty boss chamber (boss has not respawned yet).
    /// Player can choose to proceed to next floor or return safely to farm.
    /// </summary>
    public void OpenEmptyBossRoom(FloorData floorData, int floorNumber, int daysUntilReset, System.Action onReturnToBase, System.Action onNextFloor)
    {
        CloseConflictingPanels();

        currentFloor = floorData;
        currentFloorNum = floorNumber > 0 ? floorNumber : (floorData != null ? floorData.floorNumber : 1);
        isFirstClearOfThisFloor = false;
        isLootOncePerFloor = false;
        onReturnCallback = onReturnToBase;
        onNextFloorCallback = onNextFloor;

        LoadHomeChestContainer();

        if (victoryPanel != null)
        {
            DungeonUIAssetHelper.EnsureParentCanvasActive(victoryPanel);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            victoryPanel.SetActive(true);
            victoryPanel.transform.SetAsLastSibling();
        }
        UIEscapeManager.NotifyModalOpened("FloorVictory");

        AudioManager.Instance?.PlayVictoryJingle(resumeDungeonAfter: false);

        string floorName = !string.IsNullOrEmpty(currentFloor?.floorName) ? currentFloor.floorName : $"Tầng {currentFloorNum}";
        string bossName = !string.IsNullOrEmpty(currentFloor?.bossName) ? currentFloor.bossName : "Trùm Hầm Ngục";

        if (titleText != null)
        {
            titleText.text = $"TẦNG {currentFloorNum}: PHÒNG TRÙM TRỐNG";
        }
        if (subtitleText != null)
        {
            subtitleText.text = $"TRÙM [{bossName.ToUpper()}] CHƯA HỒI SINH (CẦN NGHỈ NGƠI {daysUntilReset} NGÀY)";
        }

        if (statsSectionGO != null) statsSectionGO.SetActive(true);
        if (statsBadgesText != null)
        {
            statsBadgesText.text = $"<b>TRẠNG THÁI PHÒNG:</b> <color=#55FF88>[AN TOÀN]</color>\n\n" +
                $"<color=#DCE4EC>Thủ lĩnh <b>{bossName}</b> đã bị hạ gục trước đó.\n" +
                $"Cần nghỉ ngơi <b>{daysUntilReset} ngày</b> tại Nông Trại để trùm hồi sinh.</color>\n\n" +
                $"<size=11><color=#68D391>Bạn có thể tiếp tục tiến vào tầng tiếp theo hoặc trở về nông trại an toàn!</color></size>";
        }

        if (blessingSectionGO != null) blessingSectionGO.SetActive(false);

        // Empty rewards
        currentRewardLoot.Clear();
        SetupButtonsState();

        if (statusHintText != null)
        {
            statusHintText.text = "Chọn <b>[TẦNG KẾ TIẾP]</b> để tiếp tục khám phá, hoặc <b>[VỀ NÔNG TRẠI]</b> để an toàn mang đồ về.";
        }

        if (leftOverviewScrollRect != null) leftOverviewScrollRect.verticalNormalizedPosition = 1f;
        if (rightRewardScrollRect != null) rightRewardScrollRect.verticalNormalizedPosition = 1f;

        RefreshRewardItems();
        SetupButtonsState();

        if (emptyNoticeGO != null)
        {
            TextMeshProUGUI tmp = emptyNoticeGO.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = "<b>KHÔNG CÓ PHẦN THƯỞNG TRÙM</b>\n<size=10.5><color=#F6AD55>Trùm chưa hồi sinh nên không có thêm chiến lợi phẩm đặc biệt.</color></size>";
            }
        }

        Canvas.ForceUpdateCanvases();
        if (leftOverviewScrollRect != null && leftOverviewScrollRect.content != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(leftOverviewScrollRect.content);
        }

        Debug.Log($"[FloorVictoryUI] Floor {currentFloorNum} Empty Boss Room opened. Days until reset: {daysUntilReset}");
    }

    private void CloseConflictingPanels()
    {
        if (CombatUI.Instance != null)
        {
            if (CombatUI.Instance.victoryPanel != null) CombatUI.Instance.victoryPanel.SetActive(false);
            if (CombatUI.Instance.rewardPanel != null) CombatUI.Instance.rewardPanel.SetActive(false);
            if (CombatUI.Instance.defeatPanel != null) CombatUI.Instance.defeatPanel.SetActive(false);
        }
        if (LootUI.Instance != null && LootUI.Instance.IsOpen)
        {
            LootUI.Instance.Close();
        }
        if (RewardUI.Instance != null && RewardUI.Instance.IsOpen)
        {
            RewardUI.Instance.Close();
        }
    }

    public void Close()
    {
        if (!IsOpen) return;
        PlayerStats.Instance?.SaveBackpack(false);
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }
        UIEscapeManager.NotifyModalClosed("FloorVictory");
    }

    private void LoadHomeChestContainer()
    {
        if (homeChestContainer != null) return;
        ItemContainer[] containers = GameAssetHelper.LoadAll<ItemContainer>();
        for (int i = 0; i < containers.Length; i++)
        {
            if (containers[i] != null && containers[i].name.ToLower().Contains("homechest"))
            {
                homeChestContainer = containers[i];
                HomeChest.LoadContainer(homeChestContainer);
                break;
            }
        }
    }
    #endregion

    #region Stats & Blessings Configuration
    private void SetupPermanentStats()
    {
        if (statsSectionGO == null || statsBadgesText == null) return;

        int bonusATK = currentFloor != null ? currentFloor.bonusPermanentATK : 0;
        int bonusDEF = currentFloor != null ? currentFloor.bonusPermanentDEF : 0;
        int bonusHP = currentFloor != null ? currentFloor.bonusPermanentMaxHP : 0;
        int bonusSpeed = currentFloor != null ? currentFloor.bonusPermanentSpeed : 0;

        if (bonusATK == 0 && bonusDEF == 0 && bonusHP == 0 && bonusSpeed == 0)
        {
            switch (currentFloorNum)
            {
                case 0:
                    bonusHP = 5;
                    break;
                case 1:
                    bonusATK = 1;
                    bonusHP = 5;
                    break;
                case 2:
                    bonusDEF = 1;
                    bonusHP = 10;
                    break;
                case 3:
                    bonusATK = 2;
                    bonusSpeed = 2;
                    bonusHP = 15;
                    break;
                default:
                    bonusATK = 1;
                    bonusDEF = 1;
                    bonusHP = 10;
                    break;
            }
        }

        // Check first clear condition
        bool hasClaimedBefore = ProgressionManager.Instance != null && ProgressionManager.Instance.HasClaimedFirstClearStats(currentFloorNum);
        bool shouldGrantFirstClearBonus = isFirstClearOfThisFloor && !hasClaimedBefore;

        if (shouldGrantFirstClearBonus)
        {
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.ApplyPermanentStatBonus(bonusATK, bonusDEF, bonusHP, bonusSpeed);
                ProgressionManager.Instance.MarkFirstClearStatsClaimed(currentFloorNum);
            }

            List<string> badges = new();
            if (bonusATK > 0) badges.Add($"  <color=#FF6B6B>+{bonusATK}</color> Tấn công");
            if (bonusDEF > 0) badges.Add($"  <color=#54A0FF>+{bonusDEF}</color> Phòng thủ");
            if (bonusHP > 0) badges.Add($"  <color=#1DD1A1>+{bonusHP}</color> Máu tối đa");
            if (bonusSpeed > 0) badges.Add($"  <color=#FECA57>+{bonusSpeed}</color> Tốc độ");

            statsBadgesText.text = $"<color=#FFE082><b>THƯỞNG LẦN ĐẦU VƯỢT TẦNG:</b></color>\n{string.Join("\n", badges)}\n\n<size=11><color=#88FF88>Các chỉ số này đã được cộng vĩnh viễn vào nhân vật của bạn!</color></size>";
        }
        else
        {
            // Already cleared previously or claimed reward
            string repeatNote = isLootOncePerFloor
                ? "* Mỗi tầng chỉ thưởng chỉ số vĩnh viễn và vật phẩm qua cổng một lần."
                : "* Vượt lại tầng này sẽ nhận được chiến lợi phẩm rương, không cộng thêm chỉ số vĩnh viễn.";
            statsBadgesText.text = $"<color=#88FF88><b>TRẠNG THÁI: [ĐÃ NHẬN THƯỞNG]</b></color>\n\n<color=#D0D4DC>Bạn đã nhận chỉ số vĩnh viễn của Tầng {currentFloorNum} ở lần vượt trước.</color>\n\n<size=11><color=#FFD070><i>{repeatNote}</i></color></size>";
        }

        statsSectionGO.SetActive(true);
    }

    private void SetupBlessingUnlockDisplay()
    {
        if (blessingSectionGO == null || blessingDetailsText == null) return;

        string blessingLine = "";
        switch (currentFloorNum)
        {
            case 0:
                blessingLine = "- <color=#55CCFF><b>[BẢO HỘ] Hộ Mệnh Khởi Đầu:</b></color>\n   Bảo vệ toàn bộ vật phẩm trong túi khi thất bại ở Tầng 1 (trước khi hạ Boss Tầng 1).\n\n- <color=#FFD700><b>[MỞ KHÓA] Tầng 1 Chính Thức:</b></color>\n   Tầng 1 Hầm Ngục đã sẵn sàng để bạn chinh phục!";
                break;
            case 1:
                blessingLine = "- <color=#FFD700><b>[PHÁO ĐÀI] Pháo Đài Vững Chắc:</b></color>\n   Cộng Thủ vào Công; Phòng thủ hồi +1 Thể Lực.\n\n- <color=#55FF88><b>[THẦN TỐC] Xung Kích Thần Tốc:</b></color>\n   +4 Tốc Độ, tăng sát thương khi nhanh hơn kẻ địch.";
                break;
            case 2:
                blessingLine = "- <color=#FFD700><b>[PHẢN ĐÒN] Khiên No Nê:</b></color>\n   Tăng Thủ theo cấp độ khi no bụng & phản 35% sát thương.\n\n- <color=#D070FF><b>[ĂN MÒN] Hủ Bại Ăn Mòn:</b></color>\n   Gây 3-6 độc chuẩn theo tầng và giảm 1 Thủ của kẻ thù.";
                break;
            case 3:
                blessingLine = "- <color=#FFD700><b>[ĐẠI TIỆC] Đại Tiệc Bất Tận:</b></color>\n   Hiệu ứng thức ăn kéo dài gấp đôi; món ăn đầu tiên mỗi lượt tốn 0 Thể Lực.";
                break;
            default:
                blessingLine = "- <color=#FFD700><b>[CỔ ĐẠI] Sức Mạnh Cổ Đại:</b></color>\n   Toàn bộ phước lành cổ đại đã sẵn sàng sử dụng.";
                break;
        }

        blessingDetailsText.text = $"{blessingLine}\n\n<size=11><color=#FFE090><i>Kích hoạt phước lành tại Tượng Thần ở Nông Trại trước mỗi chuyến đi.</i></color></size>";
        blessingSectionGO.SetActive(true);
    }

    private void SetupFloorLoot()
    {
        currentRewardLoot.Clear();

        if (currentFloor != null && currentFloor.clearRewardItems != null && currentFloor.clearRewardItems.Length > 0)
        {
            for (int i = 0; i < currentFloor.clearRewardItems.Length; i++)
            {
                ItemSlot s = currentFloor.clearRewardItems[i];
                if (s != null && s.itemData != null)
                {
                    int amt = s.amount > 0 ? s.amount : 1;
                    currentRewardLoot.Add(new ItemSlot { itemData = s.itemData, amount = amt });
                }
            }
        }

        if (currentRewardLoot.Count == 0)
        {
            ItemData[] allItems = GameAssetHelper.LoadAll<ItemData>();
            switch (currentFloorNum)
            {
                case 1:
                    AddItemIfExists(allItems, "WheatSeed", 5);
                    AddItemIfExists(allItems, "CarrotSeed", 5);
                    AddItemIfExists(allItems, "Carrot soup", 2);
                    break;
                case 2:
                    AddItemIfExists(allItems, "TomatoSeed", 6);
                    AddItemIfExists(allItems, "CabbageSeed", 6);
                    AddItemIfExists(allItems, "CornSeed", 4);
                    AddItemIfExists(allItems, "Tomato Soup", 2);
                    AddItemIfExists(allItems, "Cabbage Salad", 2);
                    break;
                case 3:
                    AddItemIfExists(allItems, "ChilliSeed", 8);
                    AddItemIfExists(allItems, "CucumberSeed", 8);
                    AddItemIfExists(allItems, "Spicy tomato cabbage carrot", 3);
                    break;
                case 4:
                    AddItemIfExists(allItems, "ChilliSeed", 8);
                    AddItemIfExists(allItems, "Corn butter", 3);
                    AddItemIfExists(allItems, "Item_Boss_SlimeCore", 2);
                    break;
                case 5:
                    AddItemIfExists(allItems, "CucumberSeed", 10);
                    AddItemIfExists(allItems, "Spicy tomato cabbage carrot", 3);
                    AddItemIfExists(allItems, "Item_Boss_SlimeCore", 3);
                    break;
                case 6:
                    AddItemIfExists(allItems, "Corn Spicy", 4);
                    AddItemIfExists(allItems, "Cucumber salad", 4);
                    AddItemIfExists(allItems, "Item_Boss_AncientCrown", 1);
                    break;
                case 7:
                    AddItemIfExists(allItems, "Spicy tomato cabbage carrot", 4);
                    AddItemIfExists(allItems, "Tomato Soup", 5);
                    AddItemIfExists(allItems, "Item_Boss_AncientCrown", 2);
                    break;
                case 8:
                    AddItemIfExists(allItems, "Corn butter", 5);
                    AddItemIfExists(allItems, "Cucumber salad", 5);
                    AddItemIfExists(allItems, "Item_Boss_DarkEssence", 1);
                    AddItemIfExists(allItems, "Item_Boss_AncientCrown", 2);
                    break;
                case 9:
                    AddItemIfExists(allItems, "Spicy tomato cabbage carrot", 5);
                    AddItemIfExists(allItems, "Item_Boss_DarkEssence", 2);
                    AddItemIfExists(allItems, "Item_Boss_AncientCrown", 3);
                    break;
                case 10:
                    AddItemIfExists(allItems, "Item_Boss_DarkEssence", 5);
                    AddItemIfExists(allItems, "Item_Boss_AncientCrown", 5);
                    AddItemIfExists(allItems, "Spicy tomato cabbage carrot", 10);
                    break;
                default:
                    AddItemIfExists(allItems, "CarrotSeed", 6);
                    AddItemIfExists(allItems, "TomatoSeed", 6);
                    break;
            }
        }

        if (isLootOncePerFloor) RemoveAlreadyTakenLoot();
    }

    private string GetLootTakenKey(ItemData item)
    {
        return $"Floor_{currentFloorNum}_ClearLootTaken_{item.name}";
    }

    /// <summary>
    /// Remembers how many of each clear-reward item were taken, so reopening the exit never refills them
    /// while anything left behind because the bags were full can still be claimed later.
    /// </summary>
    private void RecordLootTaken(ItemData item, int amount)
    {
        if (!isLootOncePerFloor || item == null || amount <= 0) return;
        string key = GetLootTakenKey(item);
        PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + amount);
    }

    private void RemoveAlreadyTakenLoot()
    {
        var takenLeft = new Dictionary<string, int>();
        for (int i = 0; i < currentRewardLoot.Count; i++)
        {
            ItemSlot slot = currentRewardLoot[i];
            string key = GetLootTakenKey(slot.itemData);
            if (!takenLeft.TryGetValue(key, out int taken)) taken = PlayerPrefs.GetInt(key, 0);

            int used = Mathf.Min(taken, slot.amount);
            slot.amount -= used;
            takenLeft[key] = taken - used;
        }
        currentRewardLoot.RemoveAll(s => s.amount <= 0);
    }

    private void AddItemIfExists(ItemData[] allItems, string partialName, int amount)
    {
        for (int i = 0; i < allItems.Length; i++)
        {
            if (allItems[i] != null && allItems[i].name.Equals(partialName, System.StringComparison.OrdinalIgnoreCase))
            {
                currentRewardLoot.Add(new ItemSlot { itemData = allItems[i], amount = amount });
                return;
            }
        }

        for (int i = 0; i < allItems.Length; i++)
        {
            if (allItems[i] != null && allItems[i].name.ToLower().Contains(partialName.ToLower()))
            {
                currentRewardLoot.Add(new ItemSlot { itemData = allItems[i], amount = amount });
                return;
            }
        }
    }

    private void SetupButtonsState()
    {
        if (returnToBaseButton != null)
        {
            returnToBaseButton.gameObject.SetActive(true);
            TextMeshProUGUI retBtnText = returnToBaseButton.GetComponentInChildren<TextMeshProUGUI>();
            if (retBtnText != null)
            {
                retBtnText.text = "VỀ NÔNG TRẠI";
            }
        }

        if (lootAllButton != null)
        {
            lootAllButton.gameObject.SetActive(currentRewardLoot.Count > 0);
            TextMeshProUGUI laBtnText = lootAllButton.GetComponentInChildren<TextMeshProUGUI>();
            if (laBtnText != null)
            {
                laBtnText.text = "NHẬN TẤT CẢ";
            }
        }

        if (nextFloorButton != null)
        {
            // Floor 0 (Tutorial) can advance to Floor 1
            bool hasNextFloor = currentFloorNum < DungeonFloorCatalog.MaxFloor;
            nextFloorButton.gameObject.SetActive(hasNextFloor);

            TextMeshProUGUI nextBtnText = nextFloorButton.GetComponentInChildren<TextMeshProUGUI>();
            if (nextBtnText != null)
            {
                nextBtnText.text = currentFloorNum == 0 ? "VÀO TẦNG 1 CHÍNH THỨC >>" : $"TIẾP TỤC TẦNG {currentFloorNum + 1} >>";
            }
        }

        // Explicitly position the footer buttons side-by-side from right to left
        if (victoryPanel != null)
        {
            Transform btnRowT = victoryPanel.transform.Find("MainFrame/Footer/ButtonsRow");
            if (btnRowT is RectTransform btnRowRT)
            {
                HorizontalLayoutGroup hlg = btnRowRT.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null && hlg.enabled)
                {
                    hlg.enabled = false;
                }

                btnRowRT.anchorMin = new Vector2(1, 0.5f);
                btnRowRT.anchorMax = new Vector2(1, 0.5f);
                btnRowRT.pivot = new Vector2(1, 0.5f);
                btnRowRT.anchoredPosition = new Vector2(-16, 0);
                btnRowRT.sizeDelta = new Vector2(520, 56);

                float currentX = 0f;
                const float spacing = 12f;
                const float btnHeight = 50f;

                // 1. Next Floor Button (Rightmost)
                if (nextFloorButton != null && nextFloorButton.gameObject.activeSelf)
                {
                    RectTransform rt = nextFloorButton.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(1, 0.5f);
                    rt.anchorMax = new Vector2(1, 0.5f);
                    rt.pivot = new Vector2(1, 0.5f);
                    rt.sizeDelta = new Vector2(160f, btnHeight);
                    rt.anchoredPosition = new Vector2(-currentX, 0);
                    currentX += 160f + spacing;
                }

                // 2. Return To Base Button (Next to nextFloorButton)
                if (returnToBaseButton != null && returnToBaseButton.gameObject.activeSelf)
                {
                    RectTransform rt = returnToBaseButton.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(1, 0.5f);
                    rt.anchorMax = new Vector2(1, 0.5f);
                    rt.pivot = new Vector2(1, 0.5f);
                    rt.sizeDelta = new Vector2(150f, btnHeight);
                    rt.anchoredPosition = new Vector2(-currentX, 0);
                    currentX += 150f + spacing;
                }

                // 3. Loot All Button (To the left of returnToBaseButton)
                if (lootAllButton != null && lootAllButton.gameObject.activeSelf)
                {
                    RectTransform rt = lootAllButton.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(1, 0.5f);
                    rt.anchorMax = new Vector2(1, 0.5f);
                    rt.pivot = new Vector2(1, 0.5f);
                    rt.sizeDelta = new Vector2(130f, btnHeight);
                    rt.anchoredPosition = new Vector2(-currentX, 0);
                    currentX += 130f + spacing;
                }
            }
        }
    }
    #endregion

    #region Loot Rendering & Claiming
    private void RefreshRewardItems()
    {
        if (rewardItemsContainer == null) return;

        VerticalLayoutGroup vlg = rewardItemsContainer.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.spacing = 6;
            vlg.padding = new RectOffset(4, 4, 4, 4);
        }

        if (currentRewardLoot.Count == 0)
        {
            for (int i = 0; i < activeRewardRows.Count; i++)
            {
                if (activeRewardRows[i] != null) activeRewardRows[i].SetActive(false);
            }
            ShowEmptyLootNotice();
            return;
        }

        if (emptyNoticeGO != null)
        {
            emptyNoticeGO.SetActive(false);
        }

        int validIndex = 0;
        for (int i = 0; i < currentRewardLoot.Count; i++)
        {
            ItemSlot slot = currentRewardLoot[i];
            if (slot == null || slot.itemData == null || slot.amount <= 0) continue;

            if (validIndex < activeRewardRows.Count && activeRewardRows[validIndex] != null)
            {
                activeRewardRows[validIndex].SetActive(true);
                UpdateRewardRow(activeRewardRows[validIndex], slot, i);
            }
            else
            {
                GameObject newRow = CreateRewardRow();
                if (newRow != null)
                {
                    newRow.transform.SetParent(rewardItemsContainer, false);
                    activeRewardRows.Add(newRow);
                    UpdateRewardRow(newRow, slot, i);
                }
            }
            validIndex++;
        }

        for (int i = validIndex; i < activeRewardRows.Count; i++)
        {
            if (activeRewardRows[i] != null) activeRewardRows[i].SetActive(false);
        }

        if (validIndex == 0)
        {
            ShowEmptyLootNotice();
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(rewardItemsContainer);

        if (rightRewardScrollRect != null)
        {
            rightRewardScrollRect.verticalNormalizedPosition = 1f;
            rightRewardScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }
    }

    private void ShowEmptyLootNotice()
    {
        if (rewardItemsContainer == null) return;

        if (emptyNoticeGO == null)
        {
            Transform t = rewardItemsContainer.Find("EmptyNotice");
            if (t != null) emptyNoticeGO = t.gameObject;
        }

        if (emptyNoticeGO != null)
        {
            emptyNoticeGO.SetActive(true);
            emptyNoticeGO.transform.SetAsLastSibling();
        }
    }

    private void UpdateRewardRow(GameObject row, ItemSlot slot, int slotIndex)
    {
        if (row == null || slot == null || slot.itemData == null) return;

        row.name = $"LootItem_{slotIndex}";
        ItemData item = slot.itemData;
        int amount = slot.amount;

        Image iconImg = row.transform.Find("SlotBox/Icon")?.GetComponent<Image>();
        if (iconImg != null)
        {
            iconImg.preserveAspect = true;
            iconImg.sprite = item.itemIcon;
            iconImg.enabled = item.itemIcon != null;
        }

        TextMeshProUGUI label = row.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
        if (label != null)
        {
            string category = item.itemType == ItemData.ItemType.Seed ? "<color=#A0FFA0>[SEED]</color>" : "<color=#FFA0A0>[FOOD / ITEM]</color>";
            label.text = $"<b>{item.itemName}</b> <color=#FFD700>x{amount}</color> {category}\n<size=10><color=#C8D4E2>{GetItemDescription(item)}</color></size>";
        }

        Button btn = row.transform.Find("TakeBtn")?.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            int capturedIndex = slotIndex;
            btn.onClick.AddListener(() => OnTakeSingleItem(capturedIndex));
        }
    }

    private string GetItemDescription(ItemData item)
    {
        if (item == null) return "";
        if (item.itemType == ItemData.ItemType.Seed) return "Hạt giống quý giá để gieo trồng tại Nông trại.";
        if (item.itemType == ItemData.ItemType.Food) return "Món ăn bổ dưỡng hồi phục Máu và Độ no.";
        if (item.itemType == ItemData.ItemType.Produce) return "Nông sản tươi ngon thu hoạch từ mảnh đất màu mỡ.";
        return "Chiến lợi phẩm thám hiểm giá trị thu thập từ hầm ngục.";
    }

    private void OnTakeSingleItem(int index)
    {
        if (index < 0 || index >= currentRewardLoot.Count) return;
        ItemSlot slot = currentRewardLoot[index];
        if (slot == null || slot.itemData == null || slot.amount <= 0) return;

        bool added = false;
        bool storedToHomeChest = false;

        // 1. Try add to backpack
        if (backpackContainer != null && backpackContainer.CanAddItem(slot.itemData, slot.amount))
        {
            backpackContainer.AddItem(slot.itemData, slot.amount);
            added = true;
        }

        // 2. If backpack full, route to HomeChest
        if (!added && homeChestContainer != null && homeChestContainer.CanAddItem(slot.itemData, slot.amount))
        {
            homeChestContainer.AddItem(slot.itemData, slot.amount);
            added = true;
            storedToHomeChest = true;
        }

        if (added)
        {
            RecordLootTaken(slot.itemData, slot.amount);
            currentRewardLoot.RemoveAt(index);
            RefreshRewardItems();
            SetupButtonsState();

            if (storedToHomeChest)
            {
                HomeChest.SaveContainer(homeChestContainer);
                SetHint($"<color=#FFD700>Ba lô đã đầy! {slot.itemData.itemName} đã được chuyển an toàn về Rương Nhà!</color>");
            }
            else
            {
                PlayerStats.Instance?.SaveBackpack(false);
                SetHint($"Đã nhận thành công: <b>{slot.amount}x {slot.itemData.itemName}</b> vào ba lô.");
            }
        }
        else
        {
            SetHint("<color=#FF6666>Không thể nhận: Cả Ba lô và Rương Nhà đều đã đầy!</color>");
        }
    }

    public void OnLootAllClicked()
    {
        if (currentRewardLoot.Count == 0) return;

        int itemsClaimed = 0;
        int homeChestOverflow = 0;

        for (int i = currentRewardLoot.Count - 1; i >= 0; i--)
        {
            ItemSlot slot = currentRewardLoot[i];
            if (slot == null || slot.itemData == null || slot.amount <= 0) continue;

            bool claimed = false;
            if (backpackContainer != null && backpackContainer.CanAddItem(slot.itemData, slot.amount))
            {
                backpackContainer.AddItem(slot.itemData, slot.amount);
                RecordLootTaken(slot.itemData, slot.amount);
                claimed = true;
                itemsClaimed++;
            }
            else if (backpackContainer != null && !slot.itemData.isStackable && slot.amount > 1)
            {
                while (slot.amount > 0 && backpackContainer.CanAddItem(slot.itemData, 1))
                {
                    backpackContainer.AddItem(slot.itemData, 1);
                    RecordLootTaken(slot.itemData, 1);
                    slot.amount--;
                    itemsClaimed++;
                }
                if (slot.amount <= 0) claimed = true;
            }

            if (!claimed && homeChestContainer != null && homeChestContainer.CanAddItem(slot.itemData, slot.amount))
            {
                homeChestContainer.AddItem(slot.itemData, slot.amount);
                RecordLootTaken(slot.itemData, slot.amount);
                claimed = true;
                homeChestOverflow++;
                itemsClaimed++;
            }
            else if (!claimed && homeChestContainer != null && !slot.itemData.isStackable && slot.amount > 0)
            {
                while (slot.amount > 0 && homeChestContainer.CanAddItem(slot.itemData, 1))
                {
                    homeChestContainer.AddItem(slot.itemData, 1);
                    RecordLootTaken(slot.itemData, 1);
                    slot.amount--;
                    homeChestOverflow++;
                    itemsClaimed++;
                }
                if (slot.amount <= 0) claimed = true;
            }

            if (claimed)
            {
                currentRewardLoot.RemoveAt(i);
            }
        }

        RefreshRewardItems();
        SetupButtonsState();

        if (itemsClaimed > 0)
        {
            PlayerStats.Instance?.SaveBackpack(false);
        }

        if (currentRewardLoot.Count > 0)
        {
            if (homeChestOverflow > 0)
            {
                HomeChest.SaveContainer(homeChestContainer);
            }
            SetHint("<color=#FF6666>Ba lô và Rương Nhà đều đã đầy một phần! Một số vật phẩm chưa thể nhận.</color>");
        }
        else if (homeChestOverflow > 0)
        {
            HomeChest.SaveContainer(homeChestContainer);
            SetHint($"<color=#55FF88>Đã nhận tất cả phần thưởng!</color> <color=#FFD700>({homeChestOverflow} món đầy được gửi về Rương Nhà)</color>");
        }
        else
        {
            SetHint("<color=#55FF88>Đã nhận tất cả phần thưởng vào ba lô!</color>");
        }
    }

    private void SetHint(string msg)
    {
        if (statusHintText != null)
        {
            statusHintText.text = msg;
        }
    }
    #endregion

    #region Action Buttons Click Handlers
    public void OnReturnToBaseClicked()
    {
        if (!IsOpen) return;
        OnLootAllClicked();
        var retCb = onReturnCallback;
        onReturnCallback = null;
        onNextFloorCallback = null;
        Close();

        DungeonSummaryUI summary = DungeonSummaryUI.EnsureInstance();
        if (summary != null)
        {
            summary.Show(DungeonSummaryUI.ExpeditionResult.Victory, () =>
            {
                retCb?.Invoke();
            });
            return;
        }

        retCb?.Invoke();
    }

    public void OnNextFloorClicked()
    {
        if (!IsOpen) return;
        OnLootAllClicked();
        var nextCb = onNextFloorCallback;
        onReturnCallback = null;
        onNextFloorCallback = null;
        Close();
        nextCb?.Invoke();
    }
    #endregion

    #region Reward Row Helpers
    private GameObject CreateRewardRow()
    {
        if (rewardItemsContainer == null) return null;
        Transform template = rewardItemsContainer.Find("RewardRowTemplate");
        if (template != null)
        {
            GameObject row = Instantiate(template.gameObject, rewardItemsContainer);
            row.name = "RewardRow";
            row.SetActive(true);
            return row;
        }
        return null;
    }
    #endregion
}
