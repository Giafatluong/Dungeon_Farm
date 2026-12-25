
using UnityEngine;
using System.Collections.Generic;

public class PlayerInteraction : MonoBehaviour
{
    public List<FarmPlot> currentFarmPlots = new List<FarmPlot>();
    public List<BedInteraction> currentBeds = new List<BedInteraction>();
    public InventoryController inventoryController;

    public LayerMask farmPlotLayer;

    private static readonly Collider2D[] overlapBuffer = new Collider2D[16];

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out FarmPlot farmPlot) && !currentFarmPlots.Contains(farmPlot))
        {
            currentFarmPlots.Add(farmPlot);
        }

        if (other.TryGetComponent(out BedInteraction bed) && !currentBeds.Contains(bed))
        {
            currentBeds.Add(bed);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent(out FarmPlot farmPlot))
        {
            currentFarmPlots.Remove(farmPlot);
        }

        if (other.TryGetComponent(out BedInteraction bed))
        {
            currentBeds.Remove(bed);
        }
    }

    private Camera mainCam;
    private int _lastHoveredFrame = -1;
    private FarmPlot _cachedHoveredPlot;
    private bool _cachedIsNear;
    private ContactFilter2D _cachedPlotFilter;
    private bool _hasPlotFilterInitialized = false;
    private int _lastFarmPlotLayerMask = int.MinValue;

    private void Awake()
    {
        if (currentFarmPlots != null) currentFarmPlots.Clear();
        if (currentBeds != null) currentBeds.Clear();
        mainCam = Camera.main;
        if (inventoryController == null)
        {
            inventoryController = InventoryController.Instance != null ? InventoryController.Instance : FindFirstObjectByType<InventoryController>();
        }
    }

    public static PlayerInteraction InstanceOrFind(Transform fallbackRoot = null)
    {
        if (fallbackRoot != null && fallbackRoot.TryGetComponent(out PlayerInteraction pi)) return pi;
        return FindFirstObjectByType<PlayerInteraction>();
    }

    /// <summary>
    /// True when the player is free to interact with world objects (no modal UI / inventory open).
    /// </summary>
    public bool CanInteractNow()
    {
        if (FishingMiniUI.IsActive || PlayerActionAnimator.IsActionOnCooldown) return false;
        if (CombatManager.Instance != null && (CombatManager.Instance.isCombatActive || CombatManager.Instance.isPreparingCombat)) return false;
        if (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsActuallyVisible()) return false;
        if (IsAnyUIOpen()) return false;
        if (inventoryController == null) inventoryController = InventoryController.Instance;
        if (inventoryController != null && (!inventoryController.isInteractable || inventoryController.IsInventoryOpen)) return false;
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked) return false;
        return true;
    }

    private FarmPlot _lastSweptPlot = null;
    private float _sweepCooldownTimer = 0f;

    private void Update()
    {
        if (FishingMiniUI.IsActive) return;
        if (CombatManager.Instance != null && (CombatManager.Instance.isCombatActive || CombatManager.Instance.isPreparingCombat)) return;
        if (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsActuallyVisible()) return;
        if (IsAnyUIOpen()) return;
        if (inventoryController == null) inventoryController = InventoryController.Instance;
        if (inventoryController != null && (!inventoryController.isInteractable || inventoryController.IsInventoryOpen)) return;
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked) return;

        // Continuous sweep farming: single click or drag/hold across plots
        bool pointerOverUI = UnityEngine.EventSystems.EventSystem.current != null &&
                             UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

        if (!pointerOverUI)
        {
            if (Input.GetMouseButtonDown(0))
            {
                if (PlayerActionAnimator.IsActionOnCooldown) return;
                if (mainCam == null) mainCam = Camera.main;
                Vector3 mouseWorldPos = mainCam != null ? mainCam.ScreenToWorldPoint(Input.mousePosition) : Vector3.zero;
                mouseWorldPos.z = 0f;

                ResourceNode resourceNode = GetHoveredResourceNode(mouseWorldPos);
                if (resourceNode != null && resourceNode.IsPlayerInRange(transform.position))
                {
                    resourceNode.TryHit();
                    return;
                }

                ItemData sel = InventoryButton.selectedItem;
                if (CampfireItem.IsCampfire(sel))
                {
                    CampfireItem.TryUse(sel);
                    return;
                }
                if (sel is PlaceableItemData placeableItem)
                {
                    PlaceableChestManager.TryPlaceChestAt(placeableItem, mouseWorldPos);
                    return;
                }

                bool explicitlyHoldingWaterCan = sel != null && sel.itemType == ItemData.ItemType.Tool && sel.toolType == ItemData.ToolType.WateringCan;
                bool holdingFishingRod = !explicitlyHoldingWaterCan && PlayerEquipmentManager.ResolveUsableTool(ItemData.ToolType.FishingRod, includeBackpack: false) != null;
                if (holdingFishingRod)
                {
                    FishingSpot fishingSpot = GetHoveredFishingSpot(mouseWorldPos);
                    if (fishingSpot != null)
                    {
                        if (fishingSpot.IsPlayerInRange(transform.position, mouseWorldPos))
                        {
                            fishingSpot.TryStartFishing(mouseWorldPos);
                        }
                        return;
                    }
                }

                bool hasWaterCan = PlayerEquipmentManager.ResolveUsableTool(ItemData.ToolType.WateringCan, includeBackpack: false) != null;
                WaterSource waterSource = GetHoveredWaterSource(mouseWorldPos);
                if (waterSource != null && hasWaterCan)
                {
                    if (waterSource.IsPlayerInRange(transform.position, mouseWorldPos))
                    {
                        waterSource.TryRefillWater(mouseWorldPos);
                    }
                    return;
                }

                FarmPlot plot = GetHoveredFarmPlot(out bool isNear);
                if (plot != null && isNear)
                {
                    _lastSweptPlot = plot;
                    bool didAct = ExecuteFarmPlotInteraction(plot, allowCropDestroy: true);
                    bool usingTool = (sel != null && sel.itemType == ItemData.ItemType.Tool) ||
                                     PlayerEquipmentManager.GetEquippedTool() != null;
                    _sweepCooldownTimer = didAct ? (usingTool ? 0.54f : 0.26f) : 0.15f;
                }
            }
            else if (Input.GetMouseButton(0))
            {
                _sweepCooldownTimer -= Time.deltaTime;
                if (_sweepCooldownTimer <= 0f && !PlayerActionAnimator.IsActionOnCooldown)
                {
                    FarmPlot plot = GetHoveredFarmPlot(out bool isNear);
                    if (plot != null && isNear && plot != _lastSweptPlot)
                    {
                bool hasWaterCanSweep = PlayerEquipmentManager.ResolveUsableTool(ItemData.ToolType.WateringCan, includeBackpack: false) != null;
                if (plot.currentState == FarmPlot.State.Ready ||
                    plot.currentState == FarmPlot.State.Empty ||
                    plot.currentState == FarmPlot.State.Tilled ||
                    (plot.currentState == FarmPlot.State.Planted && !plot.isWatered && hasWaterCanSweep))
                        {
                            _lastSweptPlot = plot;
                            bool didAct = ExecuteFarmPlotInteraction(plot, allowCropDestroy: false);
                            ItemData selSweep = InventoryButton.selectedItem;
                            bool usingTool = (selSweep != null && selSweep.itemType == ItemData.ItemType.Tool) ||
                                             PlayerEquipmentManager.GetEquippedTool() != null;
                            _sweepCooldownTimer = didAct ? (usingTool ? 0.54f : 0.26f) : 0.15f;
                        }
                    }
                }
            }
            else
            {
                _lastSweptPlot = null;
            }
        }
        else
        {
            _lastSweptPlot = null;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (WorldInteractionRouter.IsInteractConsumedThisFrame()) return;
            if (IsAnyUIOpen() || PlayerActionAnimator.IsActionOnCooldown) return;

            var candidate = WorldInteractionRouter.FindBestCandidate(transform.position, this);
            if (candidate.kind == WorldInteractionRouter.TargetKind.None) return;

            // Primary stations handle themselves if already running Update(), or we can fall back cleanly for tool/crop/bed
            if (candidate.kind == WorldInteractionRouter.TargetKind.Fishing && candidate.component is FishingSpot spot)
            {
                WorldInteractionRouter.ConsumeInteractFrame();
                spot.TryStartFishing(candidate.actionPoint);
                return;
            }
            if (candidate.kind == WorldInteractionRouter.TargetKind.WaterRefill && candidate.component is WaterSource water)
            {
                WorldInteractionRouter.ConsumeInteractFrame();
                water.TryRefillWater(candidate.actionPoint);
                return;
            }
            if (candidate.kind == WorldInteractionRouter.TargetKind.ReadyCrop && candidate.component is FarmPlot plot)
            {
                if (TutorialManager.Instance == null || TutorialManager.Instance.IsInteractionAllowed(TutorialManager.TutorialInteraction.HarvestCrop))
                {
                    WorldInteractionRouter.ConsumeInteractFrame();
                    plot.Harvest();
                }
                return;
            }
            if (candidate.kind == WorldInteractionRouter.TargetKind.Bed)
            {
                WorldInteractionRouter.ConsumeInteractFrame();
                InteractBed();
                return;
            }
        }
    }

    public bool IsAnyUIOpen()
    {
        return UIEscapeManager.IsAnyModalUIOpen(includeInventory: false, includeMainMenu: true);
    }

    public FarmPlot GetHoveredFarmPlot(out bool isNear)
    {
        if (Time.frameCount == _lastHoveredFrame)
        {
            isNear = _cachedIsNear;
            return _cachedHoveredPlot;
        }

        _lastHoveredFrame = Time.frameCount;
        isNear = false;
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null)
        {
            _cachedHoveredPlot = null;
            _cachedIsNear = false;
            return null;
        }
        Vector2 mousePosition = mainCam.ScreenToWorldPoint(Input.mousePosition);

        if (!_hasPlotFilterInitialized || _lastFarmPlotLayerMask != farmPlotLayer.value)
        {
            _cachedPlotFilter = ContactFilter2D.noFilter;
            _cachedPlotFilter.useTriggers = true;
            if (farmPlotLayer.value != 0)
            {
                _cachedPlotFilter.SetLayerMask(farmPlotLayer);
            }
            _lastFarmPlotLayerMask = farmPlotLayer.value;
            _hasPlotFilterInitialized = true;
        }

        int hitCount = Physics2D.OverlapPoint(mousePosition, _cachedPlotFilter, overlapBuffer);
        if (hitCount <= 0)
        {
            _cachedHoveredPlot = null;
            _cachedIsNear = false;
            return null;
        }

        FarmPlot farmPlot = null;
        for (int i = 0; i < hitCount; i++)
        {
            if (overlapBuffer[i] != null && overlapBuffer[i].TryGetComponent(out farmPlot))
            {
                break;
            }
        }

        if (farmPlot == null)
        {
            _cachedHoveredPlot = null;
            _cachedIsNear = false;
            return null;
        }

        for (int i = currentFarmPlots.Count - 1; i >= 0; i--)
        {
            if (currentFarmPlots[i] == null) currentFarmPlots.RemoveAt(i);
        }

        isNear = currentFarmPlots.Contains(farmPlot) || ((Vector2)transform.position - (Vector2)farmPlot.transform.position).sqrMagnitude <= 6.25f;
        _cachedHoveredPlot = farmPlot;
        _cachedIsNear = isNear;
        return farmPlot;
    }

    private bool TryWaterArea(FarmPlot rootPlot, ItemData waterCan)
    {
        if (rootPlot == null || waterCan == null) return false;
        int tier = Mathf.Max(1, waterCan.toolTier);
        if (tier <= 1) return rootPlot.Water(waterCan);

        List<FarmPlot> targets = rootPlot.GetToolAreaPlots(tier, transform.position);
        bool anyWatered = false;
        for (int i = 0; i < targets.Count; i++)
        {
            FarmPlot target = targets[i];
            if (target != null && (target.currentState == FarmPlot.State.Planted || target.currentState == FarmPlot.State.Tilled) && !target.isWatered)
            {
                if (target.Water(waterCan, skipStamina: anyWatered, playEffects: !anyWatered))
                {
                    anyWatered = true;
                }
                else
                {
                    break;
                }
            }
        }
        return anyWatered;
    }

    public bool ExecuteFarmPlotInteraction(FarmPlot farmPlot, bool allowCropDestroy = false)
    {
        if (farmPlot == null) return false;

        ItemData selectedItem = InventoryButton.selectedItem;
        bool holdingTool = selectedItem != null && selectedItem.itemType == ItemData.ItemType.Tool;
        bool holdingSeed = selectedItem != null && selectedItem.itemType == ItemData.ItemType.Seed;
        ItemData usableHoe = PlayerEquipmentManager.ResolveUsableTool(ItemData.ToolType.Hoe, includeBackpack: false);
        ItemData usableWaterCan = PlayerEquipmentManager.ResolveUsableTool(ItemData.ToolType.WateringCan, includeBackpack: false);
        bool holdingDestroyTool = holdingTool &&
                                  (selectedItem.toolType == ItemData.ToolType.Hoe ||
                                   selectedItem.toolType == ItemData.ToolType.Axe);

        if (farmPlot.currentState == FarmPlot.State.Empty)
        {
            bool holdingOtherTool = holdingSeed || (holdingTool && selectedItem.toolType != ItemData.ToolType.Hoe);
            if (holdingOtherTool || usableHoe == null) return false;
            int tier = Mathf.Max(1, usableHoe.toolTier);
            if (tier <= 1) return farmPlot.Till(usableHoe);

            List<FarmPlot> targets = farmPlot.GetToolAreaPlots(tier, transform.position);
            bool anyTilled = false;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null && targets[i].currentState == FarmPlot.State.Empty)
                {
                    if (targets[i].Till(usableHoe, skipStamina: anyTilled, playEffects: !anyTilled))
                    {
                        anyTilled = true;
                    }
                    else if (!anyTilled)
                    {
                        break;
                    }
                }
            }
            return anyTilled;
        }
        else if (farmPlot.currentState == FarmPlot.State.Tilled)
        {
            bool holdingOtherAction = holdingSeed || (holdingTool && selectedItem.toolType != ItemData.ToolType.WateringCan);
            if (usableWaterCan != null && !holdingOtherAction && !farmPlot.isWatered)
            {
                return TryWaterArea(farmPlot, usableWaterCan);
            }
            if (TutorialManager.Instance != null && !TutorialManager.Instance.IsInteractionAllowed(TutorialManager.TutorialInteraction.PlantSeed))
            {
                DamagePopupManager.ShowText(farmPlot.transform.position + Vector3.up * 0.8f, "Chưa đến lúc gieo hạt!", Color.yellow, 1.5f);
                return false;
            }
            return farmPlot.Planted();
        }
        else if (farmPlot.currentState == FarmPlot.State.Ready)
        {
            if (TutorialManager.Instance != null && !TutorialManager.Instance.IsInteractionAllowed(TutorialManager.TutorialInteraction.HarvestCrop))
            {
                DamagePopupManager.ShowText(farmPlot.transform.position + Vector3.up * 0.8f, "Chưa đến lúc thu hoạch!", Color.yellow, 1.5f);
                return false;
            }
            farmPlot.Harvest();
            return true;
        }
        else if (farmPlot.currentState == FarmPlot.State.Planted && farmPlot.currentCrop != null)
        {
            if (allowCropDestroy && holdingDestroyTool)
            {
                return farmPlot.DestroyPlantedCrop();
            }
            if (!farmPlot.isWatered)
            {
                if (usableWaterCan != null) return TryWaterArea(farmPlot, usableWaterCan);
                if (allowCropDestroy) // Single click, not a drag across plots
                {
                    DamagePopupManager.ShowText(farmPlot.transform.position + Vector3.up * 0.8f, "Hãy chọn Bình Tưới trên Hotbar!", new Color(0.4f, 0.8f, 1f), 1.6f);
                }
            }
            return false;
        }

        return false;
    }

    private T GetHoveredComponent<T>(Vector3 mouseWorldPos) where T : Component
    {
        int hitCount = Physics2D.OverlapPoint(mouseWorldPos, ContactFilter2D.noFilter, overlapBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            if (overlapBuffer[i] != null && overlapBuffer[i].TryGetComponent(out T comp))
            {
                return comp;
            }
        }
        return null;
    }

    private ResourceNode GetHoveredResourceNode(Vector3 mouseWorldPos)
    {
        ResourceNode direct = GetHoveredComponent<ResourceNode>(mouseWorldPos);
        if (direct != null) return direct;

        ItemData sel = InventoryButton.selectedItem;
        bool holdingAxe = sel != null && sel.itemType == ItemData.ItemType.Tool && sel.toolType == ItemData.ToolType.Axe;

        ResourceNode[] allNodes = FindObjectsByType<ResourceNode>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < allNodes.Length; i++)
        {
            var node = allNodes[i];
            if (node == null || node.isDepleted) continue;

            // Nodes with an active Collider2D require clicking near their trunk/rock collider (or tree trunk/body when holding Axe)
            if (node.nodeCollider != null && node.nodeCollider.enabled)
            {
                Vector2 closest = node.nodeCollider.ClosestPoint(mouseWorldPos);
                if (Vector2.Distance(mouseWorldPos, closest) <= 0.45f)
                {
                    return node;
                }
                if (holdingAxe && node.data != null && node.data.requiredTool == ItemData.ToolType.Axe &&
                    node.spriteRenderer != null && IsInsideCoreTreeSprite(mouseWorldPos, node.spriteRenderer.bounds))
                {
                    return node;
                }
                continue;
            }

            // Stage 0 wild saplings (root-anchored, colliderless)
            if (node.GetComponent<WildTreeNode>() != null)
            {
                Vector3 p = node.transform.position;
                if (Mathf.Abs(mouseWorldPos.x - p.x) <= 0.55f &&
                    mouseWorldPos.y >= p.y - 0.15f &&
                    mouseWorldPos.y <= p.y + 1.25f)
                {
                    return node;
                }
                continue;
            }

            // Tall colliderless scene trees (e.g., Oak/Birch/Spruce placed in Base without Collider2D)
            if (node.spriteRenderer != null && node.spriteRenderer.bounds.size.y >= 2.8f)
            {
                if (IsInsideCoreTreeSprite(mouseWorldPos, node.spriteRenderer.bounds))
                {
                    return node;
                }
                continue;
            }

            // Flat colliderless stones (e.g., GroundStone_*)
            if (Vector2.Distance(mouseWorldPos, node.transform.position) <= 0.55f)
            {
                return node;
            }
        }
        return null;
    }

    private static bool IsInsideCoreTreeSprite(Vector3 worldPos, Bounds bounds)
    {
        float halfWidth = Mathf.Min(0.85f, bounds.extents.x * 0.55f);
        return Mathf.Abs(worldPos.x - bounds.center.x) <= halfWidth &&
               worldPos.y >= bounds.min.y + 0.15f &&
               worldPos.y <= bounds.max.y - 0.35f;
    }

    private FishingSpot GetHoveredFishingSpot(Vector3 mouseWorldPos)
    {
        FishingSpot[] allSpots = FindObjectsByType<FishingSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < allSpots.Length; i++)
        {
            if (allSpots[i] != null && allSpots[i].ContainsWorldPoint(mouseWorldPos))
            {
                return allSpots[i];
            }
        }
        return GetHoveredComponent<FishingSpot>(mouseWorldPos);
    }

    public bool TryGetNearbyWaterPoint(GameObject waterObj, float range, out Vector3 nearPoint)
    {
        nearPoint = transform.position;
        if (waterObj == null) return false;

        Collider2D col = waterObj.GetComponent<Collider2D>();
        if (col != null)
        {
            Vector2 closest = col.ClosestPoint(transform.position);
            if (Vector2.Distance(transform.position, closest) <= range)
            {
                nearPoint = closest;
                return true;
            }
        }

        var tm = waterObj.GetComponent<UnityEngine.Tilemaps.Tilemap>();
        if (tm != null)
        {
            Vector3Int centerCell = tm.WorldToCell(transform.position);
            int cellRadius = Mathf.CeilToInt(range);
            float bestSqr = range * range;
            bool found = false;
            for (int dx = -cellRadius; dx <= cellRadius; dx++)
            {
                for (int dy = -cellRadius; dy <= cellRadius; dy++)
                {
                    Vector3Int c = new Vector3Int(centerCell.x + dx, centerCell.y + dy, centerCell.z);
                    if (!tm.HasTile(c)) continue;
                    Vector3 worldCenter = tm.GetCellCenterWorld(c);
                    float sqr = ((Vector2)transform.position - (Vector2)worldCenter).sqrMagnitude;
                    if (sqr <= bestSqr)
                    {
                        bestSqr = sqr;
                        nearPoint = worldCenter;
                        found = true;
                    }
                }
            }
            if (found) return true;
        }

        return false;
    }

    private WaterSource GetHoveredWaterSource(Vector3 mouseWorldPos)
    {
        WaterSource[] allSources = FindObjectsByType<WaterSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < allSources.Length; i++)
        {
            if (allSources[i] != null && allSources[i].ContainsWorldPoint(mouseWorldPos))
            {
                return allSources[i];
            }
        }
        return GetHoveredComponent<WaterSource>(mouseWorldPos);
    }

        private void InteractBed()
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.IsInteractionAllowed(TutorialManager.TutorialInteraction.BedSleep))
            return;

        if (currentBeds.Count == 0)
        {
            BedInteraction[] allBeds = FindObjectsByType<BedInteraction>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allBeds.Length; i++)
            {
                if (allBeds[i] != null && allBeds[i].IsPlayerInRange(transform.position))
                {
                    currentBeds.Add(allBeds[i]);
                    break;
                }
            }
        }

        if (currentBeds.Count == 0)
            return;

        BedInteraction nearestBed = GetNearestBed();

        if (nearestBed == null)
            return;

        if (!nearestBed.IsPlayerInRange(transform.position))
        {
            currentBeds.Remove(nearestBed);
            return;
        }

        nearestBed.Interact();
    }

    public BedInteraction GetNearestBed()
    {
        BedInteraction nearestBed = null;
        float nearestDistance = Mathf.Infinity;

        for (int i = currentBeds.Count - 1; i >= 0; i--)
        {
            if (currentBeds[i] == null)
            {
                currentBeds.RemoveAt(i);
                continue;
            }

            Collider2D bedCol = currentBeds[i].CachedCollider;
            Vector2 bedPoint = (bedCol != null) ? bedCol.ClosestPoint(transform.position) : (Vector2)currentBeds[i].transform.position;

            float distance = Vector2.Distance(transform.position, bedPoint);

            // Clean up if far away (e.g. missed trigger exit)
            if (distance > currentBeds[i].maxInteractDistance * 1.5f)
            {
                currentBeds.RemoveAt(i);
                continue;
            }

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestBed = currentBeds[i];
            }
        }

        return nearestBed;
    }
}