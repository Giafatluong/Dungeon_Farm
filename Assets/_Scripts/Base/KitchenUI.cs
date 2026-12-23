using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Redesigned Kitchen UI (Bếp Nấu Gia Đình & Sổ Tay Công Thức Ẩm Thực).
/// Uses serialized Canvas UI hierarchy in the scene/prefab instead of procedural runtime generation.
/// Divided into 3 columns:
/// 1. Sổ Tay Công Thức (Recipe Notebook & Filter Tabs)
/// 2. Nồi Nấu Bếp Lửa (Cooking Pot 4 slots, Cooking Progress Bar, Dish Output Preview, Cook/Cancel actions)
/// 3. Balo Nguyên Liệu (Backpack Inventory Grid & Quick Sort/Clear)
/// </summary>
public partial class KitchenUI : MonoBehaviour
{
    #region Singleton & Statics
    private static KitchenUI _instance;
    private static bool _isQuitting = false;
    public static KitchenUI Instance => _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _isQuitting = false;
    }

    private void OnApplicationQuit()
    {
        _isQuitting = true;
    }

    public static KitchenUI EnsureInstance()
    {
        if (_instance != null) return _instance;

        _instance = FindFirstObjectByType<KitchenUI>(FindObjectsInactive.Include);
        if (_instance != null) return _instance;

        // Try find under Canvas in scene
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] == null) continue;
            KitchenUI found = canvases[i].GetComponentInChildren<KitchenUI>(true);
            if (found != null)
            {
                _instance = found;
                return _instance;
            }
        }

        return null;
    }
    #endregion

    #region Serialized UI References
    [Header("Root Canvas & Panels")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject kitchenPanel; // Fullscreen root panel or overlay
    [SerializeField] private RectTransform windowRect;

    [Header("Top Header")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Button closeButton;

    [Header("Left Column: Sổ Tay Công Thức (Recipes)")]
    [SerializeField] private Button tabAllBtn;
    [SerializeField] private Button tabRecoveryBtn;
    [SerializeField] private Button tabSpeedBtn;
    [SerializeField] private Button tabOtherBtn;
    [SerializeField] private TextMeshProUGUI tabAllText;
    [SerializeField] private TextMeshProUGUI tabRecoveryText;
    [SerializeField] private TextMeshProUGUI tabSpeedText;
    [SerializeField] private TextMeshProUGUI tabOtherText;
    [SerializeField] private ScrollRect recipeScrollRect;
    [SerializeField] private Transform recipeContent;
    [SerializeField] private GameObject recipeCardTemplate;

    [Header("Middle Column: Nồi Nấu Bếp Lửa (Stove)")]
    [SerializeField] private TextMeshProUGUI stoveHeaderTag;
    [SerializeField] private Image stovePotIcon;
    [SerializeField] private Image stoveFireIcon;
    [SerializeField] private TextMeshProUGUI stoveSubtitleText;

    [Header("Stove: 4 Pot Slots")]
    [SerializeField] private PotSlotUI[] potSlotUIs = new PotSlotUI[4];
    [SerializeField] private GameObject potSlotsSectionGO;
    [SerializeField] private GameObject cookingStageGO;

    [Header("Stove: Center Completed Dish Display")]
    [SerializeField] private GameObject finishedDishCenterGO;
    [SerializeField] private Image finishedDishIcon;
    [SerializeField] private TextMeshProUGUI finishedDishHeader;
    [SerializeField] private TextMeshProUGUI finishedDishTitle;
    [SerializeField] private TextMeshProUGUI finishedDishStats;
    [SerializeField] private Button finishedDishClaimBtn;

    [Header("Stove: Cooking Progress")]
    [SerializeField] private TextMeshProUGUI progressLabelText;
    [SerializeField] private Slider progressSlider;
    [SerializeField] private Image progressFillImage;
    [SerializeField] private TextMeshProUGUI progressStatusText;

    [Header("Stove: Output Preview Card")]
    [SerializeField] private GameObject previewCardGO;
    [SerializeField] private Image previewFoodIcon;
    [SerializeField] private TextMeshProUGUI previewHeaderLabel;
    [SerializeField] private TextMeshProUGUI previewFoodTitle;
    [SerializeField] private TextMeshProUGUI previewFoodStats;

    [Header("Stove: Action Buttons")]
    [SerializeField] private Button cookButton;
    [SerializeField] private Button cancelPotButton;
    [SerializeField] private TextMeshProUGUI cookButtonText;

    [Header("Right Column: Balo Nguyên Liệu (Backpack)")]
    [SerializeField] private TextMeshProUGUI backpackHeaderTag;
    [SerializeField] private TextMeshProUGUI backpackSubtitleText;
    [SerializeField] private ScrollRect backpackScrollRect;
    [SerializeField] private Transform backpackGridContent;
    [SerializeField] private GameObject backpackSlotPrefab;
    [SerializeField] private Button sortBackpackButton;
    [SerializeField] private Button clearSlotsButton;

    [Header("Feedback Toast")]
    [SerializeField] private GameObject toastObject;
    [SerializeField] private TextMeshProUGUI feedbackToastText;
    #endregion

    #region Nested Classes & Enums
    [System.Serializable]
    public class PotSlotUI
    {
        public GameObject rootObject;
        public Button slotButton;
        public Image slotBackground;
        public Image itemIcon;
        public TextMeshProUGUI countText;
        public GameObject highlightBorder;
    }

    public enum RecipeFilter
    {
        All,
        Recovery,
        Speed,
        Other
    }
    #endregion

    #region Runtime Data & State
    public const int MAX_POT_SLOTS = 4;
    private readonly List<ItemSlot> potSlots = new List<ItemSlot>();

    private ItemContainer backpackContainer;
    private ItemContainer chestContainer;
    private KitchenStation currentStation;

    private RecipeFilter currentFilter = RecipeFilter.All;
    private readonly List<GameObject> activeRecipeCards = new List<GameObject>();
    private readonly List<GameObject> activeBackpackSlots = new List<GameObject>();

    private float toastTimer = 0f;
    private bool isExplicitlyOpened = false;
    private bool isInternalUpdating = false;
    private TextMeshProUGUI finishedDishQuestionText;
    private TextMeshProUGUI previewQuestionText;

    public bool IsOpen => isExplicitlyOpened && kitchenPanel != null && kitchenPanel.activeSelf;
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

        AutoBindReferences();
        RegisterButtonEvents();

        if (!isExplicitlyOpened && kitchenPanel != null)
        {
            kitchenPanel.SetActive(false);
        }
    }

    private void Start()
    {
        if (!isExplicitlyOpened && kitchenPanel != null)
        {
            kitchenPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (toastTimer > 0f)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0f)
            {
                if (toastObject != null) toastObject.SetActive(false);
                else if (feedbackToastText != null) feedbackToastText.gameObject.SetActive(false);
            }
        }

        if (currentStation == null) currentStation = KitchenStation.Instance;

        if (currentStation != null && currentStation.isCooking && IsOpen)
        {
            float elapsed = Time.time - currentStation.cookStartTime;
            float dur = Mathf.Max(0.01f, currentStation.cookDuration);
            float pct = Mathf.Clamp01(elapsed / dur);

            if (progressSlider != null) progressSlider.value = pct;
            if (progressFillImage != null)
            {
                bool showFill = pct > 0.001f;
                if (progressFillImage.gameObject.activeSelf != showFill)
                {
                    progressFillImage.gameObject.SetActive(showFill);
                }
                if (!_wasCookingUIApplied)
                {
                    progressFillImage.color = new Color(1.0f, 0.65f, 0.15f, 1f);
                }
            }

            int elapsedTenths = Mathf.FloorToInt(elapsed * 10f);
            if (!_wasCookingUIApplied || elapsedTenths != _lastCookProgressTenths)
            {
                _lastCookProgressTenths = elapsedTenths;
                if (progressStatusText != null)
                {
                    progressStatusText.text = $"ĐANG NẤU... {Mathf.RoundToInt(pct * 100)}% ({elapsed:0.0}s/{dur:0.0}s)";
                }
            }

            if (!_wasCookingUIApplied)
            {
                _wasCookingUIApplied = true;
                if (stoveSubtitleText != null)
                {
                    stoveSubtitleText.text = "Đang nấu...";
                }
                if (cookButtonText != null) cookButtonText.text = "ĐANG NẤU...";
                if (cookButton != null) cookButton.interactable = false;
                if (cancelPotButton != null)
                {
                    cancelPotButton.gameObject.SetActive(true);
                    cancelPotButton.interactable = true;
                }
            }
        }
        else if (_wasCookingUIApplied)
        {
            _wasCookingUIApplied = false;
            _lastCookProgressTenths = -1;
        }

        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            UIEscapeManager.ConsumeEscape();
            Close();
        }
    }

    private bool _wasCookingUIApplied = false;
    private int _lastCookProgressTenths = -1;

    private void OnDisable()
    {
        bool canDropInWorld = !_isQuitting && gameObject.scene.isLoaded;
        CleanupOnTeardown(allowItemReturn: true, allowWorldDrop: canDropInWorld);
    }

    private void OnDestroy()
    {
        CleanupOnTeardown(allowItemReturn: !_isQuitting && gameObject.scene.isLoaded, allowWorldDrop: false);
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void CleanupOnTeardown(bool allowItemReturn, bool allowWorldDrop)
    {
        if (allowItemReturn)
        {
            ReturnAllPotItemsToBackpack(refreshUI: false, allowWorldDrop: allowWorldDrop);
        }
        UnsubscribeContainerEvents();
        if (isExplicitlyOpened)
        {
            isExplicitlyOpened = false;
            UIEscapeManager.NotifyModalClosed("Kitchen");
        }
    }
    #endregion

    #region Public Interface
    public void Open(KitchenStation station, ItemContainer backpack, ItemContainer chest)
    {
        isExplicitlyOpened = true;
        currentStation = station;
        backpackContainer = backpack;
        chestContainer = chest;

        if (kitchenPanel == null)
        {
            AutoBindReferences();
        }

        if (canvas != null)
        {
            canvas.gameObject.SetActive(true);
        }

        if (kitchenPanel != null)
        {
            kitchenPanel.SetActive(true);
            kitchenPanel.transform.SetAsLastSibling();
        }

        UIEscapeManager.NotifyModalOpened("Kitchen");

        AudioManager.Instance?.PlayCookingMusic();

        SubscribeContainerEvents();

        currentFilter = RecipeFilter.All;
        if (backpackSubtitleText != null) backpackSubtitleText.text = "Nhấp để bỏ vào nồi";
        RefreshUI();

        if (toastObject != null) toastObject.SetActive(false);
        else if (feedbackToastText != null) feedbackToastText.gameObject.SetActive(false);
    }

    public void Close()
    {
        isExplicitlyOpened = false;
        ReturnAllPotItemsToBackpack(refreshUI: false);
        UnsubscribeContainerEvents();

        if (kitchenPanel != null)
        {
            kitchenPanel.SetActive(false);
        }

        UIEscapeManager.NotifyModalClosed("Kitchen");

        if (currentStation != null)
        {
            currentStation.OnUIClosed();
            currentStation = null;
        }

        AudioManager.Instance?.PlayFarmMusic();
    }

    public void ShowToast(string message)
    {
        if (feedbackToastText == null && toastObject == null) return;

        if (feedbackToastText != null)
        {
            feedbackToastText.text = message;
            feedbackToastText.gameObject.SetActive(true);
        }
        if (toastObject != null)
        {
            toastObject.SetActive(true);
        }
        toastTimer = 3.2f;
    }
    #endregion
}
