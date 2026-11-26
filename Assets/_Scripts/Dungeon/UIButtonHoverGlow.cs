using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Universal high-visibility UI component for buttons and interactive controls:
/// - Distinct, bold glowing golden outline (3px) on hover.
/// - Surface illumination (warm golden glow / brightness boost on hover, tactile press dim on click).
/// - Smooth tactile scale feedback (1.025x hover, 0.975x click, using unscaledDeltaTime for pause safety).
/// - Text highlight on hover.
/// - Automatically auto-attaches to all UI Buttons across all scenes and canvases.
/// </summary>
[DisallowMultipleComponent]
public class UIButtonHoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [Header("Outline Configuration")]
    [SerializeField] private Outline outline;
    [SerializeField] private Color hoverOutlineColor = new Color(1.0f, 0.95f, 0.42f, 1.0f); // Brilliant sunlight gold
    [SerializeField] private Vector2 outlineDistance = new Vector2(3f, -3f);

    [Header("Scale Animation")]
    [SerializeField] private bool enableScaleEffect = true;
    [SerializeField] private float hoverScale = 1.025f;
    [SerializeField] private float pressScale = 0.975f;
    [SerializeField] private float scaleSpeed = 18f;

    [Header("Text Configuration")]
    [SerializeField] private TextMeshProUGUI buttonText;
    [SerializeField] private Color hoverTextColor = new Color(1.0f, 0.95f, 0.50f, 1.0f); // Sunlight gold text

    private Selectable selectable;
    private Image buttonImage;
    private Color originalColor = Color.white;
    private bool hasOriginalColor = false;
    private Color originalTextColor = Color.white;
    private bool hasOriginalTextColor = false;

    private Vector3 defaultScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;

    private bool isHovered = false;
    private bool isPressed = false;
    private bool isSelected = false;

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
        if (btn == null) return null;
        // Inventory slots have specialized state handling in InventoryButton
        if (btn.GetComponent<InventoryButton>() != null) return null;
        // Skip layout/container GameObjects with an unused graphicless Button component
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
        defaultScale = transform.localScale;
        targetScale = defaultScale;
        Initialize();
    }

    public void Initialize()
    {
        selectable = GetComponent<Selectable>();
        buttonImage = GetComponent<Image>();

        if (buttonImage != null && !hasOriginalColor)
        {
            originalColor = buttonImage.color;
            hasOriginalColor = true;
        }

        if (buttonText == null)
        {
            buttonText = GetComponentInChildren<TextMeshProUGUI>(true);
        }
        if (buttonText != null && !hasOriginalTextColor)
        {
            originalTextColor = buttonText.color;
            hasOriginalTextColor = true;
        }

        if (selectable != null)
        {
            // Disable SpriteSwap and ColorTint transitions so Unity UI doesn't fight our custom hover
            selectable.transition = Selectable.Transition.None;
            selectable.spriteState = default;
        }

        if (buttonImage != null)
        {
            // Disable preserveAspect to prevent aspect-ratio squashing inside fixed frames
            buttonImage.preserveAspect = false;
        }

        // Guarantee an Outline component is always present
        if (outline == null)
        {
            outline = GetComponent<Outline>();
            if (outline == null)
            {
                outline = gameObject.AddComponent<Outline>();
            }
        }

        if (outline != null)
        {
            outline.effectDistance = outlineDistance;
            outline.useGraphicAlpha = true;
            outline.enabled = false;
        }

        if (defaultScale == Vector3.zero) defaultScale = Vector3.one;
        targetScale = defaultScale;

        UpdateVisual();
    }

    private void OnEnable()
    {
        isHovered = false;
        isPressed = false;
        isSelected = false;
        targetScale = defaultScale;
        transform.localScale = defaultScale;

        if (buttonImage != null && !hasOriginalColor)
        {
            originalColor = buttonImage.color;
            hasOriginalColor = true;
        }
        if (buttonText != null && !hasOriginalTextColor)
        {
            originalTextColor = buttonText.color;
            hasOriginalTextColor = true;
        }

        UpdateVisual();
    }

    private void OnDisable()
    {
        isHovered = false;
        isPressed = false;
        isSelected = false;
        targetScale = defaultScale;
        transform.localScale = defaultScale;

        if (outline != null) outline.enabled = false;
        if (buttonImage != null && hasOriginalColor)
        {
            buttonImage.color = originalColor;
        }
        if (buttonText != null && hasOriginalTextColor)
        {
            buttonText.color = originalTextColor;
        }
    }

    private bool isAnimatingScale = true;

    private void Update()
    {
        if (!enableScaleEffect || !isAnimatingScale) return;

        targetScale = isPressed 
            ? (defaultScale * pressScale) 
            : ((isHovered || isSelected) ? (defaultScale * hoverScale) : defaultScale);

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

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectable != null && !selectable.interactable) return;
        isHovered = true;
        isAnimatingScale = true;
        UpdateVisual();
        AudioManager.Instance?.PlayUIHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        isAnimatingScale = true;
        UpdateVisual();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (selectable != null && !selectable.interactable) return;
        isPressed = true;
        isAnimatingScale = true;
        UpdateVisual();
        AudioManager.Instance?.PlayUIClick();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        isAnimatingScale = true;
        UpdateVisual();
    }

    public void OnSelect(BaseEventData eventData)
    {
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
        bool interactable = selectable == null || selectable.interactable;
        bool active = (isHovered || isSelected) && interactable;

        // 1. Golden glowing outline
        if (outline != null)
        {
            if (active)
            {
                outline.enabled = true;
                outline.effectColor = hoverOutlineColor;
                outline.effectDistance = outlineDistance;
            }
            else
            {
                outline.enabled = false;
            }
        }

        // 2. Surface illumination
        if (buttonImage != null && hasOriginalColor)
        {
            if (!interactable)
            {
                buttonImage.color = originalColor * 0.6f;
            }
            else if (isPressed)
            {
                // Tactile feedback on click
                buttonImage.color = originalColor * 0.82f;
            }
            else if (active)
            {
                // Surface illumination on hover
                if (originalColor.r >= 0.85f && originalColor.g >= 0.85f && originalColor.b >= 0.85f)
                {
                    // For white / pre-rendered button frames: warm golden illumination
                    buttonImage.color = new Color(1.0f, 0.94f, 0.72f, originalColor.a);
                }
                else
                {
                    buttonImage.color = Color.Lerp(originalColor, new Color(1.0f, 0.96f, 0.80f, 1.0f), 0.35f);
                }
            }
            else
            {
                buttonImage.color = originalColor;
            }
        }

        // 3. Text color highlight
        if (buttonText != null && hasOriginalTextColor)
        {
            if (!interactable)
            {
                buttonText.color = originalTextColor * 0.6f;
            }
            else if (isPressed)
            {
                buttonText.color = originalTextColor * 0.85f;
            }
            else if (active)
            {
                buttonText.color = hoverTextColor;
            }
            else
            {
                buttonText.color = originalTextColor;
            }
        }
    }
}
