using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Single source of truth for world [E] interactions and InteractionPromptUI labels.
/// Guarantees that what the prompt displays is always what pressing [E] triggers,
/// and prevents multiple nearby stations from reacting to the same [E] keypress.
/// </summary>
public static class WorldInteractionRouter
{
    public enum TargetKind
    {
        None,
        HomeChest,
        PlacedChest,
        Kitchen,
        Crafting,
        Statue,
        DungeonEntrance,
        DungeonPortal,
        MineDescent,
        DungeonNpc,
        ReadyCrop,
        Fishing,
        WaterRefill,
        Bed
    }

    public struct InteractionCandidate
    {
        public TargetKind kind;
        public Transform targetTransform;
        public MonoBehaviour component;
        public string promptLabel;
        public Vector3 actionPoint;
    }

    private static int _lastConsumedFrame = -1;
    private static readonly List<PlacedChest> _placedChestBuffer = new List<PlacedChest>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _lastConsumedFrame = -1;
        _placedChestBuffer.Clear();
    }

    public static void ConsumeInteractFrame()
    {
        _lastConsumedFrame = Time.frameCount;
    }

    public static bool IsInteractConsumedThisFrame()
    {
        return _lastConsumedFrame == Time.frameCount;
    }

    /// <summary>
    /// Returns true if the given world object is currently the highest-priority [E] target
    /// and consumes this frame's [E] keypress so no other station triggers simultaneously.
    /// </summary>
    public static bool TryConsumeForTarget(MonoBehaviour caller, PlayerInteraction playerInteraction = null)
    {
        if (caller == null || IsInteractConsumedThisFrame()) return false;
        if (!Input.GetKeyDown(KeyCode.E)) return false;
        if (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsTransitioning) return false;
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked) return false;
        if (FishingMiniUI.IsActive || PlayerActionAnimator.IsActionOnCooldown) return false;
        if (UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true)) return false;

        if (playerInteraction == null)
            playerInteraction = Object.FindFirstObjectByType<PlayerInteraction>();

        Vector2 playerPos = playerInteraction != null
            ? (Vector2)playerInteraction.transform.position
            : (PlayerMovement.Instance != null ? (Vector2)PlayerMovement.Instance.transform.position : (Vector2)caller.transform.position);

        InteractionCandidate best = FindBestCandidate(playerPos, playerInteraction);
        if (best.kind == TargetKind.None || best.component != caller)
            return false;

        ConsumeInteractFrame();
        return true;
    }

    /// <summary>
    /// Finds the single best world [E] target currently in range of the player.
    /// </summary>
    public static InteractionCandidate FindBestCandidate(Vector2 playerPos, PlayerInteraction playerInteraction)
    {
        InteractionCandidate best = default;
        float bestSqr = float.MaxValue;

        // 1. Primary World Stations (arbitrated strictly by closest distance)
        HomeChest homeChest = HomeChest.Instance;
        if (homeChest != null && homeChest.playerInRange && !homeChest.isOpen)
        {
            Consider(ref best, ref bestSqr, TargetKind.HomeChest, homeChest.transform, homeChest, "Mở rương", playerPos, homeChest.transform.position);
        }

        _placedChestBuffer.Clear();
        PlacedChest[] placed = Object.FindObjectsByType<PlacedChest>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < placed.Length; i++)
        {
            if (placed[i] != null && placed[i].playerInRange && !placed[i].IsOpen)
            {
                Consider(ref best, ref bestSqr, TargetKind.PlacedChest, placed[i].transform, placed[i], "Mở rương phụ", playerPos, placed[i].transform.position);
            }
        }

        KitchenStation kitchen = KitchenStation.Instance;
        if (kitchen != null && kitchen.playerInRange && !kitchen.isOpen)
        {
            string kLabel;
            if (kitchen.hasCompletedFood && kitchen.completedRecipe != null)
                kLabel = $"Nhận: {kitchen.completedRecipe.DisplayName}";
            else if (kitchen.hasCompletedFood)
                kLabel = "Nhận món ăn";
            else
                kLabel = kitchen.isCooking ? "Đang nấu..." : "Nấu ăn";

            Consider(ref best, ref bestSqr, TargetKind.Kitchen, kitchen.transform, kitchen, kLabel, playerPos, kitchen.transform.position);
        }

        CraftingStation craft = CraftingStation.Instance;
        if (craft != null && craft.playerInRange)
        {
            Consider(ref best, ref bestSqr, TargetKind.Crafting, craft.transform, craft, "Chế tạo", playerPos, craft.transform.position);
        }

        Statue statue = Statue.Instance;
        if (statue != null && statue.playerInRange)
        {
            Consider(ref best, ref bestSqr, TargetKind.Statue, statue.transform, statue, "Dâng lễ vật", playerPos, statue.GetStatueCenter());
        }

        DungeonEntrance entrance = DungeonEntrance.Instance;
        if (entrance != null && entrance.playerInRange)
        {
            Consider(ref best, ref bestSqr, TargetKind.DungeonEntrance, entrance.transform, entrance, "Vào hầm ngục", playerPos, entrance.transform.position);
        }

        DungeonPortalInteractable[] portals = Object.FindObjectsByType<DungeonPortalInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < portals.Length; i++)
        {
            if (portals[i] != null && portals[i].playerInRange)
            {
                Consider(ref best, ref bestSqr, TargetKind.DungeonPortal, portals[i].transform, portals[i], portals[i].GetPromptLabel(), playerPos, portals[i].transform.position);
            }
        }

        MineDescentInteractable[] descents = Object.FindObjectsByType<MineDescentInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < descents.Length; i++)
        {
            if (descents[i] != null && descents[i].playerInRange)
            {
                Consider(ref best, ref bestSqr, TargetKind.MineDescent, descents[i].transform, descents[i], descents[i].GetPromptLabel(), playerPos, descents[i].transform.position);
            }
        }

        DungeonMapNpcInteractable[] npcs = Object.FindObjectsByType<DungeonMapNpcInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < npcs.Length; i++)
        {
            if (npcs[i] != null && npcs[i].playerInRange && !npcs[i].isConsumed)
            {
                string label = npcs[i].GetPromptLabel();
                if (!string.IsNullOrEmpty(label))
                    Consider(ref best, ref bestSqr, TargetKind.DungeonNpc, npcs[i].transform, npcs[i], label, playerPos, npcs[i].transform.position);
            }
        }

        if (best.kind != TargetKind.None)
        {
            return best;
        }

        // 2. Context tool / farm / bed actions when no station is in range
        if (playerInteraction != null)
        {
            // Ripe crops and beds come first: standing near water must never block harvesting or sleeping
            if (playerInteraction.currentFarmPlots != null && playerInteraction.currentFarmPlots.Count > 0)
            {
                for (int i = 0; i < playerInteraction.currentFarmPlots.Count; i++)
                {
                    FarmPlot plot = playerInteraction.currentFarmPlots[i];
                    if (plot != null && plot.currentState == FarmPlot.State.Ready)
                    {
                        return new InteractionCandidate
                        {
                            kind = TargetKind.ReadyCrop,
                            targetTransform = plot.transform,
                            component = plot,
                            promptLabel = "Thu hoạch",
                            actionPoint = plot.transform.position
                        };
                    }
                }
            }

            if (playerInteraction.currentBeds != null && playerInteraction.currentBeds.Count > 0)
            {
                BedInteraction bed = playerInteraction.GetNearestBed();
                if (bed != null && bed.IsPlayerInRange(playerPos))
                {
                    return new InteractionCandidate
                    {
                        kind = TargetKind.Bed,
                        targetTransform = bed.transform,
                        component = bed,
                        promptLabel = "Đi ngủ",
                        actionPoint = bed.transform.position
                    };
                }
            }

            // Tool actions: only when that tool is selected on the Hotbar or equipped
            ItemData sel = InventoryButton.selectedItem;
            bool explicitlyHoldingWaterCan = sel != null && sel.itemType == ItemData.ItemType.Tool && sel.toolType == ItemData.ToolType.WateringCan;

            if (!explicitlyHoldingWaterCan && PlayerEquipmentManager.ResolveUsableTool(ItemData.ToolType.FishingRod, includeBackpack: false) != null)
            {
                FishingSpot[] spots = Object.FindObjectsByType<FishingSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < spots.Length; i++)
                {
                    if (spots[i] != null && playerInteraction.TryGetNearbyWaterPoint(spots[i].gameObject, spots[i].interactRange, out Vector3 nearPos))
                    {
                        return new InteractionCandidate
                        {
                            kind = TargetKind.Fishing,
                            targetTransform = spots[i].transform,
                            component = spots[i],
                            promptLabel = "Câu cá",
                            actionPoint = nearPos
                        };
                    }
                }
            }

            if (PlayerEquipmentManager.ResolveUsableTool(ItemData.ToolType.WateringCan, includeBackpack: false) != null)
            {
                WaterSource[] sources = Object.FindObjectsByType<WaterSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < sources.Length; i++)
                {
                    if (sources[i] != null && playerInteraction.TryGetNearbyWaterPoint(sources[i].gameObject, sources[i].interactRange, out Vector3 nearPos))
                    {
                        return new InteractionCandidate
                        {
                            kind = TargetKind.WaterRefill,
                            targetTransform = sources[i].transform,
                            component = sources[i],
                            promptLabel = "Múc nước",
                            actionPoint = nearPos
                        };
                    }
                }
            }
        }

        return best;
    }

    private static void Consider(
        ref InteractionCandidate best,
        ref float bestSqr,
        TargetKind kind,
        Transform t,
        MonoBehaviour comp,
        string label,
        Vector2 playerPos,
        Vector3 worldPoint)
    {
        if (t == null || comp == null) return;
        float sqr = ((Vector2)worldPoint - playerPos).sqrMagnitude;
        if (sqr < bestSqr)
        {
            bestSqr = sqr;
            best = new InteractionCandidate
            {
                kind = kind,
                targetTransform = t,
                component = comp,
                promptLabel = label,
                actionPoint = worldPoint
            };
        }
    }
}
