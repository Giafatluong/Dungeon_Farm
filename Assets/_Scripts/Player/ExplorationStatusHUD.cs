using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Clean, border-safe Exploration HUD across Base & Top-Down Dungeon:
/// - Top-Left Card: Compact Day & Time, live HP + Fullness pill, live Stamina bar,
///   plus contextual Water bar only when holding/equipping a Watering Can.
/// - Top-Right Quick Bar: [? H] • [Rèn C] • [Túi I] • [Menu] with safe 9-slice padding.
/// - Controls Guide Modal [H]: Concise shortcut sheet.
/// </summary>
public class ExplorationStatusHUD : MonoBehaviour
{
    private static ExplorationStatusHUD _instance;
    private static bool isQuitting;

    public static bool HasInstance => _instance != null;
    public static bool IsControlsGuideOpen => _instance != null && _instance.controlsGuideModal != null && _instance.controlsGuideModal.activeSelf;

    private Canvas hudCanvas;
    private Canvas ambienceCanvas;
    private Image ambienceOverlay;

    private GameObject panelRoot;
    private TextMeshProUGUI dayTimeText;
    private GameObject sleepBadgeRoot;
    private Image hpFill;
    private TextMeshProUGUI hpText;
    private TextMeshProUGUI hungerBadgeText;
    private Image staminaFill;
    private TextMeshProUGUI staminaText;

    private GameObject waterCardRoot;
    private Image waterFill;
    private TextMeshProUGUI waterText;

    private GameObject quickActionsBar;
    private GameObject controlsGuideModal;

    private int lastDisplayedMinute = -1;
    private int lastDisplayedDay = -1;
    private bool lastDisplayedSleepDeprived;
    private int lastDisplayedHp = -1;
    private int lastDisplayedMaxHp = -1;
    private int lastDisplayedHunger = -1;
    private int lastDisplayedMaxHunger = -1;
    private int lastDisplayedStamina = -1;
    private int lastDisplayedMaxStamina = -1;
    private int lastDisplayedWater = -1;
    private int lastDisplayedMaxWater = -1;
    private bool lastHoldingWaterCan = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        isQuitting = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (isQuitting) return;
        EnsureInstance();
    }

    public static ExplorationStatusHUD EnsureInstance()
    {
        if (_instance != null) return _instance;
        _instance = FindFirstObjectByType<ExplorationStatusHUD>();
        if (_instance == null && !isQuitting && Application.isPlaying)
        {
            GameObject go = new GameObject("ExplorationStatusHUD");
            _instance = go.AddComponent<ExplorationStatusHUD>();
        }
        return _instance;
    }

    private void OnApplicationQuit() => isQuitting = true;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        BuildUI();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void Start()
    {
        SubscribeEvents();
        RefreshAll();
    }

    private void Update()
    {
        bool shouldShow = ShouldShowHUD();
        if (panelRoot != null && panelRoot.activeSelf != shouldShow)
        {
            panelRoot.SetActive(shouldShow);
        }

        bool showQuickActions = shouldShow && !UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true);
        if (quickActionsBar != null && quickActionsBar.activeSelf != showQuickActions)
        {
            quickActionsBar.SetActive(showQuickActions);
        }

        if (controlsGuideModal != null && controlsGuideModal.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.H))
            {
                if (Input.GetKeyDown(KeyCode.Escape)) UIEscapeManager.ConsumeEscape();
                CloseControlsGuide();
                return;
            }
        }
        else if (showQuickActions && Input.GetKeyDown(KeyCode.H))
        {
            ToggleControlsGuide();
        }

        UpdateDayNightAmbience(shouldShow);
        if (!shouldShow)
        {
            if (waterCardRoot != null && waterCardRoot.activeSelf) waterCardRoot.SetActive(false);
            return;
        }

        if (DayManager.Instance != null)
        {
            int curMin = DayManager.Instance.GetMinute();
            int curDay = DayManager.Instance.GetCurrentDay();
            bool sleepDeprived = DayManager.Instance.IsSleepDeprived();
            if (curMin != lastDisplayedMinute || curDay != lastDisplayedDay || sleepDeprived != lastDisplayedSleepDeprived)
            {
                RefreshClock();
            }
        }

        PlayerStats ps = PlayerStats.Instance;
        if (ps != null)
        {
            if (ps.currentHealth != lastDisplayedHp || ps.maxHealth != lastDisplayedMaxHp ||
                ps.currentHunger != lastDisplayedHunger || ps.maxHunger != lastDisplayedMaxHunger)
            {
                RefreshVitals(ps);
            }

            if (ps.currentStamina != lastDisplayedStamina || ps.maxStamina != lastDisplayedMaxStamina)
            {
                RefreshStamina(ps.currentStamina, ps.maxStamina);
            }

            ItemData waterTool = PlayerEquipmentManager.ResolveUsableTool(ItemData.ToolType.WateringCan, includeBackpack: false);
            bool holdingWaterCan = waterTool != null;
            int curW = ps.currentWater;
            int maxW = (waterTool is ToolData wtd && wtd.toolType == ItemData.ToolType.WateringCan)
                ? Mathf.Max(ps.maxWater, wtd.GetEffectiveWaterCapacity())
                : ps.maxWater;
            if (holdingWaterCan != lastHoldingWaterCan || curW != lastDisplayedWater || maxW != lastDisplayedMaxWater)
            {
                RefreshWater(holdingWaterCan, curW, maxW);
            }
        }
    }

    private bool ShouldShowHUD()
    {
        if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen) return false;
        if (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsActuallyVisible()) return false;
        if (DayTransitionUI.Instance != null && DayTransitionUI.Instance.IsOpen) return false;
        if (CombatManager.Instance != null && (CombatManager.Instance.isCombatActive || CombatManager.Instance.isPreparingCombat)) return false;
        if (DungeonTopDownManager.Instance != null && DungeonTopDownManager.Instance.IsCombatModeActive) return false;
        return PlayerStats.Instance != null;
    }

    private void SubscribeEvents()
    {
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.OnStaminaChanged -= HandleStaminaChanged;
            PlayerStats.Instance.OnStaminaChanged += HandleStaminaChanged;
        }
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnSleepDeprivedChanged -= HandleSleepDeprivedChanged;
            DayManager.Instance.OnSleepDeprivedChanged += HandleSleepDeprivedChanged;
        }
    }

    private void UnsubscribeEvents()
    {
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.OnStaminaChanged -= HandleStaminaChanged;
        }
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnSleepDeprivedChanged -= HandleSleepDeprivedChanged;
        }
    }

    private void HandleStaminaChanged(int current, int max) => RefreshStamina(current, max);
    private void HandleSleepDeprivedChanged(bool _) => RefreshClock();

    public void RefreshAll()
    {
        RefreshClock();
        if (PlayerStats.Instance != null)
        {
            RefreshVitals(PlayerStats.Instance);
            RefreshStamina(PlayerStats.Instance.currentStamina, PlayerStats.Instance.maxStamina);
        }
    }

    private void RefreshClock()
    {
        if (DayManager.Instance == null || dayTimeText == null) return;
        lastDisplayedDay = DayManager.Instance.GetCurrentDay();
        lastDisplayedMinute = DayManager.Instance.GetMinute();
        lastDisplayedSleepDeprived = DayManager.Instance.IsSleepDeprived();

        string timeColor = DayManager.Instance.GetCurrentPhase() switch
        {
            DayManager.TimeOfDayPhase.Morning => "#FDE047",
            DayManager.TimeOfDayPhase.Afternoon => "#FDBA74",
            DayManager.TimeOfDayPhase.Evening => "#F9A8D4",
            DayManager.TimeOfDayPhase.Night => "#93C5FD",
            _ => "#FFFFFF"
        };

        dayTimeText.text = $"<color=#FEF3C7>Ngày {lastDisplayedDay}</color>  •  <color={timeColor}>{DayManager.Instance.GetFormattedTime()}</color>";
        if (sleepBadgeRoot != null)
        {
            sleepBadgeRoot.SetActive(lastDisplayedSleepDeprived);
        }
    }

    private void RefreshVitals(PlayerStats ps)
    {
        if (ps == null) return;
        lastDisplayedHp = ps.currentHealth;
        lastDisplayedMaxHp = ps.maxHealth;
        lastDisplayedHunger = ps.currentHunger;
        lastDisplayedMaxHunger = ps.maxHunger;

        if (hpFill != null)
        {
            float hpRatio = ps.maxHealth > 0 ? Mathf.Clamp01((float)ps.currentHealth / ps.maxHealth) : 0f;
            hpFill.fillAmount = hpRatio;
            hpFill.color = hpRatio > 0.5f
                ? new Color(0.24f, 0.78f, 0.36f, 1f)
                : (hpRatio > 0.25f ? new Color(0.92f, 0.70f, 0.16f, 1f) : new Color(0.90f, 0.24f, 0.22f, 1f));
        }
        if (hpText != null)
        {
            hpText.text = $"HP: {ps.currentHealth}/{ps.maxHealth}";
        }
        if (hungerBadgeText != null)
        {
            int pct = ps.maxHunger > 0 ? Mathf.RoundToInt((float)ps.currentHunger / ps.maxHunger * 100f) : 100;
            string col = pct < 30 ? "#FCA5A5" : (pct >= 80 ? "#FDE047" : "#86EFAC");
            hungerBadgeText.text = $"<color={col}>No {pct}%</color>";
        }
    }

    private void RefreshStamina(int current, int max)
    {
        lastDisplayedStamina = current;
        lastDisplayedMaxStamina = max;
        if (staminaFill == null || staminaText == null) return;
        float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        staminaFill.fillAmount = ratio;
        staminaFill.color = ratio > 0.35f ? new Color(0.20f, 0.68f, 0.90f, 1f) : new Color(0.92f, 0.48f, 0.16f, 1f);
        staminaText.text = $"TL: {current}/{max}";
    }

    private void RefreshWater(bool holdingWaterCan, int curW, int maxW)
    {
        lastHoldingWaterCan = holdingWaterCan;
        lastDisplayedWater = curW;
        lastDisplayedMaxWater = maxW;
        if (waterCardRoot == null) return;
        waterCardRoot.SetActive(holdingWaterCan);
        if (holdingWaterCan)
        {
            float ratio = maxW > 0 ? Mathf.Clamp01((float)curW / maxW) : 0f;
            if (waterFill != null) waterFill.fillAmount = ratio;
            if (waterText != null) waterText.text = $"Nước: {curW}/{maxW}";
        }
    }

    private void UpdateDayNightAmbience(bool hudVisible)
    {
        if (ambienceOverlay == null) return;
        if (!hudVisible || DayManager.Instance == null)
        {
            ambienceOverlay.color = new Color(0f, 0f, 0f, 0f);
            return;
        }

        float mins = DayManager.Instance.GetCurrentTimeInMinutes();
        Color target = new Color(0f, 0f, 0f, 0f);
        Color sunset = new Color(0.95f, 0.50f, 0.22f, 0.14f);
        Color night = new Color(0.05f, 0.09f, 0.26f, 0.36f);

        if (mins >= 990f && mins < 1140f)
            target = Color.Lerp(Color.clear, sunset, Mathf.InverseLerp(990f, 1140f, mins));
        else if (mins >= 1140f && mins < 1260f)
            target = Color.Lerp(sunset, night, Mathf.InverseLerp(1140f, 1260f, mins));
        else if (mins >= 1260f || mins < 300f)
            target = night;
        else if (mins >= 300f && mins < 360f)
            target = Color.Lerp(night, Color.clear, Mathf.InverseLerp(300f, 360f, mins));

        ambienceOverlay.color = Color.Lerp(ambienceOverlay.color, target, Time.unscaledDeltaTime * 3f);
    }

    private void BuildUI()
    {
        // 1. Day/Night Screen Ambience Overlay
        GameObject ambGO = new GameObject("DayNightAmbienceCanvas");
        ambGO.transform.SetParent(transform, false);
        ambienceCanvas = ambGO.AddComponent<Canvas>();
        ambienceCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        ambienceCanvas.sortingOrder = 1;

        GameObject overlayGO = new GameObject("AmbienceOverlay");
        overlayGO.transform.SetParent(ambGO.transform, false);
        StretchFull(overlayGO.AddComponent<RectTransform>(), 0f, 0f);
        ambienceOverlay = overlayGO.AddComponent<Image>();
        ambienceOverlay.color = Color.clear;
        ambienceOverlay.raycastTarget = false;

        // 2. Main HUD Canvas
        GameObject canvasGO = new GameObject("ExplorationStatusCanvas");
        canvasGO.transform.SetParent(transform, false);
        hudCanvas = canvasGO.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 16;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // 3. Top-Left Status Card (Compact 288x108 with 18px inner wood-frame margin)
        panelRoot = new GameObject("StatusPanel", typeof(RectTransform));
        panelRoot.transform.SetParent(canvasGO.transform, false);
        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(18f, -14f);
        panelRect.sizeDelta = new Vector2(288f, 108f);

        Image bg = panelRoot.AddComponent<Image>();
        if (!DungeonUIAssetHelper.ApplyCompSprite(bg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white))
        {
            bg.color = new Color(0.16f, 0.11f, 0.08f, 0.95f);
        }

        // Row 1: Day & Time + Compact Tired Badge
        GameObject timeGO = new GameObject("DayTimeText", typeof(RectTransform));
        timeGO.transform.SetParent(panelRoot.transform, false);
        RectTransform timeRect = timeGO.GetComponent<RectTransform>();
        timeRect.anchorMin = new Vector2(0f, 1f);
        timeRect.anchorMax = new Vector2(1f, 1f);
        timeRect.pivot = new Vector2(0f, 1f);
        timeRect.offsetMin = new Vector2(18f, -36f);
        timeRect.offsetMax = new Vector2(-82f, -14f);

        dayTimeText = timeGO.AddComponent<TextMeshProUGUI>();
        dayTimeText.fontSize = 15.5f;
        dayTimeText.enableAutoSizing = true;
        dayTimeText.fontSizeMin = 12f;
        dayTimeText.fontSizeMax = 15.5f;
        dayTimeText.textWrappingMode = TextWrappingModes.NoWrap;
        dayTimeText.overflowMode = TextOverflowModes.Ellipsis;
        dayTimeText.fontStyle = FontStyles.Bold;
        dayTimeText.color = Color.white;
        dayTimeText.alignment = TextAlignmentOptions.MidlineLeft;
        dayTimeText.raycastTarget = false;

        sleepBadgeRoot = new GameObject("SleepDeprivedBadge", typeof(RectTransform));
        sleepBadgeRoot.transform.SetParent(panelRoot.transform, false);
        RectTransform badgeRect = sleepBadgeRoot.GetComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.anchoredPosition = new Vector2(-18f, -14f);
        badgeRect.sizeDelta = new Vector2(60f, 22f);
        Image sleepBg = sleepBadgeRoot.AddComponent<Image>();
        if (DungeonUIAssetHelper.ApplyCompSprite(sleepBg, "Badge_IntentPill", sliced: true, tint: new Color(0.75f, 0.18f, 0.18f, 0.96f)))
        {
            sleepBg.pixelsPerUnitMultiplier = 1.8f;
        }
        else
        {
            sleepBg.color = new Color(0.65f, 0.15f, 0.15f, 0.94f);
        }
        GameObject sleepTxtGO = new GameObject("Text", typeof(RectTransform));
        sleepTxtGO.transform.SetParent(sleepBadgeRoot.transform, false);
        StretchFull(sleepTxtGO.GetComponent<RectTransform>(), 8f, 2f);
        TextMeshProUGUI sleepTmp = sleepTxtGO.AddComponent<TextMeshProUGUI>();
        sleepTmp.text = "Mệt";
        sleepTmp.fontSize = 11.5f;
        sleepTmp.fontStyle = FontStyles.Bold;
        sleepTmp.color = new Color(1f, 0.90f, 0.88f);
        sleepTmp.alignment = TextAlignmentOptions.Center;
        sleepTmp.textWrappingMode = TextWrappingModes.NoWrap;
        sleepTmp.raycastTarget = false;
        sleepBadgeRoot.SetActive(false);

        // Row 2: HP Bar (182px) + Fullness Pill (64px) -> total 252px inside 18px left/right margins
        CreateStatusBar(
            panelRoot.transform,
            "HpBar",
            anchoredPos: new Vector2(18f, -42f),
            size: new Vector2(182f, 22f),
            fillColor: new Color(0.24f, 0.78f, 0.36f, 1f),
            out hpFill,
            out hpText);

        GameObject hungerPill = new GameObject("HungerPill", typeof(RectTransform));
        hungerPill.transform.SetParent(panelRoot.transform, false);
        RectTransform hpRT = hungerPill.GetComponent<RectTransform>();
        hpRT.anchorMin = new Vector2(1f, 1f);
        hpRT.anchorMax = new Vector2(1f, 1f);
        hpRT.pivot = new Vector2(1f, 1f);
        hpRT.anchoredPosition = new Vector2(-18f, -42f);
        hpRT.sizeDelta = new Vector2(64f, 22f);
        Image hBg = hungerPill.AddComponent<Image>();
        if (DungeonUIAssetHelper.ApplyCompSprite(hBg, "Badge_IntentPill", sliced: true, tint: new Color(0.22f, 0.16f, 0.12f, 0.96f)))
        {
            hBg.pixelsPerUnitMultiplier = 1.8f;
        }
        else
        {
            hBg.color = new Color(0.18f, 0.13f, 0.10f, 0.94f);
        }
        GameObject hTxtGO = new GameObject("Text", typeof(RectTransform));
        hTxtGO.transform.SetParent(hungerPill.transform, false);
        StretchFull(hTxtGO.GetComponent<RectTransform>(), 7f, 2f);
        hungerBadgeText = hTxtGO.AddComponent<TextMeshProUGUI>();
        hungerBadgeText.fontSize = 11.5f;
        hungerBadgeText.enableAutoSizing = true;
        hungerBadgeText.fontSizeMin = 9.5f;
        hungerBadgeText.fontSizeMax = 11.5f;
        hungerBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
        hungerBadgeText.fontStyle = FontStyles.Bold;
        hungerBadgeText.alignment = TextAlignmentOptions.Center;
        hungerBadgeText.raycastTarget = false;

        // Row 3: Stamina Bar (252px inside 18px left/right & 16px bottom margins)
        CreateStatusBar(
            panelRoot.transform,
            "StaminaBar",
            anchoredPos: new Vector2(18f, -70f),
            size: new Vector2(252f, 22f),
            fillColor: new Color(0.20f, 0.68f, 0.90f, 1f),
            out staminaFill,
            out staminaText);

        // Contextual Watering Can Card below StatusPanel
        waterCardRoot = new GameObject("WaterCard", typeof(RectTransform));
        waterCardRoot.transform.SetParent(canvasGO.transform, false);
        RectTransform wCardRT = waterCardRoot.GetComponent<RectTransform>();
        wCardRT.anchorMin = new Vector2(0f, 1f);
        wCardRT.anchorMax = new Vector2(0f, 1f);
        wCardRT.pivot = new Vector2(0f, 1f);
        wCardRT.anchoredPosition = new Vector2(18f, -128f);
        wCardRT.sizeDelta = new Vector2(204f, 44f);
        Image wCardBg = waterCardRoot.AddComponent<Image>();
        if (!DungeonUIAssetHelper.ApplyCompSprite(wCardBg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white))
        {
            wCardBg.color = new Color(0.14f, 0.12f, 0.16f, 0.95f);
        }
        CreateStatusBar(
            waterCardRoot.transform,
            "WaterBar",
            anchoredPos: new Vector2(16f, -11f),
            size: new Vector2(172f, 22f),
            fillColor: new Color(0.20f, 0.64f, 0.96f, 1f),
            out waterFill,
            out waterText);
        waterCardRoot.SetActive(false);

        BuildQuickActionsBar(canvasGO.transform);
        BuildControlsGuideModal(canvasGO.transform);
    }

    /// <summary>
    /// Crisp inset pixel-art status bar with RectMask2D so fill & label NEVER bleed outside the frame.
    /// </summary>
    private static void CreateStatusBar(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        Color fillColor,
        out Image fillImg,
        out TextMeshProUGUI labelTmp)
    {
        GameObject barGO = new GameObject(name, typeof(RectTransform));
        barGO.transform.SetParent(parent, false);
        RectTransform rt = barGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image rimImg = barGO.AddComponent<Image>();
        rimImg.color = new Color(0.08f, 0.05f, 0.04f, 0.96f);
        rimImg.raycastTarget = false;

        GameObject innerGO = new GameObject("Track", typeof(RectTransform));
        innerGO.transform.SetParent(barGO.transform, false);
        StretchFull(innerGO.GetComponent<RectTransform>(), 2f, 2f);
        Image trackImg = innerGO.AddComponent<Image>();
        trackImg.color = new Color(0.18f, 0.14f, 0.12f, 0.98f);
        trackImg.raycastTarget = false;
        innerGO.AddComponent<RectMask2D>();

        GameObject fillGO = new GameObject("Fill", typeof(RectTransform));
        fillGO.transform.SetParent(innerGO.transform, false);
        StretchFull(fillGO.GetComponent<RectTransform>(), 1f, 1f);
        fillImg = fillGO.AddComponent<Image>();
        Sprite fillSp = DungeonUIAssetHelper.FindSprite("Bar_Fill_Ghost");
        if (fillSp != null) fillImg.sprite = fillSp;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.color = fillColor;
        fillImg.raycastTarget = false;

        GameObject txtGO = new GameObject("Text", typeof(RectTransform));
        txtGO.transform.SetParent(innerGO.transform, false);
        StretchFull(txtGO.GetComponent<RectTransform>(), 6f, 0f);
        labelTmp = txtGO.AddComponent<TextMeshProUGUI>();
        labelTmp.fontSize = 12.5f;
        labelTmp.enableAutoSizing = true;
        labelTmp.fontSizeMin = 9.5f;
        labelTmp.fontSizeMax = 12.5f;
        labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
        labelTmp.overflowMode = TextOverflowModes.Ellipsis;
        labelTmp.fontStyle = FontStyles.Bold;
        labelTmp.color = Color.white;
        labelTmp.alignment = TextAlignmentOptions.Center;
        labelTmp.raycastTarget = false;
    }

    private static void StretchFull(RectTransform rt, float padX, float padY)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }

    private void BuildQuickActionsBar(Transform canvasRoot)
    {
        quickActionsBar = new GameObject("QuickActionsBar", typeof(RectTransform));
        quickActionsBar.transform.SetParent(canvasRoot, false);
        RectTransform rt = quickActionsBar.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-18f, -14f);
        rt.sizeDelta = new Vector2(336f, 40f);

        HorizontalLayoutGroup hlg = quickActionsBar.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6f;
        hlg.childAlignment = TextAnchor.MiddleRight;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        CreateHudActionButton("Btn_QuickHelp", quickActionsBar.transform, "? [H]", 58f, new Color(0.34f, 0.25f, 0.17f), ToggleControlsGuide);
        CreateHudActionButton("Btn_QuickCraft", quickActionsBar.transform, "Rèn [C]", 92f, new Color(0.50f, 0.31f, 0.14f), () =>
        {
            if (UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true)) return;
            CraftingUI.EnsureInstance()?.Open();
        });
        CreateHudActionButton("Btn_QuickInventory", quickActionsBar.transform, "Túi [I]", 86f, new Color(0.24f, 0.42f, 0.27f), () =>
        {
            InventoryController.Instance?.SwapInventoryPanel();
        });
        CreateHudActionButton("Btn_QuickMenu", quickActionsBar.transform, "Menu", 78f, new Color(0.30f, 0.22f, 0.22f), () =>
        {
            if (UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true)) return;
            MainMenuUI.EnsureInstance()?.Open();
        });
    }

    private void CreateHudActionButton(string name, Transform parent, string label, float width, Color bgColor, System.Action onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.preferredHeight = 40f;

        Image img = go.AddComponent<Image>();
        Button btn = go.AddComponent<Button>();
        Sprite btnSp = DungeonUIAssetHelper.FindSprite("Btn_Wood_Normal");
        if (btnSp != null)
        {
            img.sprite = btnSp;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.7f;
            img.color = Color.Lerp(Color.white, bgColor, 0.25f);
            btn.targetGraphic = img;
            UIButtonHoverGlow.Ensure(btn)?.SetOriginalColor(img.color);
        }
        else
        {
            DungeonUIAssetHelper.StyleButton(btn, img, bgColor);
        }
        btn.onClick.AddListener(() => onClick?.Invoke());

        GameObject txtGO = new GameObject("Label", typeof(RectTransform));
        txtGO.transform.SetParent(go.transform, false);
        StretchFull(txtGO.GetComponent<RectTransform>(), 12f, 3f);

        TextMeshProUGUI tmp = txtGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 13.5f;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 10f;
        tmp.fontSizeMax = 13.5f;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(1f, 0.95f, 0.84f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    private void BuildControlsGuideModal(Transform canvasRoot)
    {
        controlsGuideModal = new GameObject("ControlsGuideModal", typeof(RectTransform));
        controlsGuideModal.transform.SetParent(canvasRoot, false);
        StretchFull(controlsGuideModal.GetComponent<RectTransform>(), 0f, 0f);

        Image dim = controlsGuideModal.AddComponent<Image>();
        dim.color = new Color(0.04f, 0.03f, 0.02f, 0.75f);

        GameObject win = new GameObject("Window", typeof(RectTransform));
        win.transform.SetParent(controlsGuideModal.transform, false);
        RectTransform winRT = win.GetComponent<RectTransform>();
        winRT.anchorMin = new Vector2(0.5f, 0.5f);
        winRT.anchorMax = new Vector2(0.5f, 0.5f);
        winRT.sizeDelta = new Vector2(720f, 470f);

        Image winBg = win.AddComponent<Image>();
        if (!DungeonUIAssetHelper.ApplyCompSprite(winBg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white))
        {
            winBg.color = new Color(0.22f, 0.14f, 0.09f, 0.98f);
        }

        GameObject inner = new GameObject("Inner", typeof(RectTransform));
        inner.transform.SetParent(win.transform, false);
        StretchFull(inner.GetComponent<RectTransform>(), 18f, 18f);

        Image inBg = inner.AddComponent<Image>();
        if (!DungeonUIAssetHelper.ApplyCompSprite(inBg, "Panel_Parchment_9Slice", sliced: true, tint: Color.white))
        {
            inBg.color = new Color(0.93f, 0.87f, 0.74f, 1f);
        }

        GameObject headerGO = new GameObject("Header", typeof(RectTransform));
        headerGO.transform.SetParent(inner.transform, false);
        RectTransform hRT = headerGO.GetComponent<RectTransform>();
        hRT.anchorMin = new Vector2(0f, 1f);
        hRT.anchorMax = new Vector2(1f, 1f);
        hRT.pivot = new Vector2(0.5f, 1f);
        hRT.anchoredPosition = new Vector2(0f, -14f);
        hRT.sizeDelta = new Vector2(-32f, 46f);
        Image hBg = headerGO.AddComponent<Image>();
        DungeonUIAssetHelper.ApplyCompSprite(hBg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white);

        GameObject titleGO = new GameObject("Title", typeof(RectTransform));
        titleGO.transform.SetParent(headerGO.transform, false);
        StretchFull(titleGO.GetComponent<RectTransform>(), 20f, 4f);
        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text = "PHÍM TẮT ĐIỀU KHIỂN";
        titleTMP.fontSize = 19f;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.color = new Color(1f, 0.92f, 0.72f);
        titleTMP.alignment = TextAlignmentOptions.Center;

        GameObject bodyGO = new GameObject("Body", typeof(RectTransform));
        bodyGO.transform.SetParent(inner.transform, false);
        RectTransform bRT = bodyGO.GetComponent<RectTransform>();
        bRT.anchorMin = Vector2.zero;
        bRT.anchorMax = Vector2.one;
        bRT.offsetMin = new Vector2(28f, 70f);
        bRT.offsetMax = new Vector2(-28f, -72f);
        TextMeshProUGUI bodyTMP = bodyGO.AddComponent<TextMeshProUGUI>();
        bodyTMP.fontSize = 15f;
        bodyTMP.textWrappingMode = TextWrappingModes.Normal;
        bodyTMP.enableAutoSizing = true;
        bodyTMP.fontSizeMin = 12f;
        bodyTMP.fontSizeMax = 15f;
        bodyTMP.color = new Color(0.18f, 0.10f, 0.04f);
        bodyTMP.alignment = TextAlignmentOptions.TopLeft;
        bodyTMP.text =
            "<b>THÁM HIỂM & NÔNG TRẠI</b>\n" +
            "• <b>WASD</b>: Di chuyển   |   <b>Shift</b>: Chạy   |   <b>E</b>: Tương tác trạm gần nhất\n" +
            "• <b>1–9, 0, - / Cuộn chuột</b>: Chọn ô Hotbar\n" +
            "• <b>Chuột Trái</b>: Dùng công cụ / Gieo hạt / Đặt rương\n" +
            "• <b>Chuột Phải</b>: Mặc nhanh Trang bị / Ăn món hồi phục\n\n" +
            "<b>CỬA SỔ</b>\n" +
            "• <b>I</b>: Túi đồ & Trang bị   |   <b>C</b>: Chế tạo   |   <b>H</b>: Phím tắt   |   <b>ESC</b>: Đóng / Menu\n\n" +
            "<b>CHIẾN ĐẤU</b>\n" +
            "• <b>1</b>: Đánh   |   <b>2</b>: Thủ   |   <b>3</b>: Ăn   |   <b>Q / R</b>: Kỹ năng vũ khí\n" +
            "• <b>Space</b>: Xong lượt   |   <b>F</b>: Rút lui   |   <b>Tab / Click</b>: Đổi mục tiêu   |   <b>T</b>: Tốc độ";

        GameObject closeGO = new GameObject("CloseBtn", typeof(RectTransform));
        closeGO.transform.SetParent(inner.transform, false);
        RectTransform cRT = closeGO.GetComponent<RectTransform>();
        cRT.anchorMin = new Vector2(0.5f, 0f);
        cRT.anchorMax = new Vector2(0.5f, 0f);
        cRT.pivot = new Vector2(0.5f, 0f);
        cRT.anchoredPosition = new Vector2(0f, 16f);
        cRT.sizeDelta = new Vector2(200f, 42f);
        Image closeImg = closeGO.AddComponent<Image>();
        Button closeBtn = closeGO.AddComponent<Button>();
        Sprite woodSp = DungeonUIAssetHelper.FindSprite("Btn_Wood_Normal");
        if (woodSp != null)
        {
            closeImg.sprite = woodSp;
            closeImg.type = Image.Type.Sliced;
            closeImg.pixelsPerUnitMultiplier = 1.6f;
            closeImg.color = Color.Lerp(Color.white, new Color(0.55f, 0.22f, 0.18f), 0.3f);
            closeBtn.targetGraphic = closeImg;
        }
        else
        {
            DungeonUIAssetHelper.StyleButton(closeBtn, closeImg, new Color(0.55f, 0.22f, 0.18f));
        }
        closeBtn.onClick.AddListener(CloseControlsGuide);

        GameObject cTxtGO = new GameObject("Text", typeof(RectTransform));
        cTxtGO.transform.SetParent(closeGO.transform, false);
        StretchFull(cTxtGO.GetComponent<RectTransform>(), 16f, 3f);
        TextMeshProUGUI cTmp = cTxtGO.AddComponent<TextMeshProUGUI>();
        cTmp.text = "ĐÓNG [ESC]";
        cTmp.fontSize = 14.5f;
        cTmp.fontStyle = FontStyles.Bold;
        cTmp.color = Color.white;
        cTmp.alignment = TextAlignmentOptions.Center;

        controlsGuideModal.SetActive(false);
    }

    public void ToggleControlsGuide()
    {
        if (controlsGuideModal == null) return;
        if (controlsGuideModal.activeSelf) CloseControlsGuide();
        else OpenControlsGuide();
    }

    public void OpenControlsGuide()
    {
        if (controlsGuideModal == null) return;
        controlsGuideModal.SetActive(true);
        controlsGuideModal.transform.SetAsLastSibling();
        UIEscapeManager.NotifyModalOpened("ControlsGuide");
    }

    public void CloseControlsGuide()
    {
        if (controlsGuideModal == null || !controlsGuideModal.activeSelf) return;
        controlsGuideModal.SetActive(false);
        UIEscapeManager.NotifyModalClosed("ControlsGuide");
    }
}
