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
    public FishCatchEntry[] fishPool;

    private ItemDropSpawner dropSpawner;
    private Collider2D cachedCollider;
    private Tilemap cachedTilemap;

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

        ItemData selectedItem = InventoryButton.selectedItem;
        if (selectedItem == null || selectedItem.itemType != ItemData.ItemType.Tool || selectedItem.toolType != ItemData.ToolType.FishingRod)
        {
            DamagePopupManager.ShowText(popupPos + Vector3.up * 0.8f, "Hãy chọn Cần câu để câu cá!", Color.yellow, 2.2f);
            return false;
        }

        ItemData rolledFish = RollFish(selectedItem.toolTier);
        if (rolledFish == null)
        {
            DamagePopupManager.ShowText(popupPos + Vector3.up * 0.8f, "Chỗ này chưa có cá phù hợp!", Color.gray, 2.0f);
            return false;
        }

        PlayerStats ps = PlayerStats.Instance;
        int cost = selectedItem.staminaCost > 0 ? selectedItem.staminaCost : staminaCost;
        if (ps != null && !ps.ConsumeStamina(cost))
        {
            return false;
        }

        FishingMiniUI ui = FishingMiniUI.EnsureInstance();
        ui.StartMinigame(selectedItem.toolTier, (success) =>
        {
            PlayerActionAnimator.StopFishing(success, popupPos);
            if (success)
            {
                OnCatchSuccess(rolledFish, popupPos);
            }
            else
            {
                DamagePopupManager.ShowText(popupPos + Vector3.up * 0.9f, "Cá đã sổng mất!", new Color(1f, 0.55f, 0.35f), 2.0f);
            }
        });
        PlayerActionAnimator.StartFishing(popupPos);
        return true;
    }

    private ItemData RollFish(int rodTier)
    {
        if (fishPool == null || fishPool.Length == 0) return null;

        bool isNight = DayManager.Instance != null && DayManager.Instance.IsNight();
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

        if (PlayerStats.Instance != null && PlayerStats.Instance.itemContainer != null && PlayerStats.Instance.itemContainer.CanAddItem(fish, 1))
        {
            PlayerStats.Instance.itemContainer.AddItem(fish, 1);
            PlayerStats.Instance.SaveBackpack(false);
        }
        else if (dropSpawner != null)
        {
            dropSpawner.SpawnItem(fish, 1);
        }

        AudioManager.Instance?.PlayHarvestSFX();
        DamagePopupManager.ShowText(popupPos + Vector3.up * 1.0f, $"Câu được {fish.itemName}!", new Color(0.35f, 0.95f, 0.65f), 2.3f);
    }
}
