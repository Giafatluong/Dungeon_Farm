using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Universal high-visibility UI component for buttons and interactive controls:
/// - Crisp golden outline on hover (and genuine keyboard navigation, never stuck after mouse clicks).
/// - Luminance-aware text & surface illumination on hover, solid tactile press feedback, and readable disabled state.
/// - Automatic runtime tracking of Selectable.IsInteractable() and external color updates.
/// - Smooth tactile scale feedback using unscaledDeltaTime for pause safety.
/// </summary>
[DisallowMultipleComponent]
public class UIButtonHoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [Header("Outline Configuration")]
    [SerializeField] private Outline outline;
    [SerializeField] private Color hoverOutlineColor = new Color(1.0f, 0.90f, 0.35f, 0.95f);
    [SerializeField] private Vector2 outlineDistance = new Vector2(2f, -2f);

    [Header("Scale Animation")]
    [SerializeField] private bool enableScaleEffect = true;
    [SerializeField] private float hoverScale = 1.025f;
    [SerializeField] private float pressScale = 0.975f;
    [SerializeField] private float scaleSpeed = 18f;

    [Header("Text Configuration")]
    [SerializeField] private TextMeshProUGUI buttonText;
    [SerializeField] private Color hoverTextColor = new Color(1.0f, 0.95f, 0.50f, 1.0f);

    private Selectable selectable;
    private Graphic buttonGraphic;
    private Image buttonImage;
    private Color originalColor = Color.white;
    private bool hasOriginalColor = false;
    private Color originalTextColor = Color.white;
    private bool hasOriginalTextColor = false;

    private Color lastAppliedGraphicColor;
    private bool hasAppliedGraphicColor = false;
    private Color lastAppliedTextColor;
    private bool hasAppliedTextColor = false;

    private Vector3 defaultScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;
    private bool hasDefaultScale = false;

    private bool isHovered = false;
    private bool isPressed = false;
    private bool isSelected = false;
    private bool pointerDownOnSelf = false;
    private bool lastInteractable = true;
    private bool isAnimatingScale = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoRegisterSceneButtons()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AttachToAllButtons();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachToAllButtons();
    }

    /// <summary>
    /// Scans and attaches UIButtonHoverGlow to all active and inactive Buttons in current scenes.
    /// </summary>
    public static void AttachToAllButtons()
    {
        Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Button b in buttons)
        {
            if (b != null) Ensure(b);
        }
    }

    /// <summary>
    /// Ensures a button has UIButtonHoverGlow attached and initialized.
    /// </summary>
    public static UIButtonHoverGlow Ensure(Button btn)
    {
        if (btn == null || !btn.enabled) return null;
        if (btn.GetComponent<InventoryButton>() != null) return null;
        if (btn.GetComponent<Graphic>() == null && btn.targetGraphic == null) return null;

        UIButtonHoverGlow glow = btn.GetComponent<UIButtonHoverGlow>();
        if (glow == null)
        {
            glow = btn.gameObject.AddComponent<UIButtonHoverGlow>();
        }
        else
        {
            glow.Initialize();
        }
        return glow;
    }

    private void Awake()
    {
        CaptureDefaultScale();
        Initialize();
    }

    private void CaptureDefaultScale()
    {
        if (hasDefaultScale) return;
        defaultScale = transform.localScale.sqrMagnitude < 0.0001f ? Vector3.one : transform.localScale;
        targetScale = defaultScale;
        hasDefaultScale = true;
    }

    public void Initialize()
    {
        CaptureDefaultScale();

        selectable = GetComponent<Selectable>();
        if (selectable is Behaviour selBehaviour && !selBehaviour.enabled)
        {
            enabled = false;
            return;
        }
        buttonGraphic = (selectable != null && selectable.targetGraphic != null)
            ? selectable.targetGraphic
            : GetComponent<Graphic>();
        buttonImage = buttonGraphic as Image;

        if (buttonGraphic != null && !hasOriginalColor)
        {
            originalColor = buttonGraphic.color;
            hasOriginalColor = true;
        }

        if (buttonText == null)
        {
            buttonText = ResolveButtonLabel();
        }
        if (buttonText != null && !hasOriginalTextColor)
        {
            originalTextColor = buttonText.color;
            hasOriginalTextColor = true;
        }

        if (selectable != null)
        {
            selectable.transition = Selectable.Transition.None;
            selectable.spriteState = default;
        }

        if (buttonImage != null)
        {
            buttonImage.preserveAspect = false;
        }

        if (outline == null && buttonGraphic != null)
        {
            outline = buttonGraphic.GetComponent<Outline>();
            if (outline == null)
            {
                outline = buttonGraphic.gameObject.AddComponent<Outline>();
            }
        }

        if (outline != null)
        {
            outline.effectDistance = GetClampedOutlineDistance();
            outline.useGraphicAlpha = true;
            outline.enabled = false;
        }

        lastInteractable = IsButtonInteractable();
        UpdateVisual();
    }

    private TextMeshProUGUI ResolveButtonLabel()
    {
        Transform named = transform.Find("Text")
            ?? transform.Find("Text (TMP)")
            ?? transform.Find("Label")
            ?? transform.Find("Title");
        if (named != null)
        {
            TextMeshProUGUI namedTmp = named.GetComponent<TextMeshProUGUI>();
            if (namedTmp != null) return namedTmp;
        }

        TextMeshProUGUI[] tmps = GetComponentsInChildren<TextMeshProUGUI>(true);
        if (tmps != null && tmps.Length == 1)
        {
            return tmps[0];
        }
        return null;
    }

    private Vector2 GetClampedOutlineDistance()
    {
        return new Vector2(
            Mathf.Clamp(outlineDistance.x, -2f, 2f),
            Mathf.Clamp(outlineDistance.y, -2f, 2f)
        );
    }

    private bool IsButtonInteractable()
    {
        return selectable == null || selectable.IsInteractable();
    }

    private void OnEnable()
    {
        CaptureDefaultScale();
        isHovered = false;
        isPressed = false;
        isSelected = false;
        pointerDownOnSelf = false;
        isAnimatingScale = false;
        targetScale = defaultScale;
        transform.localScale = defaultScale;

        if (selectable == null || buttonGraphic == null)
        {
            Initialize();
            return;
        }

        if (buttonGraphic != null && !hasOriginalColor)
        {
            originalColor = buttonGraphic.color;
            hasOriginalColor = true;
        }
        if (buttonText != null && !hasOriginalTextColor)
        {
            originalTextColor = buttonText.color;
            hasOriginalTextColor = true;
        }

        lastInteractable = IsButtonInteractable();
        UpdateVisual();
    }

    private void OnDisable()
    {
        isHovered = false;
        isPressed = false;
        isSelected = false;
        pointerDownOnSelf = false;
        isAnimatingScale = false;
        targetScale = defaultScale;
        transform.localScale = defaultScale;

        if (outline != null) outline.enabled = false;
        if (buttonGraphic != null && hasOriginalColor)
        {
            buttonGraphic.color = originalColor;
            lastAppliedGraphicColor = originalColor;
            hasAppliedGraphicColor = true;
        }
        if (buttonText != null && hasOriginalTextColor)
        {
            buttonText.color = originalTextColor;
            lastAppliedTextColor = originalTextColor;
            hasAppliedTextColor = true;
        }
    }

    private void Update()
    {
        bool needsVisualRefresh = SyncExternalBaseColors();

        bool currentInteractable = IsButtonInteractable();
        if (currentInteractable != lastInteractable)
        {
            lastInteractable = currentInteractable;
            if (!currentInteractable)
            {
                isPressed = false;
                isSelected = false;
                pointerDownOnSelf = false;
            }
            isAnimatingScale = true;
            needsVisualRefresh = true;
        }

        if (needsVisualRefresh)
        {
            UpdateVisual();
        }

        if (!enableScaleEffect || !isAnimatingScale) return;

        bool interactable = lastInteractable;
        bool active = interactable && (isHovered || isSelected);

        targetScale = (interactable && isPressed)
            ? (defaultScale * pressScale)
            : (active ? (defaultScale * hoverScale) : defaultScale);

        if (transform.localScale != targetScale)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * scaleSpeed);
            if (Vector3.Distance(transform.localScale, targetScale) < 0.001f)
            {
                transform.localScale = targetScale;
                isAnimatingScale = false;
            }
        }
        else
        {
            isAnimatingScale = false;
        }
    }

    private bool SyncExternalBaseColors()
    {
        bool changed = false;
        if (buttonGraphic != null && hasAppliedGraphicColor && !ColorsApproximatelyEqual(buttonGraphic.color, lastAppliedGraphicColor))
        {
            originalColor = buttonGraphic.color;
            hasOriginalColor = true;
            changed = true;
        }
        if (buttonText != null && hasAppliedTextColor && !ColorsApproximatelyEqual(buttonText.color, lastAppliedTextColor))
        {
            originalTextColor = buttonText.color;
            hasOriginalTextColor = true;
            changed = true;
        }
        return changed;
    }

    private static bool ColorsApproximatelyEqual(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.004f
            && Mathf.Abs(a.g - b.g) < 0.004f
            && Mathf.Abs(a.b - b.b) < 0.004f
            && Mathf.Abs(a.a - b.a) < 0.004f;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        isAnimatingScale = true;
        UpdateVisual();
        if (IsButtonInteractable())
        {
            AudioManager.Instance?.PlayUIHover();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        pointerDownOnSelf = false;
        isAnimatingScale = true;
        UpdateVisual();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
        if (!IsButtonInteractable()) return;

        pointerDownOnSelf = true;
        isPressed = true;
        isSelected = false;
        isAnimatingScale = true;
        UpdateVisual();
        AudioManager.Instance?.PlayUIClick();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;

        isPressed = false;
        isSelected = false;
        pointerDownOnSelf = false;
        isAnimatingScale = true;
        UpdateVisual();

        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        // Ignore Unity's automatic selection on pointer click so buttons don't stay stuck glowing after mouse-up
        if (pointerDownOnSelf || Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
        {
            isSelected = false;
            return;
        }
        if (!IsButtonInteractable()) return;

        isSelected = true;
        isAnimatingScale = true;
        UpdateVisual();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        isAnimatingScale = true;
        UpdateVisual();
    }

    public void SetOriginalColor(Color color)
    {
        if (buttonGraphic == null) Initialize();
        originalColor = color;
        hasOriginalColor = true;
        UpdateVisual();
    }

    public void RefreshOutline()
    {
        if (selectable == null || outline == null)
        {
            Initialize();
        }
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        SyncExternalBaseColors();

        bool interactable = IsButtonInteractable();
        lastInteractable = interactable;

        bool active = interactable && (isHovered || isSelected);
        bool pressed = interactable && isPressed;

        if (outline != null)
        {
            if (active)
            {
                outline.enabled = true;
                outline.effectColor = hoverOutlineColor;
                outline.effectDistance = GetClampedOutlineDistance();
            }
            else
            {
                outline.enabled = false;
            }
        }

        if (buttonGraphic != null && hasOriginalColor)
        {
            Color targetImgColor;
            if (!interactable)
            {
                targetImgColor = new Color(
                    originalColor.r * 0.68f,
                    originalColor.g * 0.68f,
                    originalColor.b * 0.68f,
                    originalColor.a * 0.88f
                );
            }
            else if (pressed)
            {
                targetImgColor = new Color(
                    originalColor.r * 0.78f,
                    originalColor.g * 0.78f,
                    originalColor.b * 0.78f,
                    originalColor.a
                );
            }
            else if (active)
            {
                if (originalColor.r >= 0.92f && originalColor.g >= 0.92f && originalColor.b >= 0.92f)
                {
                    targetImgColor = new Color(1.0f, 0.97f, 0.88f, originalColor.a);
                }
                else
                {
                    targetImgColor = Color.Lerp(originalColor, Color.white, 0.28f);
                    targetImgColor.a = originalColor.a;
                }
            }
            else
            {
                targetImgColor = originalColor;
            }

            buttonGraphic.color = targetImgColor;
            lastAppliedGraphicColor = targetImgColor;
            hasAppliedGraphicColor = true;
        }

        if (buttonText != null && hasOriginalTextColor)
        {
            float lum = 0.299f * originalTextColor.r + 0.587f * originalTextColor.g + 0.114f * originalTextColor.b;
            bool isLightText = lum >= 0.45f;

            Color targetTextColor;
            if (!interactable)
            {
                targetTextColor = isLightText
                    ? new Color(originalTextColor.r * 0.72f, originalTextColor.g * 0.72f, originalTextColor.b * 0.72f, originalTextColor.a * 0.78f)
                    : Color.Lerp(originalTextColor, new Color(0.48f, 0.43f, 0.38f, originalTextColor.a), 0.5f);
                if (!isLightText) targetTextColor.a = originalTextColor.a * 0.80f;
            }
            else if (pressed)
            {
                targetTextColor = new Color(
                    originalTextColor.r * 0.88f,
                    originalTextColor.g * 0.88f,
                    originalTextColor.b * 0.88f,
                    originalTextColor.a
                );
            }
            else if (active)
            {
                targetTextColor = isLightText
                    ? new Color(hoverTextColor.r, hoverTextColor.g, hoverTextColor.b, originalTextColor.a)
                    : new Color(
                        Mathf.Max(0.10f, originalTextColor.r * 0.65f),
                        Mathf.Max(0.04f, originalTextColor.g * 0.65f),
                        Mathf.Max(0.01f, originalTextColor.b * 0.65f),
                        originalTextColor.a
                    );
            }
            else
            {
                targetTextColor = originalTextColor;
            }

            buttonText.color = targetTextColor;
            lastAppliedTextColor = targetTextColor;
            hasAppliedTextColor = true;
        }
    }
}
