using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UI for the God Statue: displays active offerings, required items, drag-and-drop slots,
/// and the player's backpack for seamless offering contributions.
/// </summary>
public partial class StatueUI : MonoBehaviour
{
    private static StatueUI _instance;
    public static StatueUI Instance => _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static StatueUI EnsureInstance()
    {
        if (_instance != null) return _instance;
        _instance = FindFirstObjectByType<StatueUI>(FindObjectsInactive.Include);
        return _instance;
    }

    [Header("Panels")]
    [SerializeField] private GameObject statuePanel;
    [SerializeField] private Transform offeringsContainer;
    [SerializeField] private Transform backpackSlotsParent;

    [Header("References")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject slotPrefab;

    [Header("Labels & Buttons")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private TextMeshProUGUI feedbackText;
    [SerializeField] private TextMeshProUGUI permanentStatsText;
    [SerializeField] private Button closeButton;

    [Header("Blessing UI (Blessings & Build Paths)")]
    [SerializeField] private TextMeshProUGUI blessingStatusText;
    [SerializeField] private Button blessingSelectButton;
    [SerializeField] private TextMeshProUGUI blessingButtonText;

    [Header("Blessing Modal (Scene Objects)")]
    [SerializeField] public GameObject blessingModalPanel;
    [SerializeField] public Button modalCloseButton;
    [SerializeField] public List<BlessingCardUI> blessingCards = new List<BlessingCardUI>();

    public enum OfferingViewCategory
    {
        Might,       // ATK
        Protection,  // DEF
        Swiftness,   // Speed
        Vitality     // Max HP
    }

    private OfferingViewCategory currentViewCategory = OfferingViewCategory.Might;

    private Statue currentStatue;
    private List<Offering> currentOfferings;
    private ItemContainer backpackContainer;

    private readonly List<InventoryButton> backpackSlots = new List<InventoryButton>();
    private readonly List<OfferingSlot> activeOfferingSlots = new List<OfferingSlot>();

    private bool isExplicitlyOpened = false;
    public bool IsOpen => (isExplicitlyOpened && statuePanel != null && statuePanel.activeSelf)
                       || (blessingModalPanel != null && blessingModalPanel.activeSelf);
    public ItemContainer PlayerBackpack => backpackContainer;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        AutoBindReferences();

        isExplicitlyOpened = false;
        if (statuePanel != null) statuePanel.SetActive(false);
        if (blessingModalPanel != null) blessingModalPanel.SetActive(false);
    }

    private void AutoBindReferences()
    {
        if (statuePanel == null)
        {
            Transform t = transform.Find("StatuePanel");
            if (t != null) statuePanel = t.gameObject;
        }
        if (offeringsContainer == null && statuePanel != null)
        {
            Transform t = statuePanel.transform.Find("Window/OfferingsColumn/ScrollView/Viewport/OfferingsContent");
            if (t != null) offeringsContainer = t;
        }
        if (backpackSlotsParent == null && statuePanel != null)
        {
            Transform t = statuePanel.transform.Find("Window/BackpackColumn/ScrollView/Viewport/BackpackSlots");
            if (t != null) backpackSlotsParent = t;
        }
        if (canvas == null)
        {
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = GetComponent<Canvas>();
        }
        if (blessingModalPanel == null)
        {
            Transform t = transform.Find("BlessingModal");
            if (t == null && statuePanel != null && statuePanel.transform.parent != null)
            {
                t = statuePanel.transform.parent.Find("BlessingModal");
            }
            if (t != null) blessingModalPanel = t.gameObject;
        }
        if (modalCloseButton == null && blessingModalPanel != null)
        {
            Transform t = blessingModalPanel.transform.Find("DialogBox/BtnCloseModal");
            if (t != null) modalCloseButton = t.GetComponent<Button>();
        }
        if ((blessingCards == null || blessingCards.Count == 0) && blessingModalPanel != null)
        {
            blessingCards = new List<BlessingCardUI>(blessingModalPanel.GetComponentsInChildren<BlessingCardUI>(true));
        }

        ApplyStatueSceneGOTYStyling();
        RegisterButtonEvents();
    }

    private void ApplyStatueSceneGOTYStyling()
    {
        if (statuePanel == null) return;
        Transform windowT = statuePanel.transform.Find("Window");
        if (windowT != null)
        {
            Transform bannerT = windowT.Find("BlessingBanner");
            if (titleText == null) titleText = windowT.Find("Title")?.GetComponent<TextMeshProUGUI>();
            if (feedbackText == null) feedbackText = windowT.Find("Feedback")?.GetComponent<TextMeshProUGUI>();
            if (permanentStatsText == null) permanentStatsText = windowT.Find("Footer/StatsText")?.GetComponent<TextMeshProUGUI>();
            if (closeButton == null) closeButton = windowT.Find("BtnClose")?.GetComponent<Button>();
            if (blessingSelectButton == null && bannerT != null) blessingSelectButton = bannerT.Find("BtnSelectBlessing")?.GetComponent<Button>();
            if (blessingStatusText == null && bannerT != null) blessingStatusText = bannerT.Find("BlessingStatusText")?.GetComponent<TextMeshProUGUI>();
            if (blessingButtonText == null && blessingSelectButton != null) blessingButtonText = blessingSelectButton.GetComponentInChildren<TextMeshProUGUI>(true);
        }
    }

    private static void ConfigureStatueTextAutoSize(TextMeshProUGUI tmp, float minSize, float maxSize, bool wrap)
    {
        if (tmp == null) return;
        
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = minSize;
        tmp.fontSizeMax = maxSize;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
    }

    private void RegisterButtonEvents()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Close);
        }
        if (blessingSelectButton != null)
        {
            blessingSelectButton.onClick.RemoveAllListeners();
            blessingSelectButton.onClick.AddListener(ShowBlessingSelectionModal);
        }
        if (modalCloseButton != null)
        {
            modalCloseButton.onClick.RemoveAllListeners();
            modalCloseButton.onClick.AddListener(CloseBlessingSelectionModal);
        }
    }

    private void Start()
    {
        // Only hide on start if not already opened by player interaction
        if (!isExplicitlyOpened && statuePanel != null)
        {
            statuePanel.SetActive(false);
        }
        RegisterButtonEvents();
    }

    public TMP_FontAsset GetDefaultFont()
    {
        if (blessingStatusText != null && blessingStatusText.font != null) return blessingStatusText.font;
        if (titleText != null && titleText.font != null) return titleText.font;
        return TMP_Settings.defaultFontAsset;
    }

    private void Update()
    {
        if (IsOpen)
        {
            UpdateBlessingTextGlowAnimation();
        }

        if (blessingModalPanel != null && blessingModalPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            UIEscapeManager.ConsumeEscape();
            CloseBlessingSelectionModal();
            return;
        }

        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            UIEscapeManager.ConsumeEscape();
            Close();
        }
    }

    private void OnDisable()
    {
        if (isExplicitlyOpened)
        {
            isExplicitlyOpened = false;
            UnsubscribeEvents();
            UIEscapeManager.NotifyModalClosed("Statue");
        }
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
        UnsubscribeEvents();
        CleanupBlessingTextGlowMaterial();
    }

    private void SubscribeEvents()
    {
        UnsubscribeEvents();
        if (backpackContainer != null)
        {
            backpackContainer.OnInventoryChange += RefreshBackpackSlots;
        }
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.OnBlessingChanged += OnBlessingStateChanged;
        }
    }

    private void UnsubscribeEvents()
    {
        if (backpackContainer != null)
        {
            backpackContainer.OnInventoryChange -= RefreshBackpackSlots;
        }
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.OnBlessingChanged -= OnBlessingStateChanged;
        }
    }

    private void OnBlessingStateChanged(BlessingType newBlessing)
    {
        UpdateBlessingDisplay();
    }

    public void Open(Statue statue, List<Offering> offerings, ItemContainer backpack)
    {
        isExplicitlyOpened = true;
        currentStatue = statue;
        currentOfferings = offerings != null ? new List<Offering>(offerings) : new List<Offering>();
        currentOfferings.RemoveAll(o => o == null);
        if (currentOfferings.Count < 40)
        {
            Offering[] allOfferings = GameAssetHelper.LoadAll<Offering>();
            if (allOfferings != null && allOfferings.Length > 0)
            {
                for (int i = 0; i < allOfferings.Length; i++)
                {
                    if (allOfferings[i] != null && !currentOfferings.Contains(allOfferings[i]))
                    {
                        currentOfferings.Add(allOfferings[i]);
                    }
                }
            }
        }
        currentOfferings.RemoveAll(o => o == null);
        backpackContainer = backpack;
        if (backpackContainer == null)
        {
            InventoryPanel invPanel = InventoryPanel.Instance != null ? InventoryPanel.Instance : FindFirstObjectByType<InventoryPanel>(FindObjectsInactive.Include);
            if (invPanel != null && invPanel.ItemContainer != null)
            {
                backpackContainer = invPanel.ItemContainer;
            }
        }
        if (backpackContainer == null)
        {
            PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
            if (ps != null && ps.itemContainer != null)
            {
                backpackContainer = ps.itemContainer;
            }
        }
        if (backpackContainer == null)
        {
            ItemContainer[] containers = GameAssetHelper.LoadAll<ItemContainer>();
            for (int i = 0; i < containers.Length; i++)
            {
                if (containers[i] != null && !containers[i].name.ToLower().Contains("chest") && !containers[i].name.ToLower().Contains("loot"))
                {
                    backpackContainer = containers[i];
                    break;
                }
            }
        }

        UIEscapeManager.NotifyModalOpened("Statue");
        ApplyStatueSceneGOTYStyling();
        RegisterButtonEvents();

        if (statuePanel != null)
        {
            statuePanel.SetActive(true);
            statuePanel.transform.SetAsLastSibling();
        }

        SubscribeEvents();

        BuildOfferingsList(true);
        BuildBackpackSlots(backpackContainer);
        UpdatePermanentStatsDisplay();
        UpdateBlessingDisplay();
        SetFeedback("Kéo thả vật phẩm từ ba lô hoặc nhấp vào ô lễ vật để dâng cúng.");
    }

    public void Close()
    {
        isExplicitlyOpened = false;
        UnsubscribeEvents();
        CloseBlessingSelectionModal();
        PlayerStats.Instance?.SaveBackpack(false);

        if (statuePanel != null)
        {
            statuePanel.SetActive(false);
        }

        UIEscapeManager.NotifyModalClosed("Statue");
        CurrentItemPanel.RefreshHotbar();
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.permanentATK > 0)
        {
            TutorialManager.Instance?.NotifyStatueOfferingDone();
        }
    }

    public void SetFeedback(string message)
    {
        if (feedbackText != null)
        {
            feedbackText.text = message;
        }
    }

    private void UpdatePermanentStatsDisplay()
    {
        if (permanentStatsText == null) return;

        int atk = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentATK : 0;
        int def = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentDEF : 0;
        int spd = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentSpeed : 0;
        int hp = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentMaxHP : 0;

        PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
        int totalHp = ps != null ? ps.maxHealth : (35 + hp);
        int totalAtk = ps != null ? ps.GetCurrentATK() : (7 + atk);
        int totalDef = ps != null ? ps.GetCurrentDEF() : (1 + def);
        int totalSpd = ps != null ? ps.GetCurrentSpeed() : (14 + spd);

        permanentStatsText.text = $"<b>Chỉ Số Vĩnh Viễn:</b>   <color=#55FF88>Máu: {totalHp} (+{hp})</color>   |   <color=#FF7777>Công: {totalAtk} (+{atk})</color>   |   <color=#77AAFF>Thủ: {totalDef} (+{def})</color>   |   <color=#FFFF77>Tốc Độ: {totalSpd} (+{spd})</color>";
    }

}
