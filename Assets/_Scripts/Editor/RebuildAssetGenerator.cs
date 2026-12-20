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
    private const string TexturesFolder = "Assets/_Assets/Textures";
    private const string ToolsFolder = "Assets/_Assets/ScriptableObjects/Tools";
    private const string ResourcesFolder = "Assets/_Assets/ScriptableObjects/Resources";
    private const string FishFolder = "Assets/_Assets/ScriptableObjects/Fish";
    private const string NodesFolder = "Assets/_Assets/ScriptableObjects/ResourceNodes";
    private const string OrePrefabsFolder = "Assets/_Assets/_Prefabs/Resources";

    private const string ToolIconsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Tool_Icons_Outline.png";
    private const string ResourceIconsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Resources_Icons_Outline.png";
    private const string FoodIconsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Food_Icons_Outline.png";
    private const string OresSheetPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Outdoor decoration/Ores.png";

    static RebuildAssetGenerator()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), ToolsFolder, "Tool_Hoe_Tier1.asset")))
            {
                GenerateAllMissingAssets();
            }
        };
    }

    [MenuItem("Tools/Rebuild/Generate Missing Kenmi Assets")]
    public static void GenerateAllMissingAssets()
    {
        EnsureFolder(ToolsFolder);
        EnsureFolder(ResourcesFolder);
        EnsureFolder(FishFolder);
        EnsureFolder(NodesFolder);
        EnsureFolder(OrePrefabsFolder);

        var toolSprites = LoadSpriteMap(ToolIconsPath);
        var resSprites = LoadSpriteMap(ResourceIconsPath);
        var foodSprites = LoadSpriteMap(FoodIconsPath);
        var oreSprites = LoadSpriteMap(OresSheetPath);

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

        CreateOrUpdateNode("Node_Stone", "Đá Thô", ResourceNodeData.ResourceCategory.Ore, ItemData.ToolType.Pickaxe, 1, 2, 4, 2, new[]
        {
            new ResourceNodeData.DropEntry { item = stone, minAmount = 1, maxAmount = 3, dropChance = 1f }
        });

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

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        RuntimeAssetRegistryBuilder.RebuildRegistry();

        Debug.Log("[RebuildAssetGenerator] Generated all missing Kenmi-style Tools, Ores, Ingots, Fish, ResourceNodes & Ore Prefabs!");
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

    private static void GenerateFarmSoilSprites()
    {
        // 16x16 Kenmi-palette soil textures (PPU = 16, Point filter)
        WriteSoilPng($"{TexturesFolder}/FarmSoil_Untilled.png", mode: 0);
        WriteSoilPng($"{TexturesFolder}/FarmSoil_Tilled.png", mode: 1);
        WriteSoilPng($"{TexturesFolder}/FarmSoil_Watered.png", mode: 2);
        WriteConnectedSoilSheet($"{TexturesFolder}/FarmSoil_TilledSheet.png", "FarmSoil_Tilled_", isWet: false);
        WriteConnectedSoilSheet($"{TexturesFolder}/FarmSoil_WateredSheet.png", "FarmSoil_Watered_", isWet: true);
        AssetDatabase.Refresh();
    }

    private static void WriteConnectedSoilSheet(string assetPath, string spritePrefix, bool isWet)
    {
        const int tileSize = 16;
        const int cols = 4;
        const int sheetSize = tileSize * cols; // 64x64 for 16 masks (0..15)
        Texture2D tex = new Texture2D(sheetSize, sheetSize, TextureFormat.RGBA32, false);

        Color sand = new Color32(223, 168, 120, 255);
        Color baseCol = isWet ? new Color32(99, 55, 36, 255) : new Color32(168, 104, 68, 255);
        Color lightCol = isWet ? new Color32(117, 67, 46, 255) : new Color32(188, 122, 84, 255);
        Color borderCol = isWet ? new Color32(74, 39, 25, 255) : new Color32(138, 83, 54, 255);
        Color furrowCol = isWet ? new Color32(58, 30, 19, 255) : new Color32(118, 68, 42, 255);
        Color wetSheen = new Color32(138, 88, 64, 255);

        for (int mask = 0; mask < 16; mask++)
        {
            bool hasN = (mask & 1) != 0;
            bool hasE = (mask & 2) != 0;
            bool hasS = (mask & 4) != 0;
            bool hasW = (mask & 8) != 0;

            int col = mask % cols;
            int rowFromTop = mask / cols;
            int originX = col * tileSize;
            int originY = (cols - 1 - rowFromTop) * tileSize;

            for (int y = 0; y < tileSize; y++)
            {
                for (int x = 0; x < tileSize; x++)
                {
                    bool leftOuter = !hasW && x == 0;
                    bool rightOuter = !hasE && x == 15;
                    bool bottomOuter = !hasS && y == 0;
                    bool topOuter = !hasN && y == 15;

                    bool isRoundedCorner =
                        (!hasN && !hasW && x == 0 && y == 15) ||
                        (!hasN && !hasE && x == 15 && y == 15) ||
                        (!hasS && !hasW && x == 0 && y == 0) ||
                        (!hasS && !hasE && x == 15 && y == 0);

                    Color c;
                    if (isRoundedCorner)
                    {
                        c = sand;
                    }
                    else if (leftOuter || rightOuter || bottomOuter || topOuter)
                    {
                        c = borderCol;
                    }
                    else
                    {
                        int minFurrowX = hasW ? 0 : 2;
                        int maxFurrowX = hasE ? 15 : 13;
                        bool inFurrowX = x >= minFurrowX && x <= maxFurrowX;
                        bool isFurrow = inFurrowX && (y == 3 || y == 7 || y == 11);
                        bool isRidgeTop = inFurrowX && (y == 4 || y == 8 || y == 12);

                        if (isFurrow)
                        {
                            c = furrowCol;
                        }
                        else if (isRidgeTop)
                        {
                            c = lightCol;
                            if (isWet && ((x == 4 && y == 12) || (x == 10 && y == 8) || (x == 6 && y == 4)))
                            {
                                c = wetSheen;
                            }
                        }
                        else
                        {
                            c = baseCol;
                        }
                    }

                    tex.SetPixel(originX + x, originY + y, c);
                }
            }
        }

        tex.Apply();
        byte[] png = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullPath, png);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var metas = new List<SpriteMetaData>(16);
            for (int mask = 0; mask < 16; mask++)
            {
                int col = mask % cols;
                int rowFromTop = mask / cols;
                metas.Add(new SpriteMetaData
                {
                    name = $"{spritePrefix}{mask}",
                    rect = new Rect(col * tileSize, (cols - 1 - rowFromTop) * tileSize, tileSize, tileSize),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                });
            }
#pragma warning disable CS0618
            importer.spritesheet = metas.ToArray();
#pragma warning restore CS0618
            importer.SaveAndReimport();
        }
    }

    private static void WriteSoilPng(string assetPath, int mode)
    {
        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color sand = new Color32(223, 168, 120, 255);      // Kenmi Path_Middle
        Color sandSoft = new Color32(209, 151, 102, 255);  // Subtle plot patch
        Color pebble = new Color32(186, 128, 82, 255);

        Color dryBase = new Color32(168, 104, 68, 255);    // Kenmi soil brown
        Color dryLight = new Color32(188, 122, 84, 255);
        Color dryBorder = new Color32(138, 83, 54, 255);
        Color dryFurrow = new Color32(118, 68, 42, 255);

        Color wetBase = new Color32(99, 55, 36, 255);      // Wet dark brown
        Color wetLight = new Color32(117, 67, 46, 255);
        Color wetBorder = new Color32(74, 39, 25, 255);
        Color wetFurrow = new Color32(58, 30, 19, 255);
        Color wetSheen = new Color32(126, 164, 188, 255);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color c;
                if (mode == 0)
                {
                    // Untilled: flat sandy plot with subtle inner rectangle & tiny pebbles
                    bool inner = x >= 1 && x <= 14 && y >= 1 && y <= 14;
                    c = inner ? sandSoft : sand;
                    if ((x == 3 && y == 11) || (x == 11 && y == 4) || (x == 6 && y == 6) || (x == 12 && y == 12))
                    {
                        c = pebble;
                    }
                }
                else
                {
                    bool isWet = (mode == 2);
                    Color baseCol = isWet ? wetBase : dryBase;
                    Color lightCol = isWet ? wetLight : dryLight;
                    Color borderCol = isWet ? wetBorder : dryBorder;
                    Color furrowCol = isWet ? wetFurrow : dryFurrow;

                    // Outer 1px frame blends smoothly with Path_Middle corners
                    bool isCorner = (x == 0 || x == 15) && (y == 0 || y == 15);
                    bool isEdge = x == 0 || x == 15 || y == 0 || y == 15;

                    if (isCorner)
                    {
                        c = sand;
                    }
                    else if (isEdge)
                    {
                        c = borderCol;
                    }
                    else
                    {
                        // 3 horizontal plowed furrows at y = 3, 7, 11 (within x = 2..13)
                        bool inFurrowX = x >= 2 && x <= 13;
                        bool isFurrow = inFurrowX && (y == 3 || y == 7 || y == 11);
                        bool isRidgeTop = inFurrowX && (y == 4 || y == 8 || y == 12);

                        if (isFurrow)
                        {
                            c = furrowCol;
                        }
                        else if (isRidgeTop)
                        {
                            c = lightCol;
                            if (isWet && ((x == 4 && y == 12) || (x == 10 && y == 8) || (x == 6 && y == 4)))
                            {
                                c = wetSheen;
                            }
                        }
                        else
                        {
                            c = baseCol;
                        }
                    }
                }
                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        byte[] png = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullPath, png);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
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
}
#endif
