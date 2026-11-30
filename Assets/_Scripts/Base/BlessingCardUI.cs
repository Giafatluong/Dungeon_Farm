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

    // Runtime-constructed glow & active badge elements
    private static Sprite _outerGlowFrameSprite;
    private static Sprite _crispBorderSprite;
    private static Sprite _badgePillSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _outerGlowFrameSprite = null;
        _crispBorderSprite = null;
        _badgePillSprite = null;
    }

    private Image outerGlowImage;
    private GameObject activeBadgeGO;
    private Image activeBadgeBg;
    private Outline activeBadgeOutline;
    private TextMeshProUGUI activeBadgeText;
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
        if (transform.localScale != targetScale)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * SCALE_SPEED);
            if (Vector3.Distance(transform.localScale, targetScale) < 0.002f)
            {
                transform.localScale = targetScale;
            }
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
            // If cardBackground does not have a sprite yet, assign matching blessing sprite
            if (cardBackground.sprite == null)
            {
                Sprite cardSprite = GetBlessingCardSprite(blessingType);
                if (cardSprite != null)
                {
                    cardBackground.sprite = cardSprite;
                }
            }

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

        // 3. Ensure Outer Glow & Crisp Border Highlight layers
        Transform outerTr = transform.Find("Card_OuterGlow");
        if (outerTr == null)
        {
            GameObject outerGO = new GameObject("Card_OuterGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            outerGO.layer = gameObject.layer;
            outerGO.transform.SetParent(transform, false);
            outerTr = outerGO.transform;
        }
        if (outerTr is RectTransform outerRT)
        {
            outerRT.anchorMin = Vector2.zero;
            outerRT.anchorMax = Vector2.one;
            outerRT.pivot = new Vector2(0.5f, 0.5f);
            outerRT.offsetMin = new Vector2(-10f, -10f);
            outerRT.offsetMax = new Vector2(10f, 10f);
        }
        outerGlowImage = outerTr.GetComponent<Image>();
        if (outerGlowImage != null)
        {
            outerGlowImage.sprite = GetOuterGlowFrameSprite();
            outerGlowImage.type = Image.Type.Sliced;
            outerGlowImage.raycastTarget = false;
        }

        Transform borderTr = transform.Find("Card_Border_Highlight");
        if (borderTr == null)
        {
            GameObject borderGO = new GameObject("Card_Border_Highlight", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderGO.layer = gameObject.layer;
            borderGO.transform.SetParent(transform, false);
            borderTr = borderGO.transform;
        }
        if (borderTr is RectTransform borderRT)
        {
            borderRT.anchorMin = Vector2.zero;
            borderRT.anchorMax = Vector2.one;
            borderRT.pivot = new Vector2(0.5f, 0.5f);
            borderRT.offsetMin = new Vector2(-3f, -3f);
            borderRT.offsetMax = new Vector2(3f, 3f);
        }
        borderTr.SetAsLastSibling();
        if (borderHighlight == null) borderHighlight = borderTr.GetComponent<Image>();
        if (borderOutline == null) borderOutline = borderTr.GetComponent<Outline>();
        if (borderHighlight != null)
        {
            if (borderHighlight.sprite == null) borderHighlight.sprite = GetCrispBorderSprite();
            borderHighlight.type = Image.Type.Sliced;
            borderHighlight.raycastTarget = false;
        }

        // 4. Ensure floating "★ ĐANG CHỌN ★" badge with glowing text outline
        Transform badgeTr = transform.Find("Card_ActiveBadge");
        if (badgeTr == null)
        {
            GameObject badgeGO = new GameObject("Card_ActiveBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            badgeGO.layer = gameObject.layer;
            badgeGO.transform.SetParent(transform, false);
            badgeTr = badgeGO.transform;

            GameObject badgeTextGO = new GameObject("BadgeText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            badgeTextGO.layer = gameObject.layer;
            badgeTextGO.transform.SetParent(badgeTr, false);
        }
        activeBadgeGO = badgeTr.gameObject;
        badgeTr.SetAsLastSibling();
        if (badgeTr is RectTransform badgeRT)
        {
            badgeRT.anchorMin = new Vector2(0.5f, 1f);
            badgeRT.anchorMax = new Vector2(0.5f, 1f);
            badgeRT.pivot = new Vector2(0.5f, 0.5f);
            badgeRT.anchoredPosition = new Vector2(0f, 2f);
            badgeRT.sizeDelta = new Vector2(158f, 28f);
        }

        activeBadgeBg = activeBadgeGO.GetComponent<Image>();
        if (activeBadgeBg != null)
        {
            activeBadgeBg.sprite = GetBadgePillSprite();
            activeBadgeBg.type = Image.Type.Sliced;
            activeBadgeBg.color = new Color(0.14f, 0.08f, 0.03f, 0.96f);
            activeBadgeBg.raycastTarget = false;
        }

        activeBadgeOutline = activeBadgeGO.GetComponent<Outline>();
        if (activeBadgeOutline != null)
        {
            activeBadgeOutline.effectColor = ColorActiveBorder;
            activeBadgeOutline.effectDistance = new Vector2(2f, -2f);
        }

        Transform badgeTextTr = badgeTr.Find("BadgeText");
        if (badgeTextTr is RectTransform badgeTextRT)
        {
            badgeTextRT.anchorMin = Vector2.zero;
            badgeTextRT.anchorMax = Vector2.one;
            badgeTextRT.offsetMin = new Vector2(6f, 0f);
            badgeTextRT.offsetMax = new Vector2(-6f, 0f);
        }
        activeBadgeText = badgeTextTr != null ? badgeTextTr.GetComponent<TextMeshProUGUI>() : null;
        if (activeBadgeText != null)
        {
            TMP_FontAsset targetFont = (titleText != null && titleText.font != null)
                ? titleText.font
                : (StatueUI.Instance != null ? StatueUI.Instance.GetDefaultFont() : TMP_Settings.defaultFontAsset);
            if (targetFont != null) activeBadgeText.font = targetFont;

            activeBadgeText.text = "★ ĐANG CHỌN ★";
            activeBadgeText.fontSize = 13f;
            activeBadgeText.fontStyle = FontStyles.Bold;
            activeBadgeText.alignment = TextAlignmentOptions.Center;
            activeBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            activeBadgeText.raycastTarget = false;
            activeBadgeText.color = new Color(1f, 0.97f, 0.80f, 1f);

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

    private static Sprite GetOuterGlowFrameSprite()
    {
        if (_outerGlowFrameSprite != null) return _outerGlowFrameSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float half = (size - 1) * 0.5f;
        const float boxHalf = 22f;
        const float cornerR = 6f;

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - half);
                float dy = Mathf.Abs(y - half);
                float qx = Mathf.Max(0f, dx - (boxHalf - cornerR));
                float qy = Mathf.Max(0f, dy - (boxHalf - cornerR));
                float sdf = Mathf.Sqrt(qx * qx + qy * qy) - cornerR;

                float a = 0f;
                if (sdf >= 0f && sdf <= 9.5f)
                {
                    a = Mathf.Pow(1f - Mathf.Clamp01(sdf / 9.5f), 1.6f);
                }
                else if (sdf < 0f && sdf >= -2f)
                {
                    a = Mathf.Clamp01(1f + sdf * 0.5f);
                }
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        _outerGlowFrameSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(22f, 22f, 22f, 22f)
        );
        return _outerGlowFrameSprite;
    }

    private static Sprite GetCrispBorderSprite()
    {
        if (_crispBorderSprite != null) return _crispBorderSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float half = (size - 1) * 0.5f;
        const float outerHalf = 30.5f;
        const float outerR = 7f;
        const float innerHalf = 26.5f;
        const float innerR = 5f;

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - half);
                float dy = Mathf.Abs(y - half);

                float oqx = Mathf.Max(0f, dx - (outerHalf - outerR));
                float oqy = Mathf.Max(0f, dy - (outerHalf - outerR));
                float sdfOuter = Mathf.Sqrt(oqx * oqx + oqy * oqy) - outerR;

                float iqx = Mathf.Max(0f, dx - (innerHalf - innerR));
                float iqy = Mathf.Max(0f, dy - (innerHalf - innerR));
                float sdfInner = Mathf.Sqrt(iqx * iqx + iqy * iqy) - innerR;

                float a = Mathf.Clamp01(1f - sdfOuter) * Mathf.Clamp01(sdfInner + 1f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        _crispBorderSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(16f, 16f, 16f, 16f)
        );
        return _crispBorderSprite;
    }

    private static Sprite GetBadgePillSprite()
    {
        if (_badgePillSprite != null) return _badgePillSprite;

        const int w = 32;
        const int h = 16;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float radius = (h - 1) * 0.5f;
        float cy = radius;
        float minCx = radius;
        float maxCx = (w - 1) - radius;

        Color32[] pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float cx = Mathf.Clamp(x, minCx, maxCx);
                float dist = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                float a = Mathf.Clamp01(radius - dist + 0.5f);
                pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        _badgePillSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, w, h),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(8f, 0f, 8f, 0f)
        );
        return _badgePillSprite;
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
        if (cardBackground != null && cardBackground.sprite == null)
        {
            Sprite sp = GetBlessingCardSprite(blessingType);
            if (sp != null) cardBackground.sprite = sp;
        }

        // Title text (if element exists)
        if (titleText != null)
        {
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

    /// <summary>
    /// Maps each BlessingType to its corresponding handcrafted Figma GOTY Card Artwork.
    /// </summary>
    public static Sprite GetBlessingArtwork(BlessingType type)
    {
        string path = type switch
        {
            BlessingType.KeepLootOnDefeat => "UI_Cards/Artworks/Art_01_NatureShield",
            BlessingType.RawVitality      => "UI_Cards/Artworks/Art_02_AncientRoots",
            BlessingType.SwiftMomentum   => "UI_Cards/Artworks/Art_05_SwiftnessBoots",
            BlessingType.BastionStrike    => "UI_Cards/Artworks/Art_03_RustedShield_PureInner",
            BlessingType.BitterDecay      => "UI_Cards/Artworks/Art_03_CursedApple",
            BlessingType.StarvingFury     => "UI_Cards/Artworks/Art_06_FlamingPumpkin",
            BlessingType.GluttonousAegis  => "UI_Cards/Artworks/Art_02_ThornPumpkin_PureInner",
            BlessingType.EndlessFeast     => "UI_Cards/Artworks/Art_04_HarvestBasket",
            _                             => "UI_Cards/Artworks/Art_01_NatureShield"
        };
        return Resources.Load<Sprite>(path);
    }

    /// <summary>
    /// Maps each BlessingType to its corresponding Elemental Jewel Crest.
    /// </summary>
    public static Sprite GetBlessingGem(BlessingType type)
    {
        string path = type switch
        {
            BlessingType.KeepLootOnDefeat => "UI_Cards/Gems/Gem_01_Emerald_Nature",
            BlessingType.RawVitality      => "UI_Cards/Gems/Gem_02_Jade_Earth",
            BlessingType.SwiftMomentum   => "UI_Cards/Gems/Gem_05_Sapphire_Wind",
            BlessingType.BastionStrike    => "UI_Cards/Gems/Gem_02_Jade_Earth",
            BlessingType.BitterDecay      => "UI_Cards/Gems/Gem_03_Amethyst_Void",
            BlessingType.StarvingFury     => "UI_Cards/Gems/Gem_06_Amber_Fire",
            BlessingType.GluttonousAegis  => "UI_Cards/Gems/Gem_04_Topaz_Bounty",
            BlessingType.EndlessFeast     => "UI_Cards/Gems/Gem_04_Topaz_Bounty",
            _                             => "UI_Cards/Gems/Gem_01_Emerald_Nature"
        };
        return Resources.Load<Sprite>(path);
    }
}