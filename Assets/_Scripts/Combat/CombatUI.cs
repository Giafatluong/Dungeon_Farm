using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class CombatUI : MonoBehaviour
{
    #region Singleton & Core References
    public static CombatUI Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [Header("Core Dependencies")]
    public CombatManager combatManager;
    public PlayerStats playerStats;
    public TurnManager turnManager;
    public EnemyTargetSelector targetSelector;
    public WaveManager waveManager;
    #endregion

    #region Inspector HUD References
    [Header("Player Status HUD")]
    public TextMeshProUGUI playerNameText;
    public Image hpFillImage;
    public TextMeshProUGUI hpText;
    public Image hungerFillImage;
    public TextMeshProUGUI hungerText;
    public TextMeshProUGUI apText;
    public TextMeshProUGUI statsText;
    public TextMeshProUGUI buffsText;
    public BuffBarUI playerBuffBar;
    public BuffBarUI targetBuffBar;

    [Header("Action Buttons")]
    public Button attackButton;
    public Button defendButton;
    public Button eatButton;
    public Button endTurnButton;

    [Header("Turn & Log Banner")]
    public Image turnBannerBg;
    public TextMeshProUGUI turnBannerText;
    public TextMeshProUGUI combatLogText;
    public TextMeshProUGUI stageProgressText;

    [Header("Battle Speed Control")]
    private GameObject speedButtonGO;
    private TextMeshProUGUI speedButtonText;
    private EnemyStats cachedTarget;
    private WeaponData cachedEquippedWeapon;

    [Header("Target Info HUD")]
    public GameObject targetInfoPanel;
    public TextMeshProUGUI targetNameText;
    public Image targetHpFill;
    public TextMeshProUGUI targetHpText;
    public TextMeshProUGUI targetIntentText;
    public Transform targetReticle;

    [Header("Food Selection Panel")]
    public GameObject foodPanel;
    public Transform foodListContainer;
    public ScrollRect foodScrollRect;
    public GameObject foodItemPrefab;
    public Button closeFoodPanelButton;
    public TextMeshProUGUI noFoodText;

    [Header("Victory & Defeat Panels")]
    public GameObject victoryPanel;
    public TextMeshProUGUI victoryText;
    public Button victoryReturnButton;
    public GameObject defeatPanel;
    public TextMeshProUGUI defeatText;
    public Button defeatReturnButton;

    [Header("Reward Panel")]
    public GameObject rewardPanel;
    public TextMeshProUGUI rewardDescriptionText;
    public Button rewardClaimButton;

    private readonly List<GameObject> activeFoodButtons = new();
    private EnemyStats currentlyBoundTarget = null;

    private Camera cachedCamera;
    private Camera MainCamera
    {
        get
        {
            if (cachedCamera == null) cachedCamera = Camera.main;
            return cachedCamera;
        }
    }
    private static readonly Collider2D[] ClickHitBuffer = new Collider2D[16];
    #endregion

    #region Unity Lifecycle
    private bool _isInitialized = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (_isInitialized) return;
        _isInitialized = true;

        FindReferences();
        BindButtons();
        SubscribeEvents();

        EnsureFoodPanelScrollRect();
        if (foodPanel != null) foodPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);
        if (rewardPanel != null) rewardPanel.SetActive(false);

        // Deactivate on-screen debug log notifications if any
        if (combatLogText != null)
        {
            combatLogText.text = "";
            combatLogText.gameObject.SetActive(false);
            if (combatLogText.transform.parent != null && combatLogText.transform.parent.name.Contains("CombatLog"))
            {
                combatLogText.transform.parent.gameObject.SetActive(false);
            }
        }

        EnsureSpeedButtonConstructed();
        EnsureExtraCombatControlsConstructed();
        ApplyModernCombatLayout();
        RefreshAll();

        CombatTutorialGuide.EnsureInitialized(this);
    }

    private void OnDestroy()
    {
        CombatTutorialGuide.Cleanup();
        UnsubscribeEvents();
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        UpdateReticle();
        HandleKeyboardShortcuts();

        if (Input.GetMouseButtonDown(0))
        {
            CheckMouseClickEnemy();
        }

        UpdatePlayerHUD();
        UpdateActionButtons();
    }
    #endregion

    #region Initialization & Bindings
    public void FindReferences()
    {
        if (combatManager == null) combatManager = FindFirstObjectByType<CombatManager>();
        if (playerStats == null)
        {
            if (combatManager != null && combatManager.playerStats != null)
                playerStats = combatManager.playerStats;
            else
                playerStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
        }
        if (turnManager == null) turnManager = FindFirstObjectByType<TurnManager>();
        if (targetSelector == null) targetSelector = FindFirstObjectByType<EnemyTargetSelector>();
        if (waveManager == null) waveManager = FindFirstObjectByType<WaveManager>();

        BindTargetInfoPanelFromScene();
    }

    private void BindTargetInfoPanelFromScene()
    {
        // 1. Check if user placed an explicit scene object named "targetinfor", "targetinfo", "TargetInfo", or "TargetInfor"
        GameObject customTargetObj = GameObject.Find("targetinfor") 
                                  ?? GameObject.Find("targetinfo") 
                                  ?? GameObject.Find("TargetInfo") 
                                  ?? GameObject.Find("TargetInfor");

        if (customTargetObj == null && transform != null)
        {
            Transform t = transform.Find("targetinfor") 
                       ?? transform.Find("targetinfo") 
                       ?? transform.Find("TargetInfo") 
                       ?? transform.Find("TargetInfor");
            if (t != null) customTargetObj = t.gameObject;
        }

        // 2. If user created their own target info panel object in the scene, prioritize it over the default/template TargetInfoPanel
        if (customTargetObj != null)
        {
            if (targetInfoPanel != null && targetInfoPanel != customTargetObj)
            {
                // Disable the old/duplicate panel so only the user's custom target info displays!
                targetInfoPanel.SetActive(false);
            }
            targetInfoPanel = customTargetObj;
        }
        else if (targetInfoPanel == null)
        {
            // Fallback: look for TargetInfoPanel in scene
            targetInfoPanel = GameObject.Find("TargetInfoPanel") ?? transform.Find("TargetInfoPanel")?.gameObject;
        }

        if (targetInfoPanel != null)
        {
            // Auto-bind child text and image components if not already bound or if they belonged to the old panel
            if (targetNameText == null || !targetNameText.transform.IsChildOf(targetInfoPanel.transform))
            {
                targetNameText = targetInfoPanel.transform.Find("TargetNameText")?.GetComponent<TextMeshProUGUI>()
                              ?? targetInfoPanel.transform.Find("Name")?.GetComponent<TextMeshProUGUI>()
                              ?? targetInfoPanel.transform.Find("Title")?.GetComponent<TextMeshProUGUI>()
                              ?? targetInfoPanel.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (targetHpFill == null || !targetHpFill.transform.IsChildOf(targetInfoPanel.transform))
            {
                targetHpFill = targetInfoPanel.transform.Find("TargetHpBar/HpFill")?.GetComponent<Image>()
                            ?? targetInfoPanel.transform.Find("HpBar/Fill")?.GetComponent<Image>()
                            ?? targetInfoPanel.transform.Find("HpFill")?.GetComponent<Image>()
                            ?? targetInfoPanel.transform.Find("Fill")?.GetComponent<Image>();
            }

            if (targetHpText == null || !targetHpText.transform.IsChildOf(targetInfoPanel.transform))
            {
                targetHpText = targetInfoPanel.transform.Find("TargetHpBar/HpText")?.GetComponent<TextMeshProUGUI>()
                            ?? targetInfoPanel.transform.Find("HpBar/Text")?.GetComponent<TextMeshProUGUI>()
                            ?? targetHpFill?.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (targetIntentText == null || !targetIntentText.transform.IsChildOf(targetInfoPanel.transform))
            {
                targetIntentText = targetInfoPanel.transform.Find("TargetIntentText")?.GetComponent<TextMeshProUGUI>()
                                ?? targetInfoPanel.transform.Find("Intent")?.GetComponent<TextMeshProUGUI>()
                                ?? targetInfoPanel.transform.Find("IntentText")?.GetComponent<TextMeshProUGUI>();
            }

            if (targetBuffBar == null || !targetBuffBar.transform.IsChildOf(targetInfoPanel.transform))
            {
                targetBuffBar = targetInfoPanel.GetComponentInChildren<BuffBarUI>(true);
            }

            SanitizeTargetInfoPanelLayout();
        }
    }

    public void SanitizeTargetInfoPanelLayout()
    {
        if (targetInfoPanel == null) return;

        RectTransform panelRT = targetInfoPanel.GetComponent<RectTransform>();
        if (panelRT != null)
        {
            panelRT.anchorMin = new Vector2(1f, 1f);
            panelRT.anchorMax = new Vector2(1f, 1f);
            panelRT.pivot = new Vector2(1f, 1f);
            panelRT.anchoredPosition = new Vector2(-18f, -14f);
            panelRT.sizeDelta = new Vector2(336f, 134f);
        }

        Image panelImg = targetInfoPanel.GetComponent<Image>();
        if (panelImg != null)
        {
            DungeonUIAssetHelper.ApplyCompSprite(panelImg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white);
        }

        // Row 1: Target Name & Speed (18px horizontal & 14px top wood-frame margin)
        if (targetNameText != null)
        {
            RectTransform nameRT = targetNameText.GetComponent<RectTransform>();
            if (nameRT != null)
            {
                nameRT.anchorMin = new Vector2(0f, 1f);
                nameRT.anchorMax = new Vector2(1f, 1f);
                nameRT.pivot = new Vector2(0.5f, 1f);
                nameRT.anchoredPosition = new Vector2(0f, -14f);
                nameRT.sizeDelta = new Vector2(-36f, 22f);
            }
            targetNameText.fontSize = 14.5f;
            targetNameText.enableAutoSizing = true;
            targetNameText.fontSizeMin = 11f;
            targetNameText.fontSizeMax = 14.5f;
            targetNameText.alignment = TextAlignmentOptions.MidlineLeft;
            targetNameText.textWrappingMode = TextWrappingModes.NoWrap;
            targetNameText.overflowMode = TextOverflowModes.Ellipsis;
        }

        // Row 2: Target HP Bar (clean inset track with RectMask2D so fill never bleeds)
        Transform hpBarTr = targetHpFill != null && targetHpFill.transform.parent != null && targetHpFill.transform.parent != targetInfoPanel.transform
            ? targetHpFill.transform.parent
            : (targetHpText != null && targetHpText.transform.parent != null && targetHpText.transform.parent != targetInfoPanel.transform ? targetHpText.transform.parent : null);

        if (hpBarTr != null)
        {
            RectTransform hpBarRT = hpBarTr.GetComponent<RectTransform>();
            if (hpBarRT != null)
            {
                hpBarRT.anchorMin = new Vector2(0f, 1f);
                hpBarRT.anchorMax = new Vector2(1f, 1f);
                hpBarRT.pivot = new Vector2(0.5f, 1f);
                hpBarRT.anchoredPosition = new Vector2(0f, -40f);
                hpBarRT.sizeDelta = new Vector2(-36f, 22f);
            }
            SanitizeBarTrackAndFill(hpBarTr, targetHpFill);
        }

        if (targetHpText != null)
        {
            RectTransform hpTextRT = targetHpText.GetComponent<RectTransform>();
            if (hpTextRT != null)
            {
                hpTextRT.anchorMin = Vector2.zero;
                hpTextRT.anchorMax = Vector2.one;
                hpTextRT.pivot = new Vector2(0.5f, 0.5f);
                hpTextRT.offsetMin = new Vector2(8f, 0f);
                hpTextRT.offsetMax = new Vector2(-8f, 0f);
            }
            targetHpText.fontSize = 12.5f;
            targetHpText.enableAutoSizing = true;
            targetHpText.fontSizeMin = 10f;
            targetHpText.fontSizeMax = 12.5f;
            targetHpText.alignment = TextAlignmentOptions.Center;
            targetHpText.textWrappingMode = TextWrappingModes.NoWrap;
            targetHpText.overflowMode = TextOverflowModes.Ellipsis;
        }

        // Row 3: Target Intent
        if (targetIntentText != null)
        {
            RectTransform intentRT = targetIntentText.GetComponent<RectTransform>();
            if (intentRT != null)
            {
                intentRT.anchorMin = new Vector2(0f, 1f);
                intentRT.anchorMax = new Vector2(1f, 1f);
                intentRT.pivot = new Vector2(0.5f, 1f);
                intentRT.anchoredPosition = new Vector2(0f, -66f);
                intentRT.sizeDelta = new Vector2(-36f, 22f);
            }
            targetIntentText.fontSize = 13.5f;
            targetIntentText.enableAutoSizing = true;
            targetIntentText.fontSizeMin = 10.5f;
            targetIntentText.fontSizeMax = 13.5f;
            targetIntentText.alignment = TextAlignmentOptions.MidlineLeft;
            targetIntentText.textWrappingMode = TextWrappingModes.NoWrap;
            targetIntentText.overflowMode = TextOverflowModes.Ellipsis;
        }

        // Row 4: Target Buff Bar
        if (targetBuffBar != null)
        {
            RectTransform buffRT = targetBuffBar.GetComponent<RectTransform>();
            if (buffRT != null)
            {
                buffRT.anchorMin = new Vector2(0f, 1f);
                buffRT.anchorMax = new Vector2(1f, 1f);
                buffRT.pivot = new Vector2(0.5f, 1f);
                buffRT.anchoredPosition = new Vector2(0f, -92f);
                buffRT.sizeDelta = new Vector2(-36f, 26f);
            }

            var hlg = targetBuffBar.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.spacing = 4f;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
            }
        }
    }

    public static void SanitizeBarTrackAndFill(Transform barTr, Image fillImg)
    {
        if (barTr == null) return;
        Image trackImg = barTr.GetComponent<Image>();
        if (trackImg != null)
        {
            // Replace thick ornamental Bar_Track caps on thin 20-22px bars with a clean dark inset track
            trackImg.sprite = null;
            trackImg.type = Image.Type.Simple;
            trackImg.color = new Color(0.10f, 0.08f, 0.07f, 0.96f);
            trackImg.raycastTarget = false;
        }
        if (barTr.GetComponent<RectMask2D>() == null)
        {
            barTr.gameObject.AddComponent<RectMask2D>();
        }
        if (fillImg != null && fillImg.transform.parent == barTr)
        {
            RectTransform fRT = fillImg.GetComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero;
            fRT.anchorMax = Vector2.one;
            fRT.offsetMin = new Vector2(2f, 2f);
            fRT.offsetMax = new Vector2(-2f, -2f);
            fillImg.raycastTarget = false;
        }
    }

    private void BindButtons()
    {
        BindButton(attackButton, OnAttackClicked);
        BindButton(defendButton, OnDefendClicked);
        BindButton(eatButton, OnEatClicked);
        BindButton(endTurnButton, OnEndTurnClicked);

        if (closeFoodPanelButton != null)
        {
            closeFoodPanelButton.onClick.RemoveAllListeners();
            closeFoodPanelButton.onClick.AddListener(() =>
            {
                if (foodPanel != null) foodPanel.SetActive(false);
            });
        }

        BindButton(victoryReturnButton, OnReturnToBaseClicked);
        BindButton(defeatReturnButton, OnReturnToBaseAfterDefeatClicked);
        BindButton(rewardClaimButton, OnRewardClaimClicked);
    }

    private void BindButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    private void SubscribeEvents()
    {
        if (combatManager != null)
        {
            combatManager.OnCombatLog += LogMessage;
            combatManager.OnTurnChanged += HandleTurnChanged;
            combatManager.OnCombatPreparationCountdown += HandleCombatPreparationCountdown;
            combatManager.OnCombatStarted += HandleCombatStarted;
            combatManager.OnPlayerActingChanged += HandlePlayerActingChanged;
        }

        if (playerStats != null)
        {
            playerStats.OnPlayerDeath += ShowDefeatScreen;
        }

        if (targetSelector != null)
        {
            targetSelector.OnTargetChanged += UpdateTargetInfo;
        }

        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.OnRunEnded += HandleRunEnded;
        }
    }

    private void UnsubscribeEvents()
    {
        if (combatManager != null)
        {
            combatManager.OnCombatLog -= LogMessage;
            combatManager.OnTurnChanged -= HandleTurnChanged;
            combatManager.OnCombatPreparationCountdown -= HandleCombatPreparationCountdown;
            combatManager.OnCombatStarted -= HandleCombatStarted;
            combatManager.OnPlayerActingChanged -= HandlePlayerActingChanged;
        }

        if (playerStats != null)
        {
            playerStats.OnPlayerDeath -= ShowDefeatScreen;
        }

        if (targetSelector != null)
        {
            targetSelector.OnTargetChanged -= UpdateTargetInfo;
        }

        if (ProgressionManager.HasInstance)
        {
            ProgressionManager.Instance.OnRunEnded -= HandleRunEnded;
        }

        if (currentlyBoundTarget != null)
        {
            currentlyBoundTarget.OnIntentChanged -= HandleTargetIntentChanged;
            currentlyBoundTarget = null;
        }
    }
    #endregion
}
