using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Top-Down Dungeon Portal at Entrance (1-way return to Base), Exit (advance to Next Floor or return to Base),
/// or Discontinuous Shortcut (jump directly to another floor).
/// </summary>
[DisallowMultipleComponent]
public class DungeonPortalInteractable : MonoBehaviour
{
    public enum PortalRole
    {
        EntranceReturn,
        FloorExit,
        Shortcut
    }

    public PortalRole role = PortalRole.FloorExit;
    public int floorNumber = 1;
    public int targetShortcutFloor = 0;
    public FloorUnlockConditionType unlockCondition = FloorUnlockConditionType.None;
    public bool isUnlocked = false;
    public ItemRequirement[] offeringRequirements;
    /// <summary>Shown while locked for a reason other than the floor's own unlock condition. Set before Initialize.</summary>
    [System.NonSerialized] public string lockedReason;

    public bool playerInRange { get; private set; }

    private SpriteRenderer sr;
    private CircleCollider2D triggerCol;
    private TextMeshPro worldBadge;
    private Light2D pointLight;
    private Transform playerTransform;
    private float nextSearchTime;
    private DungeonTopDownManager manager;

    public void Initialize(
        DungeonTopDownManager mgr,
        PortalRole portalRole,
        int floor,
        FloorUnlockConditionType condition,
        bool unlocked,
        ItemRequirement[] offerings = null,
        int shortcutFloor = 0)
    {
        manager = mgr;
        role = portalRole;
        floorNumber = floor;
        targetShortcutFloor = shortcutFloor;
        unlockCondition = condition;
        isUnlocked = unlocked;
        offeringRequirements = offerings;

        SetupVisuals();
        RefreshVisual();
    }

    private void SetupVisuals()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 10;
        sr.spriteSortPoint = SpriteSortPoint.Pivot;

        Sprite portalSprite = ResolvePortalSprite();
        sr.sprite = portalSprite ?? CreateFallbackPortalSprite();
        transform.localScale = Vector3.one;

        triggerCol = GetComponent<CircleCollider2D>();
        if (triggerCol == null) triggerCol = gameObject.AddComponent<CircleCollider2D>();
        triggerCol.isTrigger = true;
        triggerCol.radius = 1.6f;

        if (worldBadge == null)
        {
            GameObject badgeGO = new GameObject("WorldLabel");
            badgeGO.transform.SetParent(transform, false);
            badgeGO.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            worldBadge = badgeGO.AddComponent<TextMeshPro>();
            worldBadge.fontSize = 2.8f;
            worldBadge.enableAutoSizing = true;
            worldBadge.fontSizeMin = 2.0f;
            worldBadge.fontSizeMax = 2.8f;
            worldBadge.textWrappingMode = TextWrappingModes.Normal;
            worldBadge.overflowMode = TextOverflowModes.Ellipsis;
            worldBadge.alignment = TextAlignmentOptions.Center;
            worldBadge.sortingOrder = 40;
            worldBadge.rectTransform.sizeDelta = new Vector2(6.8f, 1.8f);
            badgeGO.SetActive(false);
        }

        pointLight = DungeonProceduralMapBuilder.AttachPointLight2D(gameObject, Color.cyan, 1.1f, 4.5f, 0.35f);
    }

    public void SetUnlocked(bool unlocked, bool playEffects = false)
    {
        isUnlocked = unlocked;
        RefreshVisual();
        if (unlocked && playEffects)
        {
            AudioManager.Instance?.PlayChestRewardSFX();
            VFXManager.Instance?.PlayHarvestSparkles(transform.position);
            DamagePopupManager.ShowText(transform.position + Vector3.up * 1.1f, "Cổng Dịch Chuyển Đã Mở!", new Color(0.45f, 1f, 0.7f), 2.5f);
        }
    }

    private Sprite ResolvePortalSprite()
    {
        if (role == PortalRole.EntranceReturn)
        {
            return DungeonProceduralMapBuilder.LoadGeneratedSprite("Dng_ReturnPortal") ?? DungeonUIAssetHelper.GetExitPortalSprite();
        }
        if (role == PortalRole.Shortcut)
        {
            return DungeonProceduralMapBuilder.LoadGeneratedSprite("Dng_ShortcutPortal") ?? DungeonUIAssetHelper.GetExitPortalSprite();
        }
        if (unlockCondition == FloorUnlockConditionType.ResourceOffering)
        {
            return DungeonProceduralMapBuilder.LoadGeneratedSprite(isUnlocked ? "Dng_OfferingAltar_Open" : "Dng_OfferingAltar_Locked")
                ?? DungeonUIAssetHelper.GetExitPortalSprite();
        }
        return DungeonProceduralMapBuilder.LoadGeneratedSprite(isUnlocked ? "Dng_FloorExit_Open" : "Dng_FloorExit_Locked")
            ?? DungeonUIAssetHelper.GetExitPortalSprite();
    }

    public void RefreshVisual()
    {
        if (sr != null)
        {
            Sprite updated = ResolvePortalSprite();
            if (updated != null) sr.sprite = updated;
            sr.color = (!isUnlocked && role == PortalRole.FloorExit && unlockCondition != FloorUnlockConditionType.ResourceOffering)
                ? new Color(0.92f, 0.86f, 0.90f, 1f)
                : Color.white;
        }

        if (pointLight != null)
        {
            if (role == PortalRole.EntranceReturn)
            {
                pointLight.color = new Color(0.45f, 0.82f, 1f);
                pointLight.intensity = 1.0f;
            }
            else if (role == PortalRole.Shortcut)
            {
                pointLight.color = new Color(0.85f, 0.48f, 1f);
                pointLight.intensity = 1.25f;
            }
            else if (isUnlocked)
            {
                pointLight.color = new Color(0.35f, 1f, 0.68f);
                pointLight.intensity = 1.4f;
            }
            else
            {
                pointLight.color = new Color(1f, 0.62f, 0.28f);
                pointLight.intensity = 0.95f;
            }
        }

        if (worldBadge != null)
        {
            if (role == PortalRole.EntranceReturn)
            {
                worldBadge.text = "<color=#7DD3FC>Về Nông Trại</color>";
            }
            else if (role == PortalRole.Shortcut)
            {
                worldBadge.text = isUnlocked
                    ? $"<color=#E879F9>Lối Tắt → Tầng {targetShortcutFloor}</color>"
                    : $"<color=#FCA5A5>Lối Tắt Tầng {targetShortcutFloor}: {lockedReason}</color>";
            }
            else if (isUnlocked)
            {
                worldBadge.text = $"<color=#68D391>Cổng Tầng {floorNumber} (Đã Mở)</color>";
            }
            else if (unlockCondition == FloorUnlockConditionType.ResourceOffering)
            {
                string req = DungeonOreTable.FormatOfferingSummary(offeringRequirements);
                worldBadge.text = string.IsNullOrEmpty(req)
                    ? "<color=#FDE047>Cần Dâng Lễ Vật</color>"
                    : $"<color=#FDE047>Dâng: {req}</color>";
            }
            else
            {
                string lockLabel = string.IsNullOrEmpty(lockedReason) ? DungeonFloorCatalog.GetConditionDisplayName(unlockCondition) : lockedReason;
                worldBadge.text = $"<color=#FCA5A5>{lockLabel}</color>";
            }
        }
    }

    public string GetPromptLabel()
    {
        if (role == PortalRole.EntranceReturn)
        {
            return "Về Nông Trại";
        }
        if (role == PortalRole.Shortcut)
        {
            return $"Lối Tắt Tầng {targetShortcutFloor}";
        }
        if (isUnlocked)
        {
            return floorNumber < DungeonFloorCatalog.MaxFloor ? "Cổng Qua Tầng" : "Hoàn Thành Tầng Cuối";
        }
        if (unlockCondition == FloorUnlockConditionType.ResourceOffering)
        {
            return "Dâng Lễ Vật Mở Cổng";
        }
        return "Kiểm Tra Cổng Khóa";
    }

    private void Update()
    {
        if (playerTransform == null && Time.time >= nextSearchTime)
        {
            nextSearchTime = Time.time + 0.5f;
            if (PlayerMovement.Instance != null) playerTransform = PlayerMovement.Instance.transform;
            else if (PlayerStats.Instance != null) playerTransform = PlayerStats.Instance.transform;
        }

        if (playerTransform != null)
        {
            float sqr = ((Vector2)transform.position - (Vector2)playerTransform.position).sqrMagnitude;
            playerInRange = sqr <= (2.1f * 2.1f);
            if (worldBadge != null)
            {
                bool showNear = sqr <= (5.2f * 5.2f);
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
        if (role == PortalRole.EntranceReturn)
        {
            if (manager != null)
            {
                manager.ReturnSafelyToBase();
            }
            else
            {
                ProgressionManager.Instance?.RetreatRun();
            }
            return;
        }

        if (!isUnlocked && !string.IsNullOrEmpty(lockedReason))
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 1.1f, lockedReason, new Color(1f, 0.7f, 0.35f), 2.4f);
            return;
        }

        if (role == PortalRole.Shortcut && targetShortcutFloor > 0)
        {
            int dst = Mathf.Clamp(targetShortcutFloor, 1, DungeonFloorCatalog.MaxFloor);
            ProgressionManager.Instance?.UnlockShortcutFloor(dst);
            DamagePopupManager.ShowText(transform.position + Vector3.up * 1.1f, $"Lối Tắt Tới Tầng {dst}!", new Color(0.85f, 0.55f, 1f), 2.2f);
            manager?.LoadFloor(dst, mineDepth: 1);
            return;
        }

        if (isUnlocked)
        {
            OpenExitChoices();
            return;
        }

        if (unlockCondition == FloorUnlockConditionType.ResourceOffering)
        {
            TryFulfillOffering();
            return;
        }

        // Boss condition still locked
        string msg = manager != null ? manager.GetCurrentLockHintText() : DungeonFloorCatalog.GetConditionDisplayName(unlockCondition);
        DamagePopupManager.ShowText(transform.position + Vector3.up * 1.1f, msg, new Color(1f, 0.7f, 0.35f), 2.4f);
    }

    private void TryFulfillOffering()
    {
        if (offeringRequirements == null || offeringRequirements.Length == 0)
        {
            UnlockAndNotify();
            return;
        }

        DungeonOfferingUI ui = DungeonOfferingUI.EnsureInstance();
        if (ui != null)
        {
            ui.Open(floorNumber, offeringRequirements, UnlockAndNotify);
            return;
        }

        ItemContainer backpack = PlayerStats.Instance != null ? PlayerStats.Instance.itemContainer : GameSaveManager.GetBackpackContainer();
        if (backpack == null) return;

        var missing = new List<string>();
        for (int i = 0; i < offeringRequirements.Length; i++)
        {
            var req = offeringRequirements[i];
            if (req.item == null || req.amount <= 0) continue;
            int have = backpack.GetItemCount(req.item);
            if (have < req.amount)
            {
                missing.Add($"{req.item.itemName} ({have}/{req.amount})");
            }
        }

        if (missing.Count > 0)
        {
            DamagePopupManager.ShowText(
                transform.position + Vector3.up * 1.2f,
                "Thiếu: " + string.Join(", ", missing),
                new Color(1f, 0.55f, 0.35f),
                2.8f);
            return;
        }

        for (int i = 0; i < offeringRequirements.Length; i++)
        {
            var req = offeringRequirements[i];
            if (req.item != null && req.amount > 0)
            {
                backpack.RemoveItem(req.item, req.amount);
            }
        }
        PlayerStats.Instance?.SaveBackpack(false);
        CurrentItemPanel.RefreshHotbar();
        UnlockAndNotify();
    }

    private void UnlockAndNotify()
    {
        ProgressionManager.Instance?.UnlockFloorExit(floorNumber, autoUnlockNextFloor: true);
        SetUnlocked(true, playEffects: true);
        manager?.RefreshFloorBanner();
    }

    private void OpenExitChoices()
    {
        if (manager != null)
        {
            manager.OpenExitPortalUI(floorNumber);
        }
    }

    private static Sprite CreateFallbackPortalSprite()
    {
        Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[32 * 32];
        Vector2 c = new Vector2(15.5f, 15.5f);
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                if (d < 14f && d > 10f) pixels[y * 32 + x] = new Color(0.75f, 0.85f, 0.95f, 1f);
                else if (d <= 10f) pixels[y * 32 + x] = new Color(0.25f, 0.78f, 1f, 0.85f);
                else pixels[y * 32 + x] = Color.clear;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 16f);
    }
}
