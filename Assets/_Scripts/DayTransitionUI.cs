using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the Day Transition & Morning Report UI at Base.
/// Displays a smooth fade-to-black sequence, advances the farm day,
/// and presents a stylish morning report modal summarizing farm readiness and dungeon/merchant news.
/// </summary>
public class DayTransitionUI : MonoBehaviour
{
    public static DayTransitionUI EnsureInstance()
    {
        if (Instance != null) return Instance;

        DayTransitionUI found = FindFirstObjectByType<DayTransitionUI>(FindObjectsInactive.Include);
        if (found != null)
        {
            Instance = found;
            Instance.EnsureUIConstructed();
            return Instance;
        }

        if (Application.isPlaying)
        {
            GameObject canvasGO = new GameObject("DayTransitionCanvas");
            Canvas c = canvasGO.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 9000;
            CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            Instance = canvasGO.AddComponent<DayTransitionUI>();
            Instance.targetCanvas = c;
            Instance.EnsureUIConstructed();
            Instance.ResetToHiddenState();
        }

        return Instance;
    }
    public static DayTransitionUI Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [Header("UI References (Optional - Auto constructed if null)")]
    public Canvas targetCanvas;
    public CanvasGroup fadeCanvasGroup;
    public Image fadeOverlayImage;
    public GameObject morningReportModal;
    public CanvasGroup modalCanvasGroup;

    [Header("Report Text Elements")]
    public TextMeshProUGUI headerTitleText;
    public TextMeshProUGUI headerSubtitleText;
    public TextMeshProUGUI farmSectionTitleText;
    public TextMeshProUGUI farmContentText;
    public TextMeshProUGUI worldSectionTitleText;
    public TextMeshProUGUI worldContentText;
    public Button startNewDayButton;
    public TextMeshProUGUI startNewDayButtonText;
    private RectTransform _cachedStartNewDayBtnRT;

    [Header("Transition Settings")]
    public float fadeOutDuration = 0.45f;
    public float fadeInDuration = 0.5f;

    private bool isTransitionActive = false;
    private bool isWaitingForPlayerConfirm = false;
    private Coroutine activeTransitionRoutine;

    public bool IsOpen => isTransitionActive;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        EnsureUIConstructed();
        ResetToHiddenState();
    }

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
        if (!isTransitionActive)
        {
            ResetToHiddenState();
        }
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        ResetToHiddenState();
    }

    private void OnDestroy()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (isTransitionActive)
        {
            isTransitionActive = false;
            isWaitingForPlayerConfirm = false;
            UIEscapeManager.NotifyModalClosed("DayTransition");
        }
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        EnsureUIConstructed();
        if (!isTransitionActive)
        {
            ResetToHiddenState();
        }
    }

    private void Update()
    {
        // Support pressing Space, Enter, E, ESC, or clicking the button to confirm morning report and start day
        if (isWaitingForPlayerConfirm)
        {
            if (Input.GetKeyDown(KeyCode.Space) ||

                Input.GetKeyDown(KeyCode.Return) ||

                Input.GetKeyDown(KeyCode.KeypadEnter) ||

                Input.GetKeyDown(KeyCode.E) ||

                Input.GetKeyDown(KeyCode.Escape))
            {
                UIEscapeManager.ConsumeEscape();
                OnStartNewDayClicked();
                return;
            }

            // Fallback direct mouse click detection on the Start New Day Button
            if (Input.GetMouseButtonDown(0))
            {
                if (startNewDayButton != null)
                {
                    if (_cachedStartNewDayBtnRT == null) _cachedStartNewDayBtnRT = startNewDayButton.GetComponent<RectTransform>();
                    Camera uiCam = (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? targetCanvas.worldCamera : null;
                    if (_cachedStartNewDayBtnRT != null && RectTransformUtility.RectangleContainsScreenPoint(_cachedStartNewDayBtnRT, Input.mousePosition, uiCam))
                    {
                        OnStartNewDayClicked();
                        return;
                    }
                }
            }
        }
    }

    public void ResetToHiddenState()
    {
        if (activeTransitionRoutine != null)
        {
            StopCoroutine(activeTransitionRoutine);
            activeTransitionRoutine = null;
        }

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
        }
        if (morningReportModal != null)
        {
            morningReportModal.SetActive(false);
        }
        if (modalCanvasGroup != null)
        {
            modalCanvasGroup.alpha = 0f;
            modalCanvasGroup.blocksRaycasts = false;
        }
        bool wasActive = isTransitionActive;
        isTransitionActive = false;
        isWaitingForPlayerConfirm = false;
        if (wasActive)
        {
            UIEscapeManager.NotifyModalClosed("DayTransition");
        }
    }

    /// <summary>
    /// Initiates the Day Transition sequence.
    /// Fades out the screen, executes the day advance callback, gathers farm & world reports,
    /// and displays the Morning Report modal for player confirmation.
    /// </summary>
    public void PlayTransition(int oldDay, System.Action onDayAdvancedCallback = null)
    {
        if (isTransitionActive) return;

        isTransitionActive = true;
        isWaitingForPlayerConfirm = false;
        UIEscapeManager.CloseAllModals(includeInventory: true);
        UIEscapeManager.NotifyModalOpened("DayTransition");

        EnsureUIConstructed();

        if (!isActiveAndEnabled)
        {
            isTransitionActive = false;
            onDayAdvancedCallback?.Invoke();
            UIEscapeManager.NotifyModalClosed("DayTransition");
            return;
        }

        if (activeTransitionRoutine != null)
        {
            StopCoroutine(activeTransitionRoutine);
        }

        activeTransitionRoutine = StartCoroutine(TransitionSequenceRoutine(oldDay, onDayAdvancedCallback));
    }

    private IEnumerator TransitionSequenceRoutine(int oldDay, System.Action onDayAdvancedCallback)
    {
        isTransitionActive = true;
        isWaitingForPlayerConfirm = false;

        if (morningReportModal != null) morningReportModal.SetActive(false);
        if (fadeCanvasGroup != null) fadeCanvasGroup.blocksRaycasts = true;

        // 1. Fade to Black (screen gradually darkens)
        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeOutDuration);
            }
            yield return null;
        }
        if (fadeCanvasGroup != null) fadeCanvasGroup.alpha = 1f;

        // 2. Advance the Day & Update All Systems (FarmPlots, Merchant, DayManager)
        yield return new WaitForSecondsRealtime(0.15f);
        onDayAdvancedCallback?.Invoke();
        yield return new WaitForSecondsRealtime(0.1f);

        // 3. Compile Morning Briefing Data
        int currentDay = DayManager.Instance != null ? DayManager.Instance.currentDay : (oldDay + 1);
        PopulateReportData(currentDay);

        // 4. Open Morning Report Modal with smooth fade in
        if (morningReportModal != null)
        {
            morningReportModal.SetActive(true);
            morningReportModal.transform.localScale = Vector3.one * 0.95f;
            morningReportModal.transform.SetAsLastSibling();
        }

        elapsed = 0f;
        float modalFadeDuration = 0.3f;
        while (elapsed < modalFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / modalFadeDuration);
            if (modalCanvasGroup != null)
            {
                modalCanvasGroup.alpha = t;
            }
            if (morningReportModal != null)
            {
                morningReportModal.transform.localScale = Vector3.Lerp(Vector3.one * 0.95f, Vector3.one, Mathf.SmoothStep(0f, 1f, t));
            }
            yield return null;
        }

        if (modalCanvasGroup != null)
        {
            modalCanvasGroup.alpha = 1f;
            modalCanvasGroup.interactable = true;
            modalCanvasGroup.blocksRaycasts = true;
        }
        if (morningReportModal != null)
        {
            morningReportModal.transform.localScale = Vector3.one;
            morningReportModal.transform.SetAsLastSibling();
        }
        if (startNewDayButton != null)
        {
            startNewDayButton.interactable = true;
            startNewDayButton.transform.SetAsLastSibling();
        }

        isWaitingForPlayerConfirm = true;
        activeTransitionRoutine = null;
    }

    private void PopulateReportData(int newDay)
    {
        // Title
        if (headerTitleText != null)
        {
            headerTitleText.text = $"[ BÌNH MINH - NGÀY {newDay:D2} ]";
        }
        if (headerSubtitleText != null)
        {
            headerSubtitleText.text = "Một đêm yên bình đã trôi qua. Những điều mới mẻ đang chờ đón trên nông trại và hầm ngục.";
        }

        // 1. Farm
        if (farmSectionTitleText != null)
        {
            farmSectionTitleText.text = "[ BÁO CÁO NÔNG TRẠI HÔM NAY ]";
        }

        FarmPlot[] plots = FindObjectsByType<FarmPlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int readyCount = 0;
        int plantedCount = 0;
        int emptyCount = 0;
        Dictionary<string, int> readyCropsSummary = new Dictionary<string, int>();
        List<string> plantedDetails = new List<string>();

        for (int i = 0; i < plots.Length; i++)
        {
            if (plots[i] == null) continue;

            if (plots[i].currentState == FarmPlot.State.Ready)
            {
                readyCount++;
                string cropName = (plots[i].currentCrop != null && !string.IsNullOrEmpty(plots[i].currentCrop.cropName))
                    ? plots[i].currentCrop.cropName
                    : "Nông sản";

                if (readyCropsSummary.ContainsKey(cropName))
                    readyCropsSummary[cropName]++;
                else
                    readyCropsSummary[cropName] = 1;
            }
            else if (plots[i].currentState == FarmPlot.State.Planted && plots[i].currentCrop != null)
            {
                plantedCount++;
                string cName = !string.IsNullOrEmpty(plots[i].currentCrop.cropName) ? plots[i].currentCrop.cropName : "Cây trồng";
                int totalStages = (plots[i].currentCrop.growthStages != null && plots[i].currentCrop.growthStages.Length > 0)
                    ? plots[i].currentCrop.growthStages.Length
                    : 1;
                int stageNum = plots[i].currentStage + 1;
                int daysLeftInStage = Mathf.Max(1, plots[i].currentCrop.growthTime) - plots[i].daysInCurrentStage;
                plantedDetails.Add($"{cName} (Giai đoạn {stageNum}/{totalStages}, còn ~{daysLeftInStage} ngày)");
            }
            else if (plots[i].currentState == FarmPlot.State.Planted)
            {
                plantedCount++;
            }
            else
            {
                emptyCount++;
            }
        }

        System.Text.StringBuilder farmSb = new System.Text.StringBuilder();
        if (readyCount > 0)
        {
            List<string> cropDetails = new List<string>();
            foreach (var kvp in readyCropsSummary)
            {
                cropDetails.Add($"{kvp.Key} x{kvp.Value}");
            }
            string detailStr = string.Join(", ", cropDetails);
            farmSb.AppendLine($"* <color=#86EFAC><b>{readyCount} ô nông sản</b> đã chín rộ và sẵn sàng thu hoạch!</color> ({detailStr})");
        }
        else
        {
            farmSb.AppendLine("* <color=#D6CFC4>Chưa có nông sản nào chín sáng nay.</color>");
        }

        if (plantedCount > 0)
        {
            if (plantedDetails.Count > 0 && plantedDetails.Count <= 3)
            {
                farmSb.AppendLine($"* <color=#FCD34D><b>{plantedCount} ô đang trồng</b></color>: {string.Join(", ", plantedDetails)}.");
            }
            else
            {
                farmSb.AppendLine($"* <color=#FCD34D><b>{plantedCount} ô đang trồng</b></color> cần tưới nước mỗi ngày để tiếp tục lớn.");
            }
            farmSb.AppendLine("* <color=#7DD3FC>Lưu ý: Hãy tưới nước đều mỗi ngày để cây tiếp tục phát triển.</color>");
        }

        if (emptyCount > 0)
        {
            farmSb.AppendLine($"* <color=#FDE68A><b>{emptyCount} ô đất trống</b></color> có thể xới đất và gieo thêm hạt giống mới.");
        }

        if (plots.Length == 0)
        {
            farmSb.AppendLine("* <color=#D6CFC4>Không có mảnh đất canh tác nào trong khu vực này.</color>");
        }

        if (farmContentText != null)
        {
            farmContentText.text = farmSb.ToString().TrimEnd();
        }

        // 2. World & Dungeon News
        if (worldSectionTitleText != null)
        {
            worldSectionTitleText.text = "[ TIN TỨC HẦM NGỤC & THẾ GIỚI ]";
        }

        System.Text.StringBuilder worldSb = new System.Text.StringBuilder();

        // Check Bosses on each floor
        if (ProgressionManager.Instance != null)
        {
            int highestUnlocked = Mathf.Max(1, ProgressionManager.Instance.highestUnlockedFloor);
            bool foundBossNews = false;

            for (int f = 1; f <= highestUnlocked; f++)
            {
                if (ProgressionManager.Instance.IsBossDefeated(f))
                {
                    if (ProgressionManager.Instance.IsBossAvailable(f))
                    {
                        worldSb.AppendLine($"* <color=#FCA5A5><b>[BOSS TẦNG {f}]</b> đã hồi sinh! Cổng khiêu chiến đã mở lại.</color>");
                        foundBossNews = true;
                    }
                    else
                    {
                        int daysLeft = ProgressionManager.Instance.GetDaysUntilBossReset(f);
                        worldSb.AppendLine($"* <color=#CBD5E1><b>[BOSS TẦNG {f}]</b> đang hồi sinh (còn <b>{daysLeft} ngày</b>).</color>");
                        foundBossNews = true;
                    }
                }
            }

            if (!foundBossNews)
            {
                worldSb.AppendLine("* <color=#6EE7B7>Tầng 1 Hầm ngục đã mở cửa, sẵn sàng đón các nhà thám hiểm dũng cảm.</color>");
            }
        }
        else
        {
            worldSb.AppendLine("* <color=#6EE7B7>Hầm ngục đã sẵn sàng cho chuyến thám hiểm tiếp theo của bạn.</color>");
        }

        // Check Merchant on each floor (Only notify if merchant was previously encountered on that floor)
        MerchantEvent.AdvanceCalendarStatus(newDay);
        List<MerchantEvent.FloorMerchantStatus> discoveredMerchants = MerchantEvent.GetAllDiscoveredMerchants();

        if (discoveredMerchants != null && discoveredMerchants.Count > 0)
        {
            discoveredMerchants.Sort((a, b) => a.floorNumber.CompareTo(b.floorNumber));
            for (int i = 0; i < discoveredMerchants.Count; i++)
            {
                var m = discoveredMerchants[i];
                if (m.remainingDays > 0)
                {
                    worldSb.AppendLine($"* <color=#7DD3FC><b>[THƯƠNG NHÂN DU MỤC]</b> đang ở <b>Tầng {m.floorNumber}</b> (còn <b>{m.remainingDays} ngày</b> ghé thăm).</color>");
                }
                else if (m.cooldownDays > 0)
                {
                    worldSb.AppendLine($"* <color=#D6CFC4><b>[THƯƠNG NHÂN DU MỤC]</b> ở <b>Tầng {m.floorNumber}</b> đang nhập hàng (Quay lại sau <b>{m.cooldownDays} ngày</b>).</color>");
                }
            }
        }
        // If merchant has never been discovered on any floor: DO NOT show merchant notification!

        if (worldContentText != null)
        {
            worldContentText.text = worldSb.ToString().TrimEnd();
        }
    }

    public void OnStartNewDayClicked()
    {
        if (!isWaitingForPlayerConfirm) return;
        activeTransitionRoutine = StartCoroutine(DismissReportAndFadeInRoutine());
    }

    private IEnumerator DismissReportAndFadeInRoutine()
    {
        isWaitingForPlayerConfirm = false;

        // 1. Hide Report Modal with quick fade
        float elapsed = 0f;
        float modalFadeDuration = 0.2f;
        while (elapsed < modalFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / modalFadeDuration);
            if (modalCanvasGroup != null)
            {
                modalCanvasGroup.alpha = 1f - t;
            }
            yield return null;
        }

        if (morningReportModal != null) morningReportModal.SetActive(false);
        if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;

        // 2. Fade in screen (screen gradually brightens)
        elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeInDuration);
            }
            yield return null;
        }

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
        }

        isTransitionActive = false;
        activeTransitionRoutine = null;
        UIEscapeManager.NotifyModalClosed("DayTransition");
        Debug.Log("[DayTransitionUI] New day started successfully!");
    }

    #region Scene UI Binding
    public void EnsureUIConstructed()
    {
        AutoBindSceneReferences();
        if (targetCanvas != null && (fadeCanvasGroup == null || morningReportModal == null))
        {
            BuildRuntimeFallbackUI();
        }
    }

    private void BuildRuntimeFallbackUI()
    {
        if (fadeCanvasGroup == null)
        {
            GameObject fadeGO = new GameObject("DayTransition_FadeOverlay");
            fadeGO.transform.SetParent(targetCanvas.transform, false);
            RectTransform fRT = fadeGO.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero;
            fRT.anchorMax = Vector2.one;
            fRT.offsetMin = Vector2.zero;
            fRT.offsetMax = Vector2.zero;
            fadeOverlayImage = fadeGO.AddComponent<Image>();
            fadeOverlayImage.color = new Color(0.03f, 0.04f, 0.06f, 1f);
            fadeCanvasGroup = fadeGO.AddComponent<CanvasGroup>();
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
        }

        if (morningReportModal == null)
        {
            morningReportModal = new GameObject("MorningReportModal");
            morningReportModal.transform.SetParent(targetCanvas.transform, false);
            RectTransform mRT = morningReportModal.AddComponent<RectTransform>();
            mRT.anchorMin = new Vector2(0.5f, 0.5f);
            mRT.anchorMax = new Vector2(0.5f, 0.5f);
            mRT.pivot = new Vector2(0.5f, 0.5f);
            mRT.sizeDelta = new Vector2(680f, 440f);
            Image bg = morningReportModal.AddComponent<Image>();
            if (!DungeonUIAssetHelper.ApplyCompSprite(bg, "Panel_WoodDark_9Slice", sliced: true, tint: new Color(0.95f, 0.95f, 0.95f, 0.98f)))
            {
                bg.color = new Color(0.14f, 0.10f, 0.08f, 0.96f);
            }
            modalCanvasGroup = morningReportModal.AddComponent<CanvasGroup>();

            headerTitleText = CreateFallbackTMP(morningReportModal.transform, "TitleText", new Vector2(0f, 165f), new Vector2(620f, 42f), 26f, FontStyles.Bold, new Color(1f, 0.88f, 0.45f));
            headerSubtitleText = CreateFallbackTMP(morningReportModal.transform, "SubtitleText", new Vector2(0f, 125f), new Vector2(620f, 28f), 15f, FontStyles.Normal, new Color(0.84f, 0.90f, 0.95f));
            farmSectionTitleText = CreateFallbackTMP(morningReportModal.transform, "FarmTitle", new Vector2(0f, 75f), new Vector2(600f, 26f), 17f, FontStyles.Bold, new Color(0.55f, 0.95f, 0.65f));
            farmContentText = CreateFallbackTMP(morningReportModal.transform, "FarmBody", new Vector2(0f, 25f), new Vector2(600f, 70f), 14f, FontStyles.Normal, Color.white);
            worldSectionTitleText = CreateFallbackTMP(morningReportModal.transform, "WorldTitle", new Vector2(0f, -38f), new Vector2(600f, 26f), 17f, FontStyles.Bold, new Color(0.60f, 0.85f, 1f));
            worldContentText = CreateFallbackTMP(morningReportModal.transform, "WorldBody", new Vector2(0f, -88f), new Vector2(600f, 70f), 14f, FontStyles.Normal, Color.white);

            GameObject btnGO = new GameObject("StartNewDayButton");
            btnGO.transform.SetParent(morningReportModal.transform, false);
            RectTransform bRT = btnGO.AddComponent<RectTransform>();
            bRT.anchoredPosition = new Vector2(0f, -162f);
            bRT.sizeDelta = new Vector2(260f, 48f);
            Image btnImg = btnGO.AddComponent<Image>();
            startNewDayButton = btnGO.AddComponent<Button>();
            DungeonUIAssetHelper.StyleButton(startNewDayButton, btnImg, new Color(0.24f, 0.48f, 0.25f, 1f));
            startNewDayButtonText = CreateFallbackTMP(btnGO.transform, "BtnText", Vector2.zero, new Vector2(240f, 40f), 18f, FontStyles.Bold, Color.white);
            startNewDayButtonText.text = "BẮT ĐẦU NGÀY MỚI";
            _cachedStartNewDayBtnRT = bRT;
            startNewDayButton.onClick.RemoveListener(OnStartNewDayClicked);
            startNewDayButton.onClick.AddListener(OnStartNewDayClicked);

            morningReportModal.SetActive(false);
        }
    }

    private static TextMeshProUGUI CreateFallbackTMP(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, FontStyles style, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private void AutoBindSceneReferences()
    {
        if (targetCanvas == null)
        {
            targetCanvas = GetComponentInParent<Canvas>();
            if (targetCanvas == null)
            {
                Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < canvases.Length; i++)
                {
                    if (canvases[i] != null && canvases[i].name == "DayTransitionCanvas")
                    {
                        targetCanvas = canvases[i];
                        break;
                    }
                }
            }
        }

        if (targetCanvas != null)
        {
            targetCanvas.sortingOrder = 9000;
            if (fadeCanvasGroup == null || fadeOverlayImage == null)
            {
                Transform fadeT = targetCanvas.transform.Find("DayTransition_FadeOverlay");
                if (fadeT != null)
                {
                    fadeCanvasGroup = fadeT.GetComponent<CanvasGroup>();
                    fadeOverlayImage = fadeT.GetComponent<Image>();
                }
            }

            if (morningReportModal == null)
            {
                Transform modalT = targetCanvas.transform.Find("MorningReportModal");
                if (modalT != null)
                {
                    morningReportModal = modalT.gameObject;
                }
            }
        }

        if (morningReportModal != null)
        {
            Transform modalT = morningReportModal.transform;
            if (modalCanvasGroup == null) modalCanvasGroup = morningReportModal.GetComponent<CanvasGroup>();
            if (headerTitleText == null) headerTitleText = modalT.Find("HeaderPanel/TitleText")?.GetComponent<TextMeshProUGUI>();
            if (headerSubtitleText == null) headerSubtitleText = modalT.Find("HeaderPanel/SubtitleText")?.GetComponent<TextMeshProUGUI>();
            if (farmSectionTitleText == null) farmSectionTitleText = modalT.Find("ContentContainer/FarmSectionBox/SectionTitle")?.GetComponent<TextMeshProUGUI>();
            if (farmContentText == null) farmContentText = modalT.Find("ContentContainer/FarmSectionBox/SectionBody")?.GetComponent<TextMeshProUGUI>();
            if (worldSectionTitleText == null) worldSectionTitleText = modalT.Find("ContentContainer/WorldSectionBox/SectionTitle")?.GetComponent<TextMeshProUGUI>();
            if (worldContentText == null) worldContentText = modalT.Find("ContentContainer/WorldSectionBox/SectionBody")?.GetComponent<TextMeshProUGUI>();

            if (startNewDayButton == null)
            {
                Transform btnT = modalT.Find("StartNewDayButton");
                if (btnT != null)
                {
                    startNewDayButton = btnT.GetComponent<Button>();
                    startNewDayButtonText = btnT.Find("BtnText")?.GetComponent<TextMeshProUGUI>();
                }
            }
        }

        if (startNewDayButton != null)
        {
            startNewDayButton.onClick.RemoveListener(OnStartNewDayClicked);
            startNewDayButton.onClick.AddListener(OnStartNewDayClicked);
        }
    }
    #endregion
}
