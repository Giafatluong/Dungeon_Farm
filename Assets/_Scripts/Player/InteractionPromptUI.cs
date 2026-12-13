using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows a small "[E] action" prompt right above the player whenever an object
/// that can be used with the E key (chest, kitchen, statue, dungeon entrance, bed) is in range.
/// The UI is built at runtime, so no prefab / scene setup is required.
/// </summary>
[DisallowMultipleComponent]
public class InteractionPromptUI : MonoBehaviour
{
    public static InteractionPromptUI Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }
    public bool IsPromptVisible => canvasGroup != null && canvasGroup.alpha > 0.05f;

    [Header("Layout")]
    [Tooltip("Extra world-space offset above the top of the player's sprite")]
    public float headMargin = 0.2f;
    [Tooltip("Fallback offset from player pivot when no SpriteRenderer is found")]
    public Vector3 fallbackWorldOffset = new Vector3(0f, 1.2f, 0f);
    public float fadeSpeed = 12f;
    public float bobAmplitude = 3f;
    public float bobSpeed = 4f;

    [Header("Labels")]
    public string keyLabel = "E";
    public string chestLabel = "Mở rương";
    public string kitchenLabel = "Nấu ăn";
    public string statueLabel = "Dâng lễ vật";
    public string dungeonLabel = "Vào hầm ngục";
    public string bedLabel = "Đi ngủ";

    private PlayerInteraction playerInteraction;
    private Transform playerRoot;
    private SpriteRenderer playerSprite;
    private Camera cam;

    private Canvas canvas;
    private RectTransform panelRect;
    private CanvasGroup canvasGroup;
    private TextMeshProUGUI labelText;

    private string currentLabel;
    private float popScale = 1f;

    private RecipeData _cachedCompletedRecipe;
    private string _cachedFoodClaimLabel;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        playerInteraction = GetComponent<PlayerInteraction>();
        ResolvePlayer();

        BuildUI();
    }

    private void ResolvePlayer()
    {
        playerRoot = PlayerMovement.Instance != null ? PlayerMovement.Instance.transform : transform;
        playerSprite = playerRoot.GetComponent<SpriteRenderer>();
        if (playerSprite == null) playerSprite = playerRoot.GetComponentInChildren<SpriteRenderer>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    #region UI Construction
    public bool BindSceneReferences()
    {
        if (canvas == null)
        {
            Transform t = transform.Find("InteractionPromptCanvas");
            if (t != null) canvas = t.GetComponent<Canvas>();
            else
            {
                Canvas[] all = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == "InteractionPromptCanvas")
                    {
                        canvas = all[i];
                        break;
                    }
                }
            }
        }

        if (canvas == null) return false;

        Transform canvasT = canvas.transform;
        Transform promptT = canvasT.Find("Prompt");
        if (promptT != null)
        {
            panelRect = promptT.GetComponent<RectTransform>();
            canvasGroup = promptT.GetComponent<CanvasGroup>();
            labelText = promptT.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
        }
        GraphicRaycaster gr = canvas.GetComponent<GraphicRaycaster>();
        if (gr != null) gr.enabled = false;
        Graphic[] allGraphics = canvas.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < allGraphics.Length; i++)
        {
            if (allGraphics[i] != null) allGraphics[i].raycastTarget = false;
        }
        ApplyPromptLayoutPolish();
        return panelRect != null && canvasGroup != null;
    }

    private void ApplyPromptLayoutPolish()
    {
        if (panelRect == null) return;

        Image bgImg = panelRect.GetComponent<Image>();
        if (bgImg != null)
        {
            bgImg.pixelsPerUnitMultiplier = 2f;
            bgImg.color = Color.white;
        }

        HorizontalLayoutGroup hlg = panelRect.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null)
        {
            hlg.padding = new RectOffset(14, 18, 10, 10);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }

        Transform keyT = panelRect.Find("Key");
        if (keyT != null)
        {
            LayoutElement le = keyT.GetComponent<LayoutElement>();
            if (le != null)
            {
                le.minWidth = 34f;
                le.minHeight = 34f;
                le.preferredWidth = 34f;
                le.preferredHeight = 34f;
            }

            Image keyImg = keyT.GetComponent<Image>();
            if (keyImg != null)
            {
                keyImg.pixelsPerUnitMultiplier = 2f;
                keyImg.color = Color.white;
            }

            Shadow keyShadow = keyT.GetComponent<Shadow>();
            if (keyShadow != null)
            {
                keyShadow.enabled = false;
            }

            Transform keyTextT = keyT.Find("KeyText");
            if (keyTextT != null)
            {
                RectTransform keyTextRT = keyTextT.GetComponent<RectTransform>();
                if (keyTextRT != null)
                {
                    keyTextRT.anchoredPosition = Vector2.zero;
                    keyTextRT.sizeDelta = Vector2.zero;
                }

                TextMeshProUGUI keyTMP = keyTextT.GetComponent<TextMeshProUGUI>();
                if (keyTMP != null)
                {
                    keyTMP.fontSize = 20f;
                    keyTMP.fontStyle = FontStyles.Bold;
                    keyTMP.alignment = TextAlignmentOptions.Center;
                    keyTMP.color = new Color(1f, 0.96f, 0.84f, 1f);
                }
            }
        }

        if (labelText != null)
        {
            labelText.fontSize = 21f;
            labelText.fontStyle = FontStyles.Bold;
            labelText.color = new Color(0.17f, 0.09f, 0.03f, 1f);
            labelText.horizontalAlignment = HorizontalAlignmentOptions.Left;
            labelText.verticalAlignment = VerticalAlignmentOptions.Middle;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.margin = Vector4.zero;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
    }

    public void BuildUI()
    {
        if (BindSceneReferences()) return;
        Debug.LogWarning("[InteractionPromptUI] InteractionPromptCanvas not found in scene or parent.");
    }
    #endregion

    #region Update
    private void LateUpdate()
    {
        if (panelRect == null) return;
        if (playerRoot == null || (PlayerMovement.Instance != null && playerRoot != PlayerMovement.Instance.transform))
            ResolvePlayer();

        string label = FindPromptLabel();
        bool show = label != null;

        if (!show && canvasGroup.alpha <= 0.0001f)
        {
            currentLabel = null;
            return;
        }

        if (show && label != currentLabel)
        {
            currentLabel = label;
            if (labelText != null) labelText.text = label;
            LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
            popScale = 0.8f;
            panelRect.localScale = new Vector3(popScale, popScale, 1f);
        }

        float target = show ? 1f : 0f;
        if (!Mathf.Approximately(canvasGroup.alpha, target))
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, target, fadeSpeed * Time.unscaledDeltaTime);
        }
        if (canvasGroup.alpha <= 0f)
        {
            currentLabel = null;
            return;
        }

        if (popScale < 0.999f)
        {
            popScale = Mathf.MoveTowards(popScale, 1f, 2.5f * Time.unscaledDeltaTime);
            panelRect.localScale = new Vector3(popScale, popScale, 1f);
        }

        PositionPanel();
    }

    private void PositionPanel()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || canvas == null) return;

        Vector3 worldPos;
        if (playerSprite != null && playerSprite.enabled)
        {
            Bounds b = playerSprite.bounds;
            worldPos = new Vector3(b.center.x, b.max.y + headMargin, 0f);
        }
        else
        {
            worldPos = playerRoot.position + fallbackWorldOffset;
        }

        Vector3 screen = cam.WorldToScreenPoint(worldPos);
        if (screen.z < 0f)
        {
            canvasGroup.alpha = 0f;
            return;
        }

        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        float bob = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmplitude;
        panelRect.anchoredPosition = new Vector2(screen.x / scale, screen.y / scale + bob);
    }
    #endregion

    #region Target Detection
    /// <summary>
    /// Returns the label of the nearest E-interactable in range, or null if none.
    /// Mirrors the priority rules used by each interactable's own E handling.
    /// </summary>
    private string FindPromptLabel()
    {
        if (playerInteraction != null && !playerInteraction.CanInteractNow())
            return null;

        Vector2 playerPos = playerInteraction != null ? (Vector2)playerInteraction.transform.position : (Vector2)playerRoot.position;
        float bestSqr = float.MaxValue;
        string best = null;

        HomeChest chest = HomeChest.Instance;
        if (chest != null && chest.playerInRange && !chest.isOpen)
            Consider(chest.transform, chestLabel, playerPos, ref bestSqr, ref best);

        KitchenStation kitchen = KitchenStation.Instance;
        if (kitchen != null && kitchen.playerInRange && !kitchen.isOpen)
        {
            string kLabel;
            if (kitchen.hasCompletedFood && kitchen.completedRecipe != null)
            {
                if (_cachedCompletedRecipe != kitchen.completedRecipe)
                {
                    _cachedCompletedRecipe = kitchen.completedRecipe;
                    _cachedFoodClaimLabel = $"Nhận: {kitchen.completedRecipe.DisplayName}";
                }
                kLabel = _cachedFoodClaimLabel;
            }
            else if (kitchen.hasCompletedFood)
            {
                kLabel = "Nhận món ăn";
            }
            else
            {
                kLabel = kitchen.isCooking ? "Đang nấu..." : kitchenLabel;
            }
            Consider(kitchen.transform, kLabel, playerPos, ref bestSqr, ref best);
        }

        Statue statue = Statue.Instance;
        if (statue != null && statue.playerInRange)
            Consider(statue.transform, statueLabel, playerPos, ref bestSqr, ref best, statue.GetStatueCenter());

        DungeonEntrance entrance = DungeonEntrance.Instance;
        if (entrance != null && entrance.playerInRange)
            Consider(entrance.transform, dungeonLabel, playerPos, ref bestSqr, ref best);

        if (best != null) return best;

        // Bed only triggers when nothing else is in range (see PlayerInteraction.Update)
        if (playerInteraction != null && playerInteraction.currentBeds.Count > 0)
        {
            BedInteraction bed = playerInteraction.GetNearestBed();
            if (bed != null && bed.IsPlayerInRange(playerPos))
                return bedLabel;
        }

        return null;
    }

    private static void Consider(Transform target, string label, Vector2 playerPos, ref float bestSqr, ref string best, Vector3? overridePos = null)
    {
        if (target == null) return;
        Vector2 pos = overridePos.HasValue ? (Vector2)overridePos.Value : (Vector2)target.position;
        float sqr = (pos - playerPos).sqrMagnitude;
        if (sqr < bestSqr)
        {
            bestSqr = sqr;
            best = label;
        }
    }
    #endregion
}
