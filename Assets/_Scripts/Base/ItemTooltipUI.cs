using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Professional rectangular Item Hover Tooltip styled with original pixel-art Figma GOTY assets.
/// Automatically changes frame style, border colors, badges and corner accents based on Item Rarity:
/// - Bình thường (Common)
/// - Hiếm (Rare)
/// - Cực hiếm / Bảo vật (Epic / Boss)
/// </summary>
public class ItemTooltipUI : MonoBehaviour
{
    public static ItemTooltipUI Instance { get; private set; }

    private static List<CropData> _cachedAllCrops;

    private static CropData FindCropForSeed(ItemData seed)
    {
        if (seed == null) return null;
        if (_cachedAllCrops == null || _cachedAllCrops.Count == 0)
        {
            _cachedAllCrops = new List<CropData>();
            CropData[] found = GameAssetHelper.LoadAll<CropData>();
            if (found != null)
            {
                for (int i = 0; i < found.Length; i++)
                {
                    if (found[i] != null && !_cachedAllCrops.Contains(found[i]))
                        _cachedAllCrops.Add(found[i]);
                }
            }
        }

        for (int i = 0; i < _cachedAllCrops.Count; i++)
        {
            if (_cachedAllCrops[i] != null && ItemContainer.IsItemMatch(_cachedAllCrops[i].seedItem, seed))
            {
                return _cachedAllCrops[i];
            }
        }
        return null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        _cachedAllCrops = null;
    }

    [Header("UI Hierarchy")]
    [SerializeField] private GameObject tooltipRoot;
    [SerializeField] private RectTransform tooltipRT;
    [SerializeField] private CanvasGroup tooltipCG;
    [SerializeField] private Image outerFrameImg;
    [SerializeField] private Image innerBgImg;

    [Header("Header Elements")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private Image itemIconBox;
    [SerializeField] private TextMeshProUGUI itemNameText;
    [SerializeField] private TextMeshProUGUI itemRarityBadge;
    [SerializeField] private TextMeshProUGUI itemTypeBadge;

    [Header("Content Elements")]
    [SerializeField] private Image divider1;
    [SerializeField] private TextMeshProUGUI statsText;
    [SerializeField] private Image divider2;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("Corner Accents")]
    [SerializeField] private Image[] cornerAccents;

    [SerializeField] public Canvas parentCanvas;
    [SerializeField] public RectTransform canvasRT;
    private ItemData currentItem;
    private FarmPlot currentPlot;
    private int currentPlotStage = -1;
    private FarmPlot.State currentPlotState;
    private int currentPlotDaysInStage = -1;
    private bool currentPlotIsWatered = false;
    private string currentBuffTitle;
    private string currentBuffDesc;
    private string currentBuffDuration;
    private bool isVisible = false;

    // Smooth animation & gliding state
    private float currentAlpha = 0f;
    private float currentScale = 0.94f;
    private Vector2 currentPos;
    private bool isFirstFrame = true;

    private static readonly Color CommonBorder = new Color(0.47f, 0.44f, 0.42f, 1f);     // #78716C
    private static readonly Color CommonBg = new Color(0.09f, 0.08f, 0.07f, 0.98f);       // #171412
    private static readonly Color CommonText = new Color(0.96f, 0.96f, 0.95f, 1f);       // #F5F5F4
    private static readonly Color CommonBadge = new Color(0.66f, 0.63f, 0.62f, 1f);      // #A8A29E

    private static readonly Color RareBorder = new Color(0.23f, 0.51f, 0.96f, 1f);       // #3B82F6
    private static readonly Color RareBg = new Color(0.05f, 0.08f, 0.16f, 0.98f);        // #0D1429
    private static readonly Color RareText = new Color(0.58f, 0.77f, 0.99f, 1f);        // #93C5FD
    private static readonly Color RareBadge = new Color(0.38f, 0.65f, 0.98f, 1f);       // #60A5FA

    private static readonly Color EpicBorder = new Color(0.96f, 0.62f, 0.04f, 1f);       // #F59E0B
    private static readonly Color EpicBg = new Color(0.15f, 0.08f, 0.02f, 0.98f);        // #261405
    private static readonly Color EpicText = new Color(0.99f, 0.90f, 0.54f, 1f);        // #FDE68A
    private static readonly Color EpicBadge = new Color(0.99f, 0.83f, 0.30f, 1f);       // #FCD34D

    private static readonly Color CropBorder = new Color(0.22f, 0.77f, 0.38f, 1f);       // #37C461 (Emerald)
    private static readonly Color CropBg = new Color(0.04f, 0.11f, 0.07f, 0.98f);         // #0B1C12
    private static readonly Color CropText = new Color(0.72f, 0.96f, 0.78f, 1f);         // #B7F5C7
    private static readonly Color CropBadge = new Color(0.35f, 0.88f, 0.52f, 1f);        // #59E085

    private bool isShowingCrop = false;
    public bool IsShowingCrop => isVisible && isShowingCrop;

    public static ItemTooltipUI EnsureInstance()
    {
        if (Instance != null) return Instance;

        Instance = FindFirstObjectByType<ItemTooltipUI>(FindObjectsInactive.Include);
        if (Instance != null)
        {
            Instance.BindSceneReferences();
            return Instance;
        }

        GameObject canvasGO = GameObject.Find("[ItemTooltipCanvas]") ?? GameObject.Find("ItemTooltipCanvas");
        if (canvasGO != null)
        {
            Instance = canvasGO.GetComponentInChildren<ItemTooltipUI>(true);
            if (Instance != null)
            {
                Instance.BindSceneReferences();
                return Instance;
            }
        }

        // Cross-scene fallback: instantiate ItemTooltipCanvas.prefab when starting in Base.unity
        if (Application.isPlaying)
        {
            GameObject prefab = RuntimeAssetRegistry.Instance != null ? RuntimeAssetRegistry.Instance.itemTooltipPrefab : null;
#if UNITY_EDITOR
            if (prefab == null)
            {
                prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/UI/ItemTooltipCanvas.prefab");
            }
#endif
            if (prefab != null)
            {
                GameObject instanceGO = Instantiate(prefab);
                instanceGO.name = "[ItemTooltipCanvas]";
                Instance = instanceGO.GetComponentInChildren<ItemTooltipUI>(true);
                if (Instance != null)
                {
                    Instance.BindSceneReferences();
                    return Instance;
                }
            }
        }

        return null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (Application.isPlaying) DontDestroyOnLoad(transform.root.gameObject);

        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            parentCanvas.sortingOrder = 5000;
            if (canvasRT == null) canvasRT = parentCanvas.GetComponent<RectTransform>();
        }

        if (tooltipRoot == null)
        {
            Transform existingBox = transform.Find("TooltipBox");
            if (existingBox != null)
            {
                tooltipRoot = existingBox.gameObject;
            }
        }

        BindSceneReferences();
        Hide(true);
    }

    public void BindSceneReferences()
    {
        if (tooltipRoot == null)
        {
            Transform existingBox = transform.Find("TooltipBox");
            if (existingBox != null) tooltipRoot = existingBox.gameObject;
        }
        if (tooltipRoot == null) return;
        Transform root = tooltipRoot.transform;

        tooltipCG = tooltipRoot.GetComponent<CanvasGroup>();
        tooltipRT = tooltipRoot.GetComponent<RectTransform>();
        outerFrameImg = tooltipRoot.GetComponent<Image>();
        innerBgImg = root.Find("InnerBackground")?.GetComponent<Image>();

        Transform header = root.Find("HeaderRow");
        if (header != null)
        {
            itemIconBox = header.Find("IconBox")?.GetComponent<Image>();
            itemIcon = header.Find("IconBox/Icon")?.GetComponent<Image>();
            itemNameText = header.Find("TitleColumn/ItemName")?.GetComponent<TextMeshProUGUI>() ?? header.Find("InfoCol/ItemName")?.GetComponent<TextMeshProUGUI>();
            itemRarityBadge = header.Find("TitleColumn/BadgesRow/RarityBadgeBg/RarityBadge")?.GetComponent<TextMeshProUGUI>() ?? header.Find("InfoCol/BadgeRow/RarityBadge")?.GetComponent<TextMeshProUGUI>();
            itemTypeBadge = header.Find("TitleColumn/BadgesRow/TypeBadge")?.GetComponent<TextMeshProUGUI>() ?? header.Find("InfoCol/BadgeRow/TypeBadge")?.GetComponent<TextMeshProUGUI>();
        }

        divider1 = root.Find("Divider1")?.GetComponent<Image>();
        statsText = root.Find("StatsSection")?.GetComponent<TextMeshProUGUI>() ?? root.Find("StatsText")?.GetComponent<TextMeshProUGUI>();
        divider2 = root.Find("Divider2")?.GetComponent<Image>();
        descriptionText = root.Find("DescriptionText")?.GetComponent<TextMeshProUGUI>();

        cornerAccents = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            Transform corner = root.Find($"Corner_{i}");
            if (corner != null) cornerAccents[i] = corner.GetComponent<Image>();
        }

        if (tooltipCG != null)
        {
            tooltipCG.blocksRaycasts = false;
            tooltipCG.interactable = false;
        }
        if (tooltipRT != null)
        {
            tooltipRT.sizeDelta = new Vector2(336f, tooltipRT.sizeDelta.y);
            VerticalLayoutGroup vlg = tooltipRT.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.padding = new RectOffset(16, 16, 13, 13);
                vlg.spacing = 6f;
            }
        }
        if (itemTypeBadge != null)
        {
            itemTypeBadge.verticalAlignment = VerticalAlignmentOptions.Middle;
            itemTypeBadge.margin = Vector4.zero;
            Transform badgesRow = itemTypeBadge.transform.parent;
            if (badgesRow != null)
            {
                HorizontalLayoutGroup hlg = badgesRow.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null)
                {
                    hlg.childAlignment = TextAnchor.MiddleLeft;
                    hlg.spacing = 7f;
                }
            }
        }
        if (statsText != null)
        {
            statsText.margin = Vector4.zero;
            statsText.lineSpacing = 3f;
        }
        if (descriptionText != null)
        {
            descriptionText.margin = Vector4.zero;
            descriptionText.lineSpacing = 2f;
            LayoutElement descLE = descriptionText.GetComponent<LayoutElement>();
            if (descLE != null) descLE.minHeight = 0f;
        }
        if (divider1 != null)
        {
            LayoutElement d1 = divider1.GetComponent<LayoutElement>();
            if (d1 == null) d1 = divider1.gameObject.AddComponent<LayoutElement>();
            d1.minHeight = 1.5f;
            d1.preferredHeight = 1.5f;
        }
        if (divider2 != null)
        {
            LayoutElement d2 = divider2.GetComponent<LayoutElement>();
            if (d2 == null) d2 = divider2.gameObject.AddComponent<LayoutElement>();
            d2.minHeight = 1.5f;
            d2.preferredHeight = 1.5f;
        }
        if (parentCanvas != null)
        {
            GraphicRaycaster gr = parentCanvas.GetComponent<GraphicRaycaster>();
            if (gr != null) gr.enabled = false;
        }
        Graphic[] allGraphics = tooltipRoot.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < allGraphics.Length; i++)
        {
            if (allGraphics[i] != null) allGraphics[i].raycastTarget = false;
        }
    }

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            parentCanvas.sortingOrder = 5000;
            canvasRT = parentCanvas.GetComponent<RectTransform>();
        }
        Hide(immediate: true);
    }

    private void Start()
    {
        Hide(true);
    }

    private void Update()
    {
        if (tooltipRoot == null) return;
        if (!isVisible && currentAlpha <= 0.005f && !tooltipRoot.activeSelf) return;

        float dt = Time.unscaledDeltaTime;

        // 1. Smooth Fade & Scale Spring Animation
        if (isVisible)
        {
            currentAlpha = Mathf.MoveTowards(currentAlpha, 1f, dt * 10f); // Fast yet creamy ~100ms fade-in
            currentScale = Mathf.Lerp(currentScale, 1f, 1f - Mathf.Exp(-26f * dt));
        }
        else
        {
            currentAlpha = Mathf.MoveTowards(currentAlpha, 0f, dt * 14f); // Crisp ~70ms fade-out
            currentScale = Mathf.Lerp(currentScale, 0.94f, 1f - Mathf.Exp(-26f * dt));

            if (currentAlpha <= 0.005f)
            {
                currentAlpha = 0f;
                if (tooltipRoot.activeSelf) tooltipRoot.SetActive(false);
            }
        }

        if (tooltipCG != null) tooltipCG.alpha = currentAlpha;
        if (tooltipRT != null) tooltipRT.localScale = new Vector3(currentScale, currentScale, 1f);

        // 2. Smooth Fluid Position Following (Damped / Lerp Follow)
        if (tooltipRoot.activeSelf && tooltipRT != null)
        {
            Vector2 targetPos = CalculateTargetPosition();
            if (isFirstFrame)
            {
                currentPos = targetPos;
                isFirstFrame = false;
            }
            else
            {
                // Smooth glide following the cursor
                currentPos = Vector2.Lerp(currentPos, targetPos, 1f - Mathf.Exp(-32f * dt));
            }

            tooltipRT.anchoredPosition = currentPos;
        }
    }

    private Vector2 CalculateTargetPosition()
    {
        if (canvasRT == null)
        {
            if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null) canvasRT = parentCanvas.GetComponent<RectTransform>();
        }

        Vector2 mousePos = Input.mousePosition;

        if (canvasRT != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRT, mousePos, null, out Vector2 localPoint))
        {
            float width = tooltipRT != null ? tooltipRT.rect.width : 280f;
            float height = tooltipRT != null ? tooltipRT.rect.height : 230f;
            if (width < 50f) width = 280f;
            if (height < 50f) height = 230f;

            float minX = -canvasRT.rect.width * canvasRT.pivot.x + 12f;
            float maxX = canvasRT.rect.width * (1f - canvasRT.pivot.x) - 12f;
            float minY = -canvasRT.rect.height * canvasRT.pivot.y + 12f;
            float maxY = canvasRT.rect.height * (1f - canvasRT.pivot.y) - 12f;

            float targetX = localPoint.x + 18f;
            float targetY = localPoint.y - 10f;

            // Flip horizontally if overflow
            if (targetX + width > maxX)
            {
                targetX = localPoint.x - width - 18f;
            }
            // Flip vertically if overflow
            if (targetY - height < minY)
            {
                targetY = localPoint.y + height + 10f;
            }

            targetX = Mathf.Clamp(targetX, minX, maxX - width);
            targetY = Mathf.Clamp(targetY, minY + height, maxY);

            return new Vector2(targetX, targetY);
        }
        else
        {
            return mousePos;
        }
    }

    public void Show(ItemData item, Vector3? anchorPos = null)
    {
        if (item == null)
        {
            Hide();
            return;
        }

        // Optimization: If already displaying this item, skip redundant layout rebuilds
        if (isVisible && !isShowingCrop && currentItem == item && tooltipRoot != null && tooltipRoot.activeSelf)
        {
            return;
        }

        currentPlot = null;
        currentPlotStage = -1;
        currentPlotDaysInStage = -1;

        EnsureUIReady();

        bool wasHidden = !isVisible || tooltipRoot == null || !tooltipRoot.activeSelf || currentAlpha <= 0.05f;
        currentItem = item;
        isShowingCrop = false;
        isVisible = true;

        PopulateData(item);
        ApplyRarityStyling(item.GetRarity());
        if (tooltipRT != null) tooltipRT.sizeDelta = new Vector2(342f, tooltipRT.sizeDelta.y);

        if (tooltipRoot != null)
        {
            if (!tooltipRoot.activeSelf) tooltipRoot.SetActive(true);
            RebuildTooltipLayout();

            Vector2 targetPos = CalculateTargetPosition();
            if (wasHidden)
            {
                currentPos = targetPos;
                currentAlpha = 0f;
                currentScale = 0.93f;
                isFirstFrame = true;
                if (tooltipRT != null)
                {
                    tooltipRT.anchoredPosition = currentPos;
                    tooltipRT.localScale = new Vector3(currentScale, currentScale, 1f);
                }
                if (tooltipCG != null) tooltipCG.alpha = 0f;
            }
            else
            {
                // Item switch subtle punch
                currentScale = 0.97f;
            }
        }
    }

    public void ShowCrop(FarmPlot plot)
    {
        if (plot == null || plot.currentCrop == null || plot.currentState == FarmPlot.State.Empty)
        {
            Hide();
            return;
        }

        // Optimization: If already displaying this plot with identical stage/growth/watered state, skip heavy rebuild
        if (isVisible && isShowingCrop && currentPlot == plot &&
            currentPlotStage == plot.currentStage &&
            currentPlotState == plot.currentState &&
            currentPlotDaysInStage == plot.daysInCurrentStage &&
            currentPlotIsWatered == plot.isWatered &&
            tooltipRoot != null && tooltipRoot.activeSelf)
        {
            return;
        }

        currentPlot = plot;
        currentPlotStage = plot.currentStage;
        currentPlotState = plot.currentState;
        currentPlotDaysInStage = plot.daysInCurrentStage;
        currentPlotIsWatered = plot.isWatered;

        EnsureUIReady();

        bool wasHidden = !isVisible || tooltipRoot == null || !tooltipRoot.activeSelf || currentAlpha <= 0.05f;
        currentItem = null;
        isShowingCrop = true;
        isVisible = true;

        PopulateCropData(plot);

        if (tooltipRoot != null)
        {
            if (!tooltipRoot.activeSelf) tooltipRoot.SetActive(true);
            RebuildTooltipLayout();

            Vector2 targetPos = CalculateTargetPosition();
            if (wasHidden)
            {
                currentPos = targetPos;
                currentAlpha = 0f;
                currentScale = 0.93f;
                isFirstFrame = true;
                if (tooltipRT != null)
                {
                    tooltipRT.anchoredPosition = currentPos;
                    tooltipRT.localScale = new Vector3(currentScale, currentScale, 1f);
                }
                if (tooltipCG != null) tooltipCG.alpha = 0f;
            }
            else
            {
                currentScale = 0.97f;
            }
        }
    }

    public void Hide(bool immediate = false)
    {
        isVisible = false;
        currentItem = null;
        isShowingCrop = false;
        currentPlot = null;
        currentPlotStage = -1;
        currentPlotDaysInStage = -1;

        if (immediate)
        {
            currentAlpha = 0f;
            currentScale = 0.94f;
            if (tooltipCG != null) tooltipCG.alpha = 0f;
            if (tooltipRoot != null) tooltipRoot.SetActive(false);
        }
    }

    public void ShowBuff(BuffDisplayInfo info, Vector3? anchorPos = null)
    {
        if (info == null)
        {
            Hide();
            return;
        }

        string nextTitle = info.title ?? "";
        string nextDesc = info.description ?? "";
        string nextDur = info.durationText ?? "";

        if (isVisible && !isShowingCrop && currentItem == null &&
            currentBuffTitle == nextTitle &&
            currentBuffDesc == nextDesc &&
            currentBuffDuration == nextDur &&
            tooltipRoot != null && tooltipRoot.activeSelf)
        {
            return;
        }

        currentBuffTitle = nextTitle;
        currentBuffDesc = nextDesc;
        currentBuffDuration = nextDur;
        currentPlot = null;
        currentPlotStage = -1;
        currentPlotDaysInStage = -1;
        currentItem = null;
        isShowingCrop = false;

        EnsureUIReady();

        bool wasHidden = !isVisible || tooltipRoot == null || !tooltipRoot.activeSelf || currentAlpha <= 0.05f;
        isVisible = true;

        if (itemIcon != null)
        {
            itemIcon.sprite = info.icon;
            itemIcon.gameObject.SetActive(info.icon != null);
        }

        if (itemNameText != null)
        {
            itemNameText.text = info.title ?? "";
            itemNameText.color = new Color(1f, 0.90f, 0.55f);
        }

        if (itemRarityBadge != null)
        {
            itemRarityBadge.text = info.category ?? "HIỆU ỨNG";
            itemRarityBadge.color = info.categoryColor;
        }

        if (itemTypeBadge != null)
        {
            itemTypeBadge.text = string.IsNullOrEmpty(info.durationText) ? "" : $"• {info.durationText}";
        }

        if (statsText != null)
        {
            statsText.text = "";
            statsText.gameObject.SetActive(false);
        }
        if (divider1 != null) divider1.gameObject.SetActive(true);
        if (divider2 != null) divider2.gameObject.SetActive(false);

        if (descriptionText != null)
        {
            descriptionText.text = info.description ?? "";
            descriptionText.gameObject.SetActive(true);
        }

        ApplyTooltipVisualStyle(EpicBorder, EpicBg, new Color(1f, 0.90f, 0.55f, 1f), info.categoryColor);
        if (tooltipRT != null) tooltipRT.sizeDelta = new Vector2(336f, tooltipRT.sizeDelta.y);

        if (tooltipRoot != null)
        {
            if (!tooltipRoot.activeSelf) tooltipRoot.SetActive(true);
            RebuildTooltipLayout();

            Vector2 targetPos = CalculateTargetPosition();
            if (wasHidden)
            {
                currentPos = targetPos;
                currentAlpha = 0f;
                currentScale = 0.93f;
                isFirstFrame = true;
                if (tooltipRT != null)
                {
                    tooltipRT.anchoredPosition = currentPos;
                    tooltipRT.localScale = new Vector3(currentScale, currentScale, 1f);
                }
                if (tooltipCG != null) tooltipCG.alpha = 0f;
            }
            else
            {
                currentScale = 0.97f;
            }
        }
    }

    private void PopulateCropData(FarmPlot plot)
    {
        CropData crop = plot.currentCrop;
        bool isReady = plot.currentState == FarmPlot.State.Ready;

        // 1. Icon
        Sprite iconSp = null;
        if (crop.producedItem != null && crop.producedItem.itemIcon != null)
        {
            iconSp = crop.producedItem.itemIcon;
        }
        else if (crop.growthStages != null && crop.growthStages.Length > 0)
        {
            iconSp = crop.growthStages[crop.growthStages.Length - 1];
        }

        if (itemIcon != null)
        {
            itemIcon.sprite = iconSp;
            itemIcon.gameObject.SetActive(iconSp != null);
        }

        // 2. Title
        string starPrefix = "";
        string displayName = !string.IsNullOrEmpty(crop.cropName) ? crop.cropName : crop.name;
        if (itemNameText != null)
        {
            itemNameText.text = $"{starPrefix}{displayName}";
        }

        // 3. Badges
        if (itemRarityBadge != null)
        {
            itemRarityBadge.text = isReady ? "CHÍN" : "CÂY TRỒNG";
        }

        int totalStages = (crop.growthStages != null && crop.growthStages.Length > 0) ? crop.growthStages.Length : 1;
        if (itemTypeBadge != null)
        {
            itemTypeBadge.text = "";
        }

        // 4. Stats & Information (single crisp summary line)
        StringBuilder sb = new StringBuilder();
        int harvestAmt = Mathf.Max(1, crop.harvestAmount);
        string prodName = crop.producedItem != null ? crop.producedItem.itemName : crop.cropName;

        if (isReady)
        {
            sb.Append($"<color=#50FA7B><b>Thu hoạch +{harvestAmt} {prodName}</b></color>  <color=#CBD5E1>([E] / Click)</color>");
        }
        else
        {
            int maxStage = totalStages - 1;
            int daysRemaining = Mathf.Max(1, (maxStage - plot.currentStage) * Mathf.Max(1, crop.growthTime) - plot.daysInCurrentStage);
            string waterStatus = plot.isWatered
                ? "<color=#38BDF8><b>Đã tưới</b></color>"
                : "<color=#FBBF24><b>Chưa tưới</b></color>";
            sb.Append($"<color=#CBD5E1>Còn ~{daysRemaining} ngày</color>  •  {waterStatus}");
        }

        if (statsText != null)
        {
            statsText.text = sb.ToString();
            statsText.gameObject.SetActive(true);
        }
        if (divider1 != null) divider1.gameObject.SetActive(true);
        if (descriptionText != null)
        {
            descriptionText.text = "";
            descriptionText.gameObject.SetActive(false);
        }
        if (divider2 != null) divider2.gameObject.SetActive(false);

        if (tooltipRT != null) tooltipRT.sizeDelta = new Vector2(268f, tooltipRT.sizeDelta.y);

        // 6. Style application
        Color borderColor = isReady ? EpicBorder : CropBorder;
        Color bgColor = isReady ? EpicBg : CropBg;
        Color textColor = isReady ? EpicText : CropText;
        Color badgeColor = isReady ? EpicBadge : CropBadge;

        ApplyTooltipVisualStyle(borderColor, bgColor, textColor, badgeColor);
    }

    private void PopulateData(ItemData item)
    {
        ItemData.ItemRarity rarity = item.GetRarity();

        // 1. Icon
        if (itemIcon != null)
        {
            itemIcon.sprite = item.itemIcon;
            itemIcon.gameObject.SetActive(itemIcon.sprite != null);
        }

        // 2. Title
        string starPrefix = "";
        string displayName = !string.IsNullOrEmpty(item.itemName) ? item.itemName : item.name;
        if (itemNameText != null)
        {
            itemNameText.text = $"{starPrefix}{displayName}";
        }

        // 3. Badges
        if (itemRarityBadge != null)
        {
            itemRarityBadge.text = rarity switch
            {
                ItemData.ItemRarity.Common => "BÌNH THƯỜNG",
                ItemData.ItemRarity.Rare => "HIẾM",
                ItemData.ItemRarity.Epic => "BẢO VẬT BOSS",
                _ => "VẬT PHẨM"
            };
        }

        if (itemTypeBadge != null)
        {
            string typeLabel = item.itemType switch
            {
                ItemData.ItemType.Produce => "NÔNG SẢN",
                ItemData.ItemType.Food => "MÓN ĂN",
                ItemData.ItemType.Seed => "HẠT GIỐNG",
                ItemData.ItemType.Tool => "CÔNG CỤ",
                ItemData.ItemType.Weapon => "VŨ KHÍ",
                ItemData.ItemType.Equipment => (item is EquipmentData eq && eq.slotType == EquipmentSlotType.Armor) ? "GIÁP" : "PHỤ KIỆN",
                ItemData.ItemType.Placeable => "ĐẶT THẾ GIỚI",
                _ => (rarity == ItemData.ItemRarity.Epic ? "BẢO VẬT" : (item.name.Contains("Monster") || item.name.Contains("Slime") || item.name.Contains("Bone") || item.name.Contains("Wing") || item.name.Contains("Spore") || item.name.Contains("Talon") ? "NGUYÊN LIỆU QUÁI" : "VẬT PHẨM"))
            };
            itemTypeBadge.text = string.IsNullOrEmpty(typeLabel) ? "" : $"• {typeLabel}";
        }

        // 4. Stats & Effects (concise)
        StringBuilder sb = new StringBuilder();

        if (item is FoodData food)
        {
            List<string> rec = new List<string>(3);
            if (food.healthValue > 0) rec.Add($"<color=#FF6B6B><b>+{food.healthValue} Máu</b></color>");
            if (food.hungerValue > 0) rec.Add($"<color=#FFD043><b>+{food.hungerValue} No</b></color>");
            int estStamina = food.staminaValue > 0 ? food.staminaValue : Mathf.Max(10, (food.hungerValue + food.healthValue) / 2);
            if (estStamina > 0) rec.Add($"<color=#38BDF8><b>+{estStamina} Thể lực</b></color>");
            if (rec.Count > 0) sb.AppendLine(string.Join("  |  ", rec));

            if (food.foodBuff != null && food.foodBuff.Length > 0)
            {
                for (int i = 0; i < food.foodBuff.Length; i++)
                {
                    Foodbuff b = food.foodBuff[i];
                    if (b != null && b.buffs != null)
                    {
                        string statName = !string.IsNullOrEmpty(b.buffs.buffName) ? b.buffs.buffName : b.buffs.buffType.ToString();
                        string sign = b.buffValue > 0 ? "+" : "";
                        string durType = b.buffDurationType switch
                        {
                            FoodData.BuffDurationType.Turn => "Lượt",
                            FoodData.BuffDurationType.Combat => "Trận",
                            _ => "Tầng"
                        };
                        sb.AppendLine($"<color=#50D8FF><b>{sign}{b.buffValue} {statName} ({b.buffDuration} {durType})</b></color>");
                    }
                }
            }
        }
        else if (item.itemType == ItemData.ItemType.Produce)
        {
            sb.AppendLine("<color=#FF6B6B><b>+6 Máu</b></color>  |  <color=#FFD043><b>+15 No</b></color>  |  <color=#38BDF8><b>+7 Thể lực</b></color>");
        }
        else if (item is WeaponData weapon)
        {
            sb.AppendLine($"<color=#CBD5E1>Cấp {weapon.weaponTier}:</color>  <color=#FF6B6B><b>+{weapon.attackBonus} Công</b></color> | <color=#7DD3FC><b>+{weapon.speedBonus} Tốc</b></color> | <color=#FDE047><b>+{weapon.critChanceBonus}% Chí mạng</b></color>");
            if (weapon.skills != null)
            {
                for (int i = 0; i < weapon.skills.Length; i++)
                {
                    var sk = weapon.skills[i];
                    if (sk == null) continue;
                    sb.AppendLine($"<color=#6EE7B7>• {sk.skillName} ({sk.apCost} AP):</color> {sk.description}");
                }
            }
        }
        else if (item is EquipmentData equip)
        {
            List<string> bonuses = new List<string>(4);
            if (equip.maxHpBonus > 0) bonuses.Add($"<color=#FF6B6B><b>+{equip.maxHpBonus} HP</b></color>");
            if (equip.defBonus > 0) bonuses.Add($"<color=#93C5FD><b>+{equip.defBonus} DEF</b></color>");
            if (equip.atkBonus > 0) bonuses.Add($"<color=#FDBA74><b>+{equip.atkBonus} ATK</b></color>");
            if (equip.speedBonus > 0) bonuses.Add($"<color=#86EFAC><b>+{equip.speedBonus} SPD</b></color>");
            if (equip.maxStaminaBonus > 0) bonuses.Add($"<color=#38BDF8><b>+{equip.maxStaminaBonus} Thể lực</b></color>");
            if (equip.oreDropBonusPercent > 0) bonuses.Add($"<color=#FDE047><b>+{equip.oreDropBonusPercent}% Quặng</b></color>");
            if (equip.statusResistPercent > 0) bonuses.Add($"<color=#6EE7B7><b>+{equip.statusResistPercent}% Kháng</b></color>");
            if (bonuses.Count > 0) sb.AppendLine(string.Join("  |  ", bonuses));
        }
        else if (item is PlaceableItemData placeable)
        {
            sb.AppendLine($"<color=#CBD5E1>Sức chứa:</color>  <color=#4ADE80><b>{placeable.chestSlotCapacity} ô</b></color>");
        }
        else if (item.itemType == ItemData.ItemType.Tool)
        {
            sb.AppendLine($"<color=#4ADE80><b>Cấp {Mathf.Max(1, item.toolTier)}</b></color>  |  <color=#38BDF8><b>-{Mathf.Max(1, item.staminaCost)} Thể lực</b></color>");
            if ((item.toolType == ItemData.ToolType.Hoe || item.toolType == ItemData.ToolType.WateringCan) && item.toolTier >= 2)
            {
                string areaLabel = item.toolTier == 2 ? "1x3" : (item.toolTier == 3 ? "3x2" : "3x3");
                sb.AppendLine($"<color=#FDE047><b>Phạm vi: {areaLabel} ô</b></color>");
            }
            if (item is ToolData td)
            {
                List<string> perks = new List<string>(2);
                if (td.bonusYieldChance > 0f) perks.Add($"<color=#86EFAC><b>+{Mathf.RoundToInt(td.bonusYieldChance * 100)}% rơi thêm</b></color>");
                if (td.staminaSaveChance > 0f) perks.Add($"<color=#93C5FD><b>{Mathf.RoundToInt(td.staminaSaveChance * 100)}% miễn TL</b></color>");
                if (perks.Count > 0) sb.AppendLine(string.Join("  |  ", perks));
            }
            if (item.toolType == ItemData.ToolType.WateringCan && PlayerStats.Instance != null)
            {
                int cap = item is ToolData wtd ? wtd.GetEffectiveWaterCapacity() : PlayerStats.Instance.maxWater;
                sb.AppendLine($"<color=#CBD5E1>Nước:</color>  <color=#38BDF8><b>{PlayerStats.Instance.currentWater}/{cap}</b></color>");
            }
        }
        else if (item.itemType == ItemData.ItemType.Seed)
        {
            CropData crop = FindCropForSeed(item);
            if (crop != null)
            {
                int harvestAmt = Mathf.Max(1, crop.harvestAmount);
                string prodName = crop.producedItem != null ? crop.producedItem.itemName : crop.cropName;
                int totalStages = (crop.growthStages != null && crop.growthStages.Length > 0) ? crop.growthStages.Length : 1;
                int totalDays = Mathf.Max(1, (totalStages - 1) * Mathf.Max(1, crop.growthTime));
                sb.AppendLine($"<color=#4ADE80><b>+{harvestAmt} {prodName}</b></color>  <color=#FDE047>(~{totalDays} ngày)</color>");
            }
        }
        else if (rarity == ItemData.ItemRarity.Epic)
        {
            string bossSource = (displayName.Contains("Vương Miện") || displayName.Contains("Slime")) ? "Slime Chúa" :
                                (displayName.Contains("Hoa Hồng") || displayName.Contains("Xương")) ? "Vua Xương" :
                                (displayName.Contains("Hắc Huyết") || displayName.Contains("Tinh Thể")) ? "Kỵ Sĩ Hắc Ám" : "Boss";
            sb.AppendLine($"<color=#CBD5E1>Rơi từ:</color>  <color=#F87171><b>{bossSource}</b></color>");
        }

        string statsStr = sb.ToString().TrimEnd();
        bool hasStats = !string.IsNullOrEmpty(statsStr);
        if (statsText != null)
        {
            statsText.text = statsStr;
            statsText.gameObject.SetActive(hasStats);
        }
        if (divider1 != null) divider1.gameObject.SetActive(hasStats);

        // 5. Description (only show explicit item description; skip generic filler lore)
        bool hasDesc = !string.IsNullOrEmpty(item.description);
        if (descriptionText != null)
        {
            descriptionText.text = hasDesc ? item.description : "";
            descriptionText.gameObject.SetActive(hasDesc);
        }
        if (divider2 != null) divider2.gameObject.SetActive(hasStats && hasDesc);
    }

    private void ApplyRarityStyling(ItemData.ItemRarity rarity)
    {
        Color borderColor = rarity switch
        {
            ItemData.ItemRarity.Common => CommonBorder,
            ItemData.ItemRarity.Rare => RareBorder,
            ItemData.ItemRarity.Epic => EpicBorder,
            _ => CommonBorder
        };

        Color bgColor = rarity switch
        {
            ItemData.ItemRarity.Common => CommonBg,
            ItemData.ItemRarity.Rare => RareBg,
            ItemData.ItemRarity.Epic => EpicBg,
            _ => CommonBg
        };

        Color textColor = rarity switch
        {
            ItemData.ItemRarity.Common => CommonText,
            ItemData.ItemRarity.Rare => RareText,
            ItemData.ItemRarity.Epic => EpicText,
            _ => CommonText
        };

        Color badgeColor = rarity switch
        {
            ItemData.ItemRarity.Common => CommonBadge,
            ItemData.ItemRarity.Rare => RareBadge,
            ItemData.ItemRarity.Epic => EpicBadge,
            _ => CommonBadge
        };

        ApplyTooltipVisualStyle(borderColor, bgColor, textColor, badgeColor);
    }

    private void ApplyTooltipVisualStyle(Color borderColor, Color bgColor, Color textColor, Color badgeColor)
    {
        string spriteName = (outerFrameImg != null && outerFrameImg.sprite != null) ? outerFrameImg.sprite.name : string.Empty;
        bool isUiFrame = spriteName.Equals("UI_Frame", System.StringComparison.OrdinalIgnoreCase);
        bool isDarkWoodFrame = spriteName.Equals("Panel_WoodDark_9Slice", System.StringComparison.OrdinalIgnoreCase);
        bool useGotyFrame = !string.IsNullOrEmpty(spriteName) && (spriteName.StartsWith("Comp_") || isUiFrame || isDarkWoodFrame);

        if (outerFrameImg != null)
        {
            outerFrameImg.color = isUiFrame ? new Color(0.26f, 0.17f, 0.12f, 0.97f) : (useGotyFrame ? Color.white : borderColor);
            if (innerBgImg != null)
            {
                innerBgImg.gameObject.SetActive(!useGotyFrame);
                if (!useGotyFrame) innerBgImg.color = bgColor;
            }
        }

        if (itemNameText != null) itemNameText.color = textColor;
        if (itemRarityBadge != null)
        {
            itemRarityBadge.color = badgeColor;
            Image badgeBg = itemRarityBadge.transform.parent != null ? itemRarityBadge.transform.parent.GetComponent<Image>() : null;
            if (badgeBg != null)
            {
                badgeBg.color = new Color(borderColor.r * 0.22f + 0.08f, borderColor.g * 0.22f + 0.08f, borderColor.b * 0.22f + 0.08f, 0.92f);
            }
        }
        if (divider1 != null) divider1.color = new Color(borderColor.r, borderColor.g, borderColor.b, 0.36f);
        if (divider2 != null) divider2.color = new Color(borderColor.r, borderColor.g, borderColor.b, 0.25f);

        if (cornerAccents != null)
        {
            for (int i = 0; i < cornerAccents.Length; i++)
            {
                if (cornerAccents[i] != null)
                {
                    cornerAccents[i].gameObject.SetActive(!useGotyFrame);
                    if (!useGotyFrame) cornerAccents[i].color = badgeColor;
                }
            }
        }
    }

    private void RebuildTooltipLayout()
    {
        if (itemRarityBadge != null && itemRarityBadge.transform.parent is RectTransform badgeBgRT)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(badgeBgRT);
        }
        Transform badgesRow = itemRarityBadge != null && itemRarityBadge.transform.parent != null ? itemRarityBadge.transform.parent.parent : null;
        if (badgesRow is RectTransform badgesRowRT)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(badgesRowRT);
        }
        Transform titleCol = badgesRow != null ? badgesRow.parent : null;
        if (titleCol is RectTransform titleColRT)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(titleColRT);
        }
        if (tooltipRoot != null)
        {
            Transform headerRow = tooltipRoot.transform.Find("HeaderRow");
            if (headerRow is RectTransform headerRT)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(headerRT);
            }
        }
        if (tooltipRT != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipRT);
        }
    }

    private void EnsureUIReady()
    {
        if (tooltipRoot == null)
        {
            BindSceneReferences();
        }
    }
}

