using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum DungeonMapNpcKind
{
    MerchantHub,
    SpecialMerchant,
    EventAltar,
    TreasureChest,
    Campfire
}

/// <summary>
/// Top-Down interactive stations inside Dungeon floors:
/// Fixed Merchant Hub, Special Event Merchant, Event Altar, Treasure Chest, and Campfire.
/// </summary>
[DisallowMultipleComponent]
public class DungeonMapNpcInteractable : MonoBehaviour
{
    public DungeonMapNpcKind npcKind = DungeonMapNpcKind.EventAltar;
    public int floorNumber = 1;
    public bool isConsumed = false;
    public bool playerInRange { get; private set; }

    private SpriteRenderer sr;
    private CircleCollider2D triggerCol;
    private TextMeshPro worldBadge;
    private Transform playerTransform;
    private float nextSearchTime;
    private DungeonTopDownManager manager;

    public void Initialize(DungeonTopDownManager mgr, DungeonMapNpcKind kind, int floor)
    {
        manager = mgr;
        npcKind = kind;
        floorNumber = floor;
        isConsumed = false;
        SetupVisuals();
        RefreshLabel();
    }

    private void SetupVisuals()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 10;
        sr.spriteSortPoint = SpriteSortPoint.Pivot;

        string spriteName = npcKind switch
        {
            DungeonMapNpcKind.MerchantHub => "Tent_Big",
            DungeonMapNpcKind.SpecialMerchant => "Tent_Small",
            DungeonMapNpcKind.TreasureChest => "Golden_Chest_Anim_0",
            DungeonMapNpcKind.Campfire => "Campfire_Anim_0",
            _ => "Dng_EventAltar"
        };

        Sprite sp = npcKind == DungeonMapNpcKind.EventAltar
            ? DungeonProceduralMapBuilder.LoadGeneratedSprite("Dng_EventAltar")
            : (RuntimeAssetRegistry.Instance != null ? RuntimeAssetRegistry.Instance.FindSprite(spriteName) : null);
        sr.sprite = sp ?? CreateFallbackIcon(npcKind);

        if (npcKind == DungeonMapNpcKind.MerchantHub)
        {
            transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            DungeonProceduralMapBuilder.AttachContactShadow(gameObject, -0.75f, 3.4f, 1.8f);
        }
        else if (npcKind == DungeonMapNpcKind.SpecialMerchant)
        {
            transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            DungeonProceduralMapBuilder.AttachContactShadow(gameObject, -0.65f, 2.4f, 1.4f);
        }
        else if (npcKind == DungeonMapNpcKind.TreasureChest)
        {
            DungeonProceduralMapBuilder.AttachContactShadow(gameObject, -0.35f, 1.0f, 0.9f);
        }

        triggerCol = GetComponent<CircleCollider2D>();
        if (triggerCol == null) triggerCol = gameObject.AddComponent<CircleCollider2D>();
        triggerCol.isTrigger = true;
        triggerCol.radius = 1.6f;

        if (worldBadge == null)
        {
            GameObject go = new GameObject("NpcBadge");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            worldBadge = go.AddComponent<TextMeshPro>();
            worldBadge.fontSize = 2.7f;
            worldBadge.enableAutoSizing = true;
            worldBadge.fontSizeMin = 2.0f;
            worldBadge.fontSizeMax = 2.7f;
            worldBadge.textWrappingMode = TextWrappingModes.Normal;
            worldBadge.overflowMode = TextOverflowModes.Ellipsis;
            worldBadge.alignment = TextAlignmentOptions.Center;
            worldBadge.sortingOrder = 35;
            worldBadge.rectTransform.sizeDelta = new Vector2(6.2f, 1.5f);
            go.SetActive(false);
        }

        if (npcKind == DungeonMapNpcKind.Campfire)
            DungeonProceduralMapBuilder.AttachPointLight2D(gameObject, new Color(1f, 0.68f, 0.28f), 1.35f, 5.2f, 0.45f);
        else if (npcKind == DungeonMapNpcKind.EventAltar)
            DungeonProceduralMapBuilder.AttachPointLight2D(gameObject, new Color(0.75f, 0.55f, 1f), 1.1f, 4.0f, 0.3f);
        else if (npcKind == DungeonMapNpcKind.TreasureChest)
            DungeonProceduralMapBuilder.AttachPointLight2D(gameObject, new Color(1f, 0.85f, 0.35f), 0.75f, 2.8f, 0.2f);
    }

    public void RefreshLabel()
    {
        if (worldBadge == null) return;
        if (isConsumed)
        {
            worldBadge.text = "<color=#94A3B8>(Đã dùng)</color>";
            return;
        }
        worldBadge.text = npcKind switch
        {
            DungeonMapNpcKind.MerchantHub => "<color=#FDE047>[THƯƠNG NHÂN CỐ ĐỊNH]</color>",
            DungeonMapNpcKind.SpecialMerchant => "<color=#FDE047>[THƯƠNG NHÂN ĐẶC BIỆT]</color>",
            DungeonMapNpcKind.EventAltar => "<color=#C4B5FD>[BỆ SỰ KIỆN]</color>",
            DungeonMapNpcKind.TreasureChest => "<color=#FBBF24>[RƯƠNG KHO BÁU]</color>",
            DungeonMapNpcKind.Campfire => "<color=#FB923C>[LỬA TRẠI NGHỈ CHÂN]</color>",
            _ => ""
        };
    }

    public string GetPromptLabel()
    {
        if (isConsumed) return null;
        return npcKind switch
        {
            DungeonMapNpcKind.MerchantHub => "Giao Thương (Cố Định)",
            DungeonMapNpcKind.SpecialMerchant => "Thương Nhân Đặc Biệt",
            DungeonMapNpcKind.EventAltar => "Khám Phá Sự Kiện",
            DungeonMapNpcKind.TreasureChest => "Mở Rương Kho Báu",
            DungeonMapNpcKind.Campfire => "Nghỉ Ngơi / Nấu Ăn",
            _ => "Tương Tác"
        };
    }

    private void Update()
    {
        if (isConsumed)
        {
            playerInRange = false;
            return;
        }

        if (playerTransform == null && Time.time >= nextSearchTime)
        {
            nextSearchTime = Time.time + 0.5f;
            if (PlayerMovement.Instance != null) playerTransform = PlayerMovement.Instance.transform;
            else if (PlayerStats.Instance != null) playerTransform = PlayerStats.Instance.transform;
        }

        if (playerTransform != null)
        {
            float sqr = ((Vector2)transform.position - (Vector2)playerTransform.position).sqrMagnitude;
            playerInRange = sqr <= (2.0f * 2.0f);
            if (worldBadge != null)
            {
                bool showNear = !isConsumed && sqr <= (4.6f * 4.6f);
                if (worldBadge.gameObject.activeSelf != showNear) worldBadge.gameObject.SetActive(showNear);
            }
        }

        if (playerInRange && WorldInteractionRouter.TryConsumeForTarget(this))
        {
            Interact();
        }
    }

    public void Interact()
    {
        if (isConsumed) return;

        PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
        ItemContainer backpack = ps != null ? ps.itemContainer : GameSaveManager.GetBackpackContainer();

        switch (npcKind)
        {
            case DungeonMapNpcKind.MerchantHub:
                OpenMerchant(MerchantEvent.MerchantMode.FixedHub, backpack);
                break;

            case DungeonMapNpcKind.SpecialMerchant:
                OpenMerchant(MerchantEvent.MerchantMode.SpecialEvent, backpack);
                break;

            case DungeonMapNpcKind.EventAltar:
                OpenEventAltar(ps, backpack);
                break;

            case DungeonMapNpcKind.TreasureChest:
                OpenTreasureChest(backpack);
                break;

            case DungeonMapNpcKind.Campfire:
                OpenCampfire(ps, backpack);
                break;
        }
    }

    private void OpenMerchant(MerchantEvent.MerchantMode mode, ItemContainer backpack)
    {
        MerchantEvent merchant = MerchantEvent.Instance != null ? MerchantEvent.Instance : FindFirstObjectByType<MerchantEvent>(FindObjectsInactive.Include);
        if (merchant == null)
        {
            GameObject mGO = new GameObject("MerchantEvent");
            merchant = mGO.AddComponent<MerchantEvent>();
        }
        merchant.ConfigureForFloor(floorNumber, mode);

        MerchantUI ui = MerchantUI.EnsureInstance();
        if (ui != null)
        {
            ui.Open(merchant, backpack, onContinue: null);
        }
    }

    private void OpenEventAltar(PlayerStats ps, ItemContainer backpack)
    {
        DungeonEventManager evtMgr = DungeonEventManager.Instance != null ? DungeonEventManager.Instance : FindFirstObjectByType<DungeonEventManager>(FindObjectsInactive.Include);
        if (evtMgr == null)
        {
            GameObject em = new GameObject("DungeonEventManager");
            evtMgr = em.AddComponent<DungeonEventManager>();
        }

        DungeonEvent evt = evtMgr.GetRandomEvent();
        DungeonEventUI ui = DungeonEventUI.EnsureInstance();
        if (ui != null && evt != null)
        {
            isConsumed = true;
            RefreshLabel();
            ui.OpenEvent(evt, ps, backpack, onComplete: null);
        }
    }

    private void OpenTreasureChest(ItemContainer backpack)
    {
        isConsumed = true;
        RefreshLabel();
        if (sr != null) sr.color = new Color(0.6f, 0.6f, 0.6f, 0.85f);

        RewardChest chest = FindFirstObjectByType<RewardChest>(FindObjectsInactive.Include);
        if (chest == null)
        {
            GameObject go = new GameObject("RewardChest");
            chest = go.AddComponent<RewardChest>();
        }

        List<ItemSlot> loot = chest.GenerateChestLoot(null, Mathf.Max(1, floorNumber));
        RewardUI rewardUI = RewardUI.EnsureInstance();
        if (rewardUI != null)
        {
            AudioManager.Instance?.PlayChestRewardSFX();
            rewardUI.Open(chest, loot, backpack, onComplete: null);
        }
    }

    private void OpenCampfire(PlayerStats ps, ItemContainer backpack)
    {
        Camp camp = FindFirstObjectByType<Camp>(FindObjectsInactive.Include);
        if (camp == null)
        {
            GameObject go = new GameObject("Camp");
            camp = go.AddComponent<Camp>();
        }
        CampUI campUI = CampUI.EnsureInstance();
        if (campUI != null)
        {
            camp.isSafeHubCamp = true;
            camp.OpenCamp(ps, backpack, null);
            camp.mustContinue = false;
            campUI.ShowCampScreen();
        }
        else if (ps != null)
        {
            ps.Heal(20);
            ps.RestoreStamina(35);
            DamagePopupManager.ShowText(transform.position + Vector3.up, "Nghỉ ngơi: +20 HP, +35 Thể lực!", new Color(0.45f, 1f, 0.65f), 2f);
        }
    }

    private static Sprite CreateFallbackIcon(DungeonMapNpcKind kind)
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16 * 16];
        Color c = kind switch
        {
            DungeonMapNpcKind.MerchantHub => new Color(0.25f, 0.65f, 0.95f, 1f),
            DungeonMapNpcKind.SpecialMerchant => new Color(0.95f, 0.72f, 0.25f, 1f),
            DungeonMapNpcKind.TreasureChest => new Color(1f, 0.82f, 0.20f, 1f),
            DungeonMapNpcKind.Campfire => new Color(1f, 0.45f, 0.15f, 1f),
            _ => new Color(0.72f, 0.48f, 0.98f, 1f)
        };
        for (int i = 0; i < pixels.Length; i++) pixels[i] = c;
        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}
