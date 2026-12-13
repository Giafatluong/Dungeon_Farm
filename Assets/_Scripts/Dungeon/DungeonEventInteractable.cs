using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// In-world interactive Event Altar / Shrine spawned during Dungeon Event Stages.
/// Instead of automatically popping up the event modal, the player must approach
/// or interact with this station (via [E], [Space], [Enter], or mouse click) to activate the event.
/// This allows the player to inspect their stats, manage hunger, and view their backpack before deciding to interact.
/// </summary>
[DisallowMultipleComponent]
public class DungeonEventInteractable : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public static DungeonEventInteractable Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [Header("Event Data & Context")]
    private DungeonEvent currentEvent;
    private PlayerStats playerStats;
    private ItemContainer backpackContainer;
    private System.Action onCompleteCallback;

    private bool isAwaitingInteraction = false;
    private bool isHovered = false;
    private int setupFrame = -1;

    [Header("Visual Components")]
    [SerializeField] private SpriteRenderer altarRenderer;
    [SerializeField] private BoxCollider2D boxCollider;
    [SerializeField] private Canvas promptCanvas;
    [SerializeField] private RectTransform promptPanelRect;
    [SerializeField] private CanvasGroup promptCanvasGroup;
    [SerializeField] private TextMeshProUGUI promptTitleText;
    [SerializeField] private TextMeshProUGUI promptHintText;
    [SerializeField] private Button promptClickButton;

    private Vector3 baseWorldPosition = new Vector3(1.8f, -0.5625f, 0f);
    private Camera mainCam;

    public static DungeonEventInteractable EnsureInstance()
    {
        if (Instance != null) return Instance;

        Instance = FindFirstObjectByType<DungeonEventInteractable>(FindObjectsInactive.Include);
        if (Instance != null) return Instance;

        GameObject go = new GameObject("DungeonEventStation");
        Instance = go.AddComponent<DungeonEventInteractable>();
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

        EnsureVisualComponents();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (promptCanvasGroup != null) promptCanvasGroup.alpha = 0f;
    }

    private void EnsureVisualComponents()
    {
        // 1. Altar SpriteRenderer
        if (altarRenderer == null)
        {
            altarRenderer = GetComponent<SpriteRenderer>();
            if (altarRenderer == null) altarRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        altarRenderer.sortingOrder = 20;

        // Try to load thematic fantasy shrine/altar sprites
        if (altarRenderer.sprite == null)
        {
            altarRenderer.sprite = DungeonUIAssetHelper.GetAltarSprite();
        }

        // 2. Click Collider (Generous size covering full altar sprite and immediate vicinity)
        if (boxCollider == null)
        {
            boxCollider = GetComponent<BoxCollider2D>();
            if (boxCollider == null) boxCollider = gameObject.AddComponent<BoxCollider2D>();
        }
        boxCollider.isTrigger = true;
        boxCollider.size = new Vector2(2.8f, 3.2f);
        boxCollider.offset = new Vector2(0f, 0.4f);

        // 3. Floating Prompt Canvas
        BuildPromptUI();
    }

    public void BuildPromptUI()
    {
        if (promptCanvas != null)
        {
            promptCanvas.sortingOrder = 50;
            Transform existingPanelT = promptCanvas.transform.Find("PromptPanel");
            if (existingPanelT != null)
            {
                if (promptPanelRect == null) promptPanelRect = existingPanelT.GetComponent<RectTransform>();
                if (promptCanvasGroup == null) promptCanvasGroup = existingPanelT.GetComponent<CanvasGroup>();
                if (promptTitleText == null) promptTitleText = existingPanelT.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
                if (promptHintText == null) promptHintText = existingPanelT.Find("HintText")?.GetComponent<TextMeshProUGUI>();
                if (promptClickButton == null) promptClickButton = existingPanelT.GetComponent<Button>();
            }
            if (promptClickButton != null)
            {
                promptClickButton.onClick.RemoveListener(TriggerInteraction);
                promptClickButton.onClick.AddListener(TriggerInteraction);
                UIButtonHoverGlow.Ensure(promptClickButton);
            }
            if (!isAwaitingInteraction) HidePromptImmediate();
            return;
        }

        // Check if an EventPromptCanvas already exists in scene
        promptCanvas = GetComponentInChildren<Canvas>(true);
        if (promptCanvas == null)
        {
            GameObject existingCanvasGO = GameObject.Find("EventPromptCanvas");
            if (existingCanvasGO != null) promptCanvas = existingCanvasGO.GetComponent<Canvas>();
        }

        if (promptCanvas == null)
        {
            Canvas[] all = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == "EventPromptCanvas")
                {
                    promptCanvas = all[i];
                    break;
                }
            }
        }

        if (promptCanvas != null)
        {
            promptCanvas.sortingOrder = 50;
            Transform panelT = promptCanvas.transform.Find("PromptPanel");
            if (panelT != null)
            {
                promptPanelRect = panelT.GetComponent<RectTransform>();
                promptCanvasGroup = panelT.GetComponent<CanvasGroup>();
                promptTitleText = panelT.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
                promptHintText = panelT.Find("HintText")?.GetComponent<TextMeshProUGUI>();
                promptClickButton = panelT.GetComponent<Button>();
                if (promptClickButton != null)
                {
                    promptClickButton.onClick.RemoveListener(TriggerInteraction);
                    promptClickButton.onClick.AddListener(TriggerInteraction);
                    UIButtonHoverGlow.Ensure(promptClickButton);
                }
                if (!isAwaitingInteraction) HidePromptImmediate();
                return;
            }
        }

        Debug.LogWarning("[DungeonEventInteractable] EventPromptCanvas not found in scene!");
    }

    private void HidePromptImmediate()
    {
        if (promptCanvasGroup != null)
        {
            promptCanvasGroup.alpha = 0f;
            promptCanvasGroup.interactable = false;
            promptCanvasGroup.blocksRaycasts = false;
        }
        if (promptCanvas != null)
        {
            promptCanvas.gameObject.SetActive(false);
        }
    }

    public void Setup(DungeonEvent evt, PlayerStats player, ItemContainer backpack, System.Action onComplete)
    {
        currentEvent = evt;
        playerStats = player;
        backpackContainer = backpack;
        onCompleteCallback = onComplete;
        isAwaitingInteraction = true;
        isHovered = false;
        setupFrame = Time.frameCount;

        EnsureVisualComponents();

        if (altarRenderer != null)
        {
            altarRenderer.enabled = true;
            Sprite eventSprite = null;
            if (evt != null && !string.IsNullOrEmpty(evt.eventID))
            {
                eventSprite = Resources.Load<Sprite>($"DungeonEvents/{evt.eventID}")
                           ?? RuntimeAssetRegistry.Instance?.FindSprite(evt.eventID);
            }
            altarRenderer.sprite = eventSprite != null ? eventSprite : DungeonUIAssetHelper.GetAltarSprite();
            altarRenderer.color = Color.white;
            altarRenderer.sortingOrder = 20;
        }

        // Ground the station cleanly on GroundSurfaceY at Position_1 X
        Transform pos1 = GameObject.Find("Position_1")?.transform;
        float targetX = pos1 != null ? pos1.position.x : 1.8f;
        baseWorldPosition = DungeonUIAssetHelper.GetGroundedStationPosition(altarRenderer, targetX);

        transform.position = baseWorldPosition;
        transform.localScale = Vector3.one;
        DungeonUIAssetHelper.AlignStationCollider(boxCollider, altarRenderer);
        gameObject.SetActive(true);

        if (promptCanvas != null)
        {
            promptCanvas.sortingOrder = 50;
            promptCanvas.gameObject.SetActive(true);
        }

        if (promptTitleText != null)
        {
            string title = evt != null ? evt.eventTitle : "SỰ KIỆN BÍ ẨN";
            promptTitleText.text = $"<b><color=#FFDF00>[E]</color> {title.ToUpper()}</b>";
        }

        if (promptCanvasGroup != null)
        {
            promptCanvasGroup.alpha = 1f;
            promptCanvasGroup.interactable = true;
            promptCanvasGroup.blocksRaycasts = true;
        }

        Debug.Log($"[DungeonEventInteractable] Event Station ready for '{evt?.eventTitle}' at {transform.position}. Awaiting player interaction.");
    }

    private void Update()
    {
        if (!isAwaitingInteraction) return;

        AnimateVisuals();
        HandleMouseInteraction();

        // Ignore hotkey while any modal UI or bag/eating is open
        if (UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true))
            return;

        if (CombatUI.Instance != null)
        {
            if ((CombatUI.Instance.foodPanel != null && CombatUI.Instance.foodPanel.activeSelf) ||
                (CombatUI.Instance.rewardPanel != null && CombatUI.Instance.rewardPanel.activeSelf) ||
                (CombatUI.Instance.victoryPanel != null && CombatUI.Instance.victoryPanel.activeSelf) ||
                (CombatUI.Instance.defeatPanel != null && CombatUI.Instance.defeatPanel.activeSelf))
                return;
        }

        // Player presses [E], [Space], [Enter] to interact (skip setup frame to avoid accidental instant activation)
        if (Time.frameCount > setupFrame + 1 &&
            (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            TriggerInteraction();
        }
    }

    private void HandleMouseInteraction()
    {
        if (!isAwaitingInteraction) return;

        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return;

        Vector3 mousePos = Input.mousePosition;
        Vector3 mouseWorld3D = mainCam.ScreenToWorldPoint(mousePos);
        Vector2 mouseWorld = new Vector2(mouseWorld3D.x, mouseWorld3D.y);

        bool overCollider = boxCollider != null && boxCollider.OverlapPoint(mouseWorld);
        Camera promptCam = (promptCanvas != null && promptCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? promptCanvas.worldCamera
            : null;
        bool overPrompt = promptPanelRect != null && promptCanvas != null && promptCanvas.gameObject.activeInHierarchy &&
                          RectTransformUtility.RectangleContainsScreenPoint(promptPanelRect, mousePos, promptCam);

        // Update hover state dynamically
        isHovered = overCollider || overPrompt;

        // Direct mouse click check (works reliably in all scenes regardless of raycaster config)
        if (Input.GetMouseButtonDown(0))
        {
            if (UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true))
                return;

            if (CombatUI.Instance != null)
            {
                if ((CombatUI.Instance.foodPanel != null && CombatUI.Instance.foodPanel.activeSelf) ||
                    (CombatUI.Instance.rewardPanel != null && CombatUI.Instance.rewardPanel.activeSelf) ||
                    (CombatUI.Instance.victoryPanel != null && CombatUI.Instance.victoryPanel.activeSelf) ||
                    (CombatUI.Instance.defeatPanel != null && CombatUI.Instance.defeatPanel.activeSelf))
                    return;
            }

            if (overPrompt)
            {
                TriggerInteraction();
            }
            else if (overCollider && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                TriggerInteraction();
            }
        }
    }

    private void AnimateVisuals()
    {
        // Keep ground-standing event station planted firmly on the dungeon floor
        transform.position = baseWorldPosition;

        Vector3 targetScale = isHovered ? new Vector3(1.12f, 1.12f, 1f) : Vector3.one;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * 12f);

        if (altarRenderer != null)
        {
            float pulse = (Mathf.Sin(Time.time * 2.5f) + 1f) * 0.5f;
            Color baseColor = Color.Lerp(new Color(0.92f, 0.85f, 1f), Color.white, pulse);
            if (isHovered)
            {
                // Radiant golden glow on hover to clearly indicate interactability
                altarRenderer.color = Color.Lerp(baseColor, new Color(1f, 0.95f, 0.5f, 1f), 0.7f);
            }
            else
            {
                altarRenderer.color = baseColor;
            }
        }

        // Position floating prompt above the sprite's top bounds in screen space
        if (mainCam == null) mainCam = Camera.main;
        DungeonUIAssetHelper.UpdateWorldPromptPosition(promptPanelRect, promptCanvas, mainCam, altarRenderer, baseWorldPosition, 2.3f);
    }

    #region Unity EventSystem Interfaces (For Physics2DRaycaster & EventSystem dispatch)
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!isAwaitingInteraction) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true))
            return;

        if (CombatUI.Instance != null)
        {
            if ((CombatUI.Instance.foodPanel != null && CombatUI.Instance.foodPanel.activeSelf) ||
                (CombatUI.Instance.rewardPanel != null && CombatUI.Instance.rewardPanel.activeSelf) ||
                (CombatUI.Instance.victoryPanel != null && CombatUI.Instance.victoryPanel.activeSelf) ||
                (CombatUI.Instance.defeatPanel != null && CombatUI.Instance.defeatPanel.activeSelf))
                return;
        }

        TriggerInteraction();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isAwaitingInteraction) return;
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }
    #endregion

    #region Legacy Monobehaviour Mouse Callbacks
    private void OnMouseEnter()
    {
        if (!isAwaitingInteraction) return;
        isHovered = true;
    }

    private void OnMouseExit()
    {
        isHovered = false;
    }

    private void OnMouseDown()
    {
        if (!isAwaitingInteraction) return;

        if (UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true))
            return;

        if (CombatUI.Instance != null)
        {
            if ((CombatUI.Instance.foodPanel != null && CombatUI.Instance.foodPanel.activeSelf) ||
                (CombatUI.Instance.rewardPanel != null && CombatUI.Instance.rewardPanel.activeSelf) ||
                (CombatUI.Instance.victoryPanel != null && CombatUI.Instance.victoryPanel.activeSelf) ||
                (CombatUI.Instance.defeatPanel != null && CombatUI.Instance.defeatPanel.activeSelf))
                return;
        }

        TriggerInteraction();
    }
    #endregion

    public void TriggerInteraction()
    {
        if (!isAwaitingInteraction) return;

        isAwaitingInteraction = false;
        isHovered = false;

        Debug.Log($"[DungeonEventInteractable] Player interacted! Opening Event: {currentEvent?.eventTitle}");

        // Hide prompt banner while modal is open
        if (promptCanvasGroup != null)
        {
            promptCanvasGroup.alpha = 0f;
            promptCanvasGroup.interactable = false;
            promptCanvasGroup.blocksRaycasts = false;
        }

        if (promptCanvas != null)
        {
            promptCanvas.gameObject.SetActive(false);
        }

        DungeonEventUI eventUI = DungeonEventUI.EnsureInstance();
        if (eventUI != null && currentEvent != null)
        {
            eventUI.OpenEvent(currentEvent, playerStats, backpackContainer, onComplete: () =>
            {
                Dismiss();
                onCompleteCallback?.Invoke();
            });
        }
        else
        {
            Dismiss();
            onCompleteCallback?.Invoke();
        }
    }

    public void Dismiss()
    {
        isAwaitingInteraction = false;
        isHovered = false;

        if (promptCanvasGroup != null)
        {
            promptCanvasGroup.alpha = 0f;
            promptCanvasGroup.interactable = false;
            promptCanvasGroup.blocksRaycasts = false;
        }

        if (promptCanvas != null)
        {
            promptCanvas.gameObject.SetActive(false);
        }

        gameObject.SetActive(false);
    }
}
