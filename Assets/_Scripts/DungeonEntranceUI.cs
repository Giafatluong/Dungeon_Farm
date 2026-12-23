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
    [SerializeField] private int totalFloors = DungeonFloorCatalog.MaxFloor;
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

        totalFloors = (customFloors != null && customFloors.Length > 0)
            ? Mathf.Max(totalFloors, customFloors.Length)
            : DungeonFloorCatalog.MaxFloor;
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

    private static readonly Color ColorStatusDefeatedBg = new Color(0.10f, 0.35f, 0.15f, 0.85f);
    private static readonly Color ColorStatusSelectedBg = new Color(0.40f, 0.28f, 0.05f, 0.95f);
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
        // First-time dungeon check: skip Floor 0 redirect when tutorial is disabled
        bool tutorialDisabled = TutorialManager.Instance == null || TutorialManager.Instance.disableTutorial;
        bool isDungeonTutorialCompleted = tutorialDisabled || PlayerPrefs.GetInt(TutorialManager.DungeonTutorialDoneKey, 0) == 1;
        bool bypassTutorialRedirect = ProgressionManager.Instance != null && ProgressionManager.Instance.debugUnlockAllFloors && selectedFloor > 1;
        int floorToEnter = selectedFloor;

        if (!isDungeonTutorialCompleted && !bypassTutorialRedirect)
        {
            floorToEnter = 0; // Route directly into Tutorial Floor
            Debug.Log("[DungeonEntranceUI] First time entering Dungeon: routing to Tutorial Floor (Floor 0).");
        }
        else if (!IsFloorUnlocked(selectedFloor))
        {
            string req = selectedFloor == DungeonFloorCatalog.MineHubFloor
                ? "Hãy vượt Tầng 1 để mở khóa sớm Hầm Mỏ (Tầng 10)!"
                : $"Tầng {selectedFloor} đang bị khóa! Hãy mở Cổng Cuối Tầng {selectedFloor - 1} trước.";
            ShowWarning(req);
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
            string req = floor == DungeonFloorCatalog.MineHubFloor
                ? "Hãy vượt Tầng 1 để mở khóa sớm Hầm Mỏ (Tầng 10)!"
                : $"Tầng {floor} đang bị khóa! Hãy mở Cổng Cuối Tầng {floor - 1} trước.";
            ShowWarning(req);
            return;
        }

        selectedFloor = floor;
        int maxChapter = Mathf.Max(0, (totalFloors - 1) / 10);
        int targetChapter = Mathf.Clamp((floor - 1) / 10, 0, maxChapter);
        if (targetChapter != currentChapterIndex)
        {
            SelectChapter(targetChapter);
            return;
        }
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

        // Refresh all cards in active chapter without heap allocations
        foreach (var kvp in floorCards)
        {
            int floorNum = kvp.Key;
            FloorCardUI card = kvp.Value;
            if (card == null) continue;
            bool isUnlocked = IsFloorUnlocked(floorNum);
            bool isExitCleared = ProgressionManager.Instance != null && ProgressionManager.Instance.IsFloorExitUnlocked(floorNum);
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
            DungeonFloorDescriptor fDesc = DungeonFloorCatalog.GetFloorDescriptor(floorNum);
            if (isDefeated)
            {
                bool bossAvailable = ProgressionManager.Instance == null || ProgressionManager.Instance.IsBossAvailable(floorNum);
                if (bossAvailable && fDesc.unlockCondition == FloorUnlockConditionType.DefeatBoss)
                {
                    if (card.statusBadgeText != null)
                    {
                        card.statusBadgeText.text = "BOSS HỒI SINH";
                        card.statusBadgeText.color = new Color(1f, 0.88f, 0.35f);
                    }
                    if (card.statusBadgeBg != null) card.statusBadgeBg.color = new Color(0.35f, 0.25f, 0.08f, 0.9f);
                }
                else
                {
                    if (card.statusBadgeText != null)
                    {
                        card.statusBadgeText.text = "ĐÃ THÔNG CỔNG";
                        card.statusBadgeText.color = new Color(0.90f, 1f, 0.90f);
                    }
                    if (card.statusBadgeBg != null) card.statusBadgeBg.color = ColorStatusDefeatedBg;
                }
            }
            else if (isExitCleared && !DungeonFloorCatalog.IsSafeHubFloor(floorNum))
            {
                if (card.statusBadgeText != null)
                {
                    card.statusBadgeText.text = "ĐÃ MỞ CỔNG";
                    card.statusBadgeText.color = new Color(0.90f, 1f, 0.90f);
                }
                if (card.statusBadgeBg != null) card.statusBadgeBg.color = ColorStatusDefeatedBg;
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
                    card.statusBadgeText.text = DungeonFloorCatalog.IsSafeHubFloor(floorNum) ? "TRẠM AN TOÀN" : "SẴN SÀNG";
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

        RefreshQuickHubAndChapterButtons();

        // Details / Hint Text & Enter button text
        bool selUnlocked = IsFloorUnlocked(selectedFloor);
        DungeonFloorDescriptor selDesc = DungeonFloorCatalog.GetFloorDescriptor(selectedFloor);

        if (detailsText != null && feedbackFlashCoroutine == null)
        {
            if (!selUnlocked)
            {
                string lockMsg = selectedFloor == DungeonFloorCatalog.MineHubFloor
                    ? "Mở Cổng Tầng 1 để mở khóa Hầm Mỏ."
                    : $"Mở Cổng Tầng {selectedFloor - 1} để tới tầng này.";
                detailsText.text = $"<color=#FF5252>Đang khóa: {lockMsg}</color>";
            }
            else
            {
                string extraOffering = BuildOfferingPreviewText(selectedFloor, selDesc);
                detailsText.text = !string.IsNullOrEmpty(extraOffering)
                    ? extraOffering
                    : $"<color=#FFE082>{selDesc.biomeBonusDescription}</color>";
            }
        }

        if (enterButtonText != null)
        {
            enterButtonText.text = selUnlocked ? $"VÀO TẦNG {selectedFloor}" : $"TẦNG {selectedFloor} (KHÓA)";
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
        if (detailsText == null)
        {
            detailsText = dialogPanel.transform.Find("HintText")?.GetComponent<TextMeshProUGUI>()
                ?? dialogPanel.transform.Find("HintBar/HintText")?.GetComponent<TextMeshProUGUI>();
        }
        if (detailsText != null)
        {
            detailsText.textWrappingMode = TextWrappingModes.NoWrap;
            detailsText.enableAutoSizing = true;
            detailsText.fontSizeMin = 10f;
            detailsText.fontSizeMax = 13f;
            detailsText.overflowMode = TextOverflowModes.Ellipsis;
            RectTransform dRT = detailsText.GetComponent<RectTransform>();
            if (dRT != null && detailsText.transform.parent != null && detailsText.transform.parent.name == "HintBar")
            {
                dRT.anchorMin = Vector2.zero;
                dRT.anchorMax = Vector2.one;
                dRT.offsetMin = new Vector2(16f, 4f);
                dRT.offsetMax = new Vector2(-16f, -4f);
            }
        }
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

    private int currentChapterIndex = 0;
    private Transform floorsContainer;
    private GameObject floorCardTemplate;
    private readonly List<Button> chapterButtons = new List<Button>();
    private readonly List<(int floor, Button btn, Image bg)> quickHubButtons = new List<(int, Button, Image)>();
    private bool teleportBarsBuilt = false;

    public void BindFloorCards()
    {
        if (dialogPanel == null) return;

        BuildTeleportNavigationBars();

        if (floorsContainer == null)
        {
            floorsContainer = dialogPanel.transform.Find("FloorScrollView/Viewport/TowerFloorsContainer");
        }
        if (floorsContainer == null) return;

        if (floorCardTemplate == null)
        {
            Transform firstCard = floorsContainer.Find("FloorCard_1");
            if (firstCard != null)
            {
                floorCardTemplate = Instantiate(firstCard.gameObject, floorsContainer);
                floorCardTemplate.name = "FloorCard_Template";
                floorCardTemplate.SetActive(false);
            }
            // Hide legacy static cards 1..10 so chapter builder owns container cleanly
            for (int i = floorsContainer.childCount - 1; i >= 0; i--)
            {
                Transform c = floorsContainer.GetChild(i);
                if (c.gameObject != floorCardTemplate && c.name.StartsWith("FloorCard_"))
                {
                    c.gameObject.SetActive(false);
                }
            }
        }

        if (floorCards.Count == 0)
        {
            int maxChapter = Mathf.Max(0, (totalFloors - 1) / 10);
            SelectChapter(Mathf.Clamp((selectedFloor - 1) / 10, 0, maxChapter));
        }
    }

    private void BuildTeleportNavigationBars()
    {
        if (teleportBarsBuilt || dialogPanel == null) return;
        teleportBarsBuilt = true;

        if (dialogPanel.transform is RectTransform modalRT)
        {
            modalRT.sizeDelta = new Vector2(760f, 660f);
        }

        Transform scrollT = dialogPanel.transform.Find("FloorScrollView");
        if (scrollT is RectTransform scrollRT)
        {
            scrollRT.anchorMin = Vector2.zero;
            scrollRT.anchorMax = Vector2.one;
            scrollRT.pivot = new Vector2(0.5f, 0.5f);
            scrollRT.anchoredPosition = Vector2.zero;
            scrollRT.offsetMin = new Vector2(28f, 124f);
            scrollRT.offsetMax = new Vector2(-28f, -182f);
        }

        Transform hintBarT = dialogPanel.transform.Find("HintBar");
        if (hintBarT is RectTransform hintBarRT)
        {
            hintBarRT.anchoredPosition = new Vector2(0f, 72f);
            hintBarRT.sizeDelta = new Vector2(704f, 44f);
        }

        Transform footerT = dialogPanel.transform.Find("FooterButtons");
        if (footerT is RectTransform footerRT)
        {
            footerRT.anchoredPosition = new Vector2(0f, 20f);
            footerRT.sizeDelta = new Vector2(704f, 46f);
        }

        // Row 1: Quick Teleport Hubs
        GameObject hubBar = CreateHorizontalBar("QuickTeleportHubsBar", new Vector2(0f, -102f), 34f, 6f);
        (int f, string lbl)[] hubs =
        {
            (1, "T1 Rừng"),
            (5, "T5 Chợ"),
            (10, "T10 Hầm Mỏ"),
            (15, "T15 Boss"),
            (20, "T20 Nấm")
        };
        for (int i = 0; i < hubs.Length; i++)
        {
            if (hubs[i].f > totalFloors) continue;
            int targetF = hubs[i].f;
            var (btn, bg) = CreateBarButton(hubBar.transform, hubs[i].lbl, 12.5f, () => SelectFloor(targetF));
            quickHubButtons.Add((targetF, btn, bg));
        }

        // Row 2: Chapters (10 floors per tab)
        GameObject chapBar = CreateHorizontalBar("ChapterTabsBar", new Vector2(0f, -142f), 32f, 6f);
        int chapterCount = Mathf.Max(1, Mathf.CeilToInt(totalFloors / 10f));
        for (int c = 0; c < chapterCount; c++)
        {
            int from = c * 10 + 1;
            int to = Mathf.Min(totalFloors, (c + 1) * 10);
            int captured = c;
            var (btn, _) = CreateBarButton(chapBar.transform, $"Tầng {from}–{to}", 12.5f, () => SelectChapter(captured));
            chapterButtons.Add(btn);
        }
    }

    private GameObject CreateHorizontalBar(string name, Vector2 anchoredTopPos, float height, float spacing)
    {
        GameObject bar = new GameObject(name);
        bar.transform.SetParent(dialogPanel.transform, false);
        RectTransform rt = bar.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = anchoredTopPos;
        rt.sizeDelta = new Vector2(-56f, height);

        HorizontalLayoutGroup hlg = bar.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = spacing;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        return bar;
    }

    private (Button btn, Image bg) CreateBarButton(Transform parent, string label, float fontSize, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject("Btn_" + label);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = new Color(0.20f, 0.25f, 0.34f, 0.95f);
        Button btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);

        GameObject txtGO = new GameObject("Text");
        txtGO.transform.SetParent(go.transform, false);
        RectTransform tRT = txtGO.AddComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero;
        tRT.anchorMax = Vector2.one;
        tRT.offsetMin = new Vector2(10f, 2f);
        tRT.offsetMax = new Vector2(-10f, -2f);
        TextMeshProUGUI tmp = txtGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 10f;
        tmp.fontSizeMax = fontSize;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return (btn, img);
    }

    private void SelectChapter(int chapterIndex)
    {
        int maxChapter = Mathf.Max(0, (totalFloors - 1) / 10);
        currentChapterIndex = Mathf.Clamp(chapterIndex, 0, maxChapter);
        RebuildChapterCards();
        RefreshUI();
    }

    private void RebuildChapterCards()
    {
        if (floorsContainer == null || floorCardTemplate == null) return;

        foreach (var kv in floorCards)
        {
            if (kv.Value != null && kv.Value.rootGO != null)
            {
                Destroy(kv.Value.rootGO);
            }
        }
        floorCards.Clear();

        int startFloor = currentChapterIndex * 10 + 1;
        int endFloor = Mathf.Min(totalFloors, startFloor + 9);

        // Tower visual order: highest floor at top, lowest at bottom
        for (int f = endFloor; f >= startFloor; f--)
        {
            GameObject cardGO = Instantiate(floorCardTemplate, floorsContainer, false);
            cardGO.name = $"ChapterFloorCard_{f}";
            cardGO.SetActive(true);
            cardGO.transform.SetAsLastSibling();

            Button btn = cardGO.GetComponent<Button>();
            int capturedFloor = f;
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectFloor(capturedFloor));
            }

            DungeonFloorDescriptor desc = DungeonFloorCatalog.GetFloorDescriptor(f);
            TextMeshProUGUI badgeTMP = cardGO.transform.Find("BadgeBox/BadgeText")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI nameTMP = cardGO.transform.Find("ContentBox/FloorName")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI bossTMP = cardGO.transform.Find("ContentBox/BossInfo")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI subTMP = cardGO.transform.Find("ContentBox/SubInfo")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI statusTMP = cardGO.transform.Find("StatusBadge/StatusText")?.GetComponent<TextMeshProUGUI>();

            if (badgeTMP != null) badgeTMP.text = f.ToString();
            if (nameTMP != null)
            {
                nameTMP.textWrappingMode = TextWrappingModes.NoWrap;
                nameTMP.overflowMode = TextOverflowModes.Ellipsis;
                nameTMP.text = desc.floorName;
            }
            if (bossTMP != null)
            {
                bossTMP.textWrappingMode = TextWrappingModes.NoWrap;
                bossTMP.overflowMode = TextOverflowModes.Ellipsis;
                string role = !string.IsNullOrEmpty(desc.bossName)
                    ? $"Thủ lĩnh: {desc.bossName}"
                    : DungeonFloorCatalog.GetFloorTypeDisplayName(desc.floorType);
                bossTMP.text = role;
            }
            if (subTMP != null)
            {
                subTMP.textWrappingMode = TextWrappingModes.NoWrap;
                subTMP.enableAutoSizing = true;
                subTMP.fontSizeMin = 9.5f;
                subTMP.fontSizeMax = 11.5f;
                subTMP.overflowMode = TextOverflowModes.Ellipsis;
                if (desc.unlockCondition == FloorUnlockConditionType.ResourceOffering)
                {
                    string offSum = DungeonOreTable.FormatOfferingSummary(DungeonOreTable.GetOfferingRequirementsForFloor(f));
                    subTMP.text = !string.IsNullOrEmpty(offSum) ? $"Lễ vật: {offSum}" : desc.subTitle;
                }
                else
                {
                    subTMP.text = desc.subTitle;
                }
            }
            if (statusTMP != null)
            {
                statusTMP.textWrappingMode = TextWrappingModes.NoWrap;
                statusTMP.enableAutoSizing = true;
                statusTMP.fontSizeMin = 9f;
                statusTMP.fontSizeMax = 12f;
                statusTMP.overflowMode = TextOverflowModes.Ellipsis;
            }

            floorCards[f] = new FloorCardUI
            {
                rootGO = cardGO,
                button = btn,
                backgroundImage = cardGO.GetComponent<Image>(),
                floorBadgeBg = cardGO.transform.Find("BadgeBox")?.GetComponent<Image>(),
                floorBadgeText = badgeTMP,
                floorNameText = nameTMP,
                bossInfoText = bossTMP,
                subInfoText = subTMP,
                statusBadgeText = statusTMP,
                statusBadgeBg = cardGO.transform.Find("StatusBadge")?.GetComponent<Image>(),
                floorNumber = f
            };
        }

        if (floorsContainer is RectTransform rt)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }
    }

    private static string BuildOfferingPreviewText(int floor, DungeonFloorDescriptor desc)
    {
        if (desc == null || desc.unlockCondition != FloorUnlockConditionType.ResourceOffering)
            return string.Empty;

        bool alreadyOpen = ProgressionManager.Instance != null && ProgressionManager.Instance.IsFloorExitUnlocked(floor);
        if (alreadyOpen)
            return "<color=#68D391>Cổng ra đã mở sẵn!</color>";

        ItemRequirement[] reqs = DungeonOreTable.GetOfferingRequirementsForFloor(floor);
        if (reqs == null || reqs.Length == 0) return string.Empty;

        ItemContainer backpack = PlayerStats.Instance != null ? PlayerStats.Instance.itemContainer : GameSaveManager.GetBackpackContainer();
        var parts = new List<string>(reqs.Length);
        for (int i = 0; i < reqs.Length; i++)
        {
            var r = reqs[i];
            if (r == null || r.item == null || r.amount <= 0) continue;
            int have = backpack != null ? backpack.GetItemCount(r.item) : 0;
            string col = have >= r.amount ? "#68D391" : "#FDBA74";
            parts.Add($"<color={col}>{r.item.itemName} ({have}/{r.amount})</color>");
        }
        return parts.Count > 0 ? "<color=#FFE082>Lễ vật cần dâng:</color> " + string.Join(" • ", parts) : string.Empty;
    }

    private void RefreshQuickHubAndChapterButtons()
    {
        for (int i = 0; i < chapterButtons.Count; i++)
        {
            if (chapterButtons[i] == null) continue;
            Image img = chapterButtons[i].GetComponent<Image>();
            if (img != null)
            {
                img.color = (i == currentChapterIndex)
                    ? new Color(0.85f, 0.62f, 0.16f, 1f)
                    : new Color(0.18f, 0.23f, 0.32f, 0.92f);
            }
        }

        for (int i = 0; i < quickHubButtons.Count; i++)
        {
            var (f, btn, bg) = quickHubButtons[i];
            if (bg == null) continue;
            bool unlocked = IsFloorUnlocked(f);
            bool selected = (f == selectedFloor);
            if (selected) bg.color = new Color(0.85f, 0.62f, 0.16f, 1f);
            else if (unlocked) bg.color = new Color(0.16f, 0.44f, 0.36f, 0.95f);
            else bg.color = new Color(0.18f, 0.18f, 0.22f, 0.72f);
        }
    }
    #endregion
}