using UnityEngine;

/// <summary>
/// A player-crafted, placeable storage chest in Base or Farm zones.
/// Opens the shared ChestUI and persists its own ItemContainer under chestId.
/// </summary>
public class PlacedChest : MonoBehaviour, IInteractable
{
    public static PlacedChest ActiveOpenChest { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ActiveOpenChest = null;
    }

    public string chestId;
    public string sourceItemName;
    public PlaceableKind placeableKind = PlaceableKind.WoodChest;
    public int slotCapacity = 24;
    public ItemContainer chestContainer;

    [SerializeField] private float interactDistance = 1.6f;
    public bool playerInRange;

    private SpriteRenderer spriteRenderer;
    private Collider2D col;
    private Transform playerTransform;
    private Sprite closedSprite;
    private Sprite openSprite;
    private bool _isOpen;

    public bool IsOpen => _isOpen && ChestUI.Instance != null && ChestUI.Instance.IsOpen;

    public void Initialize(string id, string itemName, PlaceableKind kind, int capacity, Sprite closedSp, Sprite openSp)
    {
        chestId = id;
        sourceItemName = itemName;
        placeableKind = kind;
        slotCapacity = Mathf.Max(8, capacity);
        closedSprite = closedSp;
        openSprite = openSp;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (col == null) col = GetComponent<Collider2D>();

        if (spriteRenderer != null && closedSprite != null)
        {
            spriteRenderer.sprite = closedSprite;
        }

        EnsureContainer();
        LoadChestData();
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
    }

    private void Start()
    {
        EnsureContainer();
        LoadChestData();
    }

    private void EnsureContainer()
    {
        if (chestContainer == null)
        {
            chestContainer = ScriptableObject.CreateInstance<ItemContainer>();
            chestContainer.name = $"PlacedChest_{chestId}";
            chestContainer.maxSlots = Mathf.Max(8, slotCapacity);
            chestContainer.EnsureSlots();
        }
    }

    private void FindPlayer()
    {
        if (PlayerStats.Instance != null) playerTransform = PlayerStats.Instance.transform;
        else if (PlayerMovement.Instance != null) playerTransform = PlayerMovement.Instance.transform;
        else
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }
    }

    private void Update()
    {
        if (playerTransform == null) FindPlayer();
        if (playerTransform != null)
        {
            Vector3 center = col != null ? col.bounds.center : transform.position;
            playerInRange = ((Vector2)center - (Vector2)playerTransform.position).sqrMagnitude <= interactDistance * interactDistance;
        }

        if (_isOpen && (ChestUI.Instance == null || !ChestUI.Instance.IsOpen))
        {
            OnChestClosedInternal();
        }

        if (!playerInRange && _isOpen)
        {
            CloseChest();
            return;
        }

        if (playerInRange && Input.GetKeyDown(KeyCode.E))
        {
            if (_isOpen)
            {
                WorldInteractionRouter.ConsumeInteractFrame();
                CloseChest();
            }
            else if (WorldInteractionRouter.TryConsumeForTarget(this))
            {
                Interact();
            }
        }
    }

    private void OnMouseDown()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;
        if (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsTransitioning) return;
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked) return;

        if (!playerInRange) return;

        // Pick up empty chest if player hits it with Axe or Pickaxe
        ItemData sel = InventoryButton.selectedItem;
        if (sel != null && sel.itemType == ItemData.ItemType.Tool &&
            (sel.toolType == ItemData.ToolType.Axe || sel.toolType == ItemData.ToolType.Pickaxe))
        {
            if (IsEmpty())
            {
                TryPickupEmptyChest();
                return;
            }
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, "Hãy lấy hết đồ trong rương trước khi thu hồi!", Color.yellow, 2.2f);
            return;
        }

        if (_isOpen || !UIEscapeManager.IsAnyModalUIOpen())
        {
            Interact();
        }
    }

    public void Interact()
    {
        if (_isOpen)
        {
            CloseChest();
        }
        else
        {
            OpenChest();
        }
    }

    public void OpenChest()
    {
        if (HomeChest.Instance != null && HomeChest.Instance.isOpen)
        {
            HomeChest.Instance.CloseChest();
        }
        if (ActiveOpenChest != null && ActiveOpenChest != this)
        {
            ActiveOpenChest.CloseChest();
        }

        EnsureContainer();
        LoadChestData();

        ItemContainer backpack = PlayerStats.Instance != null ? PlayerStats.Instance.itemContainer : null;
        if (backpack == null)
        {
            InventoryPanel invPanel = InventoryPanel.Instance != null ? InventoryPanel.Instance : FindFirstObjectByType<InventoryPanel>(FindObjectsInactive.Include);
            if (invPanel != null) backpack = invPanel.ItemContainer;
        }

        ChestUI ui = ChestUI.EnsureInstance();
        if (ui == null || backpack == null) return;

        _isOpen = true;
        ActiveOpenChest = this;
        if (spriteRenderer != null && openSprite != null) spriteRenderer.sprite = openSprite;
        AudioManager.Instance?.PlayChestOpenSFX();

        string title = placeableKind switch
        {
            PlaceableKind.IronChest => "RƯƠNG SẮT ĐẶT THÊM",
            PlaceableKind.GoldenChest => "RƯƠNG VÀNG ĐẶT THÊM",
            _ => "RƯƠNG GỖ ĐẶT THÊM"
        };

        ui.Open(chestContainer, backpack, title, OnChestClosedFromUI);
    }

    public void CloseChest()
    {
        if (ChestUI.Instance != null && ChestUI.Instance.IsOpen && ActiveOpenChest == this)
        {
            ChestUI.Instance.Close();
        }
        else
        {
            OnChestClosedInternal();
        }
    }

    private void OnChestClosedFromUI()
    {
        OnChestClosedInternal();
    }

    private void OnChestClosedInternal()
    {
        if (!_isOpen) return;
        _isOpen = false;
        if (ActiveOpenChest == this) ActiveOpenChest = null;
        if (spriteRenderer != null && closedSprite != null) spriteRenderer.sprite = closedSprite;
        SaveChestData(flush: false);
        PlayerStats.Instance?.SaveBackpack(false);
        GameSaveManager.RequestDeferredPrefsFlush();
        AudioManager.Instance?.PlayChestCloseSFX();
    }

    public bool IsEmpty()
    {
        EnsureContainer();
        if (chestContainer.itemSlots == null) return true;
        for (int i = 0; i < chestContainer.itemSlots.Length; i++)
        {
            if (chestContainer.itemSlots[i] != null && chestContainer.itemSlots[i].itemData != null && chestContainer.itemSlots[i].amount > 0)
                return false;
        }
        return true;
    }

    public bool TryPickupEmptyChest()
    {
        if (!IsEmpty()) return false;
        ItemContainer backpack = PlayerStats.Instance != null ? PlayerStats.Instance.itemContainer : null;
        ItemData itemAsset = ItemContainerPersistence.FindItemByName(sourceItemName);
        if (backpack != null && itemAsset != null)
        {
            if (!backpack.CanAddItem(itemAsset, 1))
            {
                DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, "Ba lô đầy, không thể thu hồi rương!", Color.yellow, 2.0f);
                return false;
            }
            backpack.AddItem(itemAsset, 1);
            PlayerStats.Instance?.SaveBackpack(false);
        }

        if (_isOpen) CloseChest();
        ItemContainerPersistence.ClearContainer(GetPersistenceKey());
        PlaceableChestManager.UnregisterPlacedChest(this);
        AudioManager.Instance?.PlayPickupSFX();
        Destroy(gameObject);
        return true;
    }

    public string GetPersistenceKey() => GetPersistenceKey(chestId);
    public static string GetPersistenceKey(string id) => $"PlacedChest_{id}";

    public void SaveChestData(bool flush = false)
    {
        if (chestContainer == null || string.IsNullOrEmpty(chestId)) return;
        ItemContainerPersistence.SaveContainer(chestContainer, GetPersistenceKey(), flush);
    }

    public void LoadChestData()
    {
        if (chestContainer == null || string.IsNullOrEmpty(chestId)) return;
        ItemContainerPersistence.LoadContainer(chestContainer, GetPersistenceKey(), clearIfMissing: true);
    }
}
