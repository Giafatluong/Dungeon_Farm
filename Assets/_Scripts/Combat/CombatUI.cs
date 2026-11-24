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
        RefreshAll();

        CombatTutorialGuide.EnsureInitialized(this);
    }

    private void ApplyFigmaGOTYStyling()
    {
        // Visual styling and layout are authored directly in scenes/prefabs.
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
            panelRT.anchoredPosition = new Vector2(-25f, -25f);
            panelRT.sizeDelta = new Vector2(360f, 145f);
        }

        // Row 1: Target Name & Speed (y = -10, Height = 26)
        if (targetNameText != null)
        {
            RectTransform nameRT = targetNameText.GetComponent<RectTransform>();
            if (nameRT != null)
            {
                nameRT.anchorMin = new Vector2(0f, 1f);
                nameRT.anchorMax = new Vector2(1f, 1f);
                nameRT.pivot = new Vector2(0.5f, 1f);
                nameRT.anchoredPosition = new Vector2(0f, -10f);
                nameRT.sizeDelta = new Vector2(-28f, 26f);
            }
            targetNameText.fontSize = 15f;
            targetNameText.alignment = TextAlignmentOptions.MidlineLeft;
            targetNameText.textWrappingMode = TextWrappingModes.NoWrap;
            targetNameText.overflowMode = TextOverflowModes.Ellipsis;
        }

        // Row 2: Target HP Bar (y = -42, Height = 22)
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
                hpBarRT.anchoredPosition = new Vector2(0f, -42f);
                hpBarRT.sizeDelta = new Vector2(-28f, 22f);
            }
        }

        if (targetHpText != null)
        {
            RectTransform hpTextRT = targetHpText.GetComponent<RectTransform>();
            if (hpTextRT != null)
            {
                hpTextRT.anchorMin = Vector2.zero;
                hpTextRT.anchorMax = Vector2.one;
                hpTextRT.pivot = new Vector2(0.5f, 0.5f);
                hpTextRT.anchoredPosition = Vector2.zero;
                hpTextRT.sizeDelta = Vector2.zero;
            }
            targetHpText.fontSize = 13f;
            targetHpText.alignment = TextAlignmentOptions.Center;
            targetHpText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // Row 3: Target Intent (y = -72, Height = 24)
        if (targetIntentText != null)
        {
            RectTransform intentRT = targetIntentText.GetComponent<RectTransform>();
            if (intentRT != null)
            {
                intentRT.anchorMin = new Vector2(0f, 1f);
                intentRT.anchorMax = new Vector2(1f, 1f);
                intentRT.pivot = new Vector2(0.5f, 1f);
                intentRT.anchoredPosition = new Vector2(0f, -72f);
                intentRT.sizeDelta = new Vector2(-28f, 24f);
            }
            targetIntentText.fontSize = 14f;
            targetIntentText.alignment = TextAlignmentOptions.MidlineLeft;
            targetIntentText.textWrappingMode = TextWrappingModes.NoWrap;
            targetIntentText.overflowMode = TextOverflowModes.Ellipsis;
        }

        // Row 4: Target Buff Bar (y = -104, Height = 26)
        if (targetBuffBar != null)
        {
            RectTransform buffRT = targetBuffBar.GetComponent<RectTransform>();
            if (buffRT != null)
            {
                buffRT.anchorMin = new Vector2(0f, 1f);
                buffRT.anchorMax = new Vector2(1f, 1f);
                buffRT.pivot = new Vector2(0.5f, 1f);
                buffRT.anchoredPosition = new Vector2(0f, -104f);
                buffRT.sizeDelta = new Vector2(-28f, 26f);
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

        if (ProgressionManager.Instance != null)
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
