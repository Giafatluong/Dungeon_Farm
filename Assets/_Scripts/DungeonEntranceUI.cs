using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the Dungeon Entrance UI at Base.
/// Displays available dungeon floors in a vertical tower layout (Floor 1 at the bottom, higher floors above).
/// Players must defeat the boss of the lower floor before advancing to the next floor.
/// </summary>
public class DungeonEntranceUI : MonoBehaviour
{
    [SerializeField] public GameObject enterDungeonPanel;

    [Header("Floors Configuration")]
    [SerializeField] private int totalFloors = 10;
    [SerializeField] private FloorDisplayData[] customFloors;

    [System.Serializable]
    public class FloorDisplayData
    {
        public int floorNumber;
        public string floorName;
        public string bossName;
        public string subTitle;
        [TextArea(2, 3)]
        public string description;
    }

    private readonly List<FloorDisplayData> floorList = new List<FloorDisplayData>();
    private int selectedFloor = 1;

    // Scene & Runtime UI references
    [Header("Scene UI References")]
    [SerializeField] public GameObject dialogPanel;
    [SerializeField] public TextMeshProUGUI titleText;
    [SerializeField] public TextMeshProUGUI subtitleText;
    [SerializeField] public TextMeshProUGUI detailsText;
    [SerializeField] public Button enterButton;
    [SerializeField] public TextMeshProUGUI enterButtonText;
    [SerializeField] public Button closeButton;
    private readonly Dictionary<int, FloorCardUI> floorCards = new Dictionary<int, FloorCardUI>();
    private Coroutine feedbackFlashCoroutine;
    private GameObject blessingWarningModalGO;

    private class FloorCardUI
    {
        public GameObject rootGO;
        public Button button;
        public Image backgroundImage;
        public Image floorBadgeBg;
        public TextMeshProUGUI floorBadgeText;
        public TextMeshProUGUI floorNameText;
        public TextMeshProUGUI bossInfoText;
        public TextMeshProUGUI subInfoText;
        public TextMeshProUGUI statusBadgeText;
        public Image statusBadgeBg;
        public int floorNumber;
    }

    public static DungeonEntranceUI Instance { get; private set; }
    public bool IsOpen => enterDungeonPanel != null && enterDungeonPanel.activeSelf;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializeFloorData();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        EnsureUIConstructed();
        if (enterDungeonPanel != null) enterDungeonPanel.SetActive(false);
        if (dialogPanel != null) dialogPanel.SetActive(false);
    }

    private void Update()
    {
        if (blessingWarningModalGO != null && blessingWarningModalGO.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                UIEscapeManager.ConsumeEscape();
                CloseBlessingWarningModal();
            }
            return;
        }

        if (enterDungeonPanel != null && enterDungeonPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                UIEscapeManager.ConsumeEscape();
                Close();
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                EnterSelectedFloor();
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            else if (Input.GetKeyDown(KeyCode.F10))
            {
                ProgressionManager.Instance?.UnlockAllFloors();
                RefreshUI();
            }
#endif
        }
    }

    private void InitializeFloorData()
    {
        floorList.Clear();

        if (customFloors != null && customFloors.Length > 0)
        {
            floorList.AddRange(customFloors);
            totalFloors = Mathf.Max(totalFloors, floorList.Count);
            return;
        }

        floorList.Add(new FloorDisplayData
        {
            floorNumber = 1,
            floorName = "TẦNG 1: HẦM NGỤC CỔ XƯA",
            bossName = "Vua Xương",
            subTitle = "8 Phòng Thử Thách - Nông Sản Khởi Đầu (Cà Rốt & Lúa Mì)",
            description = "Làm quen chiến đấu theo lượt và thu thập hạt giống cơ bản (Cà Rốt, Lúa Mì). Nấu Súp Cà Rốt để tăng Tốc độ và hồi máu."
        });

        floorList.Add(new FloorDisplayData
        {
            floorNumber = 2,
            floorName = "TẦNG 2: ĐẦM LẦY QUÁI VẬT",
            bossName = "Slime Chúa Khổng Lồ",
            subTitle = "16 Phòng Bền Bỉ - Nông Sản Phòng Thủ (Bắp, Bắp Cải, Cà Chua, Dưa Chuột)",
            description = "16 phòng thử sức bền với quái bọc giáp (2 Thủ, 10–14 Công). Nên mang món tăng Giáp (Bắp Nướng Bơ, Salad Bắp Cải) hoặc tăng Công (Súp Cà Chua)."
        });

        floorList.Add(new FloorDisplayData
        {
            floorNumber = 3,
            floorName = "TẦNG 3: THÀNH CỔ QUỶ DỮ",
            bossName = "Kỵ Sĩ Bầu Trời Hắc Ám",
            subTitle = "18 Phòng Tối Thượng - Sát Thương Bùng Nổ & Ớt Hiểm",
            description = "Quái thiết giáp hạng nặng (4 Thủ, 14–17 Công). Cần món ăn cao cấp (Bắp Nướng Cay, Canh Thập Cẩm Cay) kết hợp Phước Lành."
        });

        floorList.Add(new FloorDisplayData
        {
            floorNumber = 4,
            floorName = "TẦNG 4: HANG ĐỘNG NHAM THẠCH",
            bossName = "Hỏa Dơi Ma Vương",
            subTitle = "12 Phòng Rực Lửa - Sát Thương Tốc Độ & Nham Thạch",
            description = "Đàn dơi lửa Tốc độ rất cao, thường giành quyền đánh trước. Ưu tiên Súp Cà Rốt hoặc Phước Lành Tốc Độ để áp đảo lượt."
        });

        floorList.Add(new FloorDisplayData
        {
            floorNumber = 5,
            floorName = "TẦNG 5: HẦM MỘ BĂNG GIÁ",
            bossName = "Tướng Băng Xương",
            subTitle = "14 Phòng Hàn Băng - Giáp Băng Kiên Cố & Cung Thủ Bắn Tỉa",
            description = "Hộ vệ khiên băng dày kết hợp cung thủ rỉa máu từ xa. Mang theo Canh Thập Cẩm Cay hoặc Súp Cà Chua để xuyên giáp nhanh."
        });

        floorList.Add(new FloorDisplayData
        {
            floorNumber = 6,
            floorName = "TẦNG 6: RỪNG NẤM ĐỘC",
            bossName = "Nấm Ma Độc Cổ Thụ",
            subTitle = "14 Phòng U Ám - Bào Tử Độc Tố & Nổ Cảm Tử",
            description = "Quái nấm có khả năng tự nổ gây sát thương lớn. Hãy dồn 3 AP dứt điểm nhanh trước khi chúng kịp phát nổ."
        });

        floorList.Add(new FloorDisplayData
        {
            floorNumber = 7,
            floorName = "TẦNG 7: CẤM ĐỊA HUYẾT QUÁI",
            bossName = "Huyết Thử Vương",
            subTitle = "16 Phòng Đẫm Máu - Bầy Đàn Cắn Xé & Cấu Rỉa Liên Hoàn",
            description = "Bầy chuột quỷ tẩm độc tấn công liên hoàn. Cần món tăng Giáp (Bắp Nướng Bơ, Salad Bắp Cải) để giảm sát thương dồn."
        });

        floorList.Add(new FloorDisplayData
        {
            floorNumber = 8,
            floorName = "TẦNG 8: TÀN TÍCH HƯ VÔ",
            bossName = "Thiện Xạ Hư Vô Cổ Đại",
            subTitle = "16 Phòng Cổ Đại - Bắn Tỉa Chí Mạng & Sát Thủ Bóng Đêm",
            description = "Xạ thủ cổ đại có tỉ lệ chí mạng rất cao. Kết hợp Giáp Ảo, đồ tăng Thủ và Phước Lành để chống sốc sát thương."
        });

        floorList.Add(new FloorDisplayData
        {
            floorNumber = 9,
            floorName = "TẦNG 9: VỰC SÂU HẮC ÁM",
            bossName = "Tà Ma Hắc Thần",
            subTitle = "18 Phòng Vực Thẳm - Thiết Giáp Hủy Diệt & Tiêu Hao Cơn Đói",
            description = "Quái hắc ám máu dày và hành trình 18 phòng tốn nhiều Độ No. Nhớ mang dư thức ăn hồi phục và giữ mốc No Nê."
        });

        floorList.Add(new FloorDisplayData
        {
            floorNumber = 10,
            floorName = "TẦNG 10: NGAI VÀNG VĨNH CỬU",
            bossName = "Chúa Tể Bóng Tối",
            subTitle = "20 Phòng Quyết Đấu - Đỉnh Cao Hầm Ngục & Hắc Huyết Tinh Thể",
            description = "Thử thách cuối cùng với quân đoàn tinh nhuệ bảo vệ Ngai Vàng. Đánh bại Chúa Tể Bóng Tối để đoạt Hắc Huyết Tinh Thể!"
        });
    }

    public void Open()
    {
        // In tutorial: bypass floor selection UI and directly enter Floor 0 ONLY if tutorial is actively at Dungeon Gate
        bool isTutorialActive = (TutorialManager.Instance != null && !TutorialManager.Instance.IsTutorialCompleted && TutorialManager.Instance.CurrentStep == TutorialManager.TutorialStep.DungeonGate)
                             && PlayerPrefs.GetInt(TutorialManager.DungeonTutorialDoneKey, 0) == 0;
        if (isTutorialActive)
        {
            EnterFloorDirectly(0);
            return;
        }

        UIEscapeManager.NotifyModalOpened("DungeonEntrance");
        EnsureUIConstructed();

        if (enterDungeonPanel != null)
        {
            Image bgImg = enterDungeonPanel.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.color = new Color(0.02f, 0.03f, 0.06f, 0.75f);
            }

            enterDungeonPanel.SetActive(true);
        }

        if (dialogPanel != null)
        {
            dialogPanel.SetActive(true);
        }

        // Default to highest unlocked floor or current floor
        if (ProgressionManager.Instance != null)
        {
            int candidate = ProgressionManager.Instance.currentFloor;
            if (candidate > 0 && candidate <= totalFloors && IsFloorUnlocked(candidate))
            {
                selectedFloor = candidate;
            }
            else
            {
                selectedFloor = Mathf.Clamp(ProgressionManager.Instance.highestUnlockedFloor, 1, totalFloors);
            }
        }
        else
        {
            selectedFloor = 1;
        }

        RefreshUI();
    }

    public void Close()
    {
        CloseBlessingWarningModal();

        if (dialogPanel != null)
        {
            dialogPanel.SetActive(false);
        }

        if (enterDungeonPanel != null)
        {
            enterDungeonPanel.SetActive(false);
        }

        UIEscapeManager.NotifyModalClosed("DungeonEntrance");
    }

    /// <summary>
    /// Backward-compatible method called by existing Unity UI events.
    /// Enters dungeon at the currently selected floor.
    /// </summary>
    public void EnterDungeon()
    {
        EnterSelectedFloor();
    }

    // Cached Color Constants for zero-allocation UI refreshing
    private static readonly Color ColorCardSelected = new Color(1.0f, 0.78f, 0.20f, 1f);
    private static readonly Color ColorCardUnlocked = new Color(0.28f, 0.38f, 0.52f, 0.90f);
    private static readonly Color ColorCardLocked = new Color(0.20f, 0.22f, 0.26f, 0.55f);

    private static readonly Color ColorBadgeSelected = new Color(1.0f, 0.88f, 0.35f);
    private static readonly Color ColorBadgeUnlocked = new Color(0.70f, 0.85f, 1.0f);
    private static readonly Color ColorBadgeLocked = new Color(0.45f, 0.48f, 0.55f);

    private static readonly Color ColorNameUnlocked = new Color(0.92f, 0.94f, 0.98f);
    private static readonly Color ColorNameLocked = new Color(0.55f, 0.58f, 0.65f);

    private static readonly Color ColorBossSelected = new Color(1.0f, 0.85f, 0.50f);
    private static readonly Color ColorBossUnlocked = new Color(0.60f, 0.72f, 0.82f);
    private static readonly Color ColorBossLocked = new Color(0.40f, 0.42f, 0.48f);

    private static readonly Color ColorStatusDefeatedText = new Color(0.40f, 1.0f, 0.45f);
    private static readonly Color ColorStatusDefeatedBg = new Color(0.10f, 0.35f, 0.15f, 0.85f);
    private static readonly Color ColorStatusSelectedText = new Color(1.0f, 0.90f, 0.30f);
    private static readonly Color ColorStatusSelectedBg = new Color(0.40f, 0.28f, 0.05f, 0.95f);
    private static readonly Color ColorStatusUnlockedText = new Color(0.55f, 0.85f, 1.0f);
    private static readonly Color ColorStatusUnlockedBg = new Color(0.12f, 0.25f, 0.42f, 0.85f);
    private static readonly Color ColorStatusLockedText = new Color(0.65f, 0.65f, 0.65f);
    private static readonly Color ColorStatusLockedBg = new Color(0.18f, 0.18f, 0.20f, 0.85f);

    public void EnterFloorDirectly(int floor)
    {
        if (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsTransitioning) return;

        Close();
        TutorialManager.Instance?.NotifyDungeonEntered();

        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.currentFloor = floor;
        }

        if (SceneTransitionManager.Instance == null)
        {
            Debug.Log("Scene Transition Manager is NULL, fallback loading Dungeon directly");
            ProgressionManager.Instance?.StartRun(floor);
            UnityEngine.SceneManagement.SceneManager.LoadScene("Dungeon");
            return;
        }

        SceneTransitionManager.Instance.LoadDungeon(floor);
    }

    public void EnterSelectedFloor()
    {
        // First-time dungeon check: If player has not completed Dungeon Tutorial, force Tutorial Floor (Floor 0)
        // unless debugUnlockAllFloors is enabled and a specific floor (> 1) was chosen for testing
        bool isDungeonTutorialCompleted = PlayerPrefs.GetInt(TutorialManager.DungeonTutorialDoneKey, 0) == 1;
        bool bypassTutorialRedirect = ProgressionManager.Instance != null && ProgressionManager.Instance.debugUnlockAllFloors && selectedFloor > 1;
        int floorToEnter = selectedFloor;

        if (!isDungeonTutorialCompleted && !bypassTutorialRedirect)
        {
            floorToEnter = 0; // Route directly into Tutorial Floor
            Debug.Log("[DungeonEntranceUI] First time entering Dungeon: routing to Tutorial Floor (Floor 0).");
        }
        else if (!IsFloorUnlocked(selectedFloor))
        {
            ShowWarning($"Tầng {selectedFloor} đang bị khóa! Hãy đánh bại Thủ Lĩnh Tầng {selectedFloor - 1} trước.");
            return;
        }

        // Warning when player enters Floor >= 2 (or after clearing Floor 1) without a chosen blessing
        ProgressionManager pm = ProgressionManager.Instance;
        bool isAfterFloor1 = floorToEnter >= 2 || (pm != null && pm.IsBossDefeated(1));
        bool noBlessing = pm == null || pm.activeBlessing == BlessingType.None;

        if (isAfterFloor1 && noBlessing)
        {
            ShowBlessingWarningModal(floorToEnter);
            return;
        }

        EnterFloorDirectly(floorToEnter);
    }

    private void ShowBlessingWarningModal(int floorToEnter)
    {
        if (blessingWarningModalGO == null && enterDungeonPanel != null)
        {
            Transform found = enterDungeonPanel.transform.Find("BlessingWarningModal");
            if (found != null) blessingWarningModalGO = found.gameObject;
        }

        if (blessingWarningModalGO == null)
        {
            EnterFloorDirectly(floorToEnter);
            return;
        }

        blessingWarningModalGO.SetActive(true);
        blessingWarningModalGO.transform.SetAsLastSibling();

        Button cbBtn = blessingWarningModalGO.transform.Find("DialogBox/Buttons/BtnChooseBlessing")?.GetComponent<Button>();
        if (cbBtn != null)
        {
            cbBtn.onClick.RemoveAllListeners();
            cbBtn.onClick.AddListener(() =>
            {
                CloseBlessingWarningModal();
                Close();

                StatueUI statueUI = StatueUI.Instance != null ? StatueUI.Instance : FindFirstObjectByType<StatueUI>(FindObjectsInactive.Include);
                if (statueUI != null)
                {
                    statueUI.ShowBlessingSelectionModal();
                }
                DamagePopupManager.ShowText(Vector3.zero, "Hãy chọn Phước Lành tại Tượng Nữ Thần!", Color.yellow, 2.5f);
            });
        }

        Button eaBtn = blessingWarningModalGO.transform.Find("DialogBox/Buttons/BtnEnterAnyway")?.GetComponent<Button>();
        if (eaBtn != null)
        {
            eaBtn.onClick.RemoveAllListeners();
            eaBtn.onClick.AddListener(() =>
            {
                CloseBlessingWarningModal();
                EnterFloorDirectly(floorToEnter);
            });
        }
    }

    public void CloseBlessingWarningModal()
    {
        if (blessingWarningModalGO == null && enterDungeonPanel != null)
        {
            Transform found = enterDungeonPanel.transform.Find("BlessingWarningModal");
            if (found != null) blessingWarningModalGO = found.gameObject;
        }

        if (blessingWarningModalGO != null)
        {
            blessingWarningModalGO.SetActive(false);
        }
    }

    public void SelectFloor(int floor)
    {
        if (!IsFloorUnlocked(floor))
        {
            ShowWarning($"Tầng {floor} đang bị khóa! Hãy đánh bại Thủ Lĩnh Tầng {floor - 1} trước.");
            return;
        }

        selectedFloor = floor;
        RefreshUI();
    }

    public bool IsFloorUnlocked(int floor)
    {
        if (floor <= 1) return true;
        if (ProgressionManager.Instance != null)
        {
            return ProgressionManager.Instance.IsFloorUnlocked(floor);
        }
        return false;
    }

    public bool IsBossDefeated(int floor)
    {
        if (ProgressionManager.Instance != null)
        {
            return ProgressionManager.Instance.IsBossDefeated(floor);
        }
        return false;
    }

    private void RefreshUI()
    {
        if (dialogPanel == null) return;

        // Refresh all cards without heap allocations
        foreach (var kvp in floorCards)
        {
            int floorNum = kvp.Key;
            FloorCardUI card = kvp.Value;
            if (card == null) continue;
            bool isUnlocked = IsFloorUnlocked(floorNum);
            bool isDefeated = IsBossDefeated(floorNum);
            bool isSelected = (floorNum == selectedFloor);
            bool usesGotyCard = card.backgroundImage != null && card.backgroundImage.sprite != null &&
                (card.backgroundImage.sprite.name.StartsWith("Comp_") || card.backgroundImage.sprite.name.StartsWith("Panel_WoodDark"));

            // Card background tint (preserve warm dark-wood gradient when using GOTY sprite)
            if (card.backgroundImage != null)
            {
                if (usesGotyCard)
                {
                    card.backgroundImage.color = isSelected
                        ? Color.white
                        : (isUnlocked ? new Color(0.88f, 0.86f, 0.84f, 1f) : new Color(0.55f, 0.52f, 0.52f, 0.85f));
                }
                else
                {
                    card.backgroundImage.color = isSelected ? ColorCardSelected : (isUnlocked ? ColorCardUnlocked : ColorCardLocked);
                }
            }

            if (card.floorBadgeBg != null && card.floorBadgeBg.sprite != null && card.floorBadgeBg.sprite.name.StartsWith("Comp_"))
            {
                card.floorBadgeBg.color = isSelected
                    ? Color.white
                    : (isUnlocked ? new Color(0.88f, 0.88f, 0.88f, 1f) : new Color(0.58f, 0.58f, 0.62f, 0.9f));
            }

            // Text colors
            if (card.floorBadgeText != null)
                card.floorBadgeText.color = isSelected ? ColorBadgeSelected : (isUnlocked ? ColorBadgeUnlocked : ColorBadgeLocked);
            if (card.floorNameText != null)
                card.floorNameText.color = isSelected ? new Color(1f, 0.92f, 0.55f) : (isUnlocked ? ColorNameUnlocked : ColorNameLocked);
            if (card.bossInfoText != null)
                card.bossInfoText.color = isSelected ? ColorBossSelected : (isUnlocked ? ColorBossUnlocked : ColorBossLocked);
            if (card.subInfoText != null)
            {
                card.subInfoText.color = isSelected ? new Color(0.92f, 0.88f, 0.78f) : (isUnlocked ? new Color(0.75f, 0.78f, 0.82f) : new Color(0.52f, 0.50f, 0.52f));
            }

            // Status Badge
            if (isDefeated)
            {
                bool bossAvailable = ProgressionManager.Instance == null || ProgressionManager.Instance.IsBossAvailable(floorNum);
                if (bossAvailable)
                {
                    if (card.statusBadgeText != null)
                    {
                        card.statusBadgeText.text = "BOSS XUẤT HIỆN";
                        card.statusBadgeText.color = new Color(1f, 0.88f, 0.35f);
                    }
                    if (card.statusBadgeBg != null) card.statusBadgeBg.color = new Color(0.35f, 0.25f, 0.08f, 0.9f);
                }
                else
                {
                    int cd = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetDaysUntilBossReset(floorNum) : 0;
                    if (card.statusBadgeText != null)
                    {
                        card.statusBadgeText.text = $"ĐÃ VƯỢT ({cd}N)";
                        card.statusBadgeText.color = new Color(0.90f, 1f, 0.90f);
                    }
                    if (card.statusBadgeBg != null) card.statusBadgeBg.color = ColorStatusDefeatedBg;
                }
            }
            else if (isSelected)
            {
                if (card.statusBadgeText != null)
                {
                    card.statusBadgeText.text = "ĐANG CHỌN";
                    card.statusBadgeText.color = Color.white;
                }
                if (card.statusBadgeBg != null) card.statusBadgeBg.color = ColorStatusSelectedBg;
            }
            else if (isUnlocked)
            {
                if (card.statusBadgeText != null)
                {
                    card.statusBadgeText.text = "SẴN SÀNG";
                    card.statusBadgeText.color = new Color(1f, 0.88f, 0.51f);
                }
                if (card.statusBadgeBg != null) card.statusBadgeBg.color = ColorStatusUnlockedBg;
            }
            else
            {
                if (card.statusBadgeText != null)
                {
                    card.statusBadgeText.text = "ĐANG KHÓA";
                    card.statusBadgeText.color = ColorStatusLockedText;
                }
                if (card.statusBadgeBg != null) card.statusBadgeBg.color = ColorStatusLockedBg;
            }
        }

        // Details / Hint Text & Enter button text
        bool selUnlocked = IsFloorUnlocked(selectedFloor);
        bool selDefeated = IsBossDefeated(selectedFloor);

        if (detailsText != null && feedbackFlashCoroutine == null)
        {
            if (!selUnlocked)
            {
                detailsText.text = $"<color=#FF5252>Đang khóa: Hạ gục Boss Tầng {selectedFloor - 1} để mở khóa</color>";
            }
            else if (selDefeated)
            {
                bool bAvailable = ProgressionManager.Instance == null || ProgressionManager.Instance.IsBossAvailable(selectedFloor);
                if (bAvailable)
                {
                    detailsText.text = $"<color=#FFE082>Boss Tầng {selectedFloor} đã hồi sinh! Sẵn sàng khiêu chiến lại nhận thưởng.</color>";
                }
                else
                {
                    int daysLeft = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetDaysUntilBossReset(selectedFloor) : 0;
                    detailsText.text = $"<color=#69F0AE>Đã vượt tầng (Boss hồi sinh sau {daysLeft} ngày). Phòng Boss trống, có thể đi qua tầng kế.</color>";
                }
            }
            else
            {
                detailsText.text = $"<color=#FFE082>Tầng đã sẵn sàng. Nhấn [TIẾN VÀO] hoặc bấm Enter để xuất phát</color>";
            }
        }

        if (enterButtonText != null)
        {
            enterButtonText.text = selUnlocked ? $"TIẾN VÀO TẦNG {selectedFloor}" : $"TẦNG {selectedFloor} (ĐANG KHÓA)";
        }

        if (enterButton != null)
        {
            enterButton.interactable = selUnlocked;
        }
    }

    private void ShowWarning(string warning)
    {
        if (detailsText == null || !gameObject.activeInHierarchy) return;

        if (feedbackFlashCoroutine != null)
        {
            StopCoroutine(feedbackFlashCoroutine);
        }

        feedbackFlashCoroutine = StartCoroutine(FlashWarningRoutine(warning));
    }

    private System.Collections.IEnumerator FlashWarningRoutine(string warning)
    {
        detailsText.text = $"<b><color=#FF5252>[!] {warning}</color></b>";

        yield return new WaitForSecondsRealtime(2.2f);

        feedbackFlashCoroutine = null;
        RefreshUI();
    }

    #region Scene Binding
    public void EnsureUIConstructed()
    {
        if (dialogPanel != null && floorCards.Count > 0) return;

        if (dialogPanel == null && enterDungeonPanel != null)
        {
            Transform found = enterDungeonPanel.transform.Find("FloorSelectionModal");
            if (found != null) dialogPanel = found.gameObject;
        }

        if (blessingWarningModalGO == null && enterDungeonPanel != null)
        {
            Transform foundWarn = enterDungeonPanel.transform.Find("BlessingWarningModal");
            if (foundWarn != null) blessingWarningModalGO = foundWarn.gameObject;
        }

        BindSceneReferences();
        BindFloorCards();
    }

    public void BindSceneReferences()
    {
        if (dialogPanel == null) return;

        if (titleText == null) titleText = dialogPanel.transform.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
        if (subtitleText == null) subtitleText = dialogPanel.transform.Find("SubtitleText")?.GetComponent<TextMeshProUGUI>();
        if (detailsText == null) detailsText = dialogPanel.transform.Find("HintText")?.GetComponent<TextMeshProUGUI>();
        if (enterButton == null) enterButton = dialogPanel.transform.Find("FooterButtons/BtnEnterDungeon")?.GetComponent<Button>();
        if (enterButtonText == null) enterButtonText = dialogPanel.transform.Find("FooterButtons/BtnEnterDungeon/Text")?.GetComponent<TextMeshProUGUI>();
        if (closeButton == null) closeButton = dialogPanel.transform.Find("FooterButtons/BtnCancel")?.GetComponent<Button>();

        Button xBtn = dialogPanel.transform.Find("BtnCloseX")?.GetComponent<Button>();
        if (xBtn != null && xBtn.onClick.GetPersistentEventCount() == 0)
        {
            xBtn.onClick.RemoveListener(Close);
            xBtn.onClick.AddListener(Close);
        }

        if (enterButton != null && enterButton.onClick.GetPersistentEventCount() == 0)
        {
            enterButton.onClick.RemoveListener(EnterSelectedFloor);
            enterButton.onClick.AddListener(EnterSelectedFloor);
        }

        if (closeButton != null && closeButton.onClick.GetPersistentEventCount() == 0)
        {
            closeButton.onClick.RemoveListener(Close);
            closeButton.onClick.AddListener(Close);
        }
    }

    public void BindFloorCards()
    {
        if (floorCards.Count > 0) return;
        if (dialogPanel == null) return;

        if (floorList.Count == 0)
        {
            InitializeFloorData();
        }

        int numFloors = Mathf.Max(totalFloors, floorList.Count);
        for (int f = 1; f <= numFloors; f++)
        {
            Transform cardT = dialogPanel.transform.Find($"FloorScrollView/Viewport/TowerFloorsContainer/FloorCard_{f}");
            if (cardT == null) continue;

            Button btn = cardT.GetComponent<Button>();
            int capturedFloor = f;
            if (btn != null && btn.onClick.GetPersistentEventCount() == 0)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectFloor(capturedFloor));
            }

            FloorCardUI cardUI = new FloorCardUI
            {
                rootGO = cardT.gameObject,
                button = btn,
                backgroundImage = cardT.GetComponent<Image>(),
                floorBadgeBg = cardT.Find("BadgeBox")?.GetComponent<Image>(),
                floorBadgeText = cardT.Find("BadgeBox/BadgeText")?.GetComponent<TextMeshProUGUI>(),
                floorNameText = cardT.Find("ContentBox/FloorName")?.GetComponent<TextMeshProUGUI>(),
                bossInfoText = cardT.Find("ContentBox/BossInfo")?.GetComponent<TextMeshProUGUI>(),
                subInfoText = cardT.Find("ContentBox/SubInfo")?.GetComponent<TextMeshProUGUI>(),
                statusBadgeText = cardT.Find("StatusBadge/StatusText")?.GetComponent<TextMeshProUGUI>(),
                statusBadgeBg = cardT.Find("StatusBadge")?.GetComponent<Image>(),
                floorNumber = f
            };

            // Card background and badge sprites authored directly on prefab

            floorCards[f] = cardUI;
        }
    }
    #endregion
}