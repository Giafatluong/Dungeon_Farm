using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatically binds WaterSource, FishingSpot, and ResourceNode components onto existing
/// Base scene objects (Well, AutoMap_River, Bound_River_*, Trees) so gathering works out of the box.
/// </summary>
public class BaseWorldBootstrap : MonoBehaviour
{
    private const string ResourceIconsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Resources_Icons_Outline.png";

    private static ResourceNodeData _defaultTreeData;
    private static ResourceNodeData _defaultStoneData;
    private static ItemData _woodItem;
    private static ItemData _stoneItem;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _defaultTreeData = null;
        _defaultStoneData = null;
        _woodItem = null;
        _stoneItem = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitBeforeSceneLoad()
    {
        EnsureRuntimeItemsRegistered();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitOnLoad()
    {
        EnsureRuntimeItemsRegistered();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SetupBaseWorldIfActive();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetupBaseWorldIfActive();
    }

    public static ItemData GetWoodItem()
    {
        EnsureRuntimeItemsRegistered();
        return _woodItem;
    }

    public static void EnsureRuntimeItemsRegistered()
    {
        FishingSpot.RegisterDefaultFishItems();

        if (_woodItem == null)
        {
            ItemData[] allItems = GameAssetHelper.LoadAll<ItemData>();
            if (allItems != null)
            {
                for (int i = 0; i < allItems.Length; i++)
                {
                    if (allItems[i] != null && allItems[i].name == "Res_Wood")
                    {
                        _woodItem = allItems[i];
                        break;
                    }
                }
            }
        }

        if (_woodItem == null)
        {
            _woodItem = ScriptableObject.CreateInstance<ItemData>();
            _woodItem.name = "Res_Wood";
            _woodItem.itemName = "Gỗ Thô";
            _woodItem.description = "Nguyên liệu thu được từ việc chặt cây, dùng để chế tạo công cụ và xây rương.";
            _woodItem.itemType = ItemData.ItemType.Other;
            _woodItem.rarity = ItemData.ItemRarity.Common;
            _woodItem.isStackable = true;
            _woodItem.itemIcon = LoadKenmiResourceSprite("Resources_Icons_Outline_24");
            ItemContainerPersistence.RegisterRuntimeItem(_woodItem);
        }

        if (_defaultTreeData == null)
        {
            ResourceNodeData[] allNodes = GameAssetHelper.LoadAll<ResourceNodeData>();
            if (allNodes != null)
            {
                for (int i = 0; i < allNodes.Length; i++)
                {
                    if (allNodes[i] != null && allNodes[i].name == "Node_Tree")
                    {
                        _defaultTreeData = allNodes[i];
                        break;
                    }
                }
            }
        }

        if (_defaultTreeData == null)
        {
            _defaultTreeData = ScriptableObject.CreateInstance<ResourceNodeData>();
            _defaultTreeData.name = "Node_Tree_Default";
            _defaultTreeData.resourceName = "Cây Gỗ";
            _defaultTreeData.category = ResourceNodeData.ResourceCategory.Tree;
            _defaultTreeData.requiredTool = ItemData.ToolType.Axe;
            _defaultTreeData.requiredToolTier = 1;
            _defaultTreeData.maxHealth = 3;
            _defaultTreeData.staminaCostPerHit = 5;
            _defaultTreeData.respawnDays = 2;
            _defaultTreeData.drops = new ResourceNodeData.DropEntry[]
            {
                new ResourceNodeData.DropEntry
                {
                    item = _woodItem,
                    minAmount = 2,
                    maxAmount = 4,
                    dropChance = 1f
                }
            };
        }

        if (_stoneItem == null)
        {
            ItemData[] allItems = GameAssetHelper.LoadAll<ItemData>();
            if (allItems != null)
            {
                for (int i = 0; i < allItems.Length; i++)
                {
                    if (allItems[i] != null && allItems[i].name == "Res_Stone")
                    {
                        _stoneItem = allItems[i];
                        break;
                    }
                }
            }
        }

        if (_stoneItem == null)
        {
            _stoneItem = ScriptableObject.CreateInstance<ItemData>();
            _stoneItem.name = "Res_Stone";
            _stoneItem.itemName = "Đá Thô";
            _stoneItem.description = "Đá thu được khi khai thác, dùng để chế tạo và nâng cấp.";
            _stoneItem.itemType = ItemData.ItemType.Other;
            _stoneItem.rarity = ItemData.ItemRarity.Common;
            _stoneItem.isStackable = true;
            _stoneItem.itemIcon = LoadKenmiResourceSprite("Resources_Icons_Outline_30");
            ItemContainerPersistence.RegisterRuntimeItem(_stoneItem);
        }

        if (_defaultStoneData == null)
        {
            ResourceNodeData[] allNodes = GameAssetHelper.LoadAll<ResourceNodeData>();
            if (allNodes != null)
            {
                for (int i = 0; i < allNodes.Length; i++)
                {
                    if (allNodes[i] != null && allNodes[i].name == "Node_Stone")
                    {
                        _defaultStoneData = allNodes[i];
                        break;
                    }
                }
            }
        }

        if (_defaultStoneData == null)
        {
            _defaultStoneData = ScriptableObject.CreateInstance<ResourceNodeData>();
            _defaultStoneData.name = "Node_Stone_Default";
            _defaultStoneData.resourceName = "Đá Thô";
            _defaultStoneData.category = ResourceNodeData.ResourceCategory.Ore;
            _defaultStoneData.requiredTool = ItemData.ToolType.Pickaxe;
            _defaultStoneData.requiredToolTier = 1;
            _defaultStoneData.maxHealth = 2;
            _defaultStoneData.staminaCostPerHit = 4;
            _defaultStoneData.respawnDays = 2;
            _defaultStoneData.drops = new ResourceNodeData.DropEntry[]
            {
                new ResourceNodeData.DropEntry
                {
                    item = _stoneItem,
                    minAmount = 1,
                    maxAmount = 3,
                    dropChance = 1f
                }
            };
        }
    }

    private static void SetupBaseWorldIfActive()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || (!active.name.Contains("Base") && active.name != "Base"))
            return;

        EnsureRuntimeItemsRegistered();

        // 0. Replace old pre-tilled 'Ruong' tilemap overlay with clean untilled sand ground
        GameObject ruong = GameObject.Find("Ruong");
        if (ruong != null)
        {
            var ruongTilemap = ruong.GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var ruongRenderer = ruong.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>();
            if (ruongRenderer != null)
            {
                ruongRenderer.enabled = false;
            }
            if (ruongTilemap != null)
            {
                ruongTilemap.ClearAllTiles();
            }
        }

        // 1. Bind Well as WaterSource
        GameObject well = GameObject.Find("Well");
        if (well != null && well.GetComponent<WaterSource>() == null)
        {
            well.AddComponent<WaterSource>();
        }

        // 2. Bind AutoMap_River and Lake as both FishingSpot and WaterSource
        string[] waterNames = { "AutoMap_River", "Lake" };
        for (int i = 0; i < waterNames.Length; i++)
        {
            GameObject waterObj = GameObject.Find(waterNames[i]);
            if (waterObj != null)
            {
                if (waterObj.GetComponent<FishingSpot>() == null) waterObj.AddComponent<FishingSpot>();
                if (waterObj.GetComponent<WaterSource>() == null) waterObj.AddComponent<WaterSource>();
            }
        }

        // 3. Bind Bound_River_* and Bound_Lake_* colliders as FishingSpot and WaterSource
        Collider2D[] allCols = FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < allCols.Length; i++)
        {
            if (allCols[i] == null) continue;
            string n = allCols[i].gameObject.name;
            if (n.StartsWith("Bound_River_") || n.StartsWith("Bound_Lake_"))
            {
                if (allCols[i].GetComponent<FishingSpot>() == null) allCols[i].gameObject.AddComponent<FishingSpot>();
                if (allCols[i].GetComponent<WaterSource>() == null) allCols[i].gameObject.AddComponent<WaterSource>();
            }
        }

        // 4. Bind existing playable trees & stones in Base as ResourceNodes (excluding border forest walls)
        Transform borderForest = GameObject.Find("AutoMap_BorderForest")?.transform;
        SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            GameObject go = renderers[i].gameObject;
            if (borderForest != null && go.transform.IsChildOf(borderForest)) continue;
            if (go.GetComponent<WildTreeNode>() != null) continue;

            string n = go.name;
            bool isTree = n.IndexOf("Oak_Tree", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                          n.IndexOf("Fruit_Tree", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                          n.IndexOf("Birch_Tree", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                          n.IndexOf("Spruce_tree", System.StringComparison.OrdinalIgnoreCase) >= 0;

            if (isTree)
            {
                if (go.GetComponent<ResourceNode>() == null)
                {
                    ResourceNode node = go.AddComponent<ResourceNode>();
                    node.data = _defaultTreeData;
                    node.currentHealth = _defaultTreeData.maxHealth;
                    node.spriteRenderer = renderers[i];
                }
                continue;
            }

            if (n.StartsWith("GroundStone_", System.StringComparison.OrdinalIgnoreCase))
            {
                if (go.GetComponent<ResourceNode>() == null)
                {
                    ResourceNode node = go.AddComponent<ResourceNode>();
                    node.data = _defaultStoneData;
                    node.currentHealth = _defaultStoneData.maxHealth;
                    node.spriteRenderer = renderers[i];
                }
            }
        }

        // 5. Ensure Crafting Workbench (Anvil) exists in Base near the Campfire
        EnsureCraftingStationInBase();
    }

    private static void EnsureCraftingStationInBase()
    {
        if (FindFirstObjectByType<CraftingStation>(FindObjectsInactive.Include) != null)
            return;

        GameObject anvilGO = new GameObject("CraftingAnvilStation");
        Vector3 pos = new Vector3(13.0f, -2.6f, 0f);
        GameObject campfire = GameObject.Find("Campfire_Anim_1") ?? GameObject.Find("KitchenStation");
        if (campfire != null)
        {
            pos = campfire.transform.position + new Vector3(-1.35f, -0.1f, 0f);
        }
        else if (HomeChest.Instance != null)
        {
            pos = HomeChest.Instance.transform.position + new Vector3(1.45f, 0f, 0f);
        }
        anvilGO.transform.position = pos;

        SpriteRenderer sr = anvilGO.AddComponent<SpriteRenderer>();
        sr.sprite = LoadKenmiAnvilSprite();
        sr.sortingOrder = 5;

        BoxCollider2D col = anvilGO.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.85f, 0.7f);
        col.offset = new Vector2(0f, -0.05f);

        anvilGO.AddComponent<CraftingStation>();
    }

    private static Sprite LoadKenmiAnvilSprite()
    {
        Sprite sp = DungeonUIAssetHelper.FindSprite("Anvil_Anim_0");
        if (sp != null) return sp;
#if UNITY_EDITOR
        Object[] objs = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Objects/Anvil_Anim.png");
        if (objs != null)
        {
            for (int i = 0; i < objs.Length; i++)
            {
                if (objs[i] is Sprite s && s.name == "Anvil_Anim_0") return s;
            }
        }
#endif
        return null;
    }

    private static Sprite LoadKenmiResourceSprite(string spriteName)
    {
        if (RuntimeAssetRegistry.Instance != null && RuntimeAssetRegistry.Instance.kenmiResourceSprites != null)
        {
            var arr = RuntimeAssetRegistry.Instance.kenmiResourceSprites;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null && arr[i].name == spriteName) return arr[i];
            }
        }
#if UNITY_EDITOR
        Object[] loaded = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(ResourceIconsPath);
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
}
