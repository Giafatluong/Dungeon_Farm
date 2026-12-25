using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages placement, world instantiation, and persistence of player-crafted chests in Base and Farm scenes.
/// </summary>
public static class PlaceableChestManager
{
    private const string PlacedChestListKeyPrefix = "PlacedChests_Scene_";
    private const string ChestCounterKey = "PlacedChests_NextId";

    private static readonly List<PlacedChest> _activeChests = new List<PlacedChest>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _activeChests.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitAfterLoad()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        RestorePlacedChestsForActiveScene();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RestorePlacedChestsForActiveScene();
    }

    private static string GetActiveLocationKey()
    {
        if (DungeonTopDownManager.Instance != null &&
            DungeonFloorCatalog.IsEcosystemFarmFloor(DungeonTopDownManager.Instance.currentFloorNumber))
        {
            return $"EcoFarm_F{DungeonTopDownManager.Instance.currentFloorNumber}";
        }
        Scene s = SceneManager.GetActiveScene();
        return s.IsValid() ? s.name : "Base";
    }

    public static bool CanPlaceInActiveScene()
    {
        if (DungeonTopDownManager.Instance != null &&
            DungeonFloorCatalog.IsEcosystemFarmFloor(DungeonTopDownManager.Instance.currentFloorNumber))
        {
            return true;
        }
        Scene s = SceneManager.GetActiveScene();
        if (!s.IsValid()) return false;
        return s.name == "Base" || s.name.Contains("Base") || s.name.Contains("Farm");
    }

    public static bool TryPlaceChestAt(PlaceableItemData item, Vector3 worldPos)
    {
        if (item == null || !CanPlaceInActiveScene()) return false;

        PlayerStats ps = PlayerStats.Instance;
        if (ps == null || ps.itemContainer == null) return false;
        if (!ps.itemContainer.HasItem(item, 1)) return false;

        // Snap to 0.5 grid for neat placement
        Vector3 snapped = new Vector3(
            Mathf.Round(worldPos.x * 2f) / 2f,
            Mathf.Round(worldPos.y * 2f) / 2f,
            0f
        );

        // Check range from player
        if (Vector2.Distance(ps.transform.position, snapped) > 3.5f)
        {
            DamagePopupManager.ShowText(snapped + Vector3.up * 0.5f, "Quá xa để đặt rương!", new Color(1f, 0.7f, 0.3f), 1.8f);
            return false;
        }

        // Prevent placing on water, farm plots, or solid obstacles
        Collider2D[] hits = Physics2D.OverlapCircleAll(snapped, 0.42f);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D c = hits[i];
            if (c == null) continue;
            if (c.GetComponent<FarmPlot>() != null ||
                c.GetComponent<WaterSource>() != null ||
                c.GetComponent<FishingSpot>() != null ||
                c.GetComponent<PlacedChest>() != null ||
                c.GetComponent<HomeChest>() != null ||
                c.GetComponent<CraftingStation>() != null ||
                c.GetComponent<KitchenStation>() != null ||
                c.CompareTag("Player"))
            {
                DamagePopupManager.ShowText(snapped + Vector3.up * 0.5f, "Không thể đặt rương tại vị trí này!", new Color(1f, 0.45f, 0.35f), 1.8f);
                return false;
            }
            if (!c.isTrigger)
            {
                DamagePopupManager.ShowText(snapped + Vector3.up * 0.5f, "Vị trí bị vướng vật cản!", new Color(1f, 0.45f, 0.35f), 1.8f);
                return false;
            }
        }

        int nextId = PlayerPrefs.GetInt(ChestCounterKey, 1);
        PlayerPrefs.SetInt(ChestCounterKey, nextId + 1);
        string chestId = $"{GetActiveLocationKey()}_{nextId}";

        PlacedChest chest = SpawnPlacedChestObject(chestId, item.name, item.placeableKind, item.chestSlotCapacity, snapped);
        if (chest == null) return false;

        ps.itemContainer.RemoveItem(item, 1);
        ps.SaveBackpack(false);
        SavePlacedChestListForActiveScene();
        chest.SaveChestData(flush: false);
        GameSaveManager.RequestDeferredPrefsFlush();

        AudioManager.Instance?.PlayPlantSFX();
        DamagePopupManager.ShowText(snapped + Vector3.up * 0.7f, $"Đã đặt {item.itemName}!", new Color(0.45f, 0.95f, 0.55f), 1.8f);
        return true;
    }

    public static void UnregisterPlacedChest(PlacedChest chest)
    {
        if (chest == null) return;
        _activeChests.Remove(chest);
        SavePlacedChestListForActiveScene();
    }

    public static void SaveAllPlacedChestsInActiveScene(bool flush = false)
    {
        for (int i = _activeChests.Count - 1; i >= 0; i--)
        {
            if (_activeChests[i] == null)
            {
                _activeChests.RemoveAt(i);
                continue;
            }
            _activeChests[i].SaveChestData(flush: false);
        }
        SavePlacedChestListForActiveScene();
        if (flush) PlayerPrefs.Save();
    }

    public static void RestorePlacedChestsForActiveScene()
    {
        for (int i = _activeChests.Count - 1; i >= 0; i--)
        {
            if (_activeChests[i] != null)
            {
                UnityEngine.Object.Destroy(_activeChests[i].gameObject);
            }
        }
        _activeChests.Clear();
        if (!CanPlaceInActiveScene()) return;

        string sceneKey = $"{PlacedChestListKeyPrefix}{GetActiveLocationKey()}";
        string raw = PlayerPrefs.GetString(sceneKey, "");
        if (string.IsNullOrEmpty(raw)) return;

        string[] entries = raw.Split(';');
        for (int i = 0; i < entries.Length; i++)
        {
            string[] parts = entries[i].Split('|');
            if (parts.Length < 5) continue;

            string chestId = parts[0];
            string itemName = parts[1];
            if (!Enum.TryParse(parts[2], out PlaceableKind kind)) kind = PlaceableKind.WoodChest;
            if (!float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x)) continue;
            if (!float.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y)) continue;

            int cap = 24;
            if (ItemContainerPersistence.FindItemByName(itemName) is PlaceableItemData pItem)
            {
                cap = pItem.chestSlotCapacity;
            }
            else if (kind == PlaceableKind.IronChest) cap = 36;
            else if (kind == PlaceableKind.GoldenChest) cap = 45;

            SpawnPlacedChestObject(chestId, itemName, kind, cap, new Vector3(x, y, 0f));
        }
    }

    private static readonly string[] ChestLocationKeys = { "Base", "Farm", "EcoFarm_F20", "EcoFarm_F40", "EcoFarm_F60", "EcoFarm_F80" };

    /// <summary>
    /// Checks the saved contents of every player-placed chest, in all locations, for a tool of the given type.
    /// </summary>
    public static bool HasToolInPlacedChests(ItemData.ToolType toolType)
    {
        for (int l = 0; l < ChestLocationKeys.Length; l++)
        {
            string raw = PlayerPrefs.GetString($"{PlacedChestListKeyPrefix}{ChestLocationKeys[l]}", "");
            if (string.IsNullOrEmpty(raw)) continue;

            string[] entries = raw.Split(';');
            for (int i = 0; i < entries.Length; i++)
            {
                string chestId = entries[i].Split('|')[0];
                if (string.IsNullOrEmpty(chestId)) continue;
                if (ItemContainerPersistence.HasSavedTool(PlacedChest.GetPersistenceKey(chestId), toolType)) return true;
            }
        }
        return false;
    }

    public static void ClearAllPlacedChests()
    {
        for (int i = _activeChests.Count - 1; i >= 0; i--)
        {
            if (_activeChests[i] != null)
            {
                ItemContainerPersistence.ClearContainer(_activeChests[i].GetPersistenceKey());
                UnityEngine.Object.Destroy(_activeChests[i].gameObject);
            }
        }
        _activeChests.Clear();
        PlayerPrefs.DeleteKey($"{PlacedChestListKeyPrefix}Base");
        PlayerPrefs.DeleteKey($"{PlacedChestListKeyPrefix}Farm");
        PlayerPrefs.DeleteKey($"{PlacedChestListKeyPrefix}EcoFarm_F20");
        PlayerPrefs.DeleteKey($"{PlacedChestListKeyPrefix}EcoFarm_F40");
        PlayerPrefs.DeleteKey($"{PlacedChestListKeyPrefix}EcoFarm_F60");
        PlayerPrefs.DeleteKey($"{PlacedChestListKeyPrefix}EcoFarm_F80");
        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid()) PlayerPrefs.DeleteKey($"{PlacedChestListKeyPrefix}{active.name}");
        PlayerPrefs.DeleteKey(ChestCounterKey);
    }

    private static void SavePlacedChestListForActiveScene()
    {
        if (!CanPlaceInActiveScene()) return;
        string sceneKey = $"{PlacedChestListKeyPrefix}{GetActiveLocationKey()}";
        var tokens = new List<string>();
        for (int i = _activeChests.Count - 1; i >= 0; i--)
        {
            PlacedChest c = _activeChests[i];
            if (c == null)
            {
                _activeChests.RemoveAt(i);
                continue;
            }
            Vector3 p = c.transform.position;
            string px = p.x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            string py = p.y.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            tokens.Add($"{c.chestId}|{c.sourceItemName}|{c.placeableKind}|{px}|{py}");
        }

        if (tokens.Count > 0) PlayerPrefs.SetString(sceneKey, string.Join(";", tokens));
        else PlayerPrefs.DeleteKey(sceneKey);
    }

    private static PlacedChest SpawnPlacedChestObject(string chestId, string itemName, PlaceableKind kind, int capacity, Vector3 pos)
    {
        GameObject go = new GameObject($"PlacedChest_{chestId}");
        go.transform.position = pos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 10;
        sr.spriteSortPoint = SpriteSortPoint.Pivot;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.85f, 0.72f);
        col.offset = new Vector2(0f, -0.05f);

        LoadChestSprites(kind, out Sprite closedSp, out Sprite openSp);

        PlacedChest chest = go.AddComponent<PlacedChest>();
        chest.Initialize(chestId, itemName, kind, capacity, closedSp, openSp);
        _activeChests.Add(chest);
        return chest;
    }

    public static void LoadChestSprites(PlaceableKind kind, out Sprite closedSp, out Sprite openSp)
    {
        string sheetName = kind switch
        {
            PlaceableKind.IronChest => "Metal_Chest_Anim",
            PlaceableKind.GoldenChest => "Golden_Chest_Anim",
            _ => "Chest_Anim"
        };

        closedSp = DungeonUIAssetHelper.FindSprite($"{sheetName}_0");
        openSp = DungeonUIAssetHelper.FindSprite($"{sheetName}_4") ?? DungeonUIAssetHelper.FindSprite($"{sheetName}_5") ?? closedSp;

#if UNITY_EDITOR
        if (closedSp == null)
        {
            string path = $"Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Objects/{sheetName}.png";
            UnityEngine.Object[] objs = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
            if (objs != null)
            {
                for (int i = 0; i < objs.Length; i++)
                {
                    if (objs[i] is Sprite s)
                    {
                        if (closedSp == null && s.name.EndsWith("_0")) closedSp = s;
                        if (s.name.EndsWith("_4") || s.name.EndsWith("_5")) openSp = s;
                    }
                }
            }
        }
#endif
        if (openSp == null) openSp = closedSp;
    }
}
