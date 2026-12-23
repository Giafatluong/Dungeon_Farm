#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates all missing Tools, Resources, Ores, Ingots, Fish, ResourceNodeData assets,
/// and Ore Prefabs in one consistent Kenmi 16x16 pixel-art style.
/// </summary>
[InitializeOnLoad]
public static class RebuildAssetGenerator
{
    private const string CropsFolder = "Assets/_Assets/ScriptableObjects/Crops";
    private const string CropSeedsFolder = "Assets/_Assets/ScriptableObjects/CropSeeds";
    private const string ToolsFolder = "Assets/_Assets/ScriptableObjects/Tools";
    private const string WeaponsFolder = "Assets/_Assets/ScriptableObjects/Weapons";
    private const string EquipmentFolder = "Assets/_Assets/ScriptableObjects/Equipment";
    private const string CraftRecipesFolder = "Assets/_Assets/ScriptableObjects/CraftingRecipes";
    private const string ResourcesFolder = "Assets/_Assets/ScriptableObjects/Resources";
    private const string FishFolder = "Assets/_Assets/ScriptableObjects/Fish";
    private const string NodesFolder = "Assets/_Assets/ScriptableObjects/ResourceNodes";
    private const string OrePrefabsFolder = "Assets/_Assets/_Prefabs/Resources";
    private const string BuffsFolder = "Assets/_Assets/ScriptableObjects/Buff";
    private const string FoodComboFolder = "Assets/_Assets/ScriptableObjects/Food/Data/Combo";
    private const string FoodRecipesFolder = "Assets/_Assets/ScriptableObjects/Food/Recipes";

    private const string ToolIconsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Tool_Icons_Outline.png";
    private const string ResourceIconsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Resources_Icons_Outline.png";
    private const string FoodIconsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Food_Icons_Outline.png";
    private const string OresSheetPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Outdoor decoration/Ores.png";
    private const string CropsSheetPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Crops/Crops.png";
    private const string WoodChestPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Objects/Chest_Anim.png";
    private const string IronChestPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Objects/Metal_Chest_Anim.png";

    static RebuildAssetGenerator()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), ToolsFolder, "Tool_Hoe_Tier1.asset")) ||
                !File.Exists(Path.Combine(Directory.GetCurrentDirectory(), WeaponsFolder, "Weapon_CopperSword.asset")) ||
                !File.Exists(Path.Combine(Directory.GetCurrentDirectory(), FoodRecipesFolder, "Recipe_PerchSoup.asset")) ||
                !File.Exists(Path.Combine(Directory.GetCurrentDirectory(), CropSeedsFolder, "Seed_GlowMushroom.asset")) ||
                !File.Exists(Path.Combine(Directory.GetCurrentDirectory(), OrePrefabsFolder, "Node_Stone.prefab")))
            {
                GenerateAllMissingAssets();
            }
        };
    }

    [MenuItem("Tools/Rebuild/Generate Missing Kenmi Assets")]
    public static void GenerateAllMissingAssets()
    {
        EnsureFolder(ToolsFolder);
        EnsureFolder(WeaponsFolder);
        EnsureFolder(EquipmentFolder);
        EnsureFolder(CraftRecipesFolder);
        EnsureFolder(ResourcesFolder);
        EnsureFolder(FishFolder);
        EnsureFolder(NodesFolder);
        EnsureFolder(OrePrefabsFolder);
        EnsureFolder(BuffsFolder);
        EnsureFolder(FoodComboFolder);
        EnsureFolder(FoodRecipesFolder);

        var toolSprites = LoadSpriteMap(ToolIconsPath);
        var resSprites = LoadSpriteMap(ResourceIconsPath);
        var foodSprites = LoadSpriteMap(FoodIconsPath);
        var oreSprites = LoadSpriteMap(OresSheetPath);
        var woodChestSprites = LoadSpriteMap(WoodChestPath);
        var ironChestSprites = LoadSpriteMap(IronChestPath);

        // 1. Starter Tools (Tier 1)
        CreateOrUpdateTool("Tool_Hoe_Tier1", "Cuốc", "Dùng để xới đất trước khi gieo hạt.", ItemData.ToolType.Hoe, 1, 4, GetSprite(toolSprites, "Tool_Icons_Outline_5"));
        CreateOrUpdateTool("Tool_WateringCan_Tier1", "Bình Tưới", "Múc nước tại giếng/hồ và tưới cây.", ItemData.ToolType.WateringCan, 1, 3, GetSprite(toolSprites, "Tool_Icons_Outline_6"));
        CreateOrUpdateTool("Tool_Axe_Tier1", "Rìu", "Dùng để chặt cây lấy gỗ.", ItemData.ToolType.Axe, 1, 5, GetSprite(toolSprites, "Tool_Icons_Outline_3"));
        CreateOrUpdateTool("Tool_Pickaxe_Tier1", "Cuốc Chim", "Dùng để đào đá và quặng.", ItemData.ToolType.Pickaxe, 1, 5, GetSprite(toolSprites, "Tool_Icons_Outline_2"));
        CreateOrUpdateTool("Tool_FishingRod_Tier1", "Cần Câu", "Dùng để câu cá tại ao/hồ/sông.", ItemData.ToolType.FishingRod, 1, 5, GetSprite(toolSprites, "Tool_Icons_Outline_7"));

        // 2. Base Resources
        ItemData wood = CreateOrUpdateItem(ResourcesFolder, "Res_Wood", "Gỗ Thô", "Nguyên liệu thu được từ việc chặt cây, dùng để chế tạo và xây rương.", ItemData.ItemType.Other, ItemData.ItemRarity.Common, true, GetSprite(resSprites, "Resources_Icons_Outline_24"));
        ItemData stone = CreateOrUpdateItem(ResourcesFolder, "Res_Stone", "Đá Thô", "Đá thu được khi khai thác mỏ, dùng để chế tạo và nâng cấp công trình.", ItemData.ItemType.Other, ItemData.ItemRarity.Common, true, GetSprite(resSprites, "Resources_Icons_Outline_30"));

        // 3. Ores & Ingots (from Ores.png)
        ItemData copperOre = CreateOrUpdateItem(ResourcesFolder, "Ore_Copper", "Quặng Đồng", "Quặng đồng thô khai thác ở các tầng nông của Hầm Mỏ.", ItemData.ItemType.Other, ItemData.ItemRarity.Common, true, GetSprite(oreSprites, "Ores_11"));
        CreateOrUpdateItem(ResourcesFolder, "Ingot_Copper", "Thỏi Đồng", "Đồng tinh luyện dùng để nâng cấp công cụ và rèn vũ khí sơ cấp.", ItemData.ItemType.Other, ItemData.ItemRarity.Common, true, GetSprite(oreSprites, "Ores_13"));

        ItemData ironOre = CreateOrUpdateItem(ResourcesFolder, "Ore_Iron", "Quặng Sắt", "Quặng sắt chắc chắn từ Hầm Mỏ, nguyên liệu rèn vũ khí thông dụng.", ItemData.ItemType.Other, ItemData.ItemRarity.Common, true, GetSprite(oreSprites, "Ores_4"));
        CreateOrUpdateItem(ResourcesFolder, "Ingot_Iron", "Thỏi Sắt", "Sắt tinh luyện dùng chế tạo công cụ và vũ khí cấp 2.", ItemData.ItemType.Other, ItemData.ItemRarity.Rare, true, GetSprite(oreSprites, "Ores_6"));

        ItemData goldOre = CreateOrUpdateItem(ResourcesFolder, "Ore_Gold", "Quặng Vàng", "Quặng vàng quý hiếm nằm ở tầng sâu hơn trong Hầm Mỏ.", ItemData.ItemType.Other, ItemData.ItemRarity.Rare, true, GetSprite(oreSprites, "Ores_18"));
        CreateOrUpdateItem(ResourcesFolder, "Ingot_Gold", "Thỏi Vàng", "Vàng tinh luyện dùng chế tạo trang bị cao cấp và trao đổi thương nhân.", ItemData.ItemType.Other, ItemData.ItemRarity.Rare, true, GetSprite(oreSprites, "Ores_20"));

        ItemData emeraldOre = CreateOrUpdateItem(ResourcesFolder, "Ore_Emerald", "Quặng Lục Bảo", "Khoáng thạch xanh ngọc chứa nguồn năng lượng tự nhiên.", ItemData.ItemType.Other, ItemData.ItemRarity.Rare, true, GetSprite(oreSprites, "Ores_25"));
        CreateOrUpdateItem(ResourcesFolder, "Ingot_Emerald", "Ngọc Lục Bảo Tinh Chế", "Nguyên liệu chế tạo vũ khí mang kỹ năng hồi phục/độc.", ItemData.ItemType.Other, ItemData.ItemRarity.Rare, true, GetSprite(oreSprites, "Ores_27"));

        ItemData mythrilOre = CreateOrUpdateItem(ResourcesFolder, "Ore_Mythril", "Quặng Mythril", "Kim loại xanh huyền thoại chỉ xuất hiện ở độ sâu lớn.", ItemData.ItemType.Other, ItemData.ItemRarity.Epic, true, GetSprite(oreSprites, "Ores_32"));
        CreateOrUpdateItem(ResourcesFolder, "Ingot_Mythril", "Thỏi Mythril", "Kim loại siêu nhẹ và cứng để rèn vũ khí mở khóa kỹ năng cấp cao.", ItemData.ItemType.Other, ItemData.ItemRarity.Epic, true, GetSprite(oreSprites, "Ores_34"));

        ItemData rubyOre = CreateOrUpdateItem(ResourcesFolder, "Ore_Ruby", "Quặng Hồng Ngọc", "Khoáng thạch rực lửa từ tầng địa nhiệt sâu.", ItemData.ItemType.Other, ItemData.ItemRarity.Epic, true, GetSprite(oreSprites, "Ores_46"));
        CreateOrUpdateItem(ResourcesFolder, "Ingot_Ruby", "Hồng Ngọc Tinh Chế", "Nguyên liệu rèn vũ khí hệ hỏa có kỹ năng sát thương bùng nổ.", ItemData.ItemType.Other, ItemData.ItemRarity.Epic, true, GetSprite(oreSprites, "Ores_48"));

        ItemData amethystOre = CreateOrUpdateItem(ResourcesFolder, "Ore_Amethyst", "Quặng Tử Tinh", "Khoáng thạch tím cực hiếm ẩn sâu dưới đáy Hầm Mỏ.", ItemData.ItemType.Other, ItemData.ItemRarity.Epic, true, GetSprite(oreSprites, "Ores_53"));
        CreateOrUpdateItem(ResourcesFolder, "Ingot_Amethyst", "Tử Tinh Hoàn Mỹ", "Nguyên liệu tối thượng để rèn vũ khí cấp cuối.", ItemData.ItemType.Other, ItemData.ItemRarity.Epic, true, GetSprite(oreSprites, "Ores_55"));

        // 4. Fish
        CreateOrUpdateItem(FishFolder, "Fish_Perch", "Cá Rô Đồng", "Cá nước ngọt phổ biến ở sông quê.", ItemData.ItemType.Produce, ItemData.ItemRarity.Common, true, GetSprite(foodSprites, "Food_Icons_Outline_16"));
        CreateOrUpdateItem(FishFolder, "Fish_Carp", "Cá Chép Sông", "Thịt ngọt, rất thích hợp nấu súp hồi thể lực.", ItemData.ItemType.Produce, ItemData.ItemRarity.Rare, true, GetSprite(foodSprites, "Food_Icons_Outline_19"));
        CreateOrUpdateItem(FishFolder, "Fish_Goldfish", "Cá Vàng May Mắn", "Loài cá quý hiếm lấp lánh dưới nắng.", ItemData.ItemType.Produce, ItemData.ItemRarity.Rare, true, GetSprite(foodSprites, "Food_Icons_Outline_22"));
        CreateOrUpdateItem(FishFolder, "Fish_Moonfish", "Cá Ánh Trăng", "Chỉ xuất hiện vào ban đêm dưới ánh trăng.", ItemData.ItemType.Produce, ItemData.ItemRarity.Epic, true, GetSprite(foodSprites, "Food_Icons_Outline_17"));

        // 5. ResourceNodeData + Ore Prefabs
        CreateOrUpdateNode("Node_Tree", "Cây Gỗ", ResourceNodeData.ResourceCategory.Tree, ItemData.ToolType.Axe, 1, 3, 5, 2, new[]
        {
            new ResourceNodeData.DropEntry { item = wood, minAmount = 2, maxAmount = 4, dropChance = 1f }
        });

        var nodeStone = CreateOrUpdateNode("Node_Stone", "Đá Thô", ResourceNodeData.ResourceCategory.Ore, ItemData.ToolType.Pickaxe, 1, 2, 4, 2, new[]
        {
            new ResourceNodeData.DropEntry { item = stone, minAmount = 1, maxAmount = 3, dropChance = 1f }
        });
        var caveDecorSprites = LoadSpriteMap("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Outdoor decoration/Cave_Decorations.png");
        CreateOrUpdateOrePrefab("Node_Stone", nodeStone, GetSprite(caveDecorSprites, "Cave_Decorations_0") ?? GetSprite(oreSprites, "Ores_1"));

        var nodeCopper = CreateOrUpdateNode("Node_Ore_Copper", "Mỏ Đồng", ResourceNodeData.ResourceCategory.Ore, ItemData.ToolType.Pickaxe, 1, 3, 5, 2, new[]
        {
            new ResourceNodeData.DropEntry { item = copperOre, minAmount = 1, maxAmount = 3, dropChance = 1f },
            new ResourceNodeData.DropEntry { item = stone, minAmount = 1, maxAmount = 2, dropChance = 0.6f }
        });
        CreateOrUpdateOrePrefab("OreNode_Copper", nodeCopper, GetSprite(oreSprites, "Ores_7"));

        var nodeIron = CreateOrUpdateNode("Node_Ore_Iron", "Mỏ Sắt", ResourceNodeData.ResourceCategory.Ore, ItemData.ToolType.Pickaxe, 1, 4, 6, 2, new[]
        {
            new ResourceNodeData.DropEntry { item = ironOre, minAmount = 1, maxAmount = 3, dropChance = 1f },
            new ResourceNodeData.DropEntry { item = stone, minAmount = 1, maxAmount = 2, dropChance = 0.6f }
        });
        CreateOrUpdateOrePrefab("OreNode_Iron", nodeIron, GetSprite(oreSprites, "Ores_0"));

        var nodeGold = CreateOrUpdateNode("Node_Ore_Gold", "Mỏ Vàng", ResourceNodeData.ResourceCategory.Ore, ItemData.ToolType.Pickaxe, 2, 5, 7, 3, new[]
        {
            new ResourceNodeData.DropEntry { item = goldOre, minAmount = 1, maxAmount = 2, dropChance = 1f }
        });
        CreateOrUpdateOrePrefab("OreNode_Gold", nodeGold, GetSprite(oreSprites, "Ores_14"));

        var nodeEmerald = CreateOrUpdateNode("Node_Ore_Emerald", "Mỏ Lục Bảo", ResourceNodeData.ResourceCategory.Ore, ItemData.ToolType.Pickaxe, 2, 5, 7, 3, new[]
        {
            new ResourceNodeData.DropEntry { item = emeraldOre, minAmount = 1, maxAmount = 2, dropChance = 1f }
        });
        CreateOrUpdateOrePrefab("OreNode_Emerald", nodeEmerald, GetSprite(oreSprites, "Ores_21"));

        var nodeMythril = CreateOrUpdateNode("Node_Ore_Mythril", "Mỏ Mythril", ResourceNodeData.ResourceCategory.Ore, ItemData.ToolType.Pickaxe, 3, 6, 8, 3, new[]
        {
            new ResourceNodeData.DropEntry { item = mythrilOre, minAmount = 1, maxAmount = 2, dropChance = 1f }
        });
        CreateOrUpdateOrePrefab("OreNode_Mythril", nodeMythril, GetSprite(oreSprites, "Ores_28"));

        var nodeRuby = CreateOrUpdateNode("Node_Ore_Ruby", "Mỏ Hồng Ngọc", ResourceNodeData.ResourceCategory.Ore, ItemData.ToolType.Pickaxe, 3, 6, 8, 3, new[]
        {
            new ResourceNodeData.DropEntry { item = rubyOre, minAmount = 1, maxAmount = 2, dropChance = 1f }
        });
        CreateOrUpdateOrePrefab("OreNode_Ruby", nodeRuby, GetSprite(oreSprites, "Ores_42"));

        var nodeAmethyst = CreateOrUpdateNode("Node_Ore_Amethyst", "Mỏ Tử Tinh", ResourceNodeData.ResourceCategory.Ore, ItemData.ToolType.Pickaxe, 4, 7, 10, 4, new[]
        {
            new ResourceNodeData.DropEntry { item = amethystOre, minAmount = 1, maxAmount = 2, dropChance = 1f }
        });
        CreateOrUpdateOrePrefab("OreNode_Amethyst", nodeAmethyst, GetSprite(oreSprites, "Ores_49"));

        // 6. Upgraded Tools (Tier 2..4), Weapons, Equipment, Placeable Chests & Crafting Recipes
        GenerateCraftingAndEquipmentAssets(toolSprites, resSprites, foodSprites, oreSprites, woodChestSprites, ironChestSprites,
            wood, stone, copperOre, ironOre, goldOre, emeraldOre, mythrilOre, rubyOre, amethystOre);

        // 7. New Buff StatEffects & Fish/Specialty Crop Cooking Recipes
        GenerateFishCookingAssets(foodSprites);

        // 8. Ecosystem Farm Crops/Seeds/Fish & Special Merchant Blueprints
        GenerateEcosystemCropsAndBlueprints(resSprites, foodSprites, oreSprites, wood, stone, copperOre, ironOre, goldOre);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ItemContainerPersistence.InvalidateItemCache();
        RuntimeAssetRegistryBuilder.RebuildRegistry();

        Debug.Log("[RebuildAssetGenerator] Generated all Kenmi Tools, Weapons, Equipment, Crafting Recipes, Fish Dishes & Ore Prefabs!");
    }

    private static void EnsureFolder(string assetFolderPath)
    {
        string[] parts = assetFolderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private static Dictionary<string, Sprite> LoadSpriteMap(string assetPath)
    {
        var map = new Dictionary<string, Sprite>();
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        if (all != null)
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sp && !map.ContainsKey(sp.name))
                {
                    map[sp.name] = sp;
                }
            }
        }
        return map;
    }

    private static Sprite GetSprite(Dictionary<string, Sprite> map, string name)
    {
        return map.TryGetValue(name, out Sprite sp) ? sp : null;
    }

    private static ItemData CreateOrUpdateTool(string fileName, string displayName, string desc, ItemData.ToolType toolType, int tier, int staminaCost, Sprite icon)
    {
        string path = $"{ToolsFolder}/{fileName}.asset";
        ItemData asset = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.itemName = displayName;
        asset.description = desc;
        asset.itemType = ItemData.ItemType.Tool;
        asset.toolType = toolType;
        asset.toolTier = tier;
        asset.staminaCost = staminaCost;
        asset.isStackable = false;
        asset.rarity = tier >= 3 ? ItemData.ItemRarity.Epic : (tier == 2 ? ItemData.ItemRarity.Rare : ItemData.ItemRarity.Common);
        if (icon != null) asset.itemIcon = icon;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static ItemData CreateOrUpdateItem(string folder, string fileName, string displayName, string desc, ItemData.ItemType type, ItemData.ItemRarity rarity, bool stackable, Sprite icon)
    {
        string path = $"{folder}/{fileName}.asset";
        ItemData asset = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.itemName = displayName;
        asset.description = desc;
        asset.itemType = type;
        asset.rarity = rarity;
        asset.isStackable = stackable;
        if (icon != null) asset.itemIcon = icon;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static ResourceNodeData CreateOrUpdateNode(string fileName, string displayName, ResourceNodeData.ResourceCategory category, ItemData.ToolType requiredTool, int requiredTier, int maxHp, int staminaCost, int respawnDays, ResourceNodeData.DropEntry[] drops)
    {
        string path = $"{NodesFolder}/{fileName}.asset";
        ResourceNodeData asset = AssetDatabase.LoadAssetAtPath<ResourceNodeData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<ResourceNodeData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.resourceName = displayName;
        asset.category = category;
        asset.requiredTool = requiredTool;
        asset.requiredToolTier = requiredTier;
        asset.maxHealth = maxHp;
        asset.staminaCostPerHit = staminaCost;
        asset.respawnDays = respawnDays;
        asset.drops = drops;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static void CreateOrUpdateOrePrefab(string prefabName, ResourceNodeData nodeData, Sprite sprite)
    {
        string path = $"{OrePrefabsFolder}/{prefabName}.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);

        GameObject go = existing != null ? PrefabUtility.LoadPrefabContents(path) : new GameObject(prefabName);

        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr == null) sr = go.AddComponent<SpriteRenderer>();
        if (sprite != null) sr.sprite = sprite;
        sr.sortingOrder = 4;

        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        if (col == null) col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.85f, 0.85f);

        ResourceNode node = go.GetComponent<ResourceNode>();
        if (node == null) node = go.AddComponent<ResourceNode>();
        node.data = nodeData;
        node.spriteRenderer = sr;
        node.nodeCollider = col;

        if (existing != null)
        {
            PrefabUtility.SaveAsPrefabAsset(go, path);
            PrefabUtility.UnloadPrefabContents(go);
        }
        else
        {
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }
    }

    private static void GenerateCraftingAndEquipmentAssets(
        Dictionary<string, Sprite> toolSprites,
        Dictionary<string, Sprite> resSprites,
        Dictionary<string, Sprite> foodSprites,
        Dictionary<string, Sprite> oreSprites,
        Dictionary<string, Sprite> woodChestSprites,
        Dictionary<string, Sprite> ironChestSprites,
        ItemData wood, ItemData stone,
        ItemData copperOre, ItemData ironOre, ItemData goldOre,
        ItemData emeraldOre, ItemData mythrilOre, ItemData rubyOre, ItemData amethystOre)
    {
        ItemData copperIngot = AssetDatabase.LoadAssetAtPath<ItemData>($"{ResourcesFolder}/Ingot_Copper.asset");
        ItemData ironIngot = AssetDatabase.LoadAssetAtPath<ItemData>($"{ResourcesFolder}/Ingot_Iron.asset");
        ItemData goldIngot = AssetDatabase.LoadAssetAtPath<ItemData>($"{ResourcesFolder}/Ingot_Gold.asset");
        ItemData emeraldIngot = AssetDatabase.LoadAssetAtPath<ItemData>($"{ResourcesFolder}/Ingot_Emerald.asset");
        ItemData mythrilIngot = AssetDatabase.LoadAssetAtPath<ItemData>($"{ResourcesFolder}/Ingot_Mythril.asset");
        ItemData rubyIngot = AssetDatabase.LoadAssetAtPath<ItemData>($"{ResourcesFolder}/Ingot_Ruby.asset");
        ItemData amethystIngot = AssetDatabase.LoadAssetAtPath<ItemData>($"{ResourcesFolder}/Ingot_Amethyst.asset");

        Sprite pickSp = GetSprite(toolSprites, "Tool_Icons_Outline_2");
        Sprite axeSp = GetSprite(toolSprites, "Tool_Icons_Outline_3");
        Sprite swordSp = GetSprite(toolSprites, "Tool_Icons_Outline_4");
        Sprite hoeSp = GetSprite(toolSprites, "Tool_Icons_Outline_5");
        Sprite waterSp = GetSprite(toolSprites, "Tool_Icons_Outline_6");
        Sprite rodSp = GetSprite(toolSprites, "Tool_Icons_Outline_7");
        Sprite bowSp = GetSprite(toolSprites, "Tool_Icons_Outline_0");
        Sprite spearSp = GetSprite(toolSprites, "Tool_Icons_Outline_1");
        Sprite shieldBadgeSp = GetSprite(toolSprites, "Tool_Icons_Outline_8");
        Sprite torchSp = GetSprite(toolSprites, "Tool_Icons_Outline_9");
        Sprite leatherSp = GetSprite(resSprites, "Resources_Icons_Outline_28");
        Sprite slimeOrbSp = GetSprite(resSprites, "Resources_Icons_Outline_29");
        Sprite potionSp = GetSprite(foodSprites, "Food_Icons_Outline_63");

        // Smelting Recipes (Ore -> Ingot)
        CreateOrUpdateCraftRecipe("Craft_Ingot_Copper", "Luyện Thỏi Đồng", CraftingCategory.Smelting, 1,
            "Nung chảy Quặng Đồng thô thành Thỏi Đồng tinh luyện.",
            copperIngot, 1, true, new[]
            {
                new ItemRequirement { item = copperOre, amount = 3 },
                new ItemRequirement { item = wood, amount = 1 }
            });
        CreateOrUpdateCraftRecipe("Craft_Ingot_Iron", "Luyện Thỏi Sắt", CraftingCategory.Smelting, 2,
            "Nung chảy Quặng Sắt thô thành Thỏi Sắt bền chắc.",
            ironIngot, 1, true, new[]
            {
                new ItemRequirement { item = ironOre, amount = 3 },
                new ItemRequirement { item = wood, amount = 2 }
            });
        CreateOrUpdateCraftRecipe("Craft_Ingot_Gold", "Luyện Thỏi Vàng", CraftingCategory.Smelting, 3,
            "Tinh luyện Quặng Vàng thành Thỏi Vàng sáng rực.",
            goldIngot, 1, true, new[]
            {
                new ItemRequirement { item = goldOre, amount = 3 },
                new ItemRequirement { item = wood, amount = 2 }
            });
        CreateOrUpdateCraftRecipe("Craft_Ingot_Emerald", "Tinh Chế Lục Bảo", CraftingCategory.Smelting, 4,
            "Gọt giũa Quặng Lục Bảo thành Ngọc Lục Bảo Tinh Chế.",
            emeraldIngot, 1, true, new[]
            {
                new ItemRequirement { item = emeraldOre, amount = 3 },
                new ItemRequirement { item = stone, amount = 2 }
            });
        CreateOrUpdateCraftRecipe("Craft_Ingot_Mythril", "Luyện Thỏi Mythril", CraftingCategory.Smelting, 5,
            "Rèn Quặng Mythril ở nhiệt độ cao thành Thỏi Mythril.",
            mythrilIngot, 1, true, new[]
            {
                new ItemRequirement { item = mythrilOre, amount = 3 },
                new ItemRequirement { item = wood, amount = 3 }
            });
        CreateOrUpdateCraftRecipe("Craft_Ingot_Ruby", "Tinh Chế Hồng Ngọc", CraftingCategory.Smelting, 6,
            "Mài giũa Quặng Hồng Ngọc thành Hồng Ngọc Tinh Chế.",
            rubyIngot, 1, true, new[]
            {
                new ItemRequirement { item = rubyOre, amount = 3 },
                new ItemRequirement { item = goldIngot, amount = 1 }
            });
        CreateOrUpdateCraftRecipe("Craft_Ingot_Amethyst", "Tinh Chế Tử Tinh", CraftingCategory.Smelting, 7,
            "Kết tinh Quặng Tử Tinh thành Tử Tinh Hoàn Mỹ.",
            amethystIngot, 1, true, new[]
            {
                new ItemRequirement { item = amethystOre, amount = 3 },
                new ItemRequirement { item = mythrilIngot, amount = 1 }
            });

        // Upgraded Tools (Tier 2 & Tier 3 & Tier 4)
        ToolData hoeT2 = CreateOrUpdateUpgradedTool("Tool_Hoe_Tier2", "Cuốc Đồng (Cấp 2)", "Lưỡi đồng sắc bén, tiết kiệm 20% thể lực khi xới đất.", ItemData.ToolType.Hoe, 2, 3, 0, 0.10f, 0.20f, ItemData.ItemRarity.Rare, hoeSp);
        ToolData waterT2 = CreateOrUpdateUpgradedTool("Tool_WateringCan_Tier2", "Bình Tưới Đồng (Cấp 2)", "Bình chứa lớn (40 giọt nước), tiết kiệm 20% thể lực.", ItemData.ToolType.WateringCan, 2, 2, 40, 0f, 0.20f, ItemData.ItemRarity.Rare, waterSp);
        ToolData axeT2 = CreateOrUpdateUpgradedTool("Tool_Axe_Tier2", "Rìu Đồng (Cấp 2)", "Chặt cây nhanh hơn, +20% cơ hội rơi thêm gỗ.", ItemData.ToolType.Axe, 2, 4, 0, 0.20f, 0.15f, ItemData.ItemRarity.Rare, axeSp);
        ToolData pickT2 = CreateOrUpdateUpgradedTool("Tool_Pickaxe_Tier2", "Cuốc Chim Đồng (Cấp 2)", "Đủ cứng để đào Mỏ Vàng & Lục Bảo, +20% cơ hội thêm quặng.", ItemData.ToolType.Pickaxe, 2, 4, 0, 0.20f, 0.15f, ItemData.ItemRarity.Rare, pickSp);
        ToolData rodT2 = CreateOrUpdateUpgradedTool("Tool_FishingRod_Tier2", "Cần Câu Trúc (Cấp 2)", "Tăng 20% cơ hội câu được 2 cá cùng lúc.", ItemData.ToolType.FishingRod, 2, 4, 0, 0.20f, 0.15f, ItemData.ItemRarity.Rare, rodSp);

        ToolData axeT3 = CreateOrUpdateUpgradedTool("Tool_Axe_Tier3", "Rìu Sắt Rèn (Cấp 3)", "Hạ gục cây cổ thụ cực nhanh, +35% cơ hội thêm gỗ.", ItemData.ToolType.Axe, 3, 3, 0, 0.35f, 0.25f, ItemData.ItemRarity.Epic, axeSp);
        ToolData pickT3 = CreateOrUpdateUpgradedTool("Tool_Pickaxe_Tier3", "Cuốc Chim Sắt Vàng (Cấp 3)", "Khai thác được Mythril & Hồng Ngọc, +35% thêm quặng.", ItemData.ToolType.Pickaxe, 3, 4, 0, 0.35f, 0.25f, ItemData.ItemRarity.Epic, pickSp);
        ToolData waterT3 = CreateOrUpdateUpgradedTool("Tool_WateringCan_Tier3", "Bình Tưới Vàng (Cấp 3)", "Bình chứa đại (60 giọt nước), tiết kiệm 30% thể lực.", ItemData.ToolType.WateringCan, 3, 2, 60, 0f, 0.30f, ItemData.ItemRarity.Epic, waterSp);
        ToolData pickT4 = CreateOrUpdateUpgradedTool("Tool_Pickaxe_Tier4", "Cuốc Chim Mythril (Cấp 4)", "Khai thác được Tử Tinh đáy hầm mỏ, +50% thêm quặng.", ItemData.ToolType.Pickaxe, 4, 3, 0, 0.50f, 0.35f, ItemData.ItemRarity.Epic, pickSp);

        CreateOrUpdateCraftRecipe("Craft_Tool_Hoe_T2", "Chế Tạo Cuốc Đồng", CraftingCategory.Tools, 1, "Nâng cấp Cuốc xới đất lên Cấp 2.", hoeT2, 1, true, new[] { new ItemRequirement { item = wood, amount = 4 }, new ItemRequirement { item = copperIngot, amount = 3 } });
        CreateOrUpdateCraftRecipe("Craft_Tool_Water_T2", "Chế Tạo Bình Tưới Đồng", CraftingCategory.Tools, 2, "Bình chứa 40 giọt nước cho nông trại lớn.", waterT2, 1, true, new[] { new ItemRequirement { item = copperIngot, amount = 4 }, new ItemRequirement { item = stone, amount = 2 } });
        CreateOrUpdateCraftRecipe("Craft_Tool_Axe_T2", "Chế Tạo Rìu Đồng", CraftingCategory.Tools, 3, "Chặt cây nhanh và tăng sản lượng gỗ.", axeT2, 1, true, new[] { new ItemRequirement { item = wood, amount = 4 }, new ItemRequirement { item = copperIngot, amount = 3 } });
        CreateOrUpdateCraftRecipe("Craft_Tool_Pickaxe_T2", "Chế Tạo Cuốc Chim Đồng", CraftingCategory.Tools, 4, "Mở khóa đào Mỏ Vàng & Mỏ Lục Bảo.", pickT2, 1, true, new[] { new ItemRequirement { item = wood, amount = 4 }, new ItemRequirement { item = copperIngot, amount = 4 } });
        CreateOrUpdateCraftRecipe("Craft_Tool_Rod_T2", "Chế Tạo Cần Câu Trúc", CraftingCategory.Tools, 5, "Tăng tỉ lệ bắt đôi khi câu cá.", rodT2, 1, true, new[] { new ItemRequirement { item = wood, amount = 6 }, new ItemRequirement { item = copperIngot, amount = 2 } });
        CreateOrUpdateCraftRecipe("Craft_Tool_Axe_T3", "Rèn Rìu Sắt (Cấp 3)", CraftingCategory.Tools, 6, "Công cụ đốn gỗ cao cấp.", axeT3, 1, true, new[] { new ItemRequirement { item = wood, amount = 6 }, new ItemRequirement { item = ironIngot, amount = 4 } });
        CreateOrUpdateCraftRecipe("Craft_Tool_Pickaxe_T3", "Rèn Cuốc Chim Sắt Vàng", CraftingCategory.Tools, 7, "Mở khóa đào Mỏ Mythril & Mỏ Hồng Ngọc.", pickT3, 1, true, new[] { new ItemRequirement { item = wood, amount = 6 }, new ItemRequirement { item = ironIngot, amount = 4 }, new ItemRequirement { item = goldIngot, amount = 2 } });
        CreateOrUpdateCraftRecipe("Craft_Tool_Water_T3", "Rèn Bình Tưới Vàng", CraftingCategory.Tools, 8, "Dung tích cực lớn 60 giọt nước.", waterT3, 1, true, new[] { new ItemRequirement { item = ironIngot, amount = 3 }, new ItemRequirement { item = goldIngot, amount = 3 } });
        CreateOrUpdateCraftRecipe("Craft_Tool_Pickaxe_T4", "Rèn Cuốc Chim Mythril", CraftingCategory.Tools, 9, "Khai thác được Tử Tinh huyền thoại.", pickT4, 1, true, new[] { new ItemRequirement { item = mythrilIngot, amount = 4 }, new ItemRequirement { item = emeraldIngot, amount = 2 } });

        // Weapons (WeaponData with Skills!)
        WeaponData wCopper = CreateOrUpdateWeapon("Weapon_CopperSword", "Kiếm Đồng Tân Binh", "Thanh kiếm đồng cân bằng, mở đầu hành trình hầm ngục.", WeaponCategory.Sword, 1, 5, 1, 6, ItemData.ItemRarity.Common, swordSp, new[]
        {
            new WeaponSkillDefinition { skillId = "copper_slash", skillName = "Chém Mạnh", description = "Gây 1.4x sát thương Công lên 1 mục tiêu.", apCost = 1, cooldownTurns = 2, damageMultiplier = 1.4f, effectType = WeaponSkillEffect.None, effectValue = 0, effectDuration = 0 }
        });
        WeaponData wIron = CreateOrUpdateWeapon("Weapon_IronCleaver", "Đại Đao Sắt Phá Giáp", "Lưỡi đao nặng xuyên thủng lớp giáp đá của quái vật.", WeaponCategory.AxeWeapon, 2, 9, 2, 10, ItemData.ItemRarity.Rare, axeSp, new[]
        {
            new WeaponSkillDefinition { skillId = "armor_break", skillName = "Phá Giáp", description = "Gây 1.3x sát thương và giảm 3 Thủ mục tiêu.", apCost = 1, cooldownTurns = 2, damageMultiplier = 1.3f, effectType = WeaponSkillEffect.ArmorBreak, effectValue = 3, effectDuration = 3 },
            new WeaponSkillDefinition { skillId = "heavy_cleave", skillName = "Bổ Nặng", description = "Đòn chém uy lực gây 1.6x sát thương.", apCost = 2, cooldownTurns = 3, damageMultiplier = 1.6f, effectType = WeaponSkillEffect.None, effectValue = 0, effectDuration = 0 }
        });
        WeaponData wEmerald = CreateOrUpdateWeapon("Weapon_EmeraldSpear", "Thương Lục Bảo", "Ngọn thương nhẹ bén thấm độc tự nhiên và hút sinh lực.", WeaponCategory.Spear, 2, 8, 4, 12, ItemData.ItemRarity.Rare, spearSp, new[]
        {
            new WeaponSkillDefinition { skillId = "venom_thrust", skillName = "Đâm Độc", description = "Gây 1.2x sát thương và nhiễm Độc 3 lượt.", apCost = 1, cooldownTurns = 2, damageMultiplier = 1.2f, effectType = WeaponSkillEffect.Poison, effectValue = 4, effectDuration = 3 },
            new WeaponSkillDefinition { skillId = "emerald_drain", skillName = "Hút Sinh Lực", description = "Gây 1.35x sát thương và hồi 35% máu theo sát thương.", apCost = 1, cooldownTurns = 3, damageMultiplier = 1.35f, effectType = WeaponSkillEffect.Lifesteal, effectValue = 35, effectDuration = 0 }
        });
        WeaponData wMythril = CreateOrUpdateWeapon("Weapon_MythrilBlade", "Kiếm Mythril Bão Tố", "Nhẹ tựa lông hồng, cho phép tung đòn diện rộng và làm choáng.", WeaponCategory.Sword, 3, 14, 5, 16, ItemData.ItemRarity.Epic, bowSp, new[]
        {
            new WeaponSkillDefinition { skillId = "whirlwind", skillName = "Bão Kiếm", description = "Tấn công toàn bộ kẻ địch với 1.25x sát thương.", apCost = 2, cooldownTurns = 3, damageMultiplier = 1.25f, effectType = WeaponSkillEffect.AreaOfEffect, effectValue = 0, effectDuration = 0 },
            new WeaponSkillDefinition { skillId = "stun_strike", skillName = "Áp Chế", description = "Gây 1.35x sát thương và có tỉ lệ làm Choáng 1 lượt.", apCost = 1, cooldownTurns = 3, damageMultiplier = 1.35f, effectType = WeaponSkillEffect.Stun, effectValue = 1, effectDuration = 1 }
        });
        WeaponData wRuby = CreateOrUpdateWeapon("Weapon_RubyGreatsword", "Trọng Kiếm Hồng Ngọc", "Vũ khí rực lửa rèn từ Hồng Ngọc và Tử Tinh, sát thương bùng nổ.", WeaponCategory.Sword, 4, 20, 3, 22, ItemData.ItemRarity.Epic, torchSp, new[]
        {
            new WeaponSkillDefinition { skillId = "ruby_nova", skillName = "Bùng Nổ Hỏa Ngục", description = "Quét toàn bộ kẻ địch gây 1.55x sát thương.", apCost = 2, cooldownTurns = 3, damageMultiplier = 1.55f, effectType = WeaponSkillEffect.AreaOfEffect, effectValue = 0, effectDuration = 0 },
            new WeaponSkillDefinition { skillId = "crimson_rend", skillName = "Chẻ Đôi", description = "Gây 1.8x sát thương và phá 5 Giáp mục tiêu.", apCost = 2, cooldownTurns = 3, damageMultiplier = 1.8f, effectType = WeaponSkillEffect.ArmorBreak, effectValue = 5, effectDuration = 4 }
        });

        CreateOrUpdateCraftRecipe("Craft_Weapon_CopperSword", "Rèn Kiếm Đồng Tân Binh", CraftingCategory.Weapons, 1, "Vũ khí khởi đầu vững chắc cho hầm ngục.", wCopper, 1, true, new[] { new ItemRequirement { item = wood, amount = 3 }, new ItemRequirement { item = copperIngot, amount = 3 } });
        CreateOrUpdateCraftRecipe("Craft_Weapon_IronCleaver", "Rèn Đại Đao Sắt", CraftingCategory.Weapons, 2, "Chuyên trị quái giáp dày ở tầng sâu.", wIron, 1, true, new[] { new ItemRequirement { item = wood, amount = 4 }, new ItemRequirement { item = ironIngot, amount = 5 } });
        CreateOrUpdateCraftRecipe("Craft_Weapon_EmeraldSpear", "Rèn Thương Lục Bảo", CraftingCategory.Weapons, 3, "Vũ khí tốc độ cao có kỹ năng Độc & Hút máu.", wEmerald, 1, true, new[] { new ItemRequirement { item = wood, amount = 4 }, new ItemRequirement { item = emeraldIngot, amount = 3 }, new ItemRequirement { item = ironIngot, amount = 2 } });
        CreateOrUpdateCraftRecipe("Craft_Weapon_MythrilBlade", "Rèn Kiếm Mythril", CraftingCategory.Weapons, 4, "Sở hữu đòn đánh lan Bão Kiếm và Choáng.", wMythril, 1, true, new[] { new ItemRequirement { item = mythrilIngot, amount = 4 }, new ItemRequirement { item = goldIngot, amount = 2 } });
        CreateOrUpdateCraftRecipe("Craft_Weapon_RubyGreatsword", "Rèn Trọng Kiếm Hồng Ngọc", CraftingCategory.Weapons, 5, "Vũ khí tối thượng sát thương diện rộng cực mạnh.", wRuby, 1, true, new[] { new ItemRequirement { item = rubyIngot, amount = 3 }, new ItemRequirement { item = amethystIngot, amount = 2 }, new ItemRequirement { item = mythrilIngot, amount = 2 } });

        // Armor & Accessories (EquipmentData)
        EquipmentData eqLeather = CreateOrUpdateEquipment("Equip_LeatherArmor", "Áo Da Thợ Săn", "Áo giáp nhẹ giúp tăng Máu và Thủ cơ bản.", EquipmentSlotType.Armor, 1, 15, 2, 0, 1, 10, 0, 5, ItemData.ItemRarity.Common, leatherSp);
        EquipmentData eqCopperArm = CreateOrUpdateEquipment("Equip_CopperArmor", "Giáp Đồng Bảo Hộ", "Giáp đồng chắc chắn chống chịu đòn đánh và hiệu ứng xấu.", EquipmentSlotType.Armor, 2, 30, 4, 0, 0, 15, 0, 15, ItemData.ItemRarity.Rare, shieldBadgeSp);
        EquipmentData eqIronArm = CreateOrUpdateEquipment("Equip_IronArmor", "Giáp Sắt Kiên Cố", "Bộ giáp sắt nặng bảo vệ tối đa trong hầm ngục sâu.", EquipmentSlotType.Armor, 3, 55, 7, 1, 0, 20, 0, 25, ItemData.ItemRarity.Epic, shieldBadgeSp);

        EquipmentData eqMinerCharm = CreateOrUpdateEquipment("Equip_MinerCharm", "Bùa Thợ Mỏ", "Tăng mạnh sản lượng quặng rơi khi đào mỏ.", EquipmentSlotType.Accessory, 1, 0, 0, 0, 1, 15, 25, 0, ItemData.ItemRarity.Rare, slimeOrbSp);
        EquipmentData eqSwiftBoots = CreateOrUpdateEquipment("Equip_SwiftBoots", "Giày Gió Thoát Hiểm", "Tăng Tốc độ đi lượt trước, Thể lực và Kháng hiệu ứng.", EquipmentSlotType.Accessory, 2, 10, 1, 0, 4, 25, 0, 15, ItemData.ItemRarity.Rare, leatherSp);
        EquipmentData eqAmethystPendant = CreateOrUpdateEquipment("Equip_AmethystPendant", "Mặt Dây Tử Tinh", "Bảo vật quý tăng Công, Máu, Rơi quặng và Kháng hiệu ứng.", EquipmentSlotType.Accessory, 3, 25, 2, 4, 2, 30, 40, 30, ItemData.ItemRarity.Epic, slimeOrbSp);

        CreateOrUpdateCraftRecipe("Craft_Equip_LeatherArmor", "May Áo Da Thợ Săn", CraftingCategory.Equipment, 1, "Giáp sơ cấp dễ chế tạo từ gỗ và đá.", eqLeather, 1, true, new[] { new ItemRequirement { item = wood, amount = 8 }, new ItemRequirement { item = stone, amount = 4 } });
        CreateOrUpdateCraftRecipe("Craft_Equip_CopperArmor", "Rèn Giáp Đồng", CraftingCategory.Equipment, 2, "Tăng +30 HP, +4 Thủ và +15% Kháng hiệu ứng.", eqCopperArm, 1, true, new[] { new ItemRequirement { item = copperIngot, amount = 5 }, new ItemRequirement { item = wood, amount = 4 } });
        CreateOrUpdateCraftRecipe("Craft_Equip_IronArmor", "Rèn Giáp Sắt", CraftingCategory.Equipment, 3, "Tăng +55 HP, +7 Thủ và +25% Kháng hiệu ứng.", eqIronArm, 1, true, new[] { new ItemRequirement { item = ironIngot, amount = 6 }, new ItemRequirement { item = goldIngot, amount = 2 } });
        CreateOrUpdateCraftRecipe("Craft_Equip_MinerCharm", "Chế Tạo Bùa Thợ Mỏ", CraftingCategory.Equipment, 4, "Phụ kiện +25% rơi thêm quặng khi khai thác.", eqMinerCharm, 1, true, new[] { new ItemRequirement { item = copperIngot, amount = 3 }, new ItemRequirement { item = stone, amount = 6 } });
        CreateOrUpdateCraftRecipe("Craft_Equip_SwiftBoots", "Chế Tạo Giày Gió", CraftingCategory.Equipment, 5, "Phụ kiện +4 Tốc độ và +25 Thể lực.", eqSwiftBoots, 1, true, new[] { new ItemRequirement { item = ironIngot, amount = 3 }, new ItemRequirement { item = emeraldIngot, amount = 1 } });
        CreateOrUpdateCraftRecipe("Craft_Equip_AmethystPendant", "Chế Tạo Mặt Dây Tử Tinh", CraftingCategory.Equipment, 6, "Phụ kiện tối thượng +40% Rơi quặng & +30% Kháng hiệu ứng.", eqAmethystPendant, 1, true, new[] { new ItemRequirement { item = amethystIngot, amount = 2 }, new ItemRequirement { item = goldIngot, amount = 3 } });

        // Placeable Chests & Support Items
        Sprite woodChestSp = GetSprite(woodChestSprites, "Chest_Anim_0");
        Sprite ironChestSp = GetSprite(ironChestSprites, "Metal_Chest_Anim_0");

        PlaceableItemData woodChestItem = CreateOrUpdatePlaceable("Placeable_WoodChest", "Rương Gỗ Đặt Thêm", "Đặt thêm rương 24 ô tại Base hoặc Khu Farm để cất giữ tài nguyên.", PlaceableKind.WoodChest, 24, "Chest_Anim_0", ItemData.ItemRarity.Common, woodChestSp);
        PlaceableItemData ironChestItem = CreateOrUpdatePlaceable("Placeable_IronChest", "Rương Sắt Đặt Thêm", "Rương lớn 36 ô bền chắc đặt tại Base hoặc Khu Farm.", PlaceableKind.IronChest, 36, "Metal_Chest_Anim_0", ItemData.ItemRarity.Rare, ironChestSp);

        CreateOrUpdateCraftRecipe("Craft_Placeable_WoodChest", "Đóng Rương Gỗ Đặt Thêm", CraftingCategory.Structures, 1, "Tạo rương 24 ô đặt tự do quanh Base/Khu Farm.", woodChestItem, 1, true, new[] { new ItemRequirement { item = wood, amount = 12 }, new ItemRequirement { item = stone, amount = 4 } });
        CreateOrUpdateCraftRecipe("Craft_Placeable_IronChest", "Rèn Rương Sắt Đặt Thêm", CraftingCategory.Structures, 2, "Tạo rương lớn 36 ô đặt tự do quanh Base/Khu Farm.", ironChestItem, 1, true, new[] { new ItemRequirement { item = wood, amount = 10 }, new ItemRequirement { item = ironIngot, amount = 4 } });

        StatEffectData oreBuff = CreateOrUpdateBuffEffect("IncreaseOreDrop", "Tăng Rơi Quặng", StatEffectData.BuffType.OreDropBonus, StatEffectData.Stackable.No, false);
        FoodData staminaTonic = CreateOrUpdateSupportFood("Support_StaminaTonic", "Thuốc Hồi Thể Lực", "Hồi ngay +50 Thể Lực, +15 Máu và +10 Độ No.", 10, 15, 50, ItemData.ItemRarity.Common, potionSp, null);
        FoodData minerPotion = CreateOrUpdateSupportFood("Support_MinerPotion", "Thuốc Thợ Mỏ", "Tăng +35% Rơi Quặng trong 3 Tầng và hồi +30 Thể Lực.", 15, 10, 30, ItemData.ItemRarity.Rare, potionSp, new[]
        {
            new Foodbuff { buffs = oreBuff, buffDurationType = FoodData.BuffDurationType.Floor, buffDuration = 3, buffValue = 35 }
        });

        ItemData perchFish = AssetDatabase.LoadAssetAtPath<ItemData>($"{FishFolder}/Fish_Perch.asset");
        ItemData carrotItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Assets/ScriptableObjects/Crops/Carrot.asset");
        if (carrotItem != null)
        {
            CreateOrUpdateCraftRecipe("Craft_Support_StaminaTonic", "Pha Thuốc Hồi Thể Lực", CraftingCategory.Support, 1, "Hồi nhanh Thể Lực khi chặt cây/đào quặng.", staminaTonic, 1, true, new[] { new ItemRequirement { item = carrotItem, amount = 2 }, new ItemRequirement { item = wood, amount = 1 } });
        }
        if (perchFish != null)
        {
            CreateOrUpdateCraftRecipe("Craft_Support_MinerPotion", "Pha Thuốc Thợ Mỏ", CraftingCategory.Support, 2, "Tăng mạnh sản lượng khoáng sản rơi ra.", minerPotion, 1, true, new[] { new ItemRequirement { item = perchFish, amount = 1 }, new ItemRequirement { item = copperOre, amount = 2 } });
        }
    }

    private static void GenerateFishCookingAssets(Dictionary<string, Sprite> foodSprites)
    {
        StatEffectData atkBuff = AssetDatabase.LoadAssetAtPath<StatEffectData>($"{BuffsFolder}/IncreaseATK.asset");
        StatEffectData defBuff = AssetDatabase.LoadAssetAtPath<StatEffectData>($"{BuffsFolder}/IncreaseDEF.asset");
        StatEffectData spdBuff = AssetDatabase.LoadAssetAtPath<StatEffectData>($"{BuffsFolder}/IncreaseSpeed.asset");

        StatEffectData resistBuff = CreateOrUpdateBuffEffect("IncreaseStatusResist", "Kháng Hiệu Ứng", StatEffectData.BuffType.StatusResist, StatEffectData.Stackable.No, false);
        StatEffectData oreBuff = CreateOrUpdateBuffEffect("IncreaseOreDrop", "Tăng Rơi Quặng", StatEffectData.BuffType.OreDropBonus, StatEffectData.Stackable.No, false);
        StatEffectData critBuff = CreateOrUpdateBuffEffect("IncreaseCrit", "Tăng Chí Mạng", StatEffectData.BuffType.CritChance, StatEffectData.Stackable.No, false);
        StatEffectData stamEffBuff = CreateOrUpdateBuffEffect("IncreaseStaminaEfficiency", "Tiết Kiệm Thể Lực", StatEffectData.BuffType.StaminaEfficiency, StatEffectData.Stackable.No, false);

        ItemData perch = AssetDatabase.LoadAssetAtPath<ItemData>($"{FishFolder}/Fish_Perch.asset");
        ItemData carp = AssetDatabase.LoadAssetAtPath<ItemData>($"{FishFolder}/Fish_Carp.asset");
        ItemData goldfish = AssetDatabase.LoadAssetAtPath<ItemData>($"{FishFolder}/Fish_Goldfish.asset");
        ItemData moonfish = AssetDatabase.LoadAssetAtPath<ItemData>($"{FishFolder}/Fish_Moonfish.asset");

        ItemData carrot = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Assets/ScriptableObjects/Crops/Carrot.asset");
        ItemData tomato = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Assets/ScriptableObjects/Crops/Tomato.asset");
        ItemData corn = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Assets/ScriptableObjects/Crops/Corn.asset");
        ItemData wheat = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Assets/ScriptableObjects/Crops/Wheat.asset");
        ItemData chilli = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Assets/ScriptableObjects/Crops/Chilli.asset");
        ItemData cabbage = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Assets/ScriptableObjects/Crops/Cabbage.asset");
        ItemData cucumber = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Assets/ScriptableObjects/Crops/Cucumber.asset");

        Sprite soupSp = GetSprite(foodSprites, "Food_Icons_Outline_16");
        Sprite chowderSp = GetSprite(foodSprites, "Food_Icons_Outline_19");
        Sprite hotpotSp = GetSprite(foodSprites, "Food_Icons_Outline_22");
        Sprite moonSp = GetSprite(foodSprites, "Food_Icons_Outline_17");

        // 1. Súp Cá Rô Đồng: 2 Cá Rô + 1 Cà Rốt + 1 Cà Chua (= 4) -> +DEF + StatusResist
        FoodData fPerch = CreateOrUpdateSupportFood("Food_PerchSoup", "Súp Cá Rô Đồng", "Món súp nóng hổi tăng Thủ và Kháng hiệu ứng xấu.", 35, 25, 0, ItemData.ItemRarity.Rare, soupSp, new[]
        {
            new Foodbuff { buffs = defBuff, buffDurationType = FoodData.BuffDurationType.Combat, buffDuration = 2, buffValue = 3 },
            new Foodbuff { buffs = resistBuff, buffDurationType = FoodData.BuffDurationType.Floor, buffDuration = 2, buffValue = 25 }
        });
        if (perch != null && carrot != null && tomato != null)
        {
            CreateOrUpdateFoodRecipe("Recipe_PerchSoup", "Súp Cá Rô Đồng", fPerch, true, new[]
            {
                new ItemRequirement { item = perch, amount = 2 },
                new ItemRequirement { item = carrot, amount = 1 },
                new ItemRequirement { item = tomato, amount = 1 }
            });
        }

        // 2. Cháo Cá Chép Thợ Mỏ: 2 Cá Chép + 1 Bắp + 1 Lúa Mì (= 4) -> +OreDropBonus + StaminaEfficiency
        FoodData fCarp = CreateOrUpdateSupportFood("Food_CarpMinerChowder", "Cháo Cá Chép Thợ Mỏ", "Bữa ăn tiếp sức cho thợ mỏ: tăng mạnh tỉ lệ rơi quặng và tiết kiệm thể lực.", 40, 20, 0, ItemData.ItemRarity.Rare, chowderSp, new[]
        {
            new Foodbuff { buffs = oreBuff, buffDurationType = FoodData.BuffDurationType.Floor, buffDuration = 3, buffValue = 40 },
            new Foodbuff { buffs = stamEffBuff, buffDurationType = FoodData.BuffDurationType.Floor, buffDuration = 3, buffValue = 20 }
        });
        if (carp != null && corn != null && wheat != null)
        {
            CreateOrUpdateFoodRecipe("Recipe_CarpMinerChowder", "Cháo Cá Chép Thợ Mỏ", fCarp, true, new[]
            {
                new ItemRequirement { item = carp, amount = 2 },
                new ItemRequirement { item = corn, amount = 1 },
                new ItemRequirement { item = wheat, amount = 1 }
            });
        }

        // 3. Lẩu Cá Vàng Cay Nồng: 1 Cá Vàng + 1 Cá Rô + 1 Ớt + 1 Bắp Cải (= 4) -> +ATK + CritChance
        FoodData fGold = CreateOrUpdateSupportFood("Food_GoldfishSpicyPot", "Lẩu Cá Vàng Cay Nồng", "Hương vị bùng nổ tăng Công và tỉ lệ Chí Mạng trong Combat.", 45, 35, 0, ItemData.ItemRarity.Epic, hotpotSp, new[]
        {
            new Foodbuff { buffs = atkBuff, buffDurationType = FoodData.BuffDurationType.Combat, buffDuration = 2, buffValue = 5 },
            new Foodbuff { buffs = critBuff, buffDurationType = FoodData.BuffDurationType.Combat, buffDuration = 2, buffValue = 20 }
        });
        if (goldfish != null && perch != null && chilli != null && cabbage != null)
        {
            CreateOrUpdateFoodRecipe("Recipe_GoldfishSpicyPot", "Lẩu Cá Vàng Cay Nồng", fGold, true, new[]
            {
                new ItemRequirement { item = goldfish, amount = 1 },
                new ItemRequirement { item = perch, amount = 1 },
                new ItemRequirement { item = chilli, amount = 1 },
                new ItemRequirement { item = cabbage, amount = 1 }
            });
        }

        // 4. Canh Cá Ánh Trăng Thanh Tịnh: 1 Cá Ánh Trăng + 1 Cá Chép + 1 Dưa Chuột + 1 Cà Chua (= 4) -> +StatusResist + Speed + OreDropBonus
        FoodData fMoon = CreateOrUpdateSupportFood("Food_MoonfishElixirSoup", "Canh Cá Ánh Trăng", "Món ăn quý từ Cá Ánh Trăng: Kháng hiệu ứng 50%, tăng Tốc và Rơi quặng.", 50, 45, 0, ItemData.ItemRarity.Epic, moonSp, new[]
        {
            new Foodbuff { buffs = resistBuff, buffDurationType = FoodData.BuffDurationType.Floor, buffDuration = 3, buffValue = 50 },
            new Foodbuff { buffs = spdBuff, buffDurationType = FoodData.BuffDurationType.Combat, buffDuration = 2, buffValue = 4 },
            new Foodbuff { buffs = oreBuff, buffDurationType = FoodData.BuffDurationType.Floor, buffDuration = 3, buffValue = 35 }
        });
        if (moonfish != null && carp != null && cucumber != null && tomato != null)
        {
            CreateOrUpdateFoodRecipe("Recipe_MoonfishElixirSoup", "Canh Cá Ánh Trăng", fMoon, true, new[]
            {
                new ItemRequirement { item = moonfish, amount = 1 },
                new ItemRequirement { item = carp, amount = 1 },
                new ItemRequirement { item = cucumber, amount = 1 },
                new ItemRequirement { item = tomato, amount = 1 }
            });
        }
    }

    private static ToolData CreateOrUpdateUpgradedTool(string fileName, string displayName, string desc, ItemData.ToolType toolType, int tier, int staminaCost, int waterCap, float bonusYield, float staminaSave, ItemData.ItemRarity rarity, Sprite icon)
    {
        string path = $"{ToolsFolder}/{fileName}.asset";
        ToolData asset = AssetDatabase.LoadAssetAtPath<ToolData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<ToolData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.itemName = displayName;
        asset.description = desc;
        asset.itemType = ItemData.ItemType.Tool;
        asset.toolType = toolType;
        asset.toolTier = tier;
        asset.staminaCost = staminaCost;
        asset.waterCapacityOverride = waterCap;
        asset.bonusYieldChance = bonusYield;
        asset.staminaSaveChance = staminaSave;
        asset.isStackable = false;
        asset.rarity = rarity;
        if (icon != null) asset.itemIcon = icon;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static WeaponData CreateOrUpdateWeapon(string fileName, string displayName, string desc, WeaponCategory category, int tier, int atkBonus, int spdBonus, int critBonus, ItemData.ItemRarity rarity, Sprite icon, WeaponSkillDefinition[] skills)
    {
        string path = $"{WeaponsFolder}/{fileName}.asset";
        WeaponData asset = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<WeaponData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.itemName = displayName;
        asset.description = desc;
        asset.itemType = ItemData.ItemType.Weapon;
        asset.weaponCategory = category;
        asset.weaponTier = tier;
        asset.attackBonus = atkBonus;
        asset.speedBonus = spdBonus;
        asset.critChanceBonus = critBonus;
        asset.skills = skills ?? System.Array.Empty<WeaponSkillDefinition>();
        asset.isStackable = false;
        asset.rarity = rarity;
        if (icon != null) asset.itemIcon = icon;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static EquipmentData CreateOrUpdateEquipment(string fileName, string displayName, string desc, EquipmentSlotType slotType, int tier, int hp, int def, int atk, int spd, int stam, int orePct, int resistPct, ItemData.ItemRarity rarity, Sprite icon)
    {
        string path = $"{EquipmentFolder}/{fileName}.asset";
        EquipmentData asset = AssetDatabase.LoadAssetAtPath<EquipmentData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<EquipmentData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.itemName = displayName;
        asset.description = desc;
        asset.itemType = ItemData.ItemType.Equipment;
        asset.slotType = slotType;
        asset.equipmentTier = tier;
        asset.maxHpBonus = hp;
        asset.defBonus = def;
        asset.atkBonus = atk;
        asset.speedBonus = spd;
        asset.maxStaminaBonus = stam;
        asset.oreDropBonusPercent = orePct;
        asset.statusResistPercent = resistPct;
        asset.isStackable = false;
        asset.rarity = rarity;
        if (icon != null) asset.itemIcon = icon;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static PlaceableItemData CreateOrUpdatePlaceable(string fileName, string displayName, string desc, PlaceableKind kind, int capacity, string worldSpriteName, ItemData.ItemRarity rarity, Sprite icon)
    {
        string path = $"{ResourcesFolder}/{fileName}.asset";
        PlaceableItemData asset = AssetDatabase.LoadAssetAtPath<PlaceableItemData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<PlaceableItemData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.itemName = displayName;
        asset.description = desc;
        asset.itemType = ItemData.ItemType.Placeable;
        asset.placeableKind = kind;
        asset.chestSlotCapacity = capacity;
        asset.worldSpriteName = worldSpriteName;
        asset.isStackable = true;
        asset.rarity = rarity;
        if (icon != null) asset.itemIcon = icon;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static CraftingRecipeData CreateOrUpdateCraftRecipe(string fileName, string displayName, CraftingCategory category, int sortOrder, string desc, ItemData resultItem, int resultAmount, bool defaultUnlocked, ItemRequirement[] ingredients)
    {
        if (resultItem == null) return null;
        string path = $"{CraftRecipesFolder}/{fileName}.asset";
        CraftingRecipeData asset = AssetDatabase.LoadAssetAtPath<CraftingRecipeData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<CraftingRecipeData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.recipeId = fileName;
        asset.recipeName = displayName;
        asset.category = category;
        asset.sortOrder = sortOrder;
        asset.description = desc;
        asset.resultItem = resultItem;
        asset.resultAmount = Mathf.Max(1, resultAmount);
        asset.isDefaultUnlocked = defaultUnlocked;
        asset.ingredients = ingredients;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static StatEffectData CreateOrUpdateBuffEffect(string fileName, string displayName, StatEffectData.BuffType buffType, StatEffectData.Stackable stackable, bool isDebuff)
    {
        string path = $"{BuffsFolder}/{fileName}.asset";
        StatEffectData asset = AssetDatabase.LoadAssetAtPath<StatEffectData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<StatEffectData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.buffName = displayName;
        asset.buffType = buffType;
        asset.stackable = stackable;
        asset.isDebuff = isDebuff;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static FoodData CreateOrUpdateSupportFood(string fileName, string displayName, string desc, int hunger, int health, int stamina, ItemData.ItemRarity rarity, Sprite icon, Foodbuff[] buffs)
    {
        string path = $"{FoodComboFolder}/{fileName}.asset";
        FoodData asset = AssetDatabase.LoadAssetAtPath<FoodData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<FoodData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.itemName = displayName;
        asset.description = desc;
        asset.itemType = ItemData.ItemType.Food;
        asset.hungerValue = hunger;
        asset.healthValue = health;
        asset.staminaValue = stamina;
        asset.foodBuff = buffs ?? System.Array.Empty<Foodbuff>();
        asset.isStackable = true;
        asset.rarity = rarity;
        if (icon != null) asset.itemIcon = icon;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static void CreateOrUpdateFoodRecipe(string fileName, string displayName, FoodData resultFood, bool defaultUnlocked, ItemRequirement[] ingredients)
    {
        if (resultFood == null) return;
        string path = $"{FoodRecipesFolder}/{fileName}.asset";
        RecipeData asset = AssetDatabase.LoadAssetAtPath<RecipeData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<RecipeData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.recipeName = displayName;
        asset.resultFood = resultFood;
        asset.resultAmount = 1;
        asset.isDefaultUnlocked = defaultUnlocked;
        asset.isCategoryRecipe = false;
        asset.ingredients = ingredients;

        EditorUtility.SetDirty(asset);
    }

    private static void GenerateEcosystemCropsAndBlueprints(
        Dictionary<string, Sprite> resSprites,
        Dictionary<string, Sprite> foodSprites,
        Dictionary<string, Sprite> oreSprites,
        ItemData wood, ItemData stone, ItemData copperOre, ItemData ironOre, ItemData goldOre)
    {
        EnsureFolder(CropsFolder);
        EnsureFolder(CropSeedsFolder);

        var cropSheetSprites = LoadSpriteMap(CropsSheetPath);
        Sprite defaultSeedIcon = GetSprite(resSprites, "Resources_Icons_Outline_0") ?? GetSprite(foodSprites, "Food_Icons_Outline_0");

        // Fallback stage sprites from Crops.png
        Sprite[] fallbackStages = new Sprite[4];
        int foundCount = 0;
        foreach (var kv in cropSheetSprites)
        {
            if (foundCount >= 4) break;
            fallbackStages[foundCount++] = kv.Value;
        }

        // Ecosystem Fish
        CreateOrUpdateItem(FishFolder, "Fish_CaveEel", "Lươn Hang Động", "Loài cá trơn mượt sống trong Hang Nấm Ẩm (Tầng 20).", ItemData.ItemType.Produce, ItemData.ItemRarity.Rare, true, GetSprite(foodSprites, "Food_Icons_Outline_18"));
        CreateOrUpdateItem(FishFolder, "Fish_MagmaKoi", "Cá Koi Dung Nham", "Loài cá rực đỏ sống ở suối nóng Địa Nhiệt (Tầng 40).", ItemData.ItemType.Produce, ItemData.ItemRarity.Rare, true, GetSprite(foodSprites, "Food_Icons_Outline_20"));
        CreateOrUpdateItem(FishFolder, "Fish_CrystalTrout", "Cá Hồi Tinh Thể", "Loài cá phát sáng huyền bí ở Vườn Tinh Thể (Tầng 80).", ItemData.ItemType.Produce, ItemData.ItemRarity.Epic, true, GetSprite(foodSprites, "Food_Icons_Outline_21"));

        // 4 Ecosystem Specialty Crops (Floors 20, 40, 60, 80)
        CreateOrUpdateEcoCrop("GlowMushroom", "Nấm Phát Sáng", "Hạt Nấm Phát Sáng", "Nấm đặc sản của Hang Nấm Ẩm (Tầng 20).", 2, 2, ItemData.ItemRarity.Rare,
            GetSprite(foodSprites, "Food_Icons_Outline_26") ?? defaultSeedIcon, defaultSeedIcon, fallbackStages);
        CreateOrUpdateEcoCrop("EmberPepper", "Ớt Địa Nhiệt", "Hạt Ớt Địa Nhiệt", "Trái ớt rực lửa mọc ở Vườn Địa Nhiệt (Tầng 40).", 2, 2, ItemData.ItemRarity.Rare,
            GetSprite(foodSprites, "Food_Icons_Outline_12") ?? defaultSeedIcon, defaultSeedIcon, fallbackStages);
        CreateOrUpdateEcoCrop("MoonBlossom", "Hoa Ánh Trăng", "Hạt Hoa Ánh Trăng", "Đóa hoa phát quang nở rộ ở Vườn Ánh Trăng (Tầng 60).", 2, 2, ItemData.ItemRarity.Epic,
            GetSprite(foodSprites, "Food_Icons_Outline_34") ?? defaultSeedIcon, defaultSeedIcon, fallbackStages);
        CreateOrUpdateEcoCrop("CrystalBerry", "Quả Tinh Thể", "Hạt Quả Tinh Thể", "Loại quả kết tinh tinh hoa ở Vườn Tinh Thể (Tầng 80).", 3, 2, ItemData.ItemRarity.Epic,
            GetSprite(foodSprites, "Food_Icons_Outline_29") ?? defaultSeedIcon, defaultSeedIcon, fallbackStages);

        // 2 Special Blueprint-Locked Crafting Recipes (sold by Special Event Merchant / Event Floors)
        ItemData emeraldIngot = AssetDatabase.LoadAssetAtPath<ItemData>($"{ResourcesFolder}/Ingot_Emerald.asset");
        ItemData amethystIngot = AssetDatabase.LoadAssetAtPath<ItemData>($"{ResourcesFolder}/Ingot_Amethyst.asset");
        ItemData moonBlossom = AssetDatabase.LoadAssetAtPath<ItemData>($"{CropsFolder}/Produce_MoonBlossom.asset");
        ItemData glowMushroom = AssetDatabase.LoadAssetAtPath<ItemData>($"{CropsFolder}/Produce_GlowMushroom.asset");

        Sprite potionSp = GetSprite(foodSprites, "Food_Icons_Outline_63");
        Sprite ringSp = GetSprite(resSprites, "Resources_Icons_Outline_29") ?? GetSprite(oreSprites, "Ores_55");

        FoodData crystalElixir = CreateOrUpdateSupportFood(
            "Support_CrystalElixir",
            "Tinh Chất Phục Sinh",
            "Bản vẽ đặc biệt: Hồi +45 Máu, +60 Thể Lực và +25 Độ No.",
            25, 45, 60, ItemData.ItemRarity.Epic, potionSp, null);
        if (glowMushroom != null && emeraldIngot != null)
        {
            CreateOrUpdateCraftRecipe("Craft_Support_CrystalElixir", "Pha Tinh Chất Phục Sinh", CraftingCategory.Support, 3,
                "Hồi phục toàn diện Máu, Thể Lực và Độ No trong hầm ngục.", crystalElixir, 1, false,
                new[] { new ItemRequirement { item = glowMushroom, amount = 2 }, new ItemRequirement { item = emeraldIngot, amount = 1 } });
        }

        EquipmentData crystalRing = CreateOrUpdateEquipment(
            "Equip_CrystalRing",
            "Nhẫn Tinh Thể Cổ Đại",
            "Trang bị bản vẽ hiếm: +20 HP, +3 Công, +3 Thủ, +30% Rơi Quặng.",
            EquipmentSlotType.Accessory, 3, 20, 3, 3, 2, 20, 30, 20, ItemData.ItemRarity.Epic, ringSp);
        if (goldOre != null && (amethystIngot != null || emeraldIngot != null))
        {
            CreateOrUpdateCraftRecipe("Craft_Equip_CrystalRing", "Chế Tác Nhẫn Tinh Thể", CraftingCategory.Equipment, 7,
                "Phụ kiện cao cấp từ bản vẽ Thương Nhân Đặc Biệt.", crystalRing, 1, false,
                new[] { new ItemRequirement { item = amethystIngot ?? emeraldIngot, amount = 1 }, new ItemRequirement { item = goldOre, amount = 3 }, new ItemRequirement { item = moonBlossom ?? wood, amount = 2 } });
        }
    }

    private static void CreateOrUpdateEcoCrop(
        string idSuffix,
        string cropDisplayName,
        string seedDisplayName,
        string desc,
        int growthTime,
        int harvestAmount,
        ItemData.ItemRarity rarity,
        Sprite produceIcon,
        Sprite seedIcon,
        Sprite[] fallbackStages)
    {
        ItemData seedItem = CreateOrUpdateItem(CropSeedsFolder, $"Seed_{idSuffix}", seedDisplayName, $"Hạt giống: {desc}", ItemData.ItemType.Seed, rarity, true, seedIcon);
        ItemData produceItem = CreateOrUpdateItem(CropsFolder, $"Produce_{idSuffix}", cropDisplayName, desc, ItemData.ItemType.Produce, rarity, true, produceIcon);

        string cropPath = $"{CropsFolder}/Crop_{idSuffix}.asset";
        CropData crop = AssetDatabase.LoadAssetAtPath<CropData>(cropPath);
        if (crop == null)
        {
            crop = ScriptableObject.CreateInstance<CropData>();
            AssetDatabase.CreateAsset(crop, cropPath);
        }

        crop.cropName = cropDisplayName;
        crop.seedItem = seedItem;
        crop.producedItem = produceItem;
        crop.growthTime = Mathf.Max(1, growthTime);
        crop.harvestAmount = Mathf.Max(1, harvestAmount);
        if (crop.growthStages == null || crop.growthStages.Length == 0)
        {
            Sprite lastStage = produceIcon ?? fallbackStages[fallbackStages.Length - 1];
            crop.growthStages = new Sprite[]
            {
                fallbackStages[0] ?? lastStage,
                fallbackStages[1] ?? lastStage,
                fallbackStages[2] ?? lastStage,
                lastStage
            };
        }

        EditorUtility.SetDirty(crop);
    }
}
#endif
