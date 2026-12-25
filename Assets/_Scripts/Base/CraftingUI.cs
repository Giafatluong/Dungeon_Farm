using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Full pixel-art Crafting Workbench UI (Bàn Chế Tạo & Rèn Trang Bị).
/// Supports Smelting, Tools, Weapons, Armor/Accessories, Placeable Chests, and Support Items.
/// Reads ingredients from both Backpack and HomeChest when in Base.
/// </summary>
public class CraftingUI : MonoBehaviour
{
    private static CraftingUI _instance;
    public static CraftingUI Instance => _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static CraftingUI EnsureInstance()
    {
        if (_instance != null) return _instance;
        _instance = FindFirstObjectByType<CraftingUI>(FindObjectsInactive.Include);
        if (_instance != null) return _instance;

        GameObject go = new GameObject("CraftingUICanvas");
        _instance = go.AddComponent<CraftingUI>();
        _instance.BuildUI();
        return _instance;
    }

    private Canvas rootCanvas;
    private GameObject overlayGO;
    private TMP_FontAsset uiFont;

    private enum FilterTab
    {
        All,
        Smelting,
        Tools,
        Weapons,
        Equipment,
        StructuresAndSupport
    }

    private FilterTab activeTab = FilterTab.All;
    private readonly Dictionary<FilterTab, Button> tabButtons = new Dictionary<FilterTab, Button>();
    private readonly List<GameObject> recipeRowObjects = new List<GameObject>();
    private readonly List<GameObject> ingredientRowObjects = new List<GameObject>();

    private Transform recipeListContent;
    private Transform ingredientListContent;

    private Image detailIcon;
    private TextMeshProUGUI detailTitle;
    private TextMeshProUGUI detailSubtitle;
    private TextMeshProUGUI detailStatsText;
    private TextMeshProUGUI detailDescText;
    private Button craftOneBtn;
    private TextMeshProUGUI craftOneBtnText;
    private Button craftFiveBtn;
    private TextMeshProUGUI craftFiveBtnText;
    private TextMeshProUGUI toastText;

    private RectTransform windowRT;
    private CraftingRecipeData selectedRecipe;
    private float toastClearTime;
    private bool isBuilt = false;

    public bool IsOpen => overlayGO != null && overlayGO.activeSelf;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        if (!isBuilt) BuildUI();
        if (overlayGO != null) overlayGO.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    private void Update()
    {
        if (!IsOpen) return;
        FitWindowToCanvasBounds();

        if (Input.GetKeyDown(KeyCode.Escape) || (InventoryController.Instance == null && Input.GetKeyDown(KeyCode.C)))
        {
            if (Input.GetKeyDown(KeyCode.Escape)) UIEscapeManager.ConsumeEscape();
            Close();
            return;
        }

        if (toastText != null && !string.IsNullOrEmpty(toastText.text) && Time.unscaledTime >= toastClearTime)
        {
            toastText.text = "";
        }
    }

    private void FitWindowToCanvasBounds()
    {
        if (windowRT == null || rootCanvas == null) return;
        RectTransform cRT = rootCanvas.GetComponent<RectTransform>();
        if (cRT == null || cRT.rect.width < 100f || cRT.rect.height < 100f) return;

        float sx = (cRT.rect.width - 36f) / 1040f;
        float sy = (cRT.rect.height - 36f) / 650f;
        float s = Mathf.Clamp(Mathf.Min(sx, sy), 0.72f, 1f);
        if (Mathf.Abs(windowRT.localScale.x - s) > 0.005f)
        {
            windowRT.localScale = new Vector3(s, s, 1f);
        }
    }

    public void Open()
    {
        if (!isBuilt) BuildUI();
        if (overlayGO == null) return;

        overlayGO.SetActive(true);
        transform.SetAsLastSibling();
        UIEscapeManager.NotifyModalOpened("Crafting");

        CraftingManager.Instance?.EnsureRecipesLoaded();
        if (selectedRecipe == null)
        {
            var all = CraftingManager.Instance?.GetAllRecipes();
            if (all != null && all.Count > 0) selectedRecipe = all[0];
        }

        RefreshUI();
    }

    public void Close()
    {
        if (!IsOpen) return;
        overlayGO.SetActive(false);
        UIEscapeManager.NotifyModalClosed("Crafting");
        PlayerStats.Instance?.SaveBackpack(false);
        if (HomeChest.Instance != null && HomeChest.Instance.chestContainer != null)
        {
            HomeChest.SaveContainer(HomeChest.Instance.chestContainer, flush: false);
        }
        GameSaveManager.RequestDeferredPrefsFlush();
    }

    private void BuildUI()
    {
        isBuilt = true;
        uiFont = FindFont();

        rootCanvas = gameObject.GetComponent<Canvas>();
        if (rootCanvas == null) rootCanvas = gameObject.AddComponent<Canvas>();
        rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        rootCanvas.sortingOrder = 42;

        CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (gameObject.GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        overlayGO = CreateUIObject("CraftingOverlay", transform);
        StretchFull(overlayGO.GetComponent<RectTransform>());
        Image dimImg = overlayGO.AddComponent<Image>();
        dimImg.color = new Color(0.04f, 0.03f, 0.02f, 0.72f);

        GameObject windowGO = CreateUIObject("CraftingWindow", overlayGO.transform);
        RectTransform winRT = windowGO.GetComponent<RectTransform>();
        windowRT = winRT;
        winRT.anchorMin = new Vector2(0.5f, 0.5f);
        winRT.anchorMax = new Vector2(0.5f, 0.5f);
        winRT.sizeDelta = new Vector2(1040f, 650f);
        Image winBg = windowGO.AddComponent<Image>();
        ApplySpriteOrColor(winBg, "Panel_WoodDark_9Slice", Color.white);

        // Inner parchment bed
        GameObject innerGO = CreateUIObject("InnerBed", windowGO.transform);
        RectTransform innerRT = innerGO.GetComponent<RectTransform>();
        innerRT.anchorMin = Vector2.zero;
        innerRT.anchorMax = Vector2.one;
        innerRT.offsetMin = new Vector2(18f, 18f);
        innerRT.offsetMax = new Vector2(-18f, -18f);
        Image innerBg = innerGO.AddComponent<Image>();
        ApplySpriteOrColor(innerBg, "Panel_Parchment_9Slice", Color.white);

        // Header
        GameObject headerGO = CreateUIObject("HeaderBar", innerGO.transform);
        RectTransform headerRT = headerGO.GetComponent<RectTransform>();
        headerRT.anchorMin = new Vector2(0f, 1f);
        headerRT.anchorMax = new Vector2(1f, 1f);
        headerRT.pivot = new Vector2(0.5f, 1f);
        headerRT.anchoredPosition = new Vector2(0f, -10f);
        headerRT.sizeDelta = new Vector2(-24f, 54f);
        Image headerBg = headerGO.AddComponent<Image>();
        ApplySpriteOrColor(headerBg, "Panel_WoodDark_9Slice", Color.white);

        GameObject anvilIconGO = CreateUIObject("AnvilIcon", headerGO.transform);
        RectTransform anvilRT = anvilIconGO.GetComponent<RectTransform>();
        anvilRT.anchorMin = new Vector2(0f, 0.5f);
        anvilRT.anchorMax = new Vector2(0f, 0.5f);
        anvilRT.anchoredPosition = new Vector2(30f, 0f);
        anvilRT.sizeDelta = new Vector2(34f, 34f);
        Image anvilImg = anvilIconGO.AddComponent<Image>();
        anvilImg.preserveAspect = true;
        Sprite anvilSp = DungeonUIAssetHelper.FindSprite("Anvil_Anim_0") ?? DungeonUIAssetHelper.FindSprite("Tool_Icons_Outline_2");
        if (anvilSp != null) anvilImg.sprite = anvilSp;
        else anvilImg.color = Color.clear;

        TextMeshProUGUI headerTitle = CreateText("Title", headerGO.transform, "BÀN CHẾ TẠO & RÈN TRANG BỊ", 22f, FontStyles.Bold, new Color(1f, 0.92f, 0.72f), TextAlignmentOptions.MidlineLeft);
        RectTransform htRT = headerTitle.GetComponent<RectTransform>();
        htRT.anchorMin = new Vector2(0f, 0f);
        htRT.anchorMax = new Vector2(1f, 1f);
        htRT.offsetMin = new Vector2(58f, 0f);
        htRT.offsetMax = new Vector2(-60f, 0f);

        Button closeBtn = CreateButton("CloseBtn", headerGO.transform, "X", new Color(0.65f, 0.18f, 0.15f), Color.white, 18f);
        RectTransform closeRT = closeBtn.GetComponent<RectTransform>();
        closeRT.anchorMin = new Vector2(1f, 0.5f);
        closeRT.anchorMax = new Vector2(1f, 0.5f);
        closeRT.anchoredPosition = new Vector2(-26f, 0f);
        closeRT.sizeDelta = new Vector2(36f, 36f);
        Image closeImg = closeBtn.GetComponent<Image>();
        Sprite closeX = DungeonUIAssetHelper.FindSprite("Btn_CloseX");
        if (closeX != null)
        {
            closeImg.sprite = closeX;
            closeImg.type = Image.Type.Simple;
            closeImg.color = Color.white;
            closeBtn.GetComponentInChildren<TextMeshProUGUI>().text = "";
        }
        closeBtn.onClick.AddListener(Close);

        // Tabs Row
        GameObject tabsGO = CreateUIObject("CategoryTabs", innerGO.transform);
        RectTransform tabsRT = tabsGO.GetComponent<RectTransform>();
        tabsRT.anchorMin = new Vector2(0f, 1f);
        tabsRT.anchorMax = new Vector2(1f, 1f);
        tabsRT.pivot = new Vector2(0.5f, 1f);
        tabsRT.anchoredPosition = new Vector2(0f, -70f);
        tabsRT.sizeDelta = new Vector2(-28f, 40f);
        HorizontalLayoutGroup tabsHlg = tabsGO.AddComponent<HorizontalLayoutGroup>();
        tabsHlg.spacing = 8f;
        tabsHlg.childControlWidth = true;
        tabsHlg.childControlHeight = true;
        tabsHlg.childForceExpandWidth = true;
        tabsHlg.childForceExpandHeight = true;

        CreateFilterTab(tabsGO.transform, FilterTab.All, "Tất Cả");
        CreateFilterTab(tabsGO.transform, FilterTab.Smelting, "Luyện Kim");
        CreateFilterTab(tabsGO.transform, FilterTab.Tools, "Công Cụ");
        CreateFilterTab(tabsGO.transform, FilterTab.Weapons, "Vũ Khí");
        CreateFilterTab(tabsGO.transform, FilterTab.Equipment, "Giáp & Phụ Kiện");
        CreateFilterTab(tabsGO.transform, FilterTab.StructuresAndSupport, "Rương & Hỗ Trợ");

        // Body Area
        GameObject bodyGO = CreateUIObject("BodyArea", innerGO.transform);
        RectTransform bodyRT = bodyGO.GetComponent<RectTransform>();
        bodyRT.anchorMin = Vector2.zero;
        bodyRT.anchorMax = Vector2.one;
        bodyRT.offsetMin = new Vector2(14f, 14f);
        bodyRT.offsetMax = new Vector2(-14f, -118f);

        // Left: Recipe List
        GameObject leftPanel = CreateUIObject("RecipeListPanel", bodyGO.transform);
        RectTransform leftRT = leftPanel.GetComponent<RectTransform>();
        leftRT.anchorMin = new Vector2(0f, 0f);
        leftRT.anchorMax = new Vector2(0f, 1f);
        leftRT.pivot = new Vector2(0f, 0.5f);
        leftRT.anchoredPosition = Vector2.zero;
        leftRT.sizeDelta = new Vector2(424f, 0f);
        Image leftBg = leftPanel.AddComponent<Image>();
        ApplySpriteOrColor(leftBg, "Panel_WoodDark_9Slice", Color.white);

        GameObject scrollGO = CreateUIObject("RecipeScroll", leftPanel.transform);
        RectTransform scrollRT = scrollGO.GetComponent<RectTransform>();
        scrollRT.anchorMin = Vector2.zero;
        scrollRT.anchorMax = Vector2.one;
        scrollRT.offsetMin = new Vector2(14f, 14f);
        scrollRT.offsetMax = new Vector2(-14f, -14f);
        ScrollRect sr = scrollGO.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 32f;

        GameObject viewportGO = CreateUIObject("Viewport", scrollGO.transform);
        StretchFull(viewportGO.GetComponent<RectTransform>());
        viewportGO.AddComponent<RectMask2D>();
        sr.viewport = viewportGO.GetComponent<RectTransform>();

        GameObject contentGO = CreateUIObject("Content", viewportGO.transform);
        RectTransform contentRT = contentGO.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0f, 1f);
        contentRT.anchorMax = new Vector2(1f, 1f);
        contentRT.pivot = new Vector2(0.5f, 1f);
        contentRT.anchoredPosition = Vector2.zero;
        contentRT.sizeDelta = new Vector2(0f, 0f);
        VerticalLayoutGroup vlg = contentGO.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f;
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        ContentSizeFitter csf = contentGO.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = contentRT;
        recipeListContent = contentGO.transform;

        // Right: Detail Panel
        GameObject rightPanel = CreateUIObject("DetailPanel", bodyGO.transform);
        RectTransform rightRT = rightPanel.GetComponent<RectTransform>();
        rightRT.anchorMin = Vector2.zero;
        rightRT.anchorMax = Vector2.one;
        rightRT.offsetMin = new Vector2(438f, 0f);
        rightRT.offsetMax = Vector2.zero;
        Image rightBg = rightPanel.AddComponent<Image>();
        ApplySpriteOrColor(rightBg, "Panel_Parchment_Hollow_9Slice", Color.white);

        // Detail Top Card
        GameObject iconFrame = CreateUIObject("DetailIconBox", rightPanel.transform);
        RectTransform iconFrameRT = iconFrame.GetComponent<RectTransform>();
        iconFrameRT.anchorMin = new Vector2(0f, 1f);
        iconFrameRT.anchorMax = new Vector2(0f, 1f);
        iconFrameRT.anchoredPosition = new Vector2(52f, -50f);
        iconFrameRT.sizeDelta = new Vector2(72f, 72f);
        Image iconFrameBg = iconFrame.AddComponent<Image>();
        ApplySpriteOrColor(iconFrameBg, "Slot_Light_Empty", Color.white);

        GameObject iconObj = CreateUIObject("Icon", iconFrame.transform);
        RectTransform iconObjRT = iconObj.GetComponent<RectTransform>();
        iconObjRT.anchorMin = Vector2.zero;
        iconObjRT.anchorMax = Vector2.one;
        iconObjRT.offsetMin = new Vector2(10f, 10f);
        iconObjRT.offsetMax = new Vector2(-10f, -10f);
        detailIcon = iconObj.AddComponent<Image>();
        detailIcon.preserveAspect = true;

        detailTitle = CreateText("DetailTitle", rightPanel.transform, "Chọn công thức", 21f, FontStyles.Bold, new Color(0.20f, 0.10f, 0.04f), TextAlignmentOptions.MidlineLeft);
        detailTitle.enableAutoSizing = true;
        detailTitle.fontSizeMin = 15f;
        detailTitle.fontSizeMax = 21f;
        RectTransform dtRT = detailTitle.GetComponent<RectTransform>();
        dtRT.anchorMin = new Vector2(0f, 1f);
        dtRT.anchorMax = new Vector2(1f, 1f);
        dtRT.pivot = new Vector2(0.5f, 1f);
        dtRT.anchoredPosition = new Vector2(44f, -16f);
        dtRT.sizeDelta = new Vector2(-120f, 32f);

        detailSubtitle = CreateText("DetailSubtitle", rightPanel.transform, "", 13.5f, FontStyles.Bold, new Color(0.55f, 0.28f, 0.08f), TextAlignmentOptions.MidlineLeft);
        RectTransform dsRT = detailSubtitle.GetComponent<RectTransform>();
        dsRT.anchorMin = new Vector2(0f, 1f);
        dsRT.anchorMax = new Vector2(1f, 1f);
        dsRT.pivot = new Vector2(0.5f, 1f);
        dsRT.anchoredPosition = new Vector2(44f, -50f);
        dsRT.sizeDelta = new Vector2(-120f, 24f);

        // Stats & Skills Box (18px inner wood-frame padding)
        GameObject statsBox = CreateUIObject("StatsBox", rightPanel.transform);
        RectTransform sbRT = statsBox.GetComponent<RectTransform>();
        sbRT.anchorMin = new Vector2(0f, 1f);
        sbRT.anchorMax = new Vector2(1f, 1f);
        sbRT.pivot = new Vector2(0.5f, 1f);
        sbRT.anchoredPosition = new Vector2(0f, -94f);
        sbRT.sizeDelta = new Vector2(-36f, 108f);
        Image sbImg = statsBox.AddComponent<Image>();
        ApplySpriteOrColor(sbImg, "Panel_WoodDark_9Slice", Color.white);

        detailStatsText = CreateText("StatsText", statsBox.transform, "", 13.5f, FontStyles.Normal, new Color(0.96f, 0.93f, 0.86f), TextAlignmentOptions.TopLeft);
        detailStatsText.textWrappingMode = TextWrappingModes.Normal;
        detailStatsText.enableAutoSizing = true;
        detailStatsText.fontSizeMin = 10.5f;
        detailStatsText.fontSizeMax = 13.5f;
        detailStatsText.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform stRT = detailStatsText.GetComponent<RectTransform>();
        stRT.anchorMin = Vector2.zero;
        stRT.anchorMax = Vector2.one;
        stRT.offsetMin = new Vector2(18f, 12f);
        stRT.offsetMax = new Vector2(-18f, -12f);

        detailDescText = CreateText("DescText", rightPanel.transform, "", 13f, FontStyles.Italic, new Color(0.28f, 0.18f, 0.10f), TextAlignmentOptions.TopLeft);
        detailDescText.textWrappingMode = TextWrappingModes.Normal;
        detailDescText.enableAutoSizing = true;
        detailDescText.fontSizeMin = 10.5f;
        detailDescText.fontSizeMax = 13f;
        detailDescText.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform ddRT = detailDescText.GetComponent<RectTransform>();
        ddRT.anchorMin = new Vector2(0f, 1f);
        ddRT.anchorMax = new Vector2(1f, 1f);
        ddRT.pivot = new Vector2(0.5f, 1f);
        ddRT.anchoredPosition = new Vector2(0f, -208f);
        ddRT.sizeDelta = new Vector2(-36f, 34f);

        // Ingredients Header & Scrollable List
        TextMeshProUGUI ingHeader = CreateText("IngHeader", rightPanel.transform, "NGUYÊN LIỆU:", 14f, FontStyles.Bold, new Color(0.22f, 0.12f, 0.05f), TextAlignmentOptions.MidlineLeft);
        ingHeader.enableAutoSizing = true;
        ingHeader.fontSizeMin = 10.5f;
        ingHeader.fontSizeMax = 14f;
        RectTransform ihRT = ingHeader.GetComponent<RectTransform>();
        ihRT.anchorMin = new Vector2(0f, 1f);
        ihRT.anchorMax = new Vector2(1f, 1f);
        ihRT.pivot = new Vector2(0.5f, 1f);
        ihRT.anchoredPosition = new Vector2(0f, -246f);
        ihRT.sizeDelta = new Vector2(-36f, 22f);

        GameObject ingScrollGO = CreateUIObject("IngredientScroll", rightPanel.transform);
        RectTransform ingScrollRT = ingScrollGO.GetComponent<RectTransform>();
        ingScrollRT.anchorMin = Vector2.zero;
        ingScrollRT.anchorMax = Vector2.one;
        ingScrollRT.offsetMin = new Vector2(18f, 88f);
        ingScrollRT.offsetMax = new Vector2(-18f, -272f);
        ScrollRect ingSR = ingScrollGO.AddComponent<ScrollRect>();
        ingSR.horizontal = false;
        ingSR.vertical = true;
        ingSR.movementType = ScrollRect.MovementType.Clamped;

        GameObject ingViewport = CreateUIObject("Viewport", ingScrollGO.transform);
        StretchFull(ingViewport.GetComponent<RectTransform>());
        ingViewport.AddComponent<RectMask2D>();
        ingSR.viewport = ingViewport.GetComponent<RectTransform>();

        GameObject ingContainer = CreateUIObject("IngredientList", ingViewport.transform);
        RectTransform icRT = ingContainer.GetComponent<RectTransform>();
        icRT.anchorMin = new Vector2(0f, 1f);
        icRT.anchorMax = new Vector2(1f, 1f);
        icRT.pivot = new Vector2(0.5f, 1f);
        icRT.anchoredPosition = Vector2.zero;
        icRT.sizeDelta = Vector2.zero;
        VerticalLayoutGroup ingVlg = ingContainer.AddComponent<VerticalLayoutGroup>();
        ingVlg.spacing = 6f;
        ingVlg.padding = new RectOffset(2, 2, 2, 2);
        ingVlg.childControlWidth = true;
        ingVlg.childControlHeight = true;
        ingVlg.childForceExpandWidth = true;
        ingVlg.childForceExpandHeight = false;
        ContentSizeFitter ingCsf = ingContainer.AddComponent<ContentSizeFitter>();
        ingCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ingSR.content = icRT;
        ingredientListContent = ingContainer.transform;

        // Bottom Craft Actions
        toastText = CreateText("ToastText", rightPanel.transform, "", 14f, FontStyles.Bold, new Color(0.08f, 0.45f, 0.16f), TextAlignmentOptions.Center);
        RectTransform ttRT = toastText.GetComponent<RectTransform>();
        ttRT.anchorMin = new Vector2(0f, 0f);
        ttRT.anchorMax = new Vector2(1f, 0f);
        ttRT.pivot = new Vector2(0.5f, 0f);
        ttRT.anchoredPosition = new Vector2(0f, 64f);
        ttRT.sizeDelta = new Vector2(-32f, 24f);

        craftOneBtn = CreateButton("CraftOneBtn", rightPanel.transform, "CHẾ TẠO", new Color(0.22f, 0.56f, 0.28f), new Color(0.18f, 0.09f, 0.02f), 17f);
        RectTransform c1RT = craftOneBtn.GetComponent<RectTransform>();
        c1RT.anchorMin = new Vector2(0f, 0f);
        c1RT.anchorMax = new Vector2(0.65f, 0f);
        c1RT.pivot = new Vector2(0.5f, 0f);
        c1RT.offsetMin = new Vector2(18f, 14f);
        c1RT.offsetMax = new Vector2(-6f, 58f);
        craftOneBtnText = craftOneBtn.GetComponentInChildren<TextMeshProUGUI>();
        craftOneBtn.onClick.AddListener(() => OnCraftClicked(1));

        craftFiveBtn = CreateButton("CraftFiveBtn", rightPanel.transform, "CHẾ x5", new Color(0.58f, 0.38f, 0.15f), new Color(0.18f, 0.09f, 0.02f), 16f);
        RectTransform c5RT = craftFiveBtn.GetComponent<RectTransform>();
        c5RT.anchorMin = new Vector2(0.65f, 0f);
        c5RT.anchorMax = new Vector2(1f, 0f);
        c5RT.pivot = new Vector2(0.5f, 0f);
        c5RT.offsetMin = new Vector2(6f, 14f);
        c5RT.offsetMax = new Vector2(-18f, 58f);
        craftFiveBtnText = craftFiveBtn.GetComponentInChildren<TextMeshProUGUI>();
        craftFiveBtn.onClick.AddListener(() => OnCraftClicked(5));
    }

    private void CreateFilterTab(Transform parent, FilterTab tab, string label)
    {
        Button btn = CreateButton($"Tab_{tab}", parent, label, new Color(0.32f, 0.21f, 0.13f), new Color(1f, 0.94f, 0.82f), 14f);
        TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (txt != null)
        {
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 10f;
            txt.fontSizeMax = 14f;
            txt.margin = new Vector4(6f, 2f, 6f, 2f);
        }
        tabButtons[tab] = btn;
        btn.onClick.AddListener(() =>
        {
            activeTab = tab;
            RefreshUI();
        });
    }

    private void OnCraftClicked(int count)
    {
        if (selectedRecipe == null || CraftingManager.Instance == null) return;

        GetSourceContainers(out ItemContainer backpack, out ItemContainer homeChest);
        if (backpack == null)
        {
            ShowToast("Không tìm thấy ba lô!", isError: true);
            return;
        }

        ItemContainer[] sources = homeChest != null ? new[] { backpack, homeChest } : new[] { backpack };

        int crafted = 0;
        string lastMsg = "";
        for (int i = 0; i < count; i++)
        {
            if (CraftingManager.Instance.TryCraft(selectedRecipe, backpack, out string msg, sources))
            {
                crafted++;
                lastMsg = msg;
            }
            else
            {
                lastMsg = msg;
                break;
            }
        }

        if (crafted > 0)
        {
            string itemName = selectedRecipe.resultItem != null ? selectedRecipe.resultItem.itemName : selectedRecipe.DisplayName;
            int totalProduced = crafted * Mathf.Max(1, selectedRecipe.resultAmount);
            ShowToast($"Đã chế tạo: {itemName} x{totalProduced}!", isError: false);
        }
        else
        {
            ShowToast(lastMsg, isError: true);
        }

        RefreshUI();
    }

    private void ShowToast(string msg, bool isError)
    {
        if (toastText == null) return;
        toastText.color = isError ? new Color(0.75f, 0.14f, 0.12f) : new Color(0.08f, 0.48f, 0.16f);
        toastText.text = msg;
        toastClearTime = Time.unscaledTime + 3.0f;
    }

    private void GetSourceContainers(out ItemContainer backpack, out ItemContainer homeChest)
    {
        backpack = PlayerStats.Instance != null ? PlayerStats.Instance.itemContainer : null;
        if (backpack == null)
        {
            InventoryPanel inv = InventoryPanel.Instance != null ? InventoryPanel.Instance : FindFirstObjectByType<InventoryPanel>(FindObjectsInactive.Include);
            if (inv != null) backpack = inv.ItemContainer;
        }

        homeChest = HomeChest.Instance != null ? HomeChest.Instance.chestContainer : null;
        if (homeChest == null)
        {
            // Only use HomeChest when in Base
            var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (s.IsValid() && (s.name == "Base" || s.name.Contains("Base")))
            {
                HomeChest hc = FindFirstObjectByType<HomeChest>(FindObjectsInactive.Include);
                if (hc != null) homeChest = hc.chestContainer;
            }
        }
    }

    private bool MatchesTab(CraftingRecipeData r)
    {
        if (r == null) return false;
        return activeTab switch
        {
            FilterTab.Smelting => r.category == CraftingCategory.Smelting,
            FilterTab.Tools => r.category == CraftingCategory.Tools,
            FilterTab.Weapons => r.category == CraftingCategory.Weapons,
            FilterTab.Equipment => r.category == CraftingCategory.Equipment,
            FilterTab.StructuresAndSupport => r.category == CraftingCategory.Structures || r.category == CraftingCategory.Support,
            _ => true
        };
    }

    public void RefreshUI()
    {
        if (!isBuilt) return;

        foreach (var kvp in tabButtons)
        {
            bool isActive = kvp.Key == activeTab;
            Image img = kvp.Value.GetComponent<Image>();
            ApplySpriteOrColor(img, isActive ? "Tab_Active" : "Tab_Inactive", Color.white);
            TextMeshProUGUI txt = kvp.Value.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null) txt.color = isActive ? new Color(0.18f, 0.08f, 0.02f) : new Color(0.95f, 0.90f, 0.80f);
        }

        GetSourceContainers(out ItemContainer backpack, out ItemContainer homeChest);
        ItemContainer[] sources = homeChest != null ? new[] { backpack, homeChest } : new[] { backpack };

        for (int i = 0; i < recipeRowObjects.Count; i++)
        {
            if (recipeRowObjects[i] != null) Destroy(recipeRowObjects[i]);
        }
        recipeRowObjects.Clear();

        List<CraftingRecipeData> all = CraftingManager.Instance != null ? CraftingManager.Instance.GetAllRecipes() : new List<CraftingRecipeData>();
        List<CraftingRecipeData> filtered = new List<CraftingRecipeData>();
        for (int i = 0; i < all.Count; i++)
        {
            if (MatchesTab(all[i])) filtered.Add(all[i]);
        }

        if ((selectedRecipe == null || !filtered.Contains(selectedRecipe)) && filtered.Count > 0)
        {
            selectedRecipe = filtered[0];
        }

        for (int i = 0; i < filtered.Count; i++)
        {
            CraftingRecipeData r = filtered[i];
            bool unlocked = CraftingManager.Instance.IsRecipeUnlocked(r);
            bool canCraft = unlocked && CraftingManager.Instance.CanCraft(r, backpack, sources);
            bool isSelected = r == selectedRecipe;

            GameObject rowGO = CreateUIObject($"RecipeRow_{i}", recipeListContent);
            LayoutElement le = rowGO.AddComponent<LayoutElement>();
            le.minHeight = 50f;
            le.preferredHeight = 50f;

            Image rowBg = rowGO.AddComponent<Image>();

            Button btn = rowGO.AddComponent<Button>();
            btn.targetGraphic = rowBg;
            CraftingRecipeData captured = r;
            btn.onClick.AddListener(() =>
            {
                selectedRecipe = captured;
                RefreshDetail(backpack, sources);
                RefreshRowSelectionHighlights(filtered);
            });

            // Icon (safe 18px left margin inside 9-slice row)
            GameObject iconGO = CreateUIObject("Icon", rowGO.transform);
            RectTransform iRT = iconGO.GetComponent<RectTransform>();
            iRT.anchorMin = new Vector2(0f, 0.5f);
            iRT.anchorMax = new Vector2(0f, 0.5f);
            iRT.anchoredPosition = new Vector2(32f, 0f);
            iRT.sizeDelta = new Vector2(32f, 32f);
            Image iconImg = iconGO.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.sprite = r.resultItem != null ? r.resultItem.itemIcon : null;
            iconImg.color = unlocked ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.8f);

            // Title
            string qtySuffix = r.resultAmount > 1 ? $" x{r.resultAmount}" : "";
            TextMeshProUGUI nameTxt = CreateText("Name", rowGO.transform, $"{r.DisplayName}{qtySuffix}", 14f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
            nameTxt.enableAutoSizing = true;
            nameTxt.fontSizeMin = 11f;
            nameTxt.fontSizeMax = 14f;
            nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            nameTxt.overflowMode = TextOverflowModes.Ellipsis;
            RectTransform nRT = nameTxt.GetComponent<RectTransform>();
            nRT.anchorMin = new Vector2(0f, 0f);
            nRT.anchorMax = new Vector2(1f, 1f);
            nRT.offsetMin = new Vector2(56f, 6f);
            nRT.offsetMax = new Vector2(-88f, -6f);

            // Concise Status badge (safe 16px right margin)
            string statusStr = !unlocked ? "Khóa" : (canCraft ? "Đủ NL" : (CraftingManager.IsMissingAnvil(r) ? "Cần Đe" : "Thiếu"));
            TextMeshProUGUI stTxt = CreateText("Status", rowGO.transform, statusStr, 12.5f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineRight);
            stTxt.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform sRT = stTxt.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(1f, 0f);
            sRT.anchorMax = new Vector2(1f, 1f);
            sRT.pivot = new Vector2(1f, 0.5f);
            sRT.anchoredPosition = new Vector2(-16f, 0f);
            sRT.sizeDelta = new Vector2(70f, 0f);

            ApplyRecipeRowVisual(rowGO, isSelected, unlocked, canCraft);
            recipeRowObjects.Add(rowGO);
        }

        RefreshDetail(backpack, sources);
    }

    private void ApplyRecipeRowVisual(GameObject rowGO, bool isSelected, bool unlocked, bool canCraft)
    {
        if (rowGO == null) return;
        Image rowBg = rowGO.GetComponent<Image>();
        if (rowBg != null)
        {
            if (isSelected)
            {
                ApplySpriteOrColor(rowBg, "Panel_Parchment_9Slice", Color.white);
                rowBg.color = new Color(1.0f, 0.94f, 0.78f, 1f);
            }
            else
            {
                ApplySpriteOrColor(rowBg, "Panel_WoodDark_9Slice", Color.white);
                rowBg.color = canCraft
                    ? new Color(0.95f, 0.88f, 0.78f, 1f)
                    : new Color(0.76f, 0.72f, 0.68f, 0.95f);
            }
        }

        TextMeshProUGUI nameTxt = rowGO.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
        if (nameTxt != null)
        {
            nameTxt.color = isSelected ? new Color(0.18f, 0.08f, 0.02f) : new Color(0.98f, 0.94f, 0.86f);
        }

        TextMeshProUGUI stTxt = rowGO.transform.Find("Status")?.GetComponent<TextMeshProUGUI>();
        if (stTxt != null)
        {
            stTxt.color = !unlocked
                ? (isSelected ? new Color(0.38f, 0.36f, 0.34f) : new Color(0.72f, 0.72f, 0.72f))
                : (canCraft
                    ? (isSelected ? new Color(0.06f, 0.44f, 0.14f) : new Color(0.45f, 0.96f, 0.56f))
                    : (isSelected ? new Color(0.64f, 0.14f, 0.10f) : new Color(0.98f, 0.62f, 0.44f)));
        }
    }

    private void RefreshRowSelectionHighlights(List<CraftingRecipeData> filtered)
    {
        GetSourceContainers(out ItemContainer backpack, out ItemContainer homeChest);
        ItemContainer[] sources = homeChest != null ? new[] { backpack, homeChest } : new[] { backpack };
        for (int i = 0; i < recipeRowObjects.Count && i < filtered.Count; i++)
        {
            if (recipeRowObjects[i] == null) continue;
            CraftingRecipeData r = filtered[i];
            bool isSelected = r == selectedRecipe;
            bool unlocked = CraftingManager.Instance.IsRecipeUnlocked(r);
            bool canCraft = unlocked && CraftingManager.Instance.CanCraft(r, backpack, sources);
            ApplyRecipeRowVisual(recipeRowObjects[i], isSelected, unlocked, canCraft);
        }
    }

    private void RefreshDetail(ItemContainer backpack, ItemContainer[] sources)
    {
        for (int i = 0; i < ingredientRowObjects.Count; i++)
        {
            if (ingredientRowObjects[i] != null) Destroy(ingredientRowObjects[i]);
        }
        ingredientRowObjects.Clear();

        if (selectedRecipe == null || selectedRecipe.resultItem == null)
        {
            if (detailIcon != null) detailIcon.gameObject.SetActive(false);
            if (detailTitle != null) detailTitle.text = "Chưa chọn công thức";
            if (detailSubtitle != null) detailSubtitle.text = "";
            if (detailStatsText != null) detailStatsText.text = "";
            if (detailDescText != null) detailDescText.text = "";
            if (craftOneBtn != null) craftOneBtn.interactable = false;
            if (craftFiveBtn != null) craftFiveBtn.gameObject.SetActive(false);
            return;
        }

        ItemData result = selectedRecipe.resultItem;
        if (detailIcon != null)
        {
            detailIcon.gameObject.SetActive(result.itemIcon != null);
            detailIcon.sprite = result.itemIcon;
        }

        string qtyLabel = selectedRecipe.resultAmount > 1 ? $" x{selectedRecipe.resultAmount}" : "";
        detailTitle.text = $"{result.itemName}{qtyLabel}";
        detailSubtitle.text = $"{GetCategoryLabel(selectedRecipe.category)}  •  {GetRarityLabel(result.GetRarity())}";
        detailStatsText.text = BuildItemStatSummary(result);
        detailDescText.text = !string.IsNullOrEmpty(selectedRecipe.description) ? selectedRecipe.description : result.description;

        if (selectedRecipe.ingredients != null)
        {
            for (int i = 0; i < selectedRecipe.ingredients.Length; i++)
            {
                var req = selectedRecipe.ingredients[i];
                if (req == null || req.item == null || req.amount <= 0) continue;

                int have = CraftingManager.GetTotalItemCount(req.item, sources);
                bool enough = have >= req.amount;

                GameObject row = CreateUIObject($"Ing_{i}", ingredientListContent);
                LayoutElement le = row.AddComponent<LayoutElement>();
                le.minHeight = 36f;
                le.preferredHeight = 36f;
                Image rbg = row.AddComponent<Image>();
                ApplySpriteOrColor(rbg, "Panel_Parchment_9Slice", Color.white);
                rbg.color = enough ? new Color(0.86f, 0.96f, 0.82f, 1f) : new Color(0.98f, 0.86f, 0.84f, 1f);

                GameObject ic = CreateUIObject("Icon", row.transform);
                RectTransform icRT = ic.GetComponent<RectTransform>();
                icRT.anchorMin = new Vector2(0f, 0.5f);
                icRT.anchorMax = new Vector2(0f, 0.5f);
                icRT.anchoredPosition = new Vector2(22f, 0f);
                icRT.sizeDelta = new Vector2(26f, 26f);
                Image icImg = ic.AddComponent<Image>();
                icImg.preserveAspect = true;
                icImg.sprite = req.item.itemIcon;

                TextMeshProUGUI ingName = CreateText("Name", row.transform, req.item.itemName, 14f, FontStyles.Bold, new Color(0.18f, 0.10f, 0.04f), TextAlignmentOptions.MidlineLeft);
                ingName.enableAutoSizing = true;
                ingName.fontSizeMin = 11f;
                ingName.fontSizeMax = 14f;
                ingName.overflowMode = TextOverflowModes.Ellipsis;
                RectTransform inRT = ingName.GetComponent<RectTransform>();
                inRT.anchorMin = new Vector2(0f, 0f);
                inRT.anchorMax = new Vector2(1f, 1f);
                inRT.offsetMin = new Vector2(44f, 0f);
                inRT.offsetMax = new Vector2(-95f, 0f);

                Color countCol = enough ? new Color(0.08f, 0.45f, 0.14f) : new Color(0.70f, 0.14f, 0.12f);
                TextMeshProUGUI countTxt = CreateText("Count", row.transform, $"{have} / {req.amount}", 14f, FontStyles.Bold, countCol, TextAlignmentOptions.MidlineRight);
                RectTransform cntRT = countTxt.GetComponent<RectTransform>();
                cntRT.anchorMin = new Vector2(1f, 0f);
                cntRT.anchorMax = new Vector2(1f, 1f);
                cntRT.pivot = new Vector2(1f, 0.5f);
                cntRT.anchoredPosition = new Vector2(-12f, 0f);
                cntRT.sizeDelta = new Vector2(90f, 0f);

                ingredientRowObjects.Add(row);
            }
        }

        bool unlocked = CraftingManager.Instance.IsRecipeUnlocked(selectedRecipe);
        bool canCraft = unlocked && CraftingManager.Instance.CanCraft(selectedRecipe, backpack, sources);
        bool showMulti = result.isStackable && unlocked;

        RectTransform c1RT = craftOneBtn.GetComponent<RectTransform>();
        c1RT.anchorMax = new Vector2(showMulti ? 0.65f : 1f, 0f);
        c1RT.offsetMax = new Vector2(showMulti ? -6f : -18f, 58f);

        craftOneBtn.interactable = canCraft;
        Image c1Img = craftOneBtn.GetComponent<Image>();
        ApplySpriteOrColor(c1Img, canCraft ? "Btn_Parchment_Normal" : "Btn_Parchment_Disabled", Color.white);
        if (c1Img != null) c1Img.color = canCraft ? new Color(0.84f, 0.98f, 0.80f, 1f) : Color.white;
        craftOneBtnText.color = canCraft ? new Color(0.08f, 0.35f, 0.14f) : new Color(0.35f, 0.22f, 0.12f);
        craftOneBtnText.text = !unlocked ? "CHƯA MỞ KHÓA BẢN VẼ" : (canCraft ? "CHẾ TẠO" : (CraftingManager.IsMissingAnvil(selectedRecipe) ? "CẦN ĐỨNG CẠNH ĐE" : "THIẾU NGUYÊN LIỆU"));

        craftFiveBtn.gameObject.SetActive(showMulti);
        if (showMulti)
        {
            craftFiveBtn.interactable = canCraft;
            Image c5Img = craftFiveBtn.GetComponent<Image>();
            ApplySpriteOrColor(c5Img, canCraft ? "Btn_Parchment_Normal" : "Btn_Parchment_Disabled", Color.white);
            if (c5Img != null) c5Img.color = canCraft ? new Color(1.0f, 0.92f, 0.72f, 1f) : Color.white;
            craftFiveBtnText.color = canCraft ? new Color(0.35f, 0.18f, 0.04f) : new Color(0.35f, 0.22f, 0.12f);
        }
    }

    public static string BuildItemStatSummary(ItemData item)
    {
        if (item == null) return "";
        StringBuilder sb = new StringBuilder();

        if (item is WeaponData w)
        {
            sb.AppendLine($"<color=#FCA5A5><b>+{w.attackBonus} Công</b></color>   •   <color=#93C5FD><b>+{w.speedBonus} Tốc</b></color>   •   <color=#FDBA74><b>+{w.critChanceBonus}% Chí mạng</b></color>");
            if (w.skills != null && w.skills.Length > 0)
            {
                for (int i = 0; i < w.skills.Length; i++)
                {
                    var sk = w.skills[i];
                    if (sk == null) continue;
                    string key = i == 0 ? "Q" : "R";
                    sb.AppendLine($"<color=#6EE7B7>• [{key}] {sk.skillName} ({sk.apCost} AP, Hồi {sk.cooldownTurns}L):</color> x{sk.damageMultiplier:0.0#} ST");
                }
            }
        }
        else if (item is EquipmentData eq)
        {
            List<string> bonuses = new List<string>();
            if (eq.maxHpBonus > 0) bonuses.Add($"<color=#FCA5A5>+{eq.maxHpBonus} Máu</color>");
            if (eq.defBonus > 0) bonuses.Add($"<color=#93C5FD>+{eq.defBonus} Thủ</color>");
            if (eq.atkBonus > 0) bonuses.Add($"<color=#FDBA74>+{eq.atkBonus} Công</color>");
            if (eq.speedBonus > 0) bonuses.Add($"<color=#86EFAC>+{eq.speedBonus} Tốc</color>");
            if (eq.maxStaminaBonus > 0) bonuses.Add($"<color=#38BDF8>+{eq.maxStaminaBonus} Thể lực</color>");
            if (eq.oreDropBonusPercent > 0) bonuses.Add($"<color=#FDE047>+{eq.oreDropBonusPercent}% Quặng</color>");
            if (eq.statusResistPercent > 0) bonuses.Add($"<color=#A7F3D0>+{eq.statusResistPercent}% Kháng</color>");
            if (bonuses.Count > 0) sb.AppendLine(string.Join("  •  ", bonuses));
        }
        else if (item.itemType == ItemData.ItemType.Tool)
        {
            sb.AppendLine($"<color=#FDE68A><b>Cấp {Mathf.Max(1, item.toolTier)}</b></color>   •   <color=#38BDF8><b>-{Mathf.Max(1, item.staminaCost)} Thể lực/lần</b></color>");
            if (item is ToolData td)
            {
                if ((item.toolType == ItemData.ToolType.Hoe || item.toolType == ItemData.ToolType.WateringCan) && item.toolTier >= 2)
                {
                    string areaLabel = item.toolTier == 2 ? "1x3 ô" : (item.toolTier == 3 ? "3x2 ô" : "3x3 ô");
                    sb.AppendLine($"<color=#FDE047>• Phạm vi: {areaLabel}</color>");
                }
                if (item.toolType == ItemData.ToolType.WateringCan)
                    sb.AppendLine($"<color=#7DD3FC>• Bình chứa: {td.GetEffectiveWaterCapacity()} nước</color>");
                if (td.bonusYieldChance > 0f)
                    sb.AppendLine($"<color=#86EFAC>• +{Mathf.RoundToInt(td.bonusYieldChance * 100)}% rơi thêm sản lượng</color>");
            }
        }
        else if (CampfireItem.IsCampfire(item))
        {
            sb.AppendLine("<color=#FDBA74><b>Nghỉ 1 lần</b></color>  •  Ăn, nấu ăn  •  Chỉ dùng trong hầm ngục");
        }
        else if (item is PlaceableItemData pl)
        {
            sb.AppendLine($"<color=#86EFAC><b>Sức chứa: {pl.chestSlotCapacity} ô</b></color>  •  Đặt trên mặt đất");
        }
        else if (item is FoodData fd)
        {
            int estStam = fd.staminaValue > 0 ? fd.staminaValue : Mathf.Max(10, (fd.hungerValue + fd.healthValue) / 2);
            sb.AppendLine($"<color=#FCA5A5>+{fd.healthValue} Máu</color>  •  <color=#FDE047>+{fd.hungerValue} No</color>  •  <color=#38BDF8>+{estStam} Thể lực</color>");
        }
        else
        {
            sb.AppendLine("<color=#CBD5E1>Nguyên liệu chế tạo.</color>");
        }

        return sb.ToString().TrimEnd();
    }

    private static string GetCategoryLabel(CraftingCategory c)
    {
        return c switch
        {
            CraftingCategory.Smelting => "Luyện Kim",
            CraftingCategory.Tools => "Công Cụ Nâng Cấp",
            CraftingCategory.Weapons => "Vũ Khí Chiến Đấu",
            CraftingCategory.Equipment => "Giáp & Phụ Kiện",
            CraftingCategory.Structures => "Công Trình & Rương",
            CraftingCategory.Support => "Vật Phẩm Hỗ Trợ",
            _ => "Chế Tạo"
        };
    }

    private static string GetRarityLabel(ItemData.ItemRarity r)
    {
        return r switch
        {
            ItemData.ItemRarity.Rare => "Hiếm",
            ItemData.ItemRarity.Epic => "Cực Hiếm",
            _ => "Thường"
        };
    }

    #region UI Helpers
    private TMP_FontAsset FindFont()
    {
        var existing = FindFirstObjectByType<TextMeshProUGUI>(FindObjectsInactive.Include);
        if (existing != null && existing.font != null) return existing.font;
        return TMP_Settings.defaultFontAsset;
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject go = CreateUIObject(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CreateButton(string name, Transform parent, string label, Color bgCol, Color textCol, float fontSize)
    {
        GameObject go = CreateUIObject(name, parent);
        Image img = go.AddComponent<Image>();
        ApplySpriteOrColor(img, "Btn_Wood_Normal", bgCol);
        if (img.sprite != null && img.type == Image.Type.Sliced)
        {
            img.pixelsPerUnitMultiplier = 1.6f;
        }

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        TextMeshProUGUI txt = CreateText("Label", go.transform, label, fontSize, FontStyles.Bold, textCol, TextAlignmentOptions.Center);
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.overflowMode = TextOverflowModes.Ellipsis;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 10f;
        txt.fontSizeMax = fontSize;
        RectTransform tRT = txt.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero;
        tRT.anchorMax = Vector2.one;
        tRT.offsetMin = new Vector2(14f, 4f);
        tRT.offsetMax = new Vector2(-14f, -4f);
        return btn;
    }

    private void ApplySpriteOrColor(Image img, string spriteName, Color fallbackColor)
    {
        if (img == null) return;
        Sprite sp = DungeonUIAssetHelper.FindSprite(spriteName);
        if (sp != null)
        {
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.color = fallbackColor == Color.white ? Color.white : Color.Lerp(Color.white, fallbackColor, 0.35f);
        }
        else
        {
            img.color = fallbackColor;
        }
    }
    #endregion
}
