using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lightweight runtime HUD displaying Day, Real-Time Clock, Sleep-Deprived warning, and Stamina bar.
/// Automatically hides during Main Menu, Loading, Day Transition, and active Turn-based Combat.
/// </summary>
public class ExplorationStatusHUD : MonoBehaviour
{
    private static ExplorationStatusHUD _instance;
    private static bool isQuitting;

    private Canvas hudCanvas;
    private Canvas ambienceCanvas;
    private Image ambienceOverlay;
    private GameObject panelRoot;
    private TextMeshProUGUI dayTimeText;
    private TextMeshProUGUI sleepDeprivedBadge;
    private Image staminaFill;
    private TextMeshProUGUI staminaText;
    private TextMeshProUGUI waterText;

    private int lastDisplayedMinute = -1;
    private int lastDisplayedDay = -1;
    private bool lastDisplayedSleepDeprived;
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
        UpdateDayNightAmbience(shouldShow);
        if (!shouldShow) return;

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

        if (PlayerStats.Instance != null)
        {
            ItemData sel = InventoryButton.selectedItem;
            bool holdingWaterCan = sel != null && sel.itemType == ItemData.ItemType.Tool && sel.toolType == ItemData.ToolType.WateringCan;
            int curW = PlayerStats.Instance.currentWater;
            int maxW = PlayerStats.Instance.maxWater;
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
        if (CombatManager.Instance != null && CombatManager.Instance.isCombatActive) return false;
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

    private void HandleStaminaChanged(int current, int max)
    {
        RefreshStamina(current, max);
    }

    private void HandleSleepDeprivedChanged(bool _)
    {
        RefreshClock();
    }

    public void RefreshAll()
    {
        RefreshClock();
        if (PlayerStats.Instance != null)
        {
            RefreshStamina(PlayerStats.Instance.currentStamina, PlayerStats.Instance.maxStamina);
        }
    }

    private void RefreshClock()
    {
        if (DayManager.Instance == null || dayTimeText == null) return;
        lastDisplayedDay = DayManager.Instance.GetCurrentDay();
        lastDisplayedMinute = DayManager.Instance.GetMinute();
        lastDisplayedSleepDeprived = DayManager.Instance.IsSleepDeprived();

        string phaseLabel = DayManager.Instance.GetCurrentPhase() switch
        {
            DayManager.TimeOfDayPhase.Morning => "Sáng",
            DayManager.TimeOfDayPhase.Afternoon => "Chiều",
            DayManager.TimeOfDayPhase.Evening => "Tối",
            DayManager.TimeOfDayPhase.Night => "Đêm",
            _ => ""
        };

        dayTimeText.text = $"Ngày {lastDisplayedDay}  •  {DayManager.Instance.GetFormattedTime()} ({phaseLabel})";
        if (sleepDeprivedBadge != null)
        {
            sleepDeprivedBadge.gameObject.SetActive(lastDisplayedSleepDeprived);
        }
    }

    private void RefreshStamina(int current, int max)
    {
        if (staminaFill == null || staminaText == null) return;
        float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        staminaFill.fillAmount = ratio;
        staminaFill.color = ratio > 0.35f ? new Color(0.24f, 0.78f, 0.92f, 1f) : new Color(0.95f, 0.5f, 0.2f, 1f);
        staminaText.text = $"Thể lực: {current}/{max}";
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

        if (mins >= 990f && mins < 1140f) // 16:30 -> 19:00 sunset ramp
        {
            float t = Mathf.InverseLerp(990f, 1140f, mins);
            target = Color.Lerp(Color.clear, sunset, t);
        }
        else if (mins >= 1140f && mins < 1260f) // 19:00 -> 21:00 dusk to night
        {
            float t = Mathf.InverseLerp(1140f, 1260f, mins);
            target = Color.Lerp(sunset, night, t);
        }
        else if (mins >= 1260f || mins < 300f) // 21:00 -> 05:00 deep night
        {
            target = night;
        }
        else if (mins >= 300f && mins < 360f) // 05:00 -> 06:00 dawn clear
        {
            float t = Mathf.InverseLerp(300f, 360f, mins);
            target = Color.Lerp(night, Color.clear, t);
        }

        ambienceOverlay.color = Color.Lerp(ambienceOverlay.color, target, Time.unscaledDeltaTime * 3f);
    }

    private void BuildUI()
    {
        // Fullscreen Day/Night ambience tint (below HUD & modals, non-raycast)
        GameObject ambGO = new GameObject("DayNightAmbienceCanvas");
        ambGO.transform.SetParent(transform, false);
        ambienceCanvas = ambGO.AddComponent<Canvas>();
        ambienceCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        ambienceCanvas.sortingOrder = 1;

        GameObject overlayGO = new GameObject("AmbienceOverlay");
        overlayGO.transform.SetParent(ambGO.transform, false);
        RectTransform overlayRect = overlayGO.AddComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        ambienceOverlay = overlayGO.AddComponent<Image>();
        ambienceOverlay.color = Color.clear;
        ambienceOverlay.raycastTarget = false;
        GameObject canvasGO = new GameObject("ExplorationStatusCanvas");
        canvasGO.transform.SetParent(transform, false);
        hudCanvas = canvasGO.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 15;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        panelRoot = new GameObject("StatusPanel");
        panelRoot.transform.SetParent(canvasGO.transform, false);
        RectTransform panelRect = panelRoot.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(24f, -20f);
        panelRect.sizeDelta = new Vector2(330f, 88f);

        Image bg = panelRoot.AddComponent<Image>();
        bg.color = new Color(0.09f, 0.08f, 0.11f, 0.82f);

        // Day & Time row
        GameObject timeGO = new GameObject("DayTimeText");
        timeGO.transform.SetParent(panelRoot.transform, false);
        RectTransform timeRect = timeGO.AddComponent<RectTransform>();
        timeRect.anchorMin = new Vector2(0f, 1f);
        timeRect.anchorMax = new Vector2(1f, 1f);
        timeRect.pivot = new Vector2(0f, 1f);
        timeRect.anchoredPosition = new Vector2(14f, -10f);
        timeRect.sizeDelta = new Vector2(-28f, 28f);

        dayTimeText = timeGO.AddComponent<TextMeshProUGUI>();
        dayTimeText.fontSize = 20f;
        dayTimeText.fontStyle = FontStyles.Bold;
        dayTimeText.color = Color.white;
        dayTimeText.alignment = TextAlignmentOptions.Left;

        // Sleep deprived warning badge
        GameObject badgeGO = new GameObject("SleepDeprivedBadge");
        badgeGO.transform.SetParent(panelRoot.transform, false);
        RectTransform badgeRect = badgeGO.AddComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.anchoredPosition = new Vector2(-10f, -10f);
        badgeRect.sizeDelta = new Vector2(96f, 24f);

        sleepDeprivedBadge = badgeGO.AddComponent<TextMeshProUGUI>();
        sleepDeprivedBadge.fontSize = 15f;
        sleepDeprivedBadge.fontStyle = FontStyles.Bold;
        sleepDeprivedBadge.color = new Color(1f, 0.42f, 0.35f, 1f);
        sleepDeprivedBadge.alignment = TextAlignmentOptions.Right;
        sleepDeprivedBadge.text = "Thiếu ngủ";
        badgeGO.SetActive(false);

        // Stamina bar background
        GameObject barBgGO = new GameObject("StaminaBarBg");
        barBgGO.transform.SetParent(panelRoot.transform, false);
        RectTransform barBgRect = barBgGO.AddComponent<RectTransform>();
        barBgRect.anchorMin = new Vector2(0f, 0f);
        barBgRect.anchorMax = new Vector2(1f, 0f);
        barBgRect.pivot = new Vector2(0.5f, 0f);
        barBgRect.anchoredPosition = new Vector2(0f, 12f);
        barBgRect.sizeDelta = new Vector2(-28f, 24f);

        Image barBgImg = barBgGO.AddComponent<Image>();
        barBgImg.color = new Color(0.2f, 0.2f, 0.25f, 0.95f);

        // Stamina fill
        GameObject fillGO = new GameObject("StaminaFill");
        fillGO.transform.SetParent(barBgGO.transform, false);
        RectTransform fillRect = fillGO.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);

        staminaFill = fillGO.AddComponent<Image>();
        staminaFill.type = Image.Type.Filled;
        staminaFill.fillMethod = Image.FillMethod.Horizontal;
        staminaFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        staminaFill.color = new Color(0.24f, 0.78f, 0.92f, 1f);

        // Stamina text
        GameObject stamTextGO = new GameObject("StaminaText");
        stamTextGO.transform.SetParent(barBgGO.transform, false);
        RectTransform stamTextRect = stamTextGO.AddComponent<RectTransform>();
        stamTextRect.anchorMin = Vector2.zero;
        stamTextRect.anchorMax = Vector2.one;
        stamTextRect.offsetMin = Vector2.zero;
        stamTextRect.offsetMax = Vector2.zero;

        staminaText = stamTextGO.AddComponent<TextMeshProUGUI>();
        staminaText.fontSize = 15f;
        staminaText.fontStyle = FontStyles.Bold;
        staminaText.color = Color.white;
        staminaText.alignment = TextAlignmentOptions.Center;

        // Watering can indicator (shown when WateringCan is selected)
        GameObject waterGO = new GameObject("WaterText");
        waterGO.transform.SetParent(panelRoot.transform, false);
        RectTransform waterRect = waterGO.AddComponent<RectTransform>();
        waterRect.anchorMin = new Vector2(0f, 0f);
        waterRect.anchorMax = new Vector2(1f, 0f);
        waterRect.pivot = new Vector2(0.5f, 0f);
        waterRect.anchoredPosition = new Vector2(0f, -24f);
        waterRect.sizeDelta = new Vector2(-28f, 22f);

        waterText = waterGO.AddComponent<TextMeshProUGUI>();
        waterText.fontSize = 15f;
        waterText.fontStyle = FontStyles.Bold;
        waterText.color = new Color(0.45f, 0.88f, 1f, 1f);
        waterText.alignment = TextAlignmentOptions.Left;
        waterGO.SetActive(false);
    }

    private void RefreshWater(bool holdingWaterCan, int curW, int maxW)
    {
        lastHoldingWaterCan = holdingWaterCan;
        lastDisplayedWater = curW;
        lastDisplayedMaxWater = maxW;
        if (waterText == null) return;
        waterText.gameObject.SetActive(holdingWaterCan);
        if (holdingWaterCan)
        {
            waterText.text = $"Bình tưới: {curW}/{maxW} nước";
        }
    }
}
