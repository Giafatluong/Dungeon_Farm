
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
            inventoryController = FindFirstObjectByType<InventoryController>();
        }
    }

    /// <summary>
    /// True when the player is free to interact with world objects (no modal UI / inventory open).
    /// </summary>
    public bool CanInteractNow()
    {
        if (FishingMiniUI.IsActive) return false;
        if (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsActuallyVisible()) return false;
        if (IsAnyUIOpen()) return false;
        if (inventoryController != null && (!inventoryController.isInteractable || inventoryController.IsInventoryOpen)) return false;
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked) return false;
        return true;
    }

    private FarmPlot _lastSweptPlot = null;
    private float _sweepCooldownTimer = 0f;

    private void Update()
    {
        if (FishingMiniUI.IsActive) return;
        if (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsActuallyVisible()) return;
        if (IsAnyUIOpen()) return;
        if (inventoryController != null && (!inventoryController.isInteractable || inventoryController.IsInventoryOpen)) return;
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked) return;

        // Continuous sweep farming: single click or drag/hold across plots
        bool pointerOverUI = UnityEngine.EventSystems.EventSystem.current != null &&
                             UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

        if (!pointerOverUI)
        {
            if (Input.GetMouseButtonDown(0))
            {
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
                bool holdingFishingRod = sel != null && sel.itemType == ItemData.ItemType.Tool && sel.toolType == ItemData.ToolType.FishingRod;
                if (holdingFishingRod)
                {
                    FishingSpot fishingSpot = GetHoveredFishingSpot(mouseWorldPos);
                    if (fishingSpot != null)
                    {
                        if (fishingSpot.IsPlayerInRange(transform.position, mouseWorldPos))
                        {
                            fishingSpot.TryStartFishing(mouseWorldPos);
                        }
                        else
                        {
                            DamagePopupManager.ShowText(mouseWorldPos + Vector3.up * 0.6f, "Hãy lại gần bờ nước hơn để câu!", Color.yellow, 2.0f);
                        }
                        return;
                    }
                }

                bool holdingWaterCan = sel != null && sel.itemType == ItemData.ItemType.Tool && sel.toolType == ItemData.ToolType.WateringCan;
                WaterSource waterSource = GetHoveredWaterSource(mouseWorldPos);
                if (waterSource != null && (holdingWaterCan || waterSource.gameObject.name.Contains("Well")))
                {
                    if (waterSource.IsPlayerInRange(transform.position, mouseWorldPos))
                    {
                        waterSource.TryRefillWater(mouseWorldPos);
                    }
                    else
                    {
                        DamagePopupManager.ShowText(mouseWorldPos + Vector3.up * 0.6f, "Hãy lại gần nguồn nước hơn!", Color.yellow, 2.0f);
                    }
                    return;
                }

                FarmPlot plot = GetHoveredFarmPlot(out bool isNear);
                if (plot != null && isNear)
                {
                    _lastSweptPlot = plot;
                    _sweepCooldownTimer = 0.08f;
                    ExecuteFarmPlotInteraction(plot);
                }
            }
            else if (Input.GetMouseButton(0))
            {
                _sweepCooldownTimer -= Time.deltaTime;
                if (_sweepCooldownTimer <= 0f)
                {
                    FarmPlot plot = GetHoveredFarmPlot(out bool isNear);
                    if (plot != null && isNear && plot != _lastSweptPlot)
                    {
                        // Sweep actionable plots (Ready, Empty, Tilled, or Planted needing water)
                        if (plot.currentState == FarmPlot.State.Ready ||
                            plot.currentState == FarmPlot.State.Empty ||
                            plot.currentState == FarmPlot.State.Tilled ||
                            (plot.currentState == FarmPlot.State.Planted && !plot.isWatered))
                        {
                            _lastSweptPlot = plot;
                            _sweepCooldownTimer = 0.08f;
                            ExecuteFarmPlotInteraction(plot);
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
            if (IsAnyUIOpen()) return;

            // Prioritize chest when in range - never sleep while interacting with chest
            if (HomeChest.Instance != null && HomeChest.Instance.playerInRange)
                return;

            // Prioritize kitchen cooking station when in range
            if (KitchenStation.Instance != null && KitchenStation.Instance.playerInRange)
                return;

            // Prioritize statue when in range
            if (Statue.Instance != null && Statue.Instance.playerInRange)
                return;

            // Prioritize dungeon entrance when in range
            if (DungeonEntrance.Instance != null && DungeonEntrance.Instance.playerInRange)
                return;

            // Fishing or refilling water with E when standing near water
            ItemData selE = InventoryButton.selectedItem;
            if (selE != null && selE.itemType == ItemData.ItemType.Tool)
            {
                if (selE.toolType == ItemData.ToolType.FishingRod)
                {
                    FishingSpot[] spots = FindObjectsByType<FishingSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    for (int i = 0; i < spots.Length; i++)
                    {
                        if (spots[i] != null && TryGetNearbyWaterPoint(spots[i].gameObject, spots[i].interactRange, out Vector3 nearPos))
                        {
                            spots[i].TryStartFishing(nearPos);
                            return;
                        }
                    }
                }
                else if (selE.toolType == ItemData.ToolType.WateringCan)
                {
                    WaterSource[] sources = FindObjectsByType<WaterSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    for (int i = 0; i < sources.Length; i++)
                    {
                        if (sources[i] != null && TryGetNearbyWaterPoint(sources[i].gameObject, sources[i].interactRange, out Vector3 nearPos))
                        {
                            sources[i].TryRefillWater(nearPos);
                            return;
                        }
                    }
                }
            }

            // Harvest ready crop if standing in range
            if (currentFarmPlots != null && currentFarmPlots.Count > 0)
            {
                for (int i = currentFarmPlots.Count - 1; i >= 0; i--)
                {
                    if (currentFarmPlots[i] == null) currentFarmPlots.RemoveAt(i);
                }
                if (TutorialManager.Instance == null || TutorialManager.Instance.IsInteractionAllowed(TutorialManager.TutorialInteraction.HarvestCrop))
                {
                    for (int i = 0; i < currentFarmPlots.Count; i++)
                    {
                        if (currentFarmPlots[i] != null && currentFarmPlots[i].currentState == FarmPlot.State.Ready)
                        {
                            currentFarmPlots[i].Harvest();
                            return;
                        }
                    }
                }
            }

            InteractBed();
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

    public bool ExecuteFarmPlotInteraction(FarmPlot farmPlot)
    {
        if (farmPlot == null) return false;

        ItemData selectedItem = InventoryButton.selectedItem;
        bool holdingWaterCan = selectedItem != null &&
                               selectedItem.itemType == ItemData.ItemType.Tool &&
                               selectedItem.toolType == ItemData.ToolType.WateringCan;

        if (farmPlot.currentState == FarmPlot.State.Empty)
        {
            return farmPlot.Till();
        }
        else if (farmPlot.currentState == FarmPlot.State.Tilled)
        {
            if (holdingWaterCan)
            {
                return farmPlot.Water();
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
            if (holdingWaterCan)
            {
                return farmPlot.Water();
            }
            return true;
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

        ResourceNode[] allNodes = FindObjectsByType<ResourceNode>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < allNodes.Length; i++)
        {
            var node = allNodes[i];
            if (node == null || node.isDepleted || node.spriteRenderer == null) continue;
            if (node.spriteRenderer.bounds.Contains(mouseWorldPos))
            {
                return node;
            }
        }
        return null;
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

    private bool TryGetNearbyWaterPoint(GameObject waterObj, float range, out Vector3 nearPoint)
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