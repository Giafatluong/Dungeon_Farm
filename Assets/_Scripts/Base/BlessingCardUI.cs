using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Individual Blessing / Build Path Card in the Statue Blessing Selection Modal.
/// Fully styled using Figma GOTY Card Assets:
/// - Ornate Tarot Frame Base & Cutout Frame (Aspect Ratio ~ 0.70 matching 687 x 1024)
/// - Handcrafted Element Artworks (Nature, Earth, Void, Bounty, Wind, Fire)
/// - Parchment Title Ribbon & Element Crest Gem
/// - Parchment Description Panel
/// - Interactive Hover Scale & Highlight Border (no select button needed)
/// - Distinct Radiant Gold Border when Activated
/// - Free Blessing Switching anytime
/// </summary>
public class BlessingCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Blessing Type")]
    public BlessingType blessingType;

    [Header("Figma GOTY Card Elements")]
    public Image cardBackground;
    public Image artworkImage;
    public Image frameCutout;
    public Image titleRibbon;
    public Image gemImage;
    public Image descriptionPanel;

    [Header("Text & Controls")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descText;

    [Header("Select Button (Legacy / Hidden)")]
    public Button selectButton;
    public Image selectButtonBackground;
    public TextMeshProUGUI selectButtonText;

    [Header("Hover & Selection Visuals")]
    public Image borderHighlight;
    public Outline borderOutline;
    public Outline cardOutline;

    [Header("Legacy Fallbacks")]
    public Image iconImage;
    public TextMeshProUGUI iconText;

    private Canvas cardCanvas;
    private GraphicRaycaster cardRaycaster;

    private bool isHovered = false;
    private bool isCurrentActive = false;
    private bool isUnlocked = false;

    private Vector3 defaultScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;
    private const float HOVER_SCALE = 1.06f;
    private const float SCALE_SPEED = 18f;

    // Theme Colors
    private static readonly Color ColorHoverHighlight = new Color(0.12f, 0.90f, 1.0f, 1.0f);     // Bioluminescent Cyan
    private static readonly Color ColorHoverOutline   = new Color(0.02f, 0.35f, 0.50f, 0.90f);    // Deep Cyan Glow
    private static readonly Color ColorActiveBorder   = new Color(1.00f, 0.82f, 0.15f, 1.0f);     // Radiant Sunlight Gold
    private static readonly Color ColorActiveOutline  = new Color(0.70f, 0.40f, 0.05f, 0.95f);    // Warm Gold Shadow
    private static readonly Color ColorActiveHovered  = new Color(1.00f, 0.93f, 0.45f, 1.0f);     // Super Radiant Gold
    private static readonly Color ColorLockedHover    = new Color(0.85f, 0.35f, 0.35f, 0.85f);    // Muted Red/Slate Warning
    private static readonly Color ColorLockedOutline  = new Color(0.20f, 0.08f, 0.08f, 0.80f);

    private System.Action<BlessingType> onSelectCallback;

    [Header("Scene-Authored Glow & Active Badge")]
    [SerializeField] private Image outerGlowImage;
    [SerializeField] private GameObject activeBadgeGO;
    [SerializeField] private Image activeBadgeBg;
    [SerializeField] private Outline activeBadgeOutline;
    [SerializeField] private TextMeshProUGUI activeBadgeText;
    private Material activeBadgeTextMat;
    private float selectionFlashTimer = 0f;
    private const float SELECTION_FLASH_DURATION = 0.5f;

    private void Awake()
    {
        defaultScale = transform.localScale;
        targetScale = defaultScale;
        EnsureFigmaCardStructure();
    }

    private void OnDisable()
    {
        isHovered = false;
        selectionFlashTimer = 0f;
        targetScale = defaultScale;
        transform.localScale = defaultScale;
        if (cardCanvas != null)
        {
            cardCanvas.overrideSorting = false;
        }
    }

    private void OnDestroy()
    {
        if (activeBadgeTextMat != null)
        {
            Destroy(activeBadgeTextMat);
            activeBadgeTextMat = null;
        }
    }

    private void Update()
    {
        Vector3 curScale = transform.localScale;
        if ((curScale - targetScale).sqrMagnitude > 0.000004f)
        {
            curScale = Vector3.Lerp(curScale, targetScale, Time.unscaledDeltaTime * SCALE_SPEED);
            if ((curScale - targetScale).sqrMagnitude <= 0.000004f)
            {
                curScale = targetScale;
            }
            transform.localScale = curScale;
        }
        else if (!isCurrentActive && !isHovered && selectionFlashTimer <= 0f)
        {
            return;
        }

        if (selectionFlashTimer > 0f)
        {
            selectionFlashTimer = Mathf.Max(0f, selectionFlashTimer - Time.unscaledDeltaTime);
        }

        if (isCurrentActive)
        {
            AnimateActiveGlow();
        }
        else if (isHovered && isUnlocked)
        {
            AnimateHoverGlow();
        }
    }

    public void PlaySelectionFlash()
    {
        selectionFlashTimer = SELECTION_FLASH_DURATION;
        transform.localScale = defaultScale * 1.09f;
        if (isCurrentActive)
        {
            AnimateActiveGlow();
        }
    }

    #region Pointer & Hover Interactions
    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        targetScale = defaultScale * (isUnlocked ? HOVER_SCALE : 1.03f);

        if (cardCanvas != null)
        {
            cardCanvas.overrideSorting = true;
            cardCanvas.sortingOrder = 38; // Float cleanly above StatueCanvas (32) and neighboring cards
        }

        UpdateBorderVisuals();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        targetScale = defaultScale;

        if (cardCanvas != null)
        {
            cardCanvas.overrideSorting = false;
        }

        UpdateBorderVisuals();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (!isUnlocked)
        {
            BlessingInfo info = BlessingDatabase.GetBlessingInfo(blessingType);
            string req = info != null && !string.IsNullOrEmpty(info.unlockRequirement) ? info.unlockRequirement : "Chưa đủ điều kiện";
            StatueUI.Instance?.SetFeedback($"<color=#FF7777>Phước lành này chưa mở khóa! (Yêu cầu: {req})</color>");
            return;
        }

        onSelectCallback?.Invoke(blessingType);
    }
    #endregion

    /// <summary>
    /// Constructs and validates the card layout on this card.
    /// Preserves the exact user-designed card sprite (e.g. from scene / project).
    /// </summary>
    private static readonly string[] RedundantLayerNames = {
        "Card_Artwork",
        "Card_Frame_Cutout",
        "Card_Description_Panel",
        "Center_Gem",
        "Card_Title_Ribbon",
        "Icon"
    };

    public void EnsureFigmaCardStructure()
    {
        // 1. Assign cardBackground Image component
        if (cardBackground == null) cardBackground = GetComponent<Image>();

        if (cardBackground != null)
        {
            // If cardBackground does not have a custom artwork yet, assign matching blessing sprite
            if (cardBackground.sprite == null || cardBackground.sprite.name == "Card_RewardBlessing_9Slice")
            {
                Sprite cardSprite = GetBlessingCardSprite(blessingType);
                if (cardSprite != null)
                {
                    cardBackground.sprite = cardSprite;
                }
            }

            if (titleText == null)
            {
                Transform titleTf = transform.Find("TitleText") ?? transform.Find("Title");
                if (titleTf != null) titleText = titleTf.GetComponent<TextMeshProUGUI>();
            }
            if (titleText != null) titleText.gameObject.SetActive(true);

            if (descText == null)
            {
                Transform descTf = transform.Find("DescText") ?? transform.Find("Description");
                if (descTf != null) descText = descTf.GetComponent<TextMeshProUGUI>();
            }
            if (descText != null) descText.gameObject.SetActive(true);

            cardBackground.type = Image.Type.Simple;
            cardBackground.preserveAspect = false;
            cardBackground.raycastTarget = true;
        }

        // Hide legacy redundant layers if present
        for (int i = 0; i < RedundantLayerNames.Length; i++)
        {
            Transform tr = transform.Find(RedundantLayerNames[i]);
            if (tr != null)
            {
                tr.gameObject.SetActive(false);
            }
        }

        // 2. Hide selection button per user instruction (clicking the card itself selects it)
        if (selectButton == null) selectButton = transform.Find("BtnSelect")?.GetComponent<Button>();
        if (selectButton == null) selectButton = GetComponentInChildren<Button>(true);
        if (selectButton != null)
        {
            selectButton.gameObject.SetActive(false);
        }

        // 3. Bind scene-authored Outer Glow & Crisp Border Highlight layers
        if (outerGlowImage == null)
        {
            Transform outerTr = transform.Find("Card_OuterGlow");
            if (outerTr != null) outerGlowImage = outerTr.GetComponent<Image>();
        }
        if (outerGlowImage != null)
        {
            outerGlowImage.type = Image.Type.Sliced;
            outerGlowImage.fillCenter = false;
            outerGlowImage.raycastTarget = false;
        }

        Transform borderTr = transform.Find("Card_Border_Highlight");
        if (borderHighlight == null && borderTr != null) borderHighlight = borderTr.GetComponent<Image>();
        if (borderOutline == null && borderTr != null) borderOutline = borderTr.GetComponent<Outline>();
        if (borderHighlight != null)
        {
            borderHighlight.type = Image.Type.Sliced;
            borderHighlight.fillCenter = false;
            borderHighlight.raycastTarget = false;
        }

        // 4. Bind scene-authored "★ ĐANG CHỌN ★" badge
        Transform badgeTr = activeBadgeGO != null ? activeBadgeGO.transform : transform.Find("Card_ActiveBadge");
        if (badgeTr != null)
        {
            activeBadgeGO = badgeTr.gameObject;
            if (activeBadgeBg == null) activeBadgeBg = activeBadgeGO.GetComponent<Image>();
            if (activeBadgeBg != null) activeBadgeBg.raycastTarget = false;

            if (activeBadgeOutline == null) activeBadgeOutline = activeBadgeGO.GetComponent<Outline>();
            if (activeBadgeOutline != null)
            {
                activeBadgeOutline.effectColor = ColorActiveBorder;
                activeBadgeOutline.effectDistance = new Vector2(2f, -2f);
            }

            if (activeBadgeText == null)
            {
                Transform badgeTextTr = badgeTr.Find("BadgeText");
                if (badgeTextTr != null) activeBadgeText = badgeTextTr.GetComponent<TextMeshProUGUI>();
            }
            if (activeBadgeText != null)
            {
                activeBadgeText.text = "★ ĐANG CHỌN ★";
                activeBadgeText.raycastTarget = false;

                if (activeBadgeTextMat == null && activeBadgeText.fontSharedMaterial != null)
                {
                    activeBadgeTextMat = new Material(activeBadgeText.fontSharedMaterial);
                    activeBadgeTextMat.hideFlags = HideFlags.HideAndDontSave;
                    activeBadgeTextMat.EnableKeyword(ShaderUtilities.Keyword_Outline);
                    activeBadgeTextMat.EnableKeyword(ShaderUtilities.Keyword_Glow);
                    if (activeBadgeTextMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                        activeBadgeTextMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.24f);
                    if (activeBadgeTextMat.HasProperty(ShaderUtilities.ID_OutlineColor))
                        activeBadgeTextMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(1f, 0.72f, 0.08f, 1f));
                    if (activeBadgeTextMat.HasProperty(ShaderUtilities.ID_GlowColor))
                        activeBadgeTextMat.SetColor(ShaderUtilities.ID_GlowColor, new Color(1f, 0.85f, 0.20f, 0.9f));
                    if (activeBadgeTextMat.HasProperty(ShaderUtilities.ID_GlowOuter))
                        activeBadgeTextMat.SetFloat(ShaderUtilities.ID_GlowOuter, 0.45f);
                    if (activeBadgeTextMat.HasProperty(ShaderUtilities.ID_GlowPower))
                        activeBadgeTextMat.SetFloat(ShaderUtilities.ID_GlowPower, 0.65f);
                    activeBadgeText.fontMaterial = activeBadgeTextMat;
                }
            }
            activeBadgeGO.SetActive(false);
        }

        // Card outer outline component on root card image (authored in scene)
        if (cardOutline == null) cardOutline = GetComponent<Outline>();
        if (cardOutline != null) cardOutline.enabled = false;

        // Nested Canvas & GraphicRaycaster for popping out above other grid items when hovered (authored in scene)
        if (cardCanvas == null) cardCanvas = GetComponent<Canvas>();
        if (cardRaycaster == null) cardRaycaster = GetComponent<GraphicRaycaster>();
        if (cardCanvas != null) cardCanvas.overrideSorting = false;
    }

    /// <summary>
    /// Updates border highlight and outline colors according to hover and active state.
    /// </summary>
    public void UpdateBorderVisuals()
    {
        if (isCurrentActive)
        {
            // ACTIVATED BLESSING: Radiant Sunlight Gold Border + Animated Glowing Text Badge
            if (outerGlowImage != null)
            {
                outerGlowImage.enabled = true;
            }

            if (borderHighlight != null)
            {
                borderHighlight.enabled = true;
                borderHighlight.color = isHovered ? ColorActiveHovered : ColorActiveBorder;
            }

            if (borderOutline != null)
            {
                borderOutline.enabled = true;
                borderOutline.effectColor = ColorActiveOutline;
            }

            if (cardOutline != null)
            {
                cardOutline.enabled = true;
                cardOutline.effectColor = isHovered ? new Color(1f, 0.88f, 0.25f, 0.95f) : new Color(1f, 0.75f, 0.10f, 0.85f);
                cardOutline.effectDistance = new Vector2(4.5f, -4.5f);
            }

            if (activeBadgeGO != null)
            {
                activeBadgeGO.SetActive(true);
            }

            AnimateActiveGlow();
        }
        else if (isHovered)
        {
            if (activeBadgeGO != null) activeBadgeGO.SetActive(false);

            // HOVERED: Luminous Highlight Border
            if (borderHighlight != null) borderHighlight.enabled = true;
            if (!isUnlocked)
            {
                if (outerGlowImage != null)
                {
                    outerGlowImage.enabled = true;
                    outerGlowImage.color = new Color(0.95f, 0.28f, 0.28f, 0.65f);
                    outerGlowImage.rectTransform.localScale = Vector3.one;
                }
                if (borderHighlight != null) borderHighlight.color = ColorLockedHover;
                if (borderOutline != null)
                {
                    borderOutline.enabled = true;
                    borderOutline.effectColor = ColorLockedOutline;
                }
                if (cardOutline != null)
                {
                    cardOutline.enabled = true;
                    cardOutline.effectColor = ColorLockedHover;
                    cardOutline.effectDistance = new Vector2(2f, -2f);
                }
            }
            else
            {
                if (outerGlowImage != null) outerGlowImage.enabled = true;
                if (borderHighlight != null) borderHighlight.color = ColorHoverHighlight;
                if (borderOutline != null)
                {
                    borderOutline.enabled = true;
                    borderOutline.effectColor = ColorHoverOutline;
                }
                if (cardOutline != null)
                {
                    cardOutline.enabled = true;
                    cardOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.85f);
                    cardOutline.effectDistance = new Vector2(3f, -3f);
                }
                AnimateHoverGlow();
            }
        }
        else
        {
            // INACTIVE & NOT HOVERED
            if (outerGlowImage != null)
            {
                outerGlowImage.enabled = false;
                outerGlowImage.rectTransform.localScale = Vector3.one;
            }
            if (borderHighlight != null) borderHighlight.enabled = false;
            if (borderOutline != null) borderOutline.enabled = false;
            if (cardOutline != null) cardOutline.enabled = false;
            if (activeBadgeGO != null) activeBadgeGO.SetActive(false);
        }
    }

    private void AnimateActiveGlow()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f);
        float flash = selectionFlashTimer > 0f ? (selectionFlashTimer / SELECTION_FLASH_DURATION) : 0f;

        if (outerGlowImage != null)
        {
            Color glowCol = Color.Lerp(new Color(1f, 0.76f, 0.14f, 1f), new Color(1f, 0.96f, 0.62f, 1f), Mathf.Clamp01(pulse * 0.75f + flash * 0.6f));
            glowCol.a = Mathf.Clamp01(Mathf.Lerp(0.50f, 0.95f, pulse) + flash * 0.25f);
            outerGlowImage.color = glowCol;
            float s = 1f + 0.018f * pulse + 0.03f * flash;
            outerGlowImage.rectTransform.localScale = new Vector3(s, s, 1f);
        }

        if (borderHighlight != null)
        {
            Color rimCol = Color.Lerp(ColorActiveBorder, Color.Lerp(ColorActiveHovered, Color.white, flash * 0.6f), Mathf.Clamp01(pulse + flash));
            borderHighlight.color = rimCol;
        }

        if (cardOutline != null)
        {
            Color outCol = Color.Lerp(new Color(1f, 0.74f, 0.10f, 0.82f), new Color(1f, 0.92f, 0.42f, 1f), Mathf.Clamp01(pulse + flash));
            cardOutline.effectColor = outCol;
            float dist = 4.5f + pulse * 1.2f;
            cardOutline.effectDistance = new Vector2(dist, -dist);
        }

        if (activeBadgeOutline != null)
        {
            activeBadgeOutline.effectColor = Color.Lerp(new Color(1f, 0.82f, 0.15f, 1f), new Color(1f, 0.97f, 0.72f, 1f), Mathf.Clamp01(pulse + flash));
            float bDist = 2f + pulse * 0.8f;
            activeBadgeOutline.effectDistance = new Vector2(bDist, -bDist);
        }

        if (activeBadgeText != null)
        {
            activeBadgeText.color = Color.Lerp(new Color(1f, 0.92f, 0.58f, 1f), new Color(1f, 1f, 0.92f, 1f), Mathf.Clamp01(pulse + flash));
            if (activeBadgeTextMat != null)
            {
                if (activeBadgeTextMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                    activeBadgeTextMat.SetFloat(ShaderUtilities.ID_OutlineWidth, Mathf.Clamp(Mathf.Lerp(0.20f, 0.32f, pulse) + flash * 0.08f, 0f, 0.5f));
                if (activeBadgeTextMat.HasProperty(ShaderUtilities.ID_OutlineColor))
                    activeBadgeTextMat.SetColor(ShaderUtilities.ID_OutlineColor, Color.Lerp(new Color(0.95f, 0.62f, 0.04f, 1f), new Color(1f, 0.90f, 0.35f, 1f), Mathf.Clamp01(pulse + flash)));
                if (activeBadgeTextMat.HasProperty(ShaderUtilities.ID_GlowPower))
                    activeBadgeTextMat.SetFloat(ShaderUtilities.ID_GlowPower, Mathf.Clamp01(Mathf.Lerp(0.45f, 0.95f, pulse) + flash * 0.25f));
            }
        }
    }

    private void AnimateHoverGlow()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
        if (outerGlowImage != null)
        {
            Color col = ColorHoverHighlight;
            col.a = Mathf.Lerp(0.35f, 0.70f, pulse);
            outerGlowImage.color = col;
            float s = 1f + 0.012f * pulse;
            outerGlowImage.rectTransform.localScale = new Vector3(s, s, 1f);
        }
        if (borderHighlight != null)
        {
            borderHighlight.color = Color.Lerp(new Color(0.10f, 0.82f, 0.96f, 0.85f), new Color(0.45f, 0.98f, 1f, 1f), pulse);
        }
    }

    /// <summary>
    /// Refreshes the visual state of this card based on player's unlock status and active blessing.
    /// </summary>
    public void UpdateVisuals(System.Action<BlessingType> onSelectAction)
    {
        EnsureFigmaCardStructure();
        onSelectCallback = onSelectAction;

        BlessingInfo info = BlessingDatabase.GetBlessingInfo(blessingType);
        if (info == null) return;

        string title = info.title;
        string desc = info.description;
        string req = info.unlockRequirement;

        isUnlocked = ProgressionManager.Instance != null && ProgressionManager.Instance.IsBlessingUnlocked(blessingType);
        isCurrentActive = isUnlocked && ProgressionManager.Instance != null && ProgressionManager.Instance.activeBlessing == blessingType;

        // Ensure full card sprite is applied (never overwrite an already assigned custom card sprite!)
        if (cardBackground != null && (cardBackground.sprite == null || cardBackground.sprite.name == "Card_RewardBlessing_9Slice"))
        {
            Sprite sp = GetBlessingCardSprite(blessingType);
            if (sp != null) cardBackground.sprite = sp;
        }

        // Title text (if element exists)
        if (titleText != null)
        {
            if (!titleText.gameObject.activeSelf) titleText.gameObject.SetActive(true);
            titleText.text = title;
        }

        // Description text (if element exists)
        if (descText != null)
        {
            if (!isUnlocked)
            {
                descText.text = $"{desc}\n<size=7.0><color=#9C3D00><b>Khóa:</b> {req}</color></size>";
            }
            else
            {
                descText.text = desc;
            }
        }

        // Visual Theming by State (Locked, Active, Available)
        if (!isUnlocked)
        {
            // Locked: Muted slate tone
            if (cardBackground != null) cardBackground.color = new Color(0.60f, 0.62f, 0.68f, 1f);
            if (titleText != null) titleText.color = new Color(0.38f, 0.22f, 0.20f);
            if (descText != null) descText.color = new Color(0.35f, 0.25f, 0.20f);
        }
        else if (isCurrentActive)
        {
            // Active: Sunlight Golden Glow
            if (cardBackground != null) cardBackground.color = Color.white;
            if (titleText != null) titleText.color = new Color(0.24f, 0.12f, 0.04f);
            if (descText != null) descText.color = new Color(0.24f, 0.14f, 0.06f);
        }
        else
        {
            // Available: Rich Full Color
            if (cardBackground != null) cardBackground.color = Color.white;
            if (titleText != null) titleText.color = new Color(0.24f, 0.12f, 0.04f);
            if (descText != null) descText.color = new Color(0.24f, 0.14f, 0.06f);
        }

        UpdateBorderVisuals();
    }

    /// <summary>
    /// Loads the custom blessing card sprite corresponding to this blessing type.
    /// </summary>
    public static Sprite GetBlessingCardSprite(BlessingType type)
    {
        // 1. Try Resources.Load with canonical resource paths
        string resPath = type switch
        {
            BlessingType.KeepLootOnDefeat => "BlessingCards/Card_KeepLootOnDefeat",
            BlessingType.BastionStrike    => "BlessingCards/Card_BastionStrike",
            BlessingType.SwiftMomentum   => "BlessingCards/Card_SwiftMomentum",
            BlessingType.StarvingFury     => "BlessingCards/Card_StarvingFury",
            BlessingType.GluttonousAegis  => "BlessingCards/Card_GluttonousAegis",
            BlessingType.EndlessFeast     => "BlessingCards/Card_EndlessFeast",
            BlessingType.BitterDecay      => "BlessingCards/Card_BitterDecay",
            BlessingType.RawVitality      => "BlessingCards/Card_RawVitality",
            _                             => null
        };
        if (!string.IsNullOrEmpty(resPath))
        {
            Sprite sp = Resources.Load<Sprite>(resPath);
            if (sp != null) return sp;
        }

        // 2. In Unity Editor, load directly from Assets/_Assets/Assets/
#if UNITY_EDITOR
        string vnPath = type switch
        {
            BlessingType.KeepLootOnDefeat => "Assets/_Assets/Assets/Bảo hộ thần thánh.png",
            BlessingType.BastionStrike    => "Assets/_Assets/Assets/Thế thủ kiên cố.png",
            BlessingType.SwiftMomentum   => "Assets/_Assets/Assets/Đà Nhanh nhẹn.png",
            BlessingType.StarvingFury     => "Assets/_Assets/Assets/Cơn đói cuồng nộ.png",
            BlessingType.GluttonousAegis  => "Assets/_Assets/Assets/Khiên phàm ăn.png",
            BlessingType.EndlessFeast     => "Assets/_Assets/Assets/đại tiệc vô tận.png",
            BlessingType.BitterDecay      => "Assets/_Assets/Assets/Ăn mòn.png",
            BlessingType.RawVitality      => "Assets/_Assets/Assets/SInh khí nguyên bản.png",
            _                             => null
        };
        if (!string.IsNullOrEmpty(vnPath))
        {
            Sprite sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(vnPath);
            if (sp != null) return sp;
        }
#endif
        if (RuntimeAssetRegistry.Instance != null)
        {
            string vnName = type switch
            {
                BlessingType.KeepLootOnDefeat => "Bảo hộ thần thánh",
                BlessingType.BastionStrike    => "Thế thủ kiên cố",
                BlessingType.SwiftMomentum    => "Đà Nhanh nhẹn",
                BlessingType.StarvingFury     => "Cơn đói cuồng nộ",
                BlessingType.GluttonousAegis  => "Khiên phàm ăn",
                BlessingType.EndlessFeast     => "đại tiệc vô tận",
                BlessingType.BitterDecay      => "Ăn mòn",
                BlessingType.RawVitality      => "SInh khí nguyên bản",
                _                             => null
            };
            if (!string.IsNullOrEmpty(vnName))
            {
                Sprite sp = RuntimeAssetRegistry.Instance.FindSprite(vnName);
                if (sp != null) return sp;
            }
        }

        return null;
    }
}