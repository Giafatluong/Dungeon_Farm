using UnityEngine;
using TMPro;

/// <summary>
/// Dedicated Kitchen Cooking Station placed at Base.
/// Allows player to approach, view prompt, and press E or Click to open KitchenUI.
/// </summary>
public class KitchenStation : MonoBehaviour, IInteractable
{
    public static KitchenStation Instance { get; private set; }

    [Header("Interaction Settings")]
    public float interactDistance = 1.6f;
    public bool playerInRange = false;
    public bool isOpen
    {
        get => KitchenUI.Instance != null && KitchenUI.Instance.IsOpen;
        set { }
    }

    [Header("Containers")]
    public ItemContainer backpackContainer;
    public ItemContainer chestContainer;

    [Header("Cooking State")]
    public bool isCooking = false;
    public float cookStartTime = 0f;
    public float cookDuration = 4.0f;
    public RecipeData cookingRecipe;
    public RecipeData completedRecipe;
    public int completedAmount = 0;
    public bool hasCompletedFood => completedRecipe != null;

    private Transform playerTransform;
    private Collider2D col;
    private SpriteRenderer spriteRenderer;
    private static Sprite cachedCampfireSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        cachedCampfireSprite = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        UnsubscribeDayManager();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private DayManager _subscribedDayManager;
    private const string BurntCookingSentinel = "__BURNT__";
    private const string KitchenIsCookingKey = "Kitchen_IsCooking";
    private const string KitchenRecipeNameKey = "Kitchen_RecipeName";
    private const string KitchenRemainingTimeKey = "Kitchen_RemainingTime";
    private const string KitchenCompletedRecipeKey = "Kitchen_CompletedRecipeName";
    private const string KitchenCompletedAmountKey = "Kitchen_CompletedAmount";

    private void Start()
    {
        SetupVisuals();
        SetupCollider();
        FindPlayer();
        FindContainers();
        LoadCookingState();
        SubscribeDayManager();
    }

    private void SubscribeDayManager()
    {
        UnsubscribeDayManager();
        _subscribedDayManager = DayManager.Instance;
        if (_subscribedDayManager != null)
        {
            _subscribedDayManager.OnNewDay += HandleNewDayFinishCooking;
        }
    }

    private void UnsubscribeDayManager()
    {
        if (_subscribedDayManager != null)
        {
            _subscribedDayManager.OnNewDay -= HandleNewDayFinishCooking;
            _subscribedDayManager = null;
        }
    }

    private void HandleNewDayFinishCooking()
    {
        if (isCooking)
        {
            FinishCookingImmediate();
        }
    }

    public static void ClearSavedCookingState()
    {
        PlayerPrefs.DeleteKey(KitchenIsCookingKey);
        PlayerPrefs.DeleteKey(KitchenRecipeNameKey);
        PlayerPrefs.DeleteKey(KitchenRemainingTimeKey);
        PlayerPrefs.DeleteKey(KitchenCompletedRecipeKey);
        PlayerPrefs.DeleteKey(KitchenCompletedAmountKey);
    }

    public void SaveCookingState()
    {
        if (isCooking)
        {
            float dur = Mathf.Max(0.1f, cookDuration);
            float remaining = Mathf.Max(0f, (cookStartTime + dur) - Time.time);
            PlayerPrefs.SetInt(KitchenIsCookingKey, 1);
            PlayerPrefs.SetString(KitchenRecipeNameKey, cookingRecipe != null ? cookingRecipe.name : BurntCookingSentinel);
            PlayerPrefs.SetFloat(KitchenRemainingTimeKey, remaining);
        }
        else
        {
            PlayerPrefs.DeleteKey(KitchenIsCookingKey);
            PlayerPrefs.DeleteKey(KitchenRecipeNameKey);
            PlayerPrefs.DeleteKey(KitchenRemainingTimeKey);
        }

        if (completedRecipe != null)
        {
            PlayerPrefs.SetString(KitchenCompletedRecipeKey, completedRecipe.name);
            PlayerPrefs.SetInt(KitchenCompletedAmountKey, Mathf.Max(1, completedAmount));
        }
        else
        {
            PlayerPrefs.DeleteKey(KitchenCompletedRecipeKey);
            PlayerPrefs.DeleteKey(KitchenCompletedAmountKey);
        }
    }

    private void LoadCookingState()
    {
        bool wasCooking = PlayerPrefs.GetInt(KitchenIsCookingKey, 0) == 1;
        string cookingName = PlayerPrefs.GetString(KitchenRecipeNameKey, "");
        float remaining = PlayerPrefs.GetFloat(KitchenRemainingTimeKey, 0f);
        string completedName = PlayerPrefs.GetString(KitchenCompletedRecipeKey, "");
        int savedCompletedAmt = PlayerPrefs.GetInt(KitchenCompletedAmountKey, 0);

        if (!wasCooking && string.IsNullOrEmpty(completedName)) return;

        RecipeData[] allRecipes = GameAssetHelper.LoadAll<RecipeData>();
        RecipeData FindRecipe(string key)
        {
            if (string.IsNullOrEmpty(key) || allRecipes == null) return null;
            for (int i = 0; i < allRecipes.Length; i++)
            {
                if (allRecipes[i] == null) continue;
                if (string.Equals(allRecipes[i].name, key, System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(allRecipes[i].DisplayName, key, System.StringComparison.OrdinalIgnoreCase))
                {
                    return allRecipes[i];
                }
            }
            return null;
        }

        if (wasCooking && !string.IsNullOrEmpty(cookingName))
        {
            bool isBurnt = cookingName == BurntCookingSentinel;
            RecipeData foundCooking = isBurnt ? null : FindRecipe(cookingName);
            if (isBurnt || foundCooking != null)
            {
                if (cookDuration <= 0f) cookDuration = 4.0f;
                float clampedRemaining = Mathf.Clamp(remaining, 0f, cookDuration);
                if (clampedRemaining <= 0.05f)
                {
                    isCooking = false;
                    cookingRecipe = null;
                    if (foundCooking != null)
                    {
                        completedRecipe = foundCooking;
                        completedAmount = foundCooking.resultAmount > 0 ? foundCooking.resultAmount : 1;
                        if (ProgressionManager.Instance != null)
                        {
                            ProgressionManager.Instance.DiscoverRecipe(completedRecipe);
                            ProgressionManager.Instance.UnlockRecipe(completedRecipe);
                        }
                    }
                    SaveCookingState();
                }
                else
                {
                    isCooking = true;
                    cookingRecipe = foundCooking;
                    cookStartTime = Time.time - (cookDuration - clampedRemaining);
                }
            }
        }

        if (!string.IsNullOrEmpty(completedName))
        {
            RecipeData foundCompleted = FindRecipe(completedName);
            if (foundCompleted != null)
            {
                completedRecipe = foundCompleted;
                completedAmount = savedCompletedAmt > 0 ? savedCompletedAmt : (foundCompleted.resultAmount > 0 ? foundCompleted.resultAmount : 1);
            }
        }
    }

    private void SetupVisuals()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        // Clean up any old prep table props if this script is attached to a campfire
        Transform prep = transform.Find("PrepTable");
        if (prep != null)
        {
            Destroy(prep.gameObject);
        }

        if (spriteRenderer.sprite == null)
        {
            if (cachedCampfireSprite == null)
            {
                cachedCampfireSprite = FindFirstSprite("Campfire_Anim_1", "Campfire_Anim_0", "Furnace_Anim_0");
            }

            if (cachedCampfireSprite != null)
            {
                spriteRenderer.sprite = cachedCampfireSprite;
            }
        }
    }

    private void SetupCollider()
    {
        col = GetComponent<Collider2D>();
        if (col == null)
        {
            BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.2f, 1.2f);
            box.offset = Vector2.zero;
            box.isTrigger = true;
            col = box;
        }
    }

    private void FindPlayer()
    {
        if (PlayerStats.Instance != null)
        {
            playerTransform = PlayerStats.Instance.transform;
            return;
        }
        if (PlayerMovement.Instance != null)
        {
            playerTransform = PlayerMovement.Instance.transform;
            return;
        }
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }

    private void FindContainers()
    {
        if (backpackContainer == null)
        {
            InventoryPanel invPanel = InventoryPanel.Instance != null ? InventoryPanel.Instance : FindFirstObjectByType<InventoryPanel>(FindObjectsInactive.Include);
            if (invPanel != null)
            {
                backpackContainer = invPanel.ItemContainer;
            }
        }
        if (backpackContainer == null)
        {
            PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
            if (ps != null && ps.itemContainer != null)
            {
                backpackContainer = ps.itemContainer;
            }
        }
        if (backpackContainer == null)
        {
            ItemContainer[] containers = GameAssetHelper.LoadAll<ItemContainer>();
            for (int i = 0; i < containers.Length; i++)
            {
                if (containers[i] != null && !containers[i].name.ToLower().Contains("chest") && !containers[i].name.ToLower().Contains("loot"))
                {
                    backpackContainer = containers[i];
                    break;
                }
            }
        }

        if (chestContainer == null)
        {
            HomeChest homeChest = HomeChest.Instance != null ? HomeChest.Instance : FindFirstObjectByType<HomeChest>(FindObjectsInactive.Include);
            if (homeChest != null && homeChest.chestContainer != null)
            {
                chestContainer = homeChest.chestContainer;
            }
        }
        if (chestContainer == null)
        {
            ItemContainer[] containers = GameAssetHelper.LoadAll<ItemContainer>();
            for (int i = 0; i < containers.Length; i++)
            {
                if (containers[i] != null && containers[i].name.ToLower().Contains("homechest"))
                {
                    chestContainer = containers[i];
                    break;
                }
            }
        }
    }

    private float nextPlayerSearchTime = 0f;
    private Vector3 lastCheckedPlayerPos = new Vector3(float.MinValue, float.MinValue, 0f);

    private void Update()
    {
        if (isCooking)
        {
            if (Time.time >= cookStartTime + cookDuration)
            {
                FinishCookingImmediate();
            }
        }

        if (playerTransform == null)
        {
            if (Time.time >= nextPlayerSearchTime)
            {
                nextPlayerSearchTime = Time.time + 0.5f;
                FindPlayer();
            }
        }

        if (playerTransform != null)
        {
            Vector3 currentPPos = playerTransform.position;
            if (currentPPos != lastCheckedPlayerPos)
            {
                lastCheckedPlayerPos = currentPPos;
                float sqrDist = ((Vector2)(transform.position - currentPPos)).sqrMagnitude;
                bool wasInRange = playerInRange;
                playerInRange = (sqrDist <= interactDistance * interactDistance);

                if (wasInRange && !playerInRange && isOpen)
                {
                    CloseKitchen();
                }
            }
        }

        if (playerInRange && Input.GetKeyDown(KeyCode.E))
        {
            if (!isOpen && UIEscapeManager.IsAnyModalUIOpen()) return;

            if (playerTransform != null && HomeChest.Instance != null && HomeChest.Instance.playerInRange)
            {
                float distToKitchen = ((Vector2)(transform.position - playerTransform.position)).sqrMagnitude;
                float distToChest = ((Vector2)(HomeChest.Instance.transform.position - playerTransform.position)).sqrMagnitude;
                if (distToChest < distToKitchen) return;
            }

            Interact();
        }

        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            UIEscapeManager.ConsumeEscape();
            CloseKitchen();
        }
    }

    private void OnMouseDown()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;

        if (playerInRange && (isOpen || !UIEscapeManager.IsAnyModalUIOpen()))
        {
            Interact();
        }
    }

    public void Interact()
    {
        if (isOpen)
        {
            CloseKitchen();
        }
        else
        {
            if (TutorialManager.Instance != null && !TutorialManager.Instance.IsInteractionAllowed(TutorialManager.TutorialInteraction.Cooking))
            {
                DamagePopupManager.ShowText(transform.position + Vector3.up * 1.0f, "Chưa đến lúc nấu ăn! Hãy làm theo hướng dẫn.", Color.yellow, 2.0f);
                return;
            }

            OpenKitchen();
        }
    }

    public void OpenKitchen()
    {
        // Close chest or statue if open
        if (ChestUI.Instance != null && ChestUI.Instance.IsOpen)
        {
            if (HomeChest.Instance != null) HomeChest.Instance.CloseChest();
            else ChestUI.Instance.Close();
        }
        if (StatueUI.Instance != null && StatueUI.Instance.IsOpen)
        {
            StatueUI.Instance.Close();
        }

        FindContainers();

        KitchenUI ui = KitchenUI.EnsureInstance();
        if (ui != null)
        {
            ui.Open(this, backpackContainer, chestContainer);
            Debug.Log("[KitchenStation] Opened Kitchen UI at Base.");
        }
        else
        {
            Debug.LogWarning("[KitchenStation] KitchenUI could not be created or found!");
        }
    }

    public void CloseKitchen()
    {
        if (KitchenUI.Instance != null && KitchenUI.Instance.IsOpen)
        {
            KitchenUI.Instance.Close();
        }
    }

    public void OnUIClosed()
    {
        // UI closed callback
    }

    public void StartCooking(RecipeData recipe, float duration = 4.0f)
    {
        isCooking = true;
        cookStartTime = Time.time;
        cookDuration = duration;
        cookingRecipe = recipe;
        completedRecipe = null;
        completedAmount = 0;
        SaveCookingState();
        AudioManager.Instance?.PlayCookStartSFX();
    }

    public void CancelCooking()
    {
        isCooking = false;
        cookingRecipe = null;
        completedRecipe = null;
        completedAmount = 0;
        SaveCookingState();
    }

    public bool ClaimFood(ItemContainer destinationContainer, out string failReason)
    {
        failReason = "";
        if (completedRecipe == null)
        {
            failReason = "Không có món ăn nào đang chờ nhận!";
            return false;
        }
        if (completedRecipe.resultFood == null)
        {
            completedRecipe = null;
            completedAmount = 0;
            SaveCookingState();
            failReason = "Dữ liệu món ăn bị lỗi, đã dọn bếp!";
            return false;
        }

        if (destinationContainer == null)
        {
            failReason = "Không tìm thấy Balo!";
            return false;
        }

        int claimAmt = Mathf.Max(1, completedAmount);
        if (!destinationContainer.CanAddItem(completedRecipe.resultFood, claimAmt))
        {
            failReason = "Balo đầy! Hãy dọn chỗ trống trước khi nhận món ăn.";
            return false;
        }

        destinationContainer.AddItem(completedRecipe.resultFood, claimAmt);
        PlayerStats.Instance?.SaveBackpack(true);

        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.DiscoverRecipe(completedRecipe);
            ProgressionManager.Instance.UnlockRecipe(completedRecipe);
        }

        if (VFXManager.Instance != null)
        {
            VFXManager.Instance.PlayCookingSparkles(transform.position);
        }

        AudioManager.Instance?.PlayPickupSFX();

        completedRecipe = null;
        completedAmount = 0;
        SaveCookingState();
        return true;
    }

    public void FinishCookingImmediate()
    {
        if (!isCooking) return;

        isCooking = false;
        if (cookingRecipe != null)
        {
            completedRecipe = cookingRecipe;
            completedAmount = cookingRecipe.resultAmount > 0 ? cookingRecipe.resultAmount : 1;

            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.DiscoverRecipe(completedRecipe);
                ProgressionManager.Instance.UnlockRecipe(completedRecipe);
            }
        }
        cookingRecipe = null;
        SaveCookingState();

        if (VFXManager.Instance != null)
        {
            VFXManager.Instance.PlayCookingSparkles(transform.position);
        }

        AudioManager.Instance?.PlayCookCompleteSFX();

        if (KitchenUI.Instance != null && KitchenUI.Instance.IsOpen)
        {
            KitchenUI.Instance.OnStationFinishedCooking();
        }
    }

    private Sprite FindFirstSprite(params string[] spriteNames)
    {
        if (spriteNames == null || spriteNames.Length == 0) return null;

        for (int s = 0; s < spriteNames.Length; s++)
        {
            string sName = spriteNames[s];
            if (string.IsNullOrEmpty(sName)) continue;

            Sprite cached = RuntimeAssetRegistry.Instance?.FindSprite(sName) ?? DungeonUIAssetHelper.FindSprite(sName);
            if (cached != null) return cached;
        }

        Sprite[] sprites = Resources.FindObjectsOfTypeAll<Sprite>();
        for (int s = 0; s < spriteNames.Length; s++)
        {
            string sName = spriteNames[s];
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null && sprites[i].name.Equals(sName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return sprites[i];
                }
            }
        }
        for (int s = 0; s < spriteNames.Length; s++)
        {
            string sName = spriteNames[s];
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null && sprites[i].name.IndexOf(sName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return sprites[i];
                }
            }
        }
        return null;
    }
}
