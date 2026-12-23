using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Unified Wood + Parchment pixel-art modal UI for offering items to unlock a Floor Exit Portal
/// (ResourceOffering). Matches CraftingUI / ControlsGuideModal visual hierarchy.
/// </summary>
public class DungeonOfferingUI : MonoBehaviour
{
    public static DungeonOfferingUI Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    public bool IsOpen => overlayRoot != null && overlayRoot.activeSelf;

    private Canvas canvas;
    private GameObject overlayRoot;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI subtitleText;
    private Transform rowsContainer;
    private Button confirmButton;
    private TextMeshProUGUI confirmButtonText;
    private Button closeButton;

    private readonly List<GameObject> spawnedRows = new List<GameObject>();
    private int currentFloor;
    private ItemRequirement[] currentRequirements;
    private Action onConfirmedCallback;

    public static DungeonOfferingUI EnsureInstance()
    {
        if (Instance != null) return Instance;
        Instance = FindFirstObjectByType<DungeonOfferingUI>(FindObjectsInactive.Include);
        if (Instance == null && Application.isPlaying)
        {
            GameObject go = new GameObject("DungeonOfferingUICanvas");
            Instance = go.AddComponent<DungeonOfferingUI>();
        }
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildUIIfNeeded();
        if (overlayRoot != null) overlayRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UIEscapeManager.ConsumeEscape();
            Close();
        }
    }

    public void Open(int floorNumber, ItemRequirement[] requirements, Action onConfirmed)
    {
        BuildUIIfNeeded();
        UIEscapeManager.CloseAllModals(includeInventory: true, exceptModal: "DungeonOffering");

        currentFloor = floorNumber;
        currentRequirements = requirements;
        onConfirmedCallback = onConfirmed;

        if (titleText != null)
            titleText.text = $"LỄ VẬT MỞ CỔNG — TẦNG {floorNumber}";
        if (subtitleText != null)
            subtitleText.text = "Nộp đủ lễ vật để mở vĩnh viễn Cổng Qua Tầng.";

        RefreshRows();

        if (overlayRoot != null)
        {
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
        }
        UIEscapeManager.NotifyModalOpened("DungeonOffering");
    }

    public void Close()
    {
        if (overlayRoot != null) overlayRoot.SetActive(false);
        ItemTooltipUI.Instance?.Hide();
        UIEscapeManager.NotifyModalClosed("DungeonOffering");
    }

    private void RefreshRows()
    {
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null) Destroy(spawnedRows[i]);
        }
        spawnedRows.Clear();

        ItemContainer backpack = PlayerStats.Instance != null ? PlayerStats.Instance.itemContainer : GameSaveManager.GetBackpackContainer();
        bool allMet = true;

        if (currentRequirements != null)
        {
            for (int i = 0; i < currentRequirements.Length; i++)
            {
                ItemRequirement req = currentRequirements[i];
                if (req.item == null || req.amount <= 0) continue;

                int have = backpack != null ? backpack.GetItemCount(req.item) : 0;
                bool enough = have >= req.amount;
                if (!enough) allMet = false;

                CreateRequirementRow(req.item, have, req.amount, enough);
            }
        }

        if (confirmButton != null)
        {
            confirmButton.interactable = allMet;
            Image btnImg = confirmButton.GetComponent<Image>();
            if (btnImg != null)
            {
                btnImg.color = allMet
                    ? Color.Lerp(Color.white, new Color(0.24f, 0.56f, 0.30f, 1f), 0.32f)
                    : new Color(0.42f, 0.38f, 0.36f, 0.85f);
            }
        }

        if (confirmButtonText != null)
        {
            confirmButtonText.text = allMet ? "DÂNG LỄ VẬT" : "CHƯA ĐỦ LỄ VẬT";
            confirmButtonText.color = allMet ? new Color(1f, 0.96f, 0.86f) : new Color(0.78f, 0.74f, 0.70f);
        }
    }

    private void CreateRequirementRow(ItemData item, int have, int need, bool enough)
    {
        if (rowsContainer == null) return;

        GameObject rowGO = new GameObject($"OfferingRow_{item.name}", typeof(RectTransform));
        rowGO.transform.SetParent(rowsContainer, false);
        rowGO.GetComponent<RectTransform>().sizeDelta = new Vector2(540f, 62f);

        Image rowBg = rowGO.AddComponent<Image>();
        if (DungeonUIAssetHelper.ApplyCompSprite(rowBg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white))
        {
            rowBg.pixelsPerUnitMultiplier = 1.3f;
        }
        else
        {
            rowBg.color = new Color(0.22f, 0.16f, 0.12f, 0.96f);
        }

        // Hover tooltip for the required offering item
        EventTrigger trigger = rowGO.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => ItemTooltipUI.EnsureInstance()?.Show(item, rowGO.transform.position));
        trigger.triggers.Add(enter);
        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => ItemTooltipUI.Instance?.Hide());
        trigger.triggers.Add(exit);

        HorizontalLayoutGroup hlg = rowGO.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(20, 20, 8, 8);
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject slotGO = new GameObject("IconSlot", typeof(RectTransform));
        slotGO.transform.SetParent(rowGO.transform, false);
        slotGO.GetComponent<RectTransform>().sizeDelta = new Vector2(46f, 46f);
        Image slotBg = slotGO.AddComponent<Image>();
        Sprite slotSprite = DungeonUIAssetHelper.FindSprite(enough ? "Slot_Light_Selected" : "Slot_Light_Empty")
                         ?? DungeonUIAssetHelper.FindSprite("UI_Slot");
        if (slotSprite != null)
        {
            slotBg.sprite = slotSprite;
            slotBg.type = slotSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        }
        slotBg.color = Color.white;
        slotBg.raycastTarget = false;

        GameObject iconGO = new GameObject("Icon", typeof(RectTransform));
        iconGO.transform.SetParent(slotGO.transform, false);
        RectTransform iconRT = iconGO.GetComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0.12f, 0.12f);
        iconRT.anchorMax = new Vector2(0.88f, 0.88f);
        iconRT.offsetMin = Vector2.zero;
        iconRT.offsetMax = Vector2.zero;
        Image iconImg = iconGO.AddComponent<Image>();
        iconImg.sprite = item.itemIcon;
        iconImg.preserveAspect = true;
        iconImg.enabled = item.itemIcon != null;
        iconImg.raycastTarget = false;

        GameObject nameGO = new GameObject("Name", typeof(RectTransform));
        nameGO.transform.SetParent(rowGO.transform, false);
        nameGO.GetComponent<RectTransform>().sizeDelta = new Vector2(304f, 40f);
        TextMeshProUGUI nameTMP = nameGO.AddComponent<TextMeshProUGUI>();
        nameTMP.text = !string.IsNullOrEmpty(item.itemName) ? item.itemName : item.name;
        nameTMP.fontSize = 16.5f;
        nameTMP.fontStyle = FontStyles.Bold;
        nameTMP.color = new Color(1f, 0.94f, 0.82f);
        nameTMP.alignment = TextAlignmentOptions.MidlineLeft;
        nameTMP.enableAutoSizing = true;
        nameTMP.fontSizeMin = 12f;
        nameTMP.fontSizeMax = 16.5f;
        nameTMP.textWrappingMode = TextWrappingModes.NoWrap;
        nameTMP.overflowMode = TextOverflowModes.Ellipsis;
        nameTMP.raycastTarget = false;

        GameObject countGO = new GameObject("Count", typeof(RectTransform));
        countGO.transform.SetParent(rowGO.transform, false);
        countGO.GetComponent<RectTransform>().sizeDelta = new Vector2(118f, 40f);
        TextMeshProUGUI countTMP = countGO.AddComponent<TextMeshProUGUI>();
        countTMP.text = enough
            ? $"<color=#6EE7B7><b>{have} / {need}</b></color>"
            : $"<color=#FCA5A5><b>{have} / {need}</b></color>";
        countTMP.fontSize = 16f;
        countTMP.fontStyle = FontStyles.Bold;
        countTMP.alignment = TextAlignmentOptions.MidlineRight;
        countTMP.textWrappingMode = TextWrappingModes.NoWrap;
        countTMP.raycastTarget = false;

        spawnedRows.Add(rowGO);
    }

    private void OnConfirmClicked()
    {
        ItemContainer backpack = PlayerStats.Instance != null ? PlayerStats.Instance.itemContainer : GameSaveManager.GetBackpackContainer();
        if (backpack == null) return;

        if (currentRequirements != null)
        {
            for (int i = 0; i < currentRequirements.Length; i++)
            {
                var req = currentRequirements[i];
                if (req.item != null && req.amount > 0 && backpack.GetItemCount(req.item) < req.amount)
                {
                    RefreshRows();
                    return;
                }
            }

            for (int i = 0; i < currentRequirements.Length; i++)
            {
                var req = currentRequirements[i];
                if (req.item != null && req.amount > 0)
                {
                    backpack.RemoveItem(req.item, req.amount);
                }
            }
        }

        PlayerStats.Instance?.SaveBackpack(false);
        CurrentItemPanel.RefreshHotbar();
        Close();
        onConfirmedCallback?.Invoke();
    }

    private void BuildUIIfNeeded()
    {
        if (overlayRoot != null) return;

        canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;

        CanvasScaler cs = GetComponent<CanvasScaler>();
        if (cs == null) cs = gameObject.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;
        if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

        overlayRoot = new GameObject("OfferingOverlay", typeof(RectTransform));
        overlayRoot.transform.SetParent(transform, false);
        StretchFull(overlayRoot.GetComponent<RectTransform>(), 0f, 0f);
        Image ovImg = overlayRoot.AddComponent<Image>();
        ovImg.color = new Color(0.03f, 0.03f, 0.05f, 0.75f);

        GameObject win = new GameObject("OfferingWindow", typeof(RectTransform));
        win.transform.SetParent(overlayRoot.transform, false);
        RectTransform winRT = win.GetComponent<RectTransform>();
        winRT.anchorMin = new Vector2(0.5f, 0.5f);
        winRT.anchorMax = new Vector2(0.5f, 0.5f);
        winRT.pivot = new Vector2(0.5f, 0.5f);
        winRT.sizeDelta = new Vector2(640f, 470f);
        Image winBg = win.AddComponent<Image>();
        if (!DungeonUIAssetHelper.ApplyCompSprite(winBg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white))
        {
            winBg.color = new Color(0.16f, 0.11f, 0.08f, 0.98f);
        }

        // Inner Parchment Bed (matching CraftingUI & ControlsGuideModal)
        GameObject inner = new GameObject("InnerBed", typeof(RectTransform));
        inner.transform.SetParent(win.transform, false);
        StretchFull(inner.GetComponent<RectTransform>(), 18f, 18f);
        Image innerBg = inner.AddComponent<Image>();
        if (!DungeonUIAssetHelper.ApplyCompSprite(innerBg, "Panel_Parchment_9Slice", sliced: true, tint: Color.white))
        {
            innerBg.color = new Color(0.92f, 0.86f, 0.74f, 1f);
        }

        // Header Bar Plaque + Btn_CloseX
        GameObject headerGO = new GameObject("HeaderBar", typeof(RectTransform));
        headerGO.transform.SetParent(inner.transform, false);
        RectTransform hRT = headerGO.GetComponent<RectTransform>();
        hRT.anchorMin = new Vector2(0f, 1f);
        hRT.anchorMax = new Vector2(1f, 1f);
        hRT.pivot = new Vector2(0.5f, 1f);
        hRT.anchoredPosition = new Vector2(0f, -10f);
        hRT.sizeDelta = new Vector2(-24f, 52f);
        Image hBg = headerGO.AddComponent<Image>();
        DungeonUIAssetHelper.ApplyCompSprite(hBg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white);

        GameObject titleGO = new GameObject("Title", typeof(RectTransform));
        titleGO.transform.SetParent(headerGO.transform, false);
        RectTransform tRT = titleGO.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero;
        tRT.anchorMax = Vector2.one;
        tRT.offsetMin = new Vector2(20f, 4f);
        tRT.offsetMax = new Vector2(-56f, -4f);
        titleText = titleGO.AddComponent<TextMeshProUGUI>();
        titleText.fontSize = 20f;
        titleText.enableAutoSizing = true;
        titleText.fontSizeMin = 14f;
        titleText.fontSizeMax = 20f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = new Color(1f, 0.92f, 0.70f);
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        titleText.raycastTarget = false;

        GameObject xBtnGO = new GameObject("TopCloseBtn", typeof(RectTransform));
        xBtnGO.transform.SetParent(headerGO.transform, false);
        RectTransform xRT = xBtnGO.GetComponent<RectTransform>();
        xRT.anchorMin = new Vector2(1f, 0.5f);
        xRT.anchorMax = new Vector2(1f, 0.5f);
        xRT.anchoredPosition = new Vector2(-26f, 0f);
        xRT.sizeDelta = new Vector2(34f, 34f);
        Image xImg = xBtnGO.AddComponent<Image>();
        Button xBtn = xBtnGO.AddComponent<Button>();
        Sprite closeX = DungeonUIAssetHelper.FindSprite("Btn_CloseX");
        if (closeX != null)
        {
            xImg.sprite = closeX;
            xImg.type = Image.Type.Simple;
            xImg.color = Color.white;
            xBtn.targetGraphic = xImg;
        }
        else
        {
            DungeonUIAssetHelper.StyleButton(xBtn, xImg, new Color(0.60f, 0.18f, 0.16f));
        }
        xBtn.onClick.AddListener(Close);

        // Subtitle on Parchment
        GameObject subGO = new GameObject("Subtitle", typeof(RectTransform));
        subGO.transform.SetParent(inner.transform, false);
        RectTransform sRT = subGO.GetComponent<RectTransform>();
        sRT.anchorMin = new Vector2(0f, 1f);
        sRT.anchorMax = new Vector2(1f, 1f);
        sRT.pivot = new Vector2(0.5f, 1f);
        sRT.anchoredPosition = new Vector2(0f, -68f);
        sRT.sizeDelta = new Vector2(-40f, 28f);
        subtitleText = subGO.AddComponent<TextMeshProUGUI>();
        subtitleText.fontSize = 14.5f;
        subtitleText.fontStyle = FontStyles.Italic;
        subtitleText.color = new Color(0.24f, 0.14f, 0.06f);
        subtitleText.alignment = TextAlignmentOptions.Center;
        subtitleText.raycastTarget = false;

        // Rows container
        GameObject rowsGO = new GameObject("RowsContainer", typeof(RectTransform));
        rowsGO.transform.SetParent(inner.transform, false);
        RectTransform rRT = rowsGO.GetComponent<RectTransform>();
        rRT.anchorMin = new Vector2(0.5f, 0.5f);
        rRT.anchorMax = new Vector2(0.5f, 0.5f);
        rRT.pivot = new Vector2(0.5f, 0.5f);
        rRT.anchoredPosition = new Vector2(0f, -4f);
        rRT.sizeDelta = new Vector2(548f, 236f);
        VerticalLayoutGroup vlg = rowsGO.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 10f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;
        rowsContainer = rowsGO.transform;

        // Footer Buttons
        GameObject footerGO = new GameObject("FooterButtons", typeof(RectTransform));
        footerGO.transform.SetParent(inner.transform, false);
        RectTransform fRT = footerGO.GetComponent<RectTransform>();
        fRT.anchorMin = new Vector2(0.5f, 0f);
        fRT.anchorMax = new Vector2(0.5f, 0f);
        fRT.pivot = new Vector2(0.5f, 0f);
        fRT.anchoredPosition = new Vector2(0f, 14f);
        fRT.sizeDelta = new Vector2(548f, 50f);
        HorizontalLayoutGroup fhlg = footerGO.AddComponent<HorizontalLayoutGroup>();
        fhlg.spacing = 16f;
        fhlg.childAlignment = TextAnchor.MiddleCenter;
        fhlg.childControlWidth = false;
        fhlg.childControlHeight = false;

        confirmButton = CreateFooterButton(footerGO.transform, "ConfirmButton", 340f, 46f, new Color(0.24f, 0.56f, 0.30f, 1f), out confirmButtonText);
        confirmButton.onClick.AddListener(OnConfirmClicked);

        closeButton = CreateFooterButton(footerGO.transform, "CloseButton", 168f, 46f, new Color(0.52f, 0.22f, 0.18f, 1f), out TextMeshProUGUI closeTmp);
        closeTmp.text = "ĐÓNG [ESC]";
        closeButton.onClick.AddListener(Close);
    }

    private static Button CreateFooterButton(Transform parent, string name, float w, float h, Color tint, out TextMeshProUGUI label)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
        Image img = go.AddComponent<Image>();
        Button btn = go.AddComponent<Button>();
        Sprite woodSp = DungeonUIAssetHelper.FindSprite("Btn_Wood_Normal");
        if (woodSp != null)
        {
            img.sprite = woodSp;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.6f;
            img.color = Color.Lerp(Color.white, tint, 0.32f);
            btn.targetGraphic = img;
            UIButtonHoverGlow.Ensure(btn)?.SetOriginalColor(img.color);
        }
        else
        {
            DungeonUIAssetHelper.StyleButton(btn, img, tint);
        }

        GameObject txtGO = new GameObject("Label", typeof(RectTransform));
        txtGO.transform.SetParent(go.transform, false);
        StretchFull(txtGO.GetComponent<RectTransform>(), 16f, 4f);
        label = txtGO.AddComponent<TextMeshProUGUI>();
        label.fontSize = 15f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 11f;
        label.fontSizeMax = 15f;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return btn;
    }

    private static void StretchFull(RectTransform rt, float padX, float padY)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }
}
