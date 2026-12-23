using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Attach to any pond, river, or cave water (Collider2D or Tilemap) to allow fishing with a FishingRod.
/// Automatically provides a default river fish pool when none is assigned in Inspector.
/// </summary>
public class FishingSpot : MonoBehaviour
{
    [Serializable]
    public struct FishCatchEntry
    {
        public ItemData fishItem;
        public int minRodTier;
        [Range(0.1f, 10f)]
        public float weight;
        public bool nightOnly;
    }

    [Header("Fishing Configuration")]
    public float interactRange = 3.2f;
    public int staminaCost = 5;
    public int ecosystemFloor = 0;
    public bool isPerpetualNight = false;
    public FishCatchEntry[] fishPool;

    private ItemDropSpawner dropSpawner;
    private Collider2D cachedCollider;
    private Tilemap cachedTilemap;
    private Tilemap bridgeTilemap;

    private static FishCatchEntry[] _defaultRiverPool;
    private const string FoodIconsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Food_Icons_Outline.png";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _defaultRiverPool = null;
    }

    private void Awake()
    {
        cachedCollider = GetComponent<Collider2D>();
        cachedTilemap = GetComponent<Tilemap>();
        bridgeTilemap = GameObject.Find("AutoMap_Bridges")?.GetComponent<Tilemap>();
        dropSpawner = GetComponent<ItemDropSpawner>();
        if (dropSpawner == null) dropSpawner = gameObject.AddComponent<ItemDropSpawner>();
        EnsureDefaultFishPool();
    }

    public void EnsureDefaultFishPool()
    {
        if (fishPool != null && fishPool.Length > 0) return;
        if (_defaultRiverPool == null)
        {
            _defaultRiverPool = new FishCatchEntry[]
            {
                new FishCatchEntry
                {
                    fishItem = CreateRuntimeFish("Fish_Perch", "Cá Rô Đồng", "Cá nước ngọt phổ biến ở sông quê.", ItemData.ItemRarity.Common, "Food_Icons_Outline_16"),
                    minRodTier = 1,
                    weight = 6f,
                    nightOnly = false
                },
                new FishCatchEntry
                {
                    fishItem = CreateRuntimeFish("Fish_Carp", "Cá Chép Sông", "Thịt ngọt, rất thích hợp nấu súp hồi thể lực.", ItemData.ItemRarity.Rare, "Food_Icons_Outline_19"),
                    minRodTier = 1,
                    weight = 3.5f,
                    nightOnly = false
                },
                new FishCatchEntry
                {
                    fishItem = CreateRuntimeFish("Fish_Goldfish", "Cá Vàng May Mắn", "Loài cá quý hiếm lấp lánh dưới nắng.", ItemData.ItemRarity.Rare, "Food_Icons_Outline_22"),
                    minRodTier = 1,
                    weight = 1.5f,
                    nightOnly = false
                },
                new FishCatchEntry
                {
                    fishItem = CreateRuntimeFish("Fish_Moonfish", "Cá Ánh Trăng", "Chỉ xuất hiện vào ban đêm dưới ánh trăng.", ItemData.ItemRarity.Epic, "Food_Icons_Outline_17"),
                    minRodTier = 1,
                    weight = 3.5f,
                    nightOnly = true
                }
            };
        }
        fishPool = _defaultRiverPool;
    }

    public static void RegisterDefaultFishItems()
    {
        if (_defaultRiverPool != null) return;
        CreateRuntimeFish("Fish_Perch", "Cá Rô Đồng", "Cá nước ngọt phổ biến ở sông quê.", ItemData.ItemRarity.Common, "Food_Icons_Outline_16");
        CreateRuntimeFish("Fish_Carp", "Cá Chép Sông", "Thịt ngọt, rất thích hợp nấu súp hồi thể lực.", ItemData.ItemRarity.Rare, "Food_Icons_Outline_19");
        CreateRuntimeFish("Fish_Goldfish", "Cá Vàng May Mắn", "Loài cá quý hiếm lấp lánh dưới nắng.", ItemData.ItemRarity.Rare, "Food_Icons_Outline_22");
        CreateRuntimeFish("Fish_Moonfish", "Cá Ánh Trăng", "Chỉ xuất hiện vào ban đêm dưới ánh trăng.", ItemData.ItemRarity.Epic, "Food_Icons_Outline_17");
        CreateRuntimeFish("Fish_CaveEel", "Lươn Hang Động", "Loài cá trơn mượt sống trong Hang Nấm Ẩm (Tầng 20).", ItemData.ItemRarity.Rare, "Food_Icons_Outline_18");
        CreateRuntimeFish("Fish_MagmaKoi", "Cá Koi Dung Nham", "Loài cá rực đỏ sống ở suối nóng Địa Nhiệt (Tầng 40).", ItemData.ItemRarity.Rare, "Food_Icons_Outline_20");
        CreateRuntimeFish("Fish_CrystalTrout", "Cá Hồi Tinh Thể", "Loài cá phát sáng huyền bí ở Vườn Tinh Thể (Tầng 80).", ItemData.ItemRarity.Epic, "Food_Icons_Outline_21");
    }

    public void ConfigureForEcosystemFloor(int floor)
    {
        ecosystemFloor = floor;
        isPerpetualNight = (floor == 60);
        RegisterDefaultFishItems();

        if (floor == 20)
        {
            fishPool = new FishCatchEntry[]
            {
                new FishCatchEntry { fishItem = CreateRuntimeFish("Fish_CaveEel", "Lươn Hang Động", "Loài cá trơn mượt sống trong Hang Nấm Ẩm (Tầng 20).", ItemData.ItemRarity.Rare, "Food_Icons_Outline_18"), minRodTier = 1, weight = 5f },
                new FishCatchEntry { fishItem = CreateRuntimeFish("Fish_Perch", "Cá Rô Đồng", "Cá nước ngọt phổ biến ở sông quê.", ItemData.ItemRarity.Common, "Food_Icons_Outline_16"), minRodTier = 1, weight = 3f },
                new FishCatchEntry { fishItem = CreateRuntimeFish("Fish_Carp", "Cá Chép Sông", "Thịt ngọt, rất thích hợp nấu súp hồi thể lực.", ItemData.ItemRarity.Rare, "Food_Icons_Outline_19"), minRodTier = 1, weight = 2f }
            };
        }
        else if (floor == 40)
        {
            fishPool = new FishCatchEntry[]
            {
                new FishCatchEntry { fishItem = CreateRuntimeFish("Fish_MagmaKoi", "Cá Koi Dung Nham", "Loài cá rực đỏ sống ở suối nóng Địa Nhiệt (Tầng 40).", ItemData.ItemRarity.Rare, "Food_Icons_Outline_20"), minRodTier = 1, weight = 5f },
                new FishCatchEntry { fishItem = CreateRuntimeFish("Fish_Goldfish", "Cá Vàng May Mắn", "Loài cá quý hiếm lấp lánh dưới nắng.", ItemData.ItemRarity.Rare, "Food_Icons_Outline_22"), minRodTier = 1, weight = 3f }
            };
        }
        else if (floor == 60)
        {
            fishPool = new FishCatchEntry[]
            {
                new FishCatchEntry { fishItem = CreateRuntimeFish("Fish_Moonfish", "Cá Ánh Trăng", "Chỉ xuất hiện vào ban đêm dưới ánh trăng.", ItemData.ItemRarity.Epic, "Food_Icons_Outline_17"), minRodTier = 1, weight = 6f, nightOnly = true },
                new FishCatchEntry { fishItem = CreateRuntimeFish("Fish_Carp", "Cá Chép Sông", "Thịt ngọt, rất thích hợp nấu súp hồi thể lực.", ItemData.ItemRarity.Rare, "Food_Icons_Outline_19"), minRodTier = 1, weight = 3f }
            };
        }
        else if (floor == 80)
        {
            fishPool = new FishCatchEntry[]
            {
                new FishCatchEntry { fishItem = CreateRuntimeFish("Fish_CrystalTrout", "Cá Hồi Tinh Thể", "Loài cá phát sáng huyền bí ở Vườn Tinh Thể (Tầng 80).", ItemData.ItemRarity.Epic, "Food_Icons_Outline_21"), minRodTier = 2, weight = 5f },
                new FishCatchEntry { fishItem = CreateRuntimeFish("Fish_Moonfish", "Cá Ánh Trăng", "Chỉ xuất hiện vào ban đêm dưới ánh trăng.", ItemData.ItemRarity.Epic, "Food_Icons_Outline_17"), minRodTier = 1, weight = 3f },
                new FishCatchEntry { fishItem = CreateRuntimeFish("Fish_Goldfish", "Cá Vàng May Mắn", "Loài cá quý hiếm lấp lánh dưới nắng.", ItemData.ItemRarity.Rare, "Food_Icons_Outline_22"), minRodTier = 1, weight = 2f }
            };
        }
        else
        {
            fishPool = null;
            EnsureDefaultFishPool();
        }
    }

    private static ItemData CreateRuntimeFish(string assetId, string displayName, string desc, ItemData.ItemRarity rarity, string spriteName)
    {
        ItemData[] existing = GameAssetHelper.LoadAll<ItemData>();
        if (existing != null)
        {
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && string.Equals(existing[i].name, assetId, StringComparison.OrdinalIgnoreCase))
                {
                    return existing[i];
                }
            }
        }

        ItemData fish = ScriptableObject.CreateInstance<ItemData>();
        fish.name = assetId;
        fish.itemName = displayName;
        fish.description = desc;
        fish.itemType = ItemData.ItemType.Produce;
        fish.rarity = rarity;
        fish.isStackable = true;
        fish.itemIcon = LoadKenmiFoodSprite(spriteName);
        ItemContainerPersistence.RegisterRuntimeItem(fish);
        return fish;
    }

    private static Sprite LoadKenmiFoodSprite(string spriteName)
    {
        if (RuntimeAssetRegistry.Instance != null && RuntimeAssetRegistry.Instance.kenmiFoodSprites != null)
        {
            var arr = RuntimeAssetRegistry.Instance.kenmiFoodSprites;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null && arr[i].name == spriteName) return arr[i];
            }
        }
#if UNITY_EDITOR
        UnityEngine.Object[] loaded = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(FoodIconsPath);
        if (loaded != null)
        {
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] is Sprite sp && sp.name == spriteName) return sp;
            }
        }
#endif
        return null;
    }

    public bool ContainsWorldPoint(Vector3 worldPos)
    {
        if (bridgeTilemap != null && bridgeTilemap.HasTile(bridgeTilemap.WorldToCell(worldPos)))
        {
            return false;
        }
        if (cachedTilemap != null)
        {
            Vector3Int cell = cachedTilemap.WorldToCell(worldPos);
            if (cachedTilemap.HasTile(cell)) return true;
        }
        if (cachedCollider != null)
        {
            if (cachedCollider.OverlapPoint(worldPos)) return true;
        }
        return false;
    }

    public bool IsPlayerInRange(Vector3 playerPos)
    {
        return IsPlayerInRange(playerPos, transform.position);
    }

    public bool IsPlayerInRange(Vector3 playerPos, Vector3 targetWorldPos)
    {
        if (cachedTilemap != null)
        {
            return Vector2.Distance(playerPos, targetWorldPos) <= interactRange;
        }
        if (cachedCollider != null)
        {
            Vector2 closest = cachedCollider.ClosestPoint(playerPos);
            return Vector2.Distance(playerPos, closest) <= interactRange;
        }
        return Vector2.Distance(playerPos, targetWorldPos) <= interactRange;
    }

    public bool TryStartFishing()
    {
        return TryStartFishing(transform.position);
    }

    public bool TryStartFishing(Vector3 popupPos)
    {
        if (FishingMiniUI.IsActive) return false;

        EnsureDefaultFishPool();

        ItemData selectedItem = PlayerEquipmentManager.ResolveUsableTool(ItemData.ToolType.FishingRod, includeBackpack: false);
        if (selectedItem == null)
        {
            return false;
        }

        ItemData rolledFish = RollFish(selectedItem.toolTier);
        if (rolledFish == null)
        {
            return false;
        }

        PlayerStats ps = PlayerStats.Instance;
        int staminaBefore = ps != null ? ps.currentStamina : 0;
        if (ps != null && !ps.ConsumeToolStamina(selectedItem, staminaCost))
        {
            return false;
        }
        int staminaSpent = ps != null ? Mathf.Max(0, staminaBefore - ps.currentStamina) : 0;

        FishingMiniUI ui = FishingMiniUI.EnsureInstance();
        ui.StartMinigame(selectedItem.toolTier, (success) =>
        {
            PlayerActionAnimator.StopFishing(success, popupPos);
            if (success)
            {
                OnCatchSuccess(rolledFish, popupPos);
                float bonusChance = PlayerEquipmentManager.GetToolMasteryBonusYieldChance(ItemData.ToolType.FishingRod);
                if (selectedItem is ToolData td) bonusChance = Mathf.Max(bonusChance, td.bonusYieldChance);
                if (bonusChance > 0f && UnityEngine.Random.value < bonusChance)
                {
                    OnCatchSuccess(rolledFish, popupPos + Vector3.right * 0.25f);
                }
            }
            else
            {
                if (ps != null && staminaSpent > 1)
                {
                    ps.RestoreStamina(staminaSpent - 1, showPopup: false);
                }
                DamagePopupManager.ShowText(popupPos + Vector3.up * 0.9f, "Cá đã sổng mất!", new Color(1f, 0.55f, 0.35f), 2.0f);
            }
        });
        PlayerActionAnimator.StartFishing(popupPos);
        return true;
    }

    private ItemData RollFish(int rodTier)
    {
        if (fishPool == null || fishPool.Length == 0) return null;

        bool isNight = isPerpetualNight || (DayManager.Instance != null && DayManager.Instance.IsNight());
        List<FishCatchEntry> valid = new List<FishCatchEntry>(fishPool.Length);
        float totalWeight = 0f;

        for (int i = 0; i < fishPool.Length; i++)
        {
            var entry = fishPool[i];
            if (entry.fishItem == null) continue;
            if (rodTier < entry.minRodTier) continue;
            if (entry.nightOnly && !isNight) continue;

            float w = Mathf.Max(0.1f, entry.weight);
            totalWeight += w;
            valid.Add(entry);
        }

        if (valid.Count == 0 || totalWeight <= 0f) return null;

        float roll = UnityEngine.Random.Range(0f, totalWeight);
        float cumulative = 0f;
        for (int i = 0; i < valid.Count; i++)
        {
            cumulative += Mathf.Max(0.1f, valid[i].weight);
            if (roll <= cumulative)
            {
                return valid[i].fishItem;
            }
        }
        return valid[valid.Count - 1].fishItem;
    }

    private void OnCatchSuccess(ItemData fish, Vector3 popupPos)
    {
        if (fish == null) return;

        Vector3 startPos = popupPos;
        startPos.z = 0f;

        GameObject playerObj = PlayerMovement.Instance != null
            ? PlayerMovement.Instance.gameObject
            : (PlayerStats.Instance != null ? PlayerStats.Instance.gameObject : GameObject.FindGameObjectWithTag("Player"));

        Vector3 endPos = startPos;
        if (playerObj != null)
        {
            Vector3 playerPos = playerObj.transform.position;
            playerPos.z = 0f;
            Vector2 toPlayer = (Vector2)(playerPos - startPos);
            float dist = toPlayer.magnitude;

            if (dist > 0.25f)
            {
                Vector2 dir = toPlayer / dist;
                float jumpDist = dist >= 0.9f
                    ? Mathf.Clamp(dist * 0.72f, 0.70f, 1.80f)
                    : Mathf.Max(0.45f, dist * 0.80f);
                endPos = startPos + (Vector3)(dir * jumpDist);
            }
            else
            {
                SpriteRenderer psr = playerObj.GetComponent<SpriteRenderer>() ?? playerObj.GetComponentInChildren<SpriteRenderer>();
                float fallbackX = (psr != null && psr.flipX) ? 0.65f : -0.65f;
                endPos = startPos + new Vector3(fallbackX, -0.25f, 0f);
            }
        }
        else
        {
            endPos = startPos + new Vector3(0f, -0.75f, 0f);
        }

        if (dropSpawner != null)
        {
            dropSpawner.SpawnItemArc(fish, 1, startPos, endPos, 0.95f, 0.56f);
        }
        else
        {
            ItemContainer bag = PlayerStats.Instance != null ? PlayerStats.Instance.itemContainer : null;
            ItemDrop.SpawnRuntimeDropArc(fish, 1, startPos, endPos, 0.95f, 0.56f, bag, playerObj);
        }

        Color popupColor = fish.GetRarity() switch
        {
            ItemData.ItemRarity.Epic => new Color(1.0f, 0.78f, 0.22f),
            ItemData.ItemRarity.Rare => new Color(0.38f, 0.78f, 1.0f),
            _ => new Color(0.35f, 0.95f, 0.65f)
        };

        AudioManager.Instance?.PlayHarvestSFX();
        DamagePopupManager.ShowText(popupPos + Vector3.up * 1.15f, $"Câu được {fish.itemName}!", popupColor, 2.3f);
    }
}
