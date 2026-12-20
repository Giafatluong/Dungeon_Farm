using UnityEngine;

/// <summary>
/// World-class farming UX enhancement:
/// 1. Tile Cursor Highlight: Renders a snappy, color-coded grid bracket around the hovered farm plot.
///    - Gold pulse for Ready-to-harvest crops
///    - Emerald green for valid Planting spots (when a seed is selected)
///    - Sky cyan for growing crops
///    - Soft rose/red when plot is out of reach
/// 2. Crop Inspect Tooltip: Triggers ItemTooltipUI when hovering crops.
/// </summary>
[DisallowMultipleComponent]
public class FarmCursorHighlight : MonoBehaviour
{
    public static FarmCursorHighlight Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private PlayerInteraction playerInteraction;
    private Camera mainCam;

    // Visual Bracket Highlight
    private GameObject highlightGO;
    private SpriteRenderer highlightRenderer;

    private FarmPlot currentHoveredPlot;
    private float hoverTimer;
    private float currentHighlightAlpha;
    private FarmPlot _lastShownTooltipPlot;
    private int _lastShownTooltipStage = -1;
    private int _lastShownTooltipDaysInStage = -1;
    private FarmPlot.State _lastShownTooltipState;
    private bool _lastShownTooltipIsWatered;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        playerInteraction = GetComponent<PlayerInteraction>();
        if (playerInteraction == null) playerInteraction = FindFirstObjectByType<PlayerInteraction>();
        mainCam = Camera.main;

        BuildHighlightObject();
    }

    private void OnDisable()
    {
        DismissHighlights();
        if (highlightGO != null) highlightGO.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (highlightGO != null) Destroy(highlightGO);
    }

    #region Scene Binding
    private void BuildHighlightObject()
    {
        if (highlightGO == null)
        {
            Transform t = transform.Find("[FarmTileHighlight]");
            if (t != null) highlightGO = t.gameObject;
        }

        if (highlightGO != null && highlightRenderer == null)
        {
            highlightRenderer = highlightGO.GetComponent<SpriteRenderer>();
        }
    }
    #endregion

    private void Update()
    {
        if (mainCam == null) mainCam = Camera.main;

        // Hide if any modal UI (chest, dialogue, cooking, main menu, or inventory) is open
        bool isUIBlocking = UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true)
                         || (TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked);
        bool pointerOverUI = UnityEngine.EventSystems.EventSystem.current != null &&
                             UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

        if (isUIBlocking || pointerOverUI || playerInteraction == null)
        {
            DismissHighlights();
            return;
        }

        // Query hovered plot from PlayerInteraction
        FarmPlot hovered = playerInteraction.GetHoveredFarmPlot(out bool isNear);

        if (hovered != null)
        {
            if (hovered != currentHoveredPlot)
            {
                currentHoveredPlot = hovered;
                hoverTimer = 0f;
            }
            hoverTimer += Time.deltaTime;

            UpdateBracketVisual(hovered, isNear);
            UpdateTooltipVisual(hovered, isNear);
        }
        else
        {
            currentHoveredPlot = null;
            hoverTimer = 0f;
            DismissHighlights();
        }
    }

    private void UpdateBracketVisual(FarmPlot plot, bool isNear)
    {
        if (highlightGO == null || highlightRenderer == null) return;

        if (!highlightGO.activeSelf) highlightGO.SetActive(true);

        // Snap to plot center
        highlightGO.transform.position = plot.transform.position;

        // Determine color & pulse animation
        Color targetColor;
        float targetScale = 1.02f;

        if (!isNear)
        {
            targetColor = new Color(1f, 0.35f, 0.35f, 0.5f); // Out of reach (Reddish)
        }
        else if (plot.currentState == FarmPlot.State.Ready)
        {
            // Golden Harvest glow with alive pulse
            float pulse = 0.04f * Mathf.Sin(Time.time * 6f);
            targetScale = 1.05f + pulse;
            targetColor = new Color(1f, 0.88f, 0.15f, 0.92f);
        }
        else if (plot.currentState == FarmPlot.State.Empty)
        {
            bool hasHoeSelected = InventoryButton.selectedItem != null &&
                                  InventoryButton.selectedItem.itemType == ItemData.ItemType.Tool &&
                                  InventoryButton.selectedItem.toolType == ItemData.ToolType.Hoe;
            if (hasHoeSelected)
            {
                targetColor = new Color(0.95f, 0.78f, 0.30f, 0.88f); // Warm Tilling Amber
            }
            else
            {
                targetColor = new Color(1f, 1f, 1f, 0.45f); // Neutral Translucent White
            }
        }
        else if (plot.currentState == FarmPlot.State.Tilled)
        {
            bool hasSeedSelected = InventoryButton.selectedItem != null &&
                                  (InventoryButton.selectedItem.itemType == ItemData.ItemType.Seed ||
                                   (!string.IsNullOrEmpty(InventoryButton.selectedItem.itemName) && InventoryButton.selectedItem.itemName.IndexOf("seed", System.StringComparison.OrdinalIgnoreCase) >= 0));
            bool hasWaterCan = InventoryButton.selectedItem != null &&
                               InventoryButton.selectedItem.itemType == ItemData.ItemType.Tool &&
                               InventoryButton.selectedItem.toolType == ItemData.ToolType.WateringCan;
            if (hasSeedSelected)
            {
                targetColor = new Color(0.32f, 0.98f, 0.48f, 0.88f); // Emerald Planting Green
            }
            else if (hasWaterCan && !plot.isWatered)
            {
                targetColor = new Color(0.30f, 0.85f, 1f, 0.88f); // Watering Cyan
            }
            else
            {
                targetColor = new Color(1f, 1f, 1f, 0.45f);
            }
        }
        else // Planted (Growing)
        {
            bool hasWaterCan = InventoryButton.selectedItem != null &&
                               InventoryButton.selectedItem.itemType == ItemData.ItemType.Tool &&
                               InventoryButton.selectedItem.toolType == ItemData.ToolType.WateringCan;
            targetColor = (hasWaterCan && !plot.isWatered)
                ? new Color(0.30f, 0.85f, 1f, 0.92f)
                : new Color(0.55f, 0.85f, 1f, 0.78f);
        }

        currentHighlightAlpha = Mathf.MoveTowards(currentHighlightAlpha, targetColor.a, Time.deltaTime * 10f);
        targetColor.a = currentHighlightAlpha;

        highlightRenderer.color = targetColor;
        highlightGO.transform.localScale = new Vector3(targetScale, targetScale, 1f);
    }

    private void UpdateTooltipVisual(FarmPlot plot, bool isNear)
    {
        // Check if hovering over a planted or harvest-ready crop
        bool isCropPlot = plot != null && plot.currentCrop != null &&
                         (plot.currentState == FarmPlot.State.Planted || plot.currentState == FarmPlot.State.Ready);

        if (isCropPlot && hoverTimer >= 0.04f)
        {
            if (_lastShownTooltipPlot != plot ||
                _lastShownTooltipStage != plot.currentStage ||
                _lastShownTooltipDaysInStage != plot.daysInCurrentStage ||
                _lastShownTooltipState != plot.currentState ||
                _lastShownTooltipIsWatered != plot.isWatered ||
                ItemTooltipUI.Instance == null ||
                !ItemTooltipUI.Instance.IsShowingCrop)
            {
                _lastShownTooltipPlot = plot;
                _lastShownTooltipStage = plot.currentStage;
                _lastShownTooltipDaysInStage = plot.daysInCurrentStage;
                _lastShownTooltipState = plot.currentState;
                _lastShownTooltipIsWatered = plot.isWatered;
                ItemTooltipUI.EnsureInstance()?.ShowCrop(plot);
            }
        }
        else
        {
            _lastShownTooltipPlot = null;
            if (ItemTooltipUI.Instance != null && ItemTooltipUI.Instance.IsShowingCrop)
            {
                ItemTooltipUI.Instance.Hide();
            }
        }
    }

    private void DismissHighlights()
    {
        _lastShownTooltipPlot = null;
        if (highlightRenderer != null && (currentHighlightAlpha > 0f || (highlightGO != null && highlightGO.activeSelf)))
        {
            currentHighlightAlpha = Mathf.MoveTowards(currentHighlightAlpha, 0f, Time.deltaTime * 14f);
            Color c = highlightRenderer.color;
            c.a = currentHighlightAlpha;
            highlightRenderer.color = c;
            if (currentHighlightAlpha <= 0.01f)
            {
                currentHighlightAlpha = 0f;
                if (highlightGO != null && highlightGO.activeSelf)
                {
                    highlightGO.SetActive(false);
                }
            }
        }

        if (ItemTooltipUI.Instance != null && ItemTooltipUI.Instance.IsShowingCrop)
        {
            ItemTooltipUI.Instance.Hide();
        }
    }
}
