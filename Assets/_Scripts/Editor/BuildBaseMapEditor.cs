#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class BuildBaseMapEditor
{
    private const string ScenePath = "Assets/_Scenes/Base.unity";
    private const string ScratchDir = @"C:\Users\dohuu\.gemini\antigravity\brain\9f9c5965-a1ff-4596-a7d5-cb975e42c55d\scratch";

    private const string TilesDir = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/TilePallete/Tiles";
    private const string SpritesDir = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites";
    private const string DecoPrefabsDir = "Assets/_Assets/_Prefabs/Deco";
    private const string TitleMapDir = "Assets/_Assets/TitleMap";
    private const string CainosGrassDir = "Assets/Cainos/Pixel Art Top Down - Basic/Tile Palette/TP Grass";
    private const string CainosTexDir = "Assets/Cainos/Pixel Art Top Down - Basic/Texture";

    private static readonly Color CoolStoneTint = new Color(0.84f, 0.90f, 1.0f, 1f);
    private static readonly Color PortalRingTint = new Color(0.86f, 0.91f, 1.0f, 1f);

    private struct TreeOption
    {
        public string name;
        public GameObject prefab;
        public Sprite sprite;
    }

    [MenuItem("Tools/Base Map/Build Missing Base Map Areas")]
    public static void BuildFromMenu()
    {
        BuildInternal(captureScreenshots: false);
    }

    public static void BuildAndVerify()
    {
        BuildInternal(captureScreenshots: true);
    }

    private static void BuildInternal(bool captureScreenshots)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"[BuildBaseMapEditor] Failed to open scene: {ScenePath}");
            return;
        }

        if (captureScreenshots)
        {
            Directory.CreateDirectory(ScratchDir);
            string beforePath = Path.Combine(ScratchDir, "base_before.png");
            if (!File.Exists(beforePath))
            {
                CaptureOverview(beforePath, new Vector3(18f, -2f, -10f), 26f, 1920, 1080);
            }
        }

        GameObject mapGO = FindRootObject(scene, "Map");
        GameObject envGO = FindRootObject(scene, "Environment");
        if (mapGO == null || envGO == null)
        {
            Debug.LogError("[BuildBaseMapEditor] Could not find root 'Map' or 'Environment' GameObject in Base.unity.");
            return;
        }

        Tilemap grassTM = GetTilemap(mapGO.transform, "Grass");
        Tilemap hoaTM = GetTilemap(mapGO.transform, "Grass/Hoa");
        Tilemap lakeTM = GetTilemap(mapGO.transform, "Lake");
        Tilemap ruongTM = GetTilemap(mapGO.transform, "Ruong");
        Tilemap fenceTM = GetTilemap(mapGO.transform, "Fence");
        Tilemap stoneGroundTM = GetTilemap(mapGO.transform, "StoneGround");
        Tilemap portalGrassTM = GetTilemap(mapGO.transform, "Portal/Grass");
        Tilemap portalTM = GetTilemap(mapGO.transform, "Portal");
        Tilemap wallTM = GetTilemap(mapGO.transform, "Portal/Wall");
        Tilemap bongTM = GetTilemap(mapGO.transform, "Portal/Bong");

        if (grassTM == null || hoaTM == null || lakeTM == null || ruongTM == null ||
            stoneGroundTM == null || portalGrassTM == null || wallTM == null)
        {
            Debug.LogError("[BuildBaseMapEditor] One or more required Tilemaps under 'Map' could not be found.");
            return;
        }

        Transform treeParent = envGO.transform.Find("Tree");
        Transform decorParent = envGO.transform.Find("Decor");
        if (treeParent == null || decorParent == null)
        {
            Debug.LogError("[BuildBaseMapEditor] Could not find 'Environment/Tree' or 'Environment/Decor'.");
            return;
        }

        // Load grass & dirt tiles
        TileBase grassMiddle = LoadAsset<TileBase>($"{TilesDir}/Grass_2_Middle.asset");
        TileBase[] grassTextureVariants =
        {
            LoadAsset<TileBase>($"{TilesDir}/Grass_Tiles_2_65.asset"),
            LoadAsset<TileBase>($"{TilesDir}/Grass_Tiles_2_66.asset"),
            LoadAsset<TileBase>($"{TilesDir}/Grass_Tiles_2_67.asset"),
        };
        TileBase pathMiddle = LoadAsset<TileBase>($"{TilesDir}/Path_Middle.asset");
        var dirtTiles = new Dictionary<int, TileBase>();
        int[] neededDirtIds = { 32, 33, 34, 40, 42, 47, 48, 49, 55, 56, 61, 62 };
        foreach (int id in neededDirtIds)
        {
            dirtTiles[id] = LoadAsset<TileBase>($"{TilesDir}/Grass_Tiles_2_{id}.asset");
        }

        // Load water tiles (Water_Tile_2_0..12 + Water_Middle)
        TileBase waterMiddle = LoadAsset<TileBase>($"{TilesDir}/Water_Middle.asset");
        TileBase[] waterTiles = new TileBase[13];
        for (int i = 0; i <= 12; i++)
        {
            waterTiles[i] = LoadAsset<TileBase>($"{TilesDir}/Water_Tile_2_{i}.asset");
        }

        // Load stone cliff tiles (Stone_Cliff_2_Tile_0..37)
        TileBase[] cliffTiles = new TileBase[38];
        for (int i = 0; i <= 37; i++)
        {
            cliffTiles[i] = LoadAsset<TileBase>($"{TilesDir}/Stone_Cliff_2_Tile_{i}.asset");
        }

        // Load bridges, picnic blanket, fences, pavement
        var bridgeStone = new Dictionary<int, TileBase>();
        int[] stoneBridgeIds = { 0, 1, 2, 3, 7, 8, 9, 10, 11, 15, 16, 17, 18, 19, 23, 24, 25, 26, 27, 31 };
        foreach (int id in stoneBridgeIds)
        {
            bridgeStone[id] = LoadAsset<TileBase>($"{TilesDir}/Bridge_Stone_Horizontal_{id}.asset");
        }

        var bridgeWood = new Dictionary<int, TileBase>();
        int[] woodBridgeIds = { 12, 13, 14, 21, 22, 23 };
        foreach (int id in woodBridgeIds)
        {
            bridgeWood[id] = LoadAsset<TileBase>($"{TilesDir}/Bridge_Wood_{id}.asset");
        }

        var picnicBlanket = new Dictionary<int, TileBase>();
        int[] picnicIds = { 0, 1, 2, 6, 7, 8, 12, 13, 14 };
        foreach (int id in picnicIds)
        {
            picnicBlanket[id] = LoadAsset<TileBase>($"{TilesDir}/Picnic_Blankets_{id}.asset");
        }

        var fenceTiles = new Dictionary<int, TileBase>();
        int[] fenceIds = { 1, 2, 3, 4, 5, 7, 13, 15 };
        foreach (int id in fenceIds)
        {
            fenceTiles[id] = LoadAsset<TileBase>($"{TitleMapDir}/Fences_{id}.asset");
        }

        TileBase slabSq1 = LoadAsset<TileBase>($"{TilesDir}/Bridge_Stone_Vertical_1.asset");
        TileBase slabSq2 = LoadAsset<TileBase>($"{TilesDir}/Bridge_Stone_Vertical_2.asset");
        TileBase slabWideL = LoadAsset<TileBase>($"{TilesDir}/Bridge_Stone_Vertical_5.asset");
        TileBase slabWideR = LoadAsset<TileBase>($"{TilesDir}/Bridge_Stone_Vertical_6.asset");

        var grassEdgeTiles = new Dictionary<int, TileBase>();
        int[] grassEdgeIds = { 0, 1, 2, 8, 9, 14, 15, 16, 22, 23, 28, 29 };
        foreach (int id in grassEdgeIds)
        {
            grassEdgeTiles[id] = LoadAsset<TileBase>($"{TilesDir}/Grass_Tiles_2_{id}.asset");
        }

        List<TileBase> hoaTiles = CollectHoaTiles(hoaTM);

        // Load Deco prefabs
        GameObject bigFruitTree = LoadAsset<GameObject>($"{DecoPrefabsDir}/Big_Fruit_Tree_1.prefab");
        GameObject medFruitTree = LoadAsset<GameObject>($"{DecoPrefabsDir}/Medium_Fruit_Tree_1.prefab");
        GameObject oakTree = LoadAsset<GameObject>($"{DecoPrefabsDir}/Oak_Tree_1.prefab");
        GameObject oakTreeSmall = LoadAsset<GameObject>($"{DecoPrefabsDir}/Oak_Tree_Small_1.prefab");
        GameObject bush23 = LoadAsset<GameObject>($"{DecoPrefabsDir}/Outdoor_Decor_23.prefab");
        GameObject bush45 = LoadAsset<GameObject>($"{DecoPrefabsDir}/Outdoor_Decor_45.prefab");
        GameObject stoneLantern = LoadAsset<GameObject>($"{DecoPrefabsDir}/TX Props Stone Lantern.prefab");
        GameObject stonePillar = LoadAsset<GameObject>($"{DecoPrefabsDir}/TX Props Pillar.prefab");
        GameObject runePillarX3 = LoadAsset<GameObject>($"{DecoPrefabsDir}/TX Props Rune Pillar X3.prefab");

        // Load Kenmi sprites
        Sprite birchTree1 = LoadSubSprite($"{SpritesDir}/Trees/Birch_Tree.png", "Birch_Tree_1");
        Sprite birchStump = LoadSubSprite($"{SpritesDir}/Trees/Birch_Tree.png", "Birch_Tree_0");
        Sprite spruceTree1 = LoadSubSprite($"{SpritesDir}/Trees/Spruce_tree.png", "Spruce_tree_1");
        Sprite spruceStump = LoadSubSprite($"{SpritesDir}/Trees/Spruce_tree.png", "Spruce_tree_0");
        Sprite bigTorchSprite = LoadSubSprite($"{SpritesDir}/Outdoor decoration/Big_Torch_Anim.png", "Big_Torch_Anim_3");
        Sprite torchSprite = LoadSubSprite($"{SpritesDir}/Outdoor decoration/Torch_Anim.png", "Torch_Anim_3");

        Sprite chickenCoopSprite = LoadAsset<Sprite>($"{SpritesDir}/House/Buildings/Chicken_Coop.png");
        Sprite tentSmallSprite = LoadAsset<Sprite>($"{SpritesDir}/House/Buildings/Tent/Tent_Small.png");
        Sprite haySmall = LoadSubSprite($"{SpritesDir}/Outdoor decoration/Hay_Bales.png", "Hay_Bales_0");
        Sprite hayLarge = LoadSubSprite($"{SpritesDir}/Outdoor decoration/Hay_Bales.png", "Hay_Bales_1");
        Sprite campStump = LoadSubSprite($"{SpritesDir}/Outdoor decoration/Camp_Decor.png", "Camp_Decor_0");
        Sprite campLogH = LoadSubSprite($"{SpritesDir}/Outdoor decoration/Camp_Decor.png", "Camp_Decor_1");
        Sprite campStool = LoadSubSprite($"{SpritesDir}/Outdoor decoration/Camp_Decor.png", "Camp_Decor_2");
        Sprite picnicBasket = LoadSubSprite($"{SpritesDir}/Outdoor decoration/Picnic_Basket.png", "Picnic_Basket_0");
        Sprite waterTrough = LoadSubSprite($"{SpritesDir}/Outdoor decoration/Water_Troughs.png", "Water_Troughs_1");

        List<Sprite> wildflowerSprites = LoadUnpottedFlowerSprites($"{SpritesDir}/Outdoor decoration/Flowers.png");

        // Load Outdoor_Decor sub-sprites (logs, mushrooms, boulders, lily pads, water rocks, cattails)
        var outdoorDecor = LoadAllSubSprites($"{SpritesDir}/Outdoor decoration/Outdoor_Decor.png");
        Sprite[] mushrooms = GetSprites(outdoorDecor, "Outdoor_Decor_6", "Outdoor_Decor_7", "Outdoor_Decor_8", "Outdoor_Decor_12", "Outdoor_Decor_13", "Outdoor_Decor_14", "Outdoor_Decor_20", "Outdoor_Decor_26");
        Sprite[] fallenLogs = GetSprites(outdoorDecor, "Outdoor_Decor_30", "Outdoor_Decor_32", "Outdoor_Decor_34", "Outdoor_Decor_36", "Outdoor_Decor_38", "Outdoor_Decor_40");
        Sprite[] landBoulders = GetSprites(outdoorDecor, "Outdoor_Decor_18", "Outdoor_Decor_19", "Outdoor_Decor_27", "Outdoor_Decor_28");
        Sprite[] lilyPads = GetSprites(outdoorDecor, "Outdoor_Decor_9", "Outdoor_Decor_10", "Outdoor_Decor_11", "Outdoor_Decor_15");
        Sprite[] waterRocks = GetSprites(outdoorDecor, "Outdoor_Decor_16", "Outdoor_Decor_17", "Outdoor_Decor_21", "Outdoor_Decor_29");
        Sprite cattailSprite = outdoorDecor.TryGetValue("Outdoor_Decor_22", out Sprite ct) ? ct : null;

        // Load TitleMap prop sprites
        Sprite barrelSprite = GetTileSprite($"{TitleMapDir}/TX Props Barrel.asset");
        Sprite crateSprite = GetTileSprite($"{TitleMapDir}/TX Props Crate.asset");
        Sprite potASprite = GetTileSprite($"{TitleMapDir}/TX Props Pot A.asset");
        Sprite potBSprite = GetTileSprite($"{TitleMapDir}/TX Props Pot B.asset");
        Sprite potCSprite = GetTileSprite($"{TitleMapDir}/TX Props Pot C.asset");
        Sprite roadSignESprite = GetTileSprite($"{TitleMapDir}/TX Props Road Sign E.asset");
        Sprite benchESprite = GetTileSprite($"{TitleMapDir}/TX Props Stone Bench E.asset");
        Sprite benchWSprite = GetTileSprite($"{TitleMapDir}/TX Props Stone Bench W.asset");
        Sprite benchSSprite = GetTileSprite($"{TitleMapDir}/TX Props Stone Bench S.asset");
        Sprite pillarBrokenSprite = GetTileSprite($"{TitleMapDir}/TX Props Pillar Broken.asset");
        Sprite[] stoneSprites = LoadTileSprites(TitleMapDir, "TX Props - Stone 0", 1, 6);
        Sprite[] brickSprites = LoadTileSprites(TitleMapDir, "TX Props - Brick 0", 1, 3);

        // ====================================================================
        // CLEAN LEGACY EAST-BANK CLUTTER (keep Statue, Portal, EnterSpace intact!)
        // ====================================================================
        Transform portalRoot = mapGO.transform.Find("Portal");
        DisableLegacyEastBankClutter(decorParent, portalRoot, wallTM, bongTM, portalGrassTM);

        // ====================================================================
        // CREATE IDEMPOTENT TILEMAP LAYERS UNDER MAP
        // ====================================================================
        Tilemap riverTM = GetOrRecreateTilemap(mapGO.transform, "AutoMap_River", sortingOrder: 1);
        Tilemap cliffsTM = GetOrRecreateTilemap(mapGO.transform, "AutoMap_Cliffs", sortingOrder: 2);
        Tilemap bridgesTM = GetOrRecreateTilemap(mapGO.transform, "AutoMap_Bridges", sortingOrder: 2);
        Tilemap overlayTM = GetOrRecreateTilemap(mapGO.transform, "AutoMap_Overlay", sortingOrder: 2);
        Tilemap barnFenceTM = GetOrRecreateTilemap(mapGO.transform, "AutoMap_BarnFence", sortingOrder: 3);

        // ====================================================================
        // LAYER 0: GRASS BASE, TEXTURE VARIATION & CONNECTED DIRT ROADS
        // ====================================================================
        FixGrassDefects(grassTM, grassMiddle, dirtTiles[33], dirtTiles[48]);
        ResetEastBankGrass(grassTM, portalGrassTM, grassMiddle);
        HashSet<Vector3Int> newlyFilledGrassCells = FillMissingGrass(grassTM, lakeTM, ruongTM, portalGrassTM, grassMiddle);

        // Paint connected new dirt paths (Barn, Bridge, Riverside Offering Approach, Pilgrimage Path, Picnic Spur)
        HashSet<Vector2Int> newDirtCells = PaintNewConnectedDirtRoads(grassTM, grassMiddle, pathMiddle, dirtTiles);

        // ====================================================================
        // LAYER 0.5: MOUNTAIN RIVER & TWO SACRED REFLECTING POOLS (AutoMap_River)
        // ====================================================================
        HashSet<Vector2Int> riverCells = BuildRiverAndSacredPools(riverTM, grassTM, grassMiddle, waterMiddle, waterTiles);

        // ====================================================================
        // LAYER 1: REDESIGNED OCTAGONAL OFFERING SANCTUARY & PORTAL GLADE
        // ====================================================================
        RebuildOfferingSanctuaryAndPortalGlade(
            stoneGroundTM, portalGrassTM, portalTM, grassTM, hoaTM, grassMiddle,
            overlayTM, slabSq1, slabSq2, slabWideL, slabWideR, grassEdgeTiles, cliffTiles, newDirtCells);

        // ====================================================================
        // LAYER 2: NORTHERN, EASTERN, WESTERN & OFFERING TERRACE CLIFFS
        // ====================================================================
        HashSet<Vector2Int> cliffCells = BuildMountainCliffs(cliffsTM, grassTM, grassMiddle, cliffTiles, riverCells);

        // ====================================================================
        // LAYER 3: BRIDGES, PICNIC BLANKET & FENCED BARN PASTURE
        // ====================================================================
        BuildBridgesAndGroundFeatures(bridgesTM, overlayTM, barnFenceTM, bridgeStone, bridgeWood, picnicBlanket, fenceTiles);

        // Scatter grass texture variants on pure Grass_2_Middle cells (avoiding all structures/paths/water/cliffs)
        var rng = new System.Random(202603);
        ApplyGrassTextureVariation(grassTM, grassMiddle, grassTextureVariants, lakeTM, ruongTM, fenceTM, stoneGroundTM, portalGrassTM, riverCells, cliffCells, newDirtCells, rng);

        // ====================================================================
        // LAYER 4: PLAYABLE PROPS, BUILDINGS, FOLIAGE & MICRO-DETAILS
        // ====================================================================
        List<Vector2> existingTreePositions = CollectChildWorldPositions(treeParent, skipName: "AutoMap_Trees");
        List<Vector2> existingDecorPositions = CollectChildWorldPositions(decorParent, skipName: "AutoMap_Decor");

        Transform autoTrees = RecreateChild(treeParent, "AutoMap_Trees");
        Transform autoDecor = RecreateChild(decorParent, "AutoMap_Decor");
        Transform autoGroundDecor = RecreateChild(envGO.transform, "AutoMap_GroundDecor");
        Transform autoBorderForest = RecreateChild(envGO.transform, "AutoMap_BorderForest");
        Transform autoBounds = RecreateChild(mapGO.transform, "AutoMap_Bounds");

        var placedTrees = new List<Vector2>(existingTreePositions);
        var placedDecor = new List<Vector2>(existingDecorPositions);

        TreeOption optOak = new TreeOption { name = "Oak_Tree_1", prefab = oakTree };
        TreeOption optOakSmall = new TreeOption { name = "Oak_Tree_Small_1", prefab = oakTreeSmall };
        TreeOption optBigFruit = new TreeOption { name = "Big_Fruit_Tree_1", prefab = bigFruitTree };
        TreeOption optMedFruit = new TreeOption { name = "Medium_Fruit_Tree_1", prefab = medFruitTree };
        TreeOption optBirch = new TreeOption { name = "Birch_Tree_1", sprite = birchTree1 };
        TreeOption optSpruce = new TreeOption { name = "Spruce_tree_1", sprite = spruceTree1 };

        TreeOption[] allSpecies = { optOak, optBigFruit, optMedFruit, optBirch, optSpruce, optOakSmall };
        GameObject[] bushes = { bush23, bush45 };

        int treesCount = 0;
        int propsCount = 0;

        // --- ZONE 1: Fenced Barn Yard (X=17..24, Y=6..12) ---
        if (chickenCoopSprite != null)
        {
            CreateSpriteProp("Chicken_Coop", chickenCoopSprite, new Vector2(21.0f, 9.8f), autoDecor,
                sortingOrder: 4, addCollider: true, colliderSize: new Vector2(3.20f, 2.00f), colliderOffset: new Vector2(0f, -1.45f));
            placedDecor.Add(new Vector2(21.0f, 9.8f));
            propsCount++;
        }
        propsCount += PlaceDecorSpriteSafe("Hay_Barn_1", hayLarge, new Vector2(18.5f, 8.6f), autoDecor, placedDecor, true, new Vector2(1.70f, 0.65f), colOffset: new Vector2(0f, -0.14f));
        propsCount += PlaceDecorSpriteSafe("Hay_Barn_2", haySmall, new Vector2(18.5f, 7.6f), autoDecor, placedDecor, true, new Vector2(0.76f, 0.55f), colOffset: new Vector2(0f, -0.16f));
        propsCount += PlaceDecorSpriteSafe("Trough_Barn", waterTrough, new Vector2(23.6f, 8.3f), autoDecor, placedDecor, true, new Vector2(1.72f, 0.62f), colOffset: new Vector2(0f, -0.10f));
        propsCount += PlaceDecorSpriteSafe("Barrel_Barn", barrelSprite, new Vector2(18.6f, 10.9f), autoDecor, placedDecor, true, new Vector2(0.72f, 0.50f), colOffset: new Vector2(0f, 0.25f));
        propsCount += PlaceDecorSpriteSafe("Crate_Barn", crateSprite, new Vector2(23.6f, 10.8f), autoDecor, placedDecor, true, new Vector2(0.88f, 0.65f), colOffset: new Vector2(0f, 0.34f));

        // --- ZONE 2: Adventurer's Camp & Crossroads (X=13..24, Y=-6..4) ---
        if (tentSmallSprite != null)
        {
            CreateSpriteProp("Camp_Tent", tentSmallSprite, new Vector2(21.2f, 1.5f), autoDecor,
                sortingOrder: 4, addCollider: true, colliderSize: new Vector2(2.40f, 1.60f), colliderOffset: new Vector2(0f, -1.42f));
            placedDecor.Add(new Vector2(21.2f, 1.5f));
            propsCount++;
        }
        propsCount += PlaceDecorSpriteSafe("Camp_LogBench", campLogH, new Vector2(15.9f, -2.1f), autoDecor, placedDecor, true, new Vector2(0.92f, 0.45f), allowWallOverlap: true, colOffset: new Vector2(0f, -0.12f));
        propsCount += PlaceDecorSpriteSafe("Camp_StumpSeat", campStump, new Vector2(15.5f, -3.5f), autoDecor, placedDecor, true, new Vector2(0.60f, 0.45f), allowWallOverlap: true, colOffset: new Vector2(0.03f, -0.12f));
        propsCount += PlaceDecorSpriteSafe("Camp_Stool", campStool, new Vector2(13.2f, -3.2f), autoDecor, placedDecor, true, new Vector2(0.46f, 0.42f), allowWallOverlap: true, colOffset: new Vector2(0f, -0.16f));
        propsCount += PlaceDecorSpriteSafe("Camp_Barrel", barrelSprite, new Vector2(23.5f, 1.2f), autoDecor, placedDecor, true, new Vector2(0.72f, 0.50f), colOffset: new Vector2(0f, 0.25f));
        propsCount += PlaceDecorSpriteSafe("Camp_Crate", crateSprite, new Vector2(23.6f, -0.3f), autoDecor, placedDecor, true, new Vector2(0.88f, 0.65f), colOffset: new Vector2(0f, 0.34f));
        propsCount += PlaceDecorSpriteSafe("Crossroads_SignE", roadSignESprite, new Vector2(16.3f, -5.7f), autoDecor, placedDecor, true, new Vector2(0.45f, 0.35f), colOffset: new Vector2(0.04f, 0.20f));

        // --- ZONE 3: West Bank Grove & Riverside Overlook (X=21..32, Y=-4..11) ---
        var valleyTrees = new (TreeOption opt, Vector2 pos)[]
        {
            (optBirch,    new Vector2(22.5f, -2.8f)),
            (optMedFruit, new Vector2(14.5f, 9.8f)),
            (optOakSmall, new Vector2(15.6f, 5.2f)),
            // East bank of river north of Offering Cliff (X=30..31.5, Y=6..11)
            (optBirch,    new Vector2(31.1f, 10.8f)),
        };
        foreach (var item in valleyTrees)
        {
            if (TryPlaceTreeOption(item.opt, item.pos, autoTrees, placedTrees, placedDecor, minDist: 2.3f))
                treesCount++;
        }
        propsCount += PlaceDecorSpriteSafe("Overlook_StoneBench", benchWSprite, new Vector2(30.8f, 6.6f), autoDecor, placedDecor, true, new Vector2(0.70f, 1.45f), allowWallOverlap: true, tint: CoolStoneTint, colOffset: new Vector2(0f, 0.78f));

        // --- ZONE 4: Lakeside Picnic Meadow & Southern Woodland Glade ---
        if (picnicBasket != null)
        {
            CreateSpriteProp("Picnic_Basket", picnicBasket, new Vector2(15.0f, -12.0f), autoGroundDecor, sortingOrder: 3, addCollider: false, Vector2.zero, Vector2.zero);
            placedDecor.Add(new Vector2(15.0f, -12.0f));
            propsCount++;
        }
        propsCount += PlaceDecorSpriteSafe("Picnic_Bench", campLogH, new Vector2(17.1f, -11.6f), autoDecor, placedDecor, true, new Vector2(0.92f, 0.45f), colOffset: new Vector2(0f, -0.12f));
        propsCount += PlaceDecorSpriteSafe("Picnic_Stump", campStump, new Vector2(12.9f, -12.2f), autoDecor, placedDecor, true, new Vector2(0.60f, 0.45f), allowWallOverlap: true, colOffset: new Vector2(0.03f, -0.12f));
        propsCount += PlaceDecorSpriteSafe("Southern_StoneBench", benchSSprite, new Vector2(22.2f, -11.2f), autoDecor, placedDecor, true, new Vector2(1.55f, 0.65f), tint: CoolStoneTint, colOffset: new Vector2(0f, 0.38f));
        propsCount += PlaceDecorSpriteSafe("Glade_Stump1", birchStump, new Vector2(21.4f, -14.0f), autoDecor, placedDecor, true, new Vector2(0.56f, 0.45f), colOffset: new Vector2(0f, -1.24f));
        propsCount += PlaceDecorSpriteSafe("Glade_Stump2", spruceStump, new Vector2(31.6f, -15.4f), autoDecor, placedDecor, true, new Vector2(0.74f, 0.50f), colOffset: new Vector2(0f, -1.32f));

        var southGladeTrees = new (TreeOption opt, Vector2 pos)[]
        {
            (optBirch,    new Vector2(12.2f, -15.4f)),
            (optMedFruit, new Vector2(18.6f, -12.4f)),
            (optSpruce,   new Vector2(17.5f, -16.4f)),
            (optBigFruit, new Vector2(22.8f, -15.6f)),
            (optSpruce,   new Vector2(31.4f, -13.6f)),
            (optOakSmall, new Vector2(34.5f, -16.0f)),
            (optBirch,    new Vector2(35.2f, -12.2f)),
            (optSpruce,   new Vector2(40.4f, -16.2f)),
            (optOak,      new Vector2(45.4f, -13.6f)),
            (optMedFruit, new Vector2(46.6f, -9.2f)),
            (optBirch,    new Vector2(46.6f, -4.5f)),
            (optSpruce,   new Vector2(46.2f, -0.5f)),
            (optOakSmall, new Vector2(34.2f, -1.8f)),
            (optOakSmall, new Vector2(-8.6f, -14.5f)),
            (optBirch,    new Vector2(-8.8f, -8.2f)),
        };
        foreach (var item in southGladeTrees)
        {
            if (TryPlaceTreeOption(item.opt, item.pos, autoTrees, placedTrees, placedDecor, minDist: 2.5f))
                treesCount++;
        }

        // --- ZONE 5: North & West Farmstead Perimeter ---
        var farmPerimeterTrees = new (TreeOption opt, Vector2 pos)[]
        {
            (optOak,      new Vector2(-8.2f, 10.3f)),
            (optBirch,    new Vector2(-4.2f, 10.4f)),
            (optMedFruit, new Vector2(0.0f, 10.3f)),
            (optSpruce,   new Vector2(4.2f, 10.4f)),
            (optBigFruit, new Vector2(8.6f, 10.3f)),
            (optOakSmall, new Vector2(12.5f, 10.3f)),
        };
        foreach (var item in farmPerimeterTrees)
        {
            if (TryPlaceTreeOption(item.opt, item.pos, autoTrees, placedTrees, placedDecor, minDist: 2.5f))
                treesCount++;
        }

        propsCount += PlaceDecorSpriteSafe("WestFarm_Hay1", hayLarge, new Vector2(-10.1f, 4.8f), autoDecor, placedDecor, true, new Vector2(1.70f, 0.65f), colOffset: new Vector2(0f, -0.14f));
        propsCount += PlaceDecorSpriteSafe("WestFarm_Hay2", haySmall, new Vector2(-10.1f, 3.8f), autoDecor, placedDecor, true, new Vector2(0.76f, 0.55f), colOffset: new Vector2(0f, -0.16f));
        propsCount += PlaceDecorSpriteSafe("WestFarm_Barrel", barrelSprite, new Vector2(-10.1f, -0.7f), autoDecor, placedDecor, true, new Vector2(0.72f, 0.50f), colOffset: new Vector2(0f, 0.25f));
        propsCount += PlaceDecorSpriteSafe("WestFarm_Crate", crateSprite, new Vector2(-10.1f, -2.3f), autoDecor, placedDecor, true, new Vector2(0.88f, 0.65f), colOffset: new Vector2(0f, 0.34f));

        Vector2[] playableBushes =
        {
            new Vector2(-6.1f, 9.6f), new Vector2(-2.0f, 9.6f), new Vector2(2.2f, 9.6f),
            new Vector2(6.4f, 9.6f), new Vector2(-10.2f, 1.4f), new Vector2(-10.2f, 7.2f),
            new Vector2(16.8f, 8.2f), new Vector2(24.4f, 2.2f), new Vector2(30.4f, 7.8f),
            new Vector2(18.6f, -14.2f), new Vector2(23.8f, -12.6f), new Vector2(33.8f, -12.8f),
            new Vector2(38.2f, -14.6f), new Vector2(42.8f, -14.6f), new Vector2(45.8f, -11.6f),
            new Vector2(45.8f, -7.4f),
        };
        for (int i = 0; i < playableBushes.Length; i++)
        {
            if (TryPlacePlayablePrefab(bushes[i % bushes.Length], playableBushes[i], autoDecor, placedTrees, placedDecor, minDist: 1.3f))
                propsCount++;
        }

        // --- ZONE 6: Brand-New Elevated Offering Sanctuary & Octagonal Portal Glade ---
        // A. Elevated Offering Terrace (Y=6..15, centered on X=40.5)
        // 4 Tall Flaming Braziers flanking top of stairs & Goddess Statue
        propsCount += PlaceDecorSpriteSafe("Offering_Brazier_StairL", bigTorchSprite, new Vector2(38.3f, 6.4f), autoDecor, placedDecor, true, new Vector2(0.48f, 0.42f), allowWallOverlap: true, colOffset: new Vector2(0.03f, -0.46f));
        propsCount += PlaceDecorSpriteSafe("Offering_Brazier_StairR", bigTorchSprite, new Vector2(42.7f, 6.4f), autoDecor, placedDecor, true, new Vector2(0.48f, 0.42f), allowWallOverlap: true, colOffset: new Vector2(0.03f, -0.46f));
        propsCount += PlaceDecorSpriteSafe("Offering_Brazier_StatueL", bigTorchSprite, new Vector2(37.9f, 12.8f), autoDecor, placedDecor, true, new Vector2(0.48f, 0.42f), allowWallOverlap: true, colOffset: new Vector2(0.03f, -0.46f));
        propsCount += PlaceDecorSpriteSafe("Offering_Brazier_StatueR", bigTorchSprite, new Vector2(43.1f, 12.8f), autoDecor, placedDecor, true, new Vector2(0.48f, 0.42f), allowWallOverlap: true, colOffset: new Vector2(0.03f, -0.46f));

        // Crescent of 3 Ancient Rune Monoliths behind Goddess Statue
        if (TryPlacePlayablePrefab(runePillarX3, new Vector2(38.2f, 14.6f), autoDecor, placedTrees, placedDecor, minDist: 1.2f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;
        if (TryPlacePlayablePrefab(runePillarX3, new Vector2(40.5f, 15.1f), autoDecor, placedTrees, placedDecor, minDist: 1.2f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;
        if (TryPlacePlayablePrefab(runePillarX3, new Vector2(42.8f, 14.6f), autoDecor, placedTrees, placedDecor, minDist: 1.2f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;

        // 4 Symmetrical Stone Lanterns framing the Terrace & Reflecting Pools
        if (TryPlacePlayablePrefab(stoneLantern, new Vector2(33.6f, 6.8f), autoDecor, placedTrees, placedDecor, minDist: 1.1f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;
        if (TryPlacePlayablePrefab(stoneLantern, new Vector2(47.4f, 6.8f), autoDecor, placedTrees, placedDecor, minDist: 1.1f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;
        if (TryPlacePlayablePrefab(stoneLantern, new Vector2(36.3f, 13.7f), autoDecor, placedTrees, placedDecor, minDist: 1.1f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;
        if (TryPlacePlayablePrefab(stoneLantern, new Vector2(44.7f, 13.7f), autoDecor, placedTrees, placedDecor, minDist: 1.1f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;

        // Stone Benches & Clay Offering Urns on Dais
        propsCount += PlaceDecorSpriteSafe("Offering_Bench_E", benchESprite, new Vector2(37.4f, 10.4f), autoDecor, placedDecor, true, new Vector2(0.70f, 1.45f), allowWallOverlap: true, tint: CoolStoneTint, colOffset: new Vector2(0f, 0.78f));
        propsCount += PlaceDecorSpriteSafe("Offering_Bench_W", benchWSprite, new Vector2(43.6f, 10.4f), autoDecor, placedDecor, true, new Vector2(0.70f, 1.45f), allowWallOverlap: true, tint: CoolStoneTint, colOffset: new Vector2(0f, 0.78f));
        propsCount += PlaceDecorSpriteSafe("Offering_Urn_SW", potASprite, new Vector2(38.5f, 7.8f), autoDecor, placedDecor, true, new Vector2(0.56f, 0.44f), allowWallOverlap: true, colOffset: new Vector2(0f, 0.24f));
        propsCount += PlaceDecorSpriteSafe("Offering_Urn_SE", potBSprite, new Vector2(42.5f, 7.8f), autoDecor, placedDecor, true, new Vector2(0.56f, 0.44f), allowWallOverlap: true, colOffset: new Vector2(0f, 0.24f));
        propsCount += PlaceDecorSpriteSafe("Offering_Urn_NW", potCSprite, new Vector2(39.3f, 13.7f), autoDecor, placedDecor, true, new Vector2(0.56f, 0.44f), allowWallOverlap: true, colOffset: new Vector2(0f, 0.24f));
        propsCount += PlaceDecorSpriteSafe("Offering_Urn_NE", potASprite, new Vector2(41.7f, 13.7f), autoDecor, placedDecor, true, new Vector2(0.56f, 0.44f), allowWallOverlap: true, colOffset: new Vector2(0f, 0.24f));

        // Sacred Golden Birch & Evergreen Spruce Trees framing the Offering Terrace
        var offeringGrove = new (TreeOption opt, Vector2 pos)[]
        {
            (optSpruce, new Vector2(33.5f, 14.5f)),
            (optSpruce, new Vector2(47.5f, 14.5f)),
            (optBirch,  new Vector2(35.5f, 15.0f)),
            (optBirch,  new Vector2(45.5f, 15.0f)),
            (optBirch,  new Vector2(33.4f, 11.8f)),
            (optBirch,  new Vector2(47.6f, 11.8f)),
        };
        foreach (var item in offeringGrove)
        {
            if (TryPlaceTreeOption(item.opt, item.pos, autoTrees, placedTrees, placedDecor, minDist: 1.9f, allowWallOverlap: true))
                treesCount++;
        }

        // B. Lower Pilgrimage Meadow & Octagonal Portal Glade (Y=-12..2)
        // Torches at foot of Carved Stone Stairs & Portal Entry
        propsCount += PlaceDecorSpriteSafe("StairFoot_TorchL", torchSprite, new Vector2(38.4f, 1.5f), autoDecor, placedDecor, true, new Vector2(0.45f, 0.40f), allowWallOverlap: true, colOffset: new Vector2(-0.03f, -0.52f));
        propsCount += PlaceDecorSpriteSafe("StairFoot_TorchR", torchSprite, new Vector2(42.6f, 1.5f), autoDecor, placedDecor, true, new Vector2(0.45f, 0.40f), allowWallOverlap: true, colOffset: new Vector2(-0.03f, -0.52f));
        if (TryPlacePlayablePrefab(stoneLantern, new Vector2(38.2f, -2.0f), autoDecor, placedTrees, placedDecor, minDist: 1.1f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;
        if (TryPlacePlayablePrefab(stoneLantern, new Vector2(42.8f, -2.0f), autoDecor, placedTrees, placedDecor, minDist: 1.1f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;

        // 4 Ancient Stone Pillars framing Octagonal Portal Glade
        if (TryPlacePlayablePrefab(stonePillar, new Vector2(37.4f, -5.8f), autoDecor, placedTrees, placedDecor, minDist: 1.0f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;
        if (TryPlacePlayablePrefab(stonePillar, new Vector2(43.6f, -5.8f), autoDecor, placedTrees, placedDecor, minDist: 1.0f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;
        if (TryPlacePlayablePrefab(stonePillar, new Vector2(37.4f, -10.2f), autoDecor, placedTrees, placedDecor, minDist: 1.0f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;
        if (TryPlacePlayablePrefab(stonePillar, new Vector2(43.6f, -10.2f), autoDecor, placedTrees, placedDecor, minDist: 1.0f, allowWallOverlap: true, tint: CoolStoneTint)) propsCount++;

        // Flaming Torches at Portal West Approach & Broken Ruin Pillars after Stone Bridge
        propsCount += PlaceDecorSpriteSafe("WestEntry_TorchN", torchSprite, new Vector2(36.0f, -6.1f), autoDecor, placedDecor, true, new Vector2(0.45f, 0.40f), allowWallOverlap: true, colOffset: new Vector2(-0.03f, -0.52f));
        propsCount += PlaceDecorSpriteSafe("WestEntry_TorchS", torchSprite, new Vector2(36.0f, -9.9f), autoDecor, placedDecor, true, new Vector2(0.45f, 0.40f), allowWallOverlap: true, colOffset: new Vector2(-0.03f, -0.52f));
        propsCount += PlaceDecorSpriteSafe("Approach_PillarBroken_N", pillarBrokenSprite, new Vector2(32.2f, -5.0f), autoDecor, placedDecor, true, new Vector2(0.88f, 0.72f), tint: CoolStoneTint, colOffset: new Vector2(0f, 0.38f));
        propsCount += PlaceDecorSpriteSafe("Approach_PillarBroken_S", pillarBrokenSprite, new Vector2(32.2f, -10.3f), autoDecor, placedDecor, true, new Vector2(0.88f, 0.72f), tint: CoolStoneTint, colOffset: new Vector2(0f, 0.38f));

        // Fallen Logs & Mossy Boulders (with colliders)
        Vector2[] logSpots = { new Vector2(19.6f, -15.8f), new Vector2(-9.6f, -11.2f), new Vector2(33.4f, -14.8f), new Vector2(16.6f, 10.6f) };
        for (int i = 0; i < logSpots.Length && fallenLogs.Length > 0; i++)
        {
            propsCount += PlaceDecorSpriteSafe($"FallenLog_{i}", fallenLogs[i % fallenLogs.Length], logSpots[i], autoDecor, placedDecor, true, new Vector2(1.46f, 0.50f), colOffset: new Vector2(0f, -0.08f));
        }

        // --- ZONE 7: Abundant Ground Micro-Details (Flowers, Mushrooms, Boulders, River Decor) ---
        int hoaPlaced = SprinkleHoa(hoaTM, grassTM, grassMiddle, stoneGroundTM, portalGrassTM, wallTM, ruongTM, lakeTM, newlyFilledGrassCells, hoaTiles, riverCells, cliffCells, rng);
        int groundDecorPlaced = ScatterGroundDecor(
            autoGroundDecor, grassTM, grassMiddle, fenceTM, stoneGroundTM, portalGrassTM, wallTM, ruongTM, lakeTM,
            riverCells, cliffCells, wildflowerSprites, mushrooms, landBoulders, lilyPads, waterRocks, cattailSprite,
            stoneSprites, brickSprites, rng);

        // --- ZONE 8: Dense Multi-Species Highland & Perimeter Forest ---
        int borderPropsPlaced = BuildOuterBorderForest(autoBorderForest, allSpecies, bushes, wildflowerSprites, mushrooms, landBoulders, fallenLogs, riverCells, cliffCells, rng);

        // --- ZONE 9: Airtight Playable Bounds, Lake, River & Barn Fence Colliders ---
        BuildPlayableBoundsAndWaterColliders(autoBounds);

        // --- ZONE 10: Configure Camera Bounds on Main Camera ---
        CameraController camCtrl = UnityEngine.Object.FindFirstObjectByType<CameraController>();
        if (camCtrl != null)
        {
            camCtrl.useBounds = true;
            camCtrl.boundsMin = new Vector2(-15.0f, -20.5f);
            camCtrl.boundsMax = new Vector2(53.0f, 20.5f);
            EditorUtility.SetDirty(camCtrl);

            Camera mainCamComp = camCtrl.GetComponent<Camera>();
            float ortho = (mainCamComp != null && mainCamComp.orthographic) ? mainCamComp.orthographicSize : 5f;
            float halfH = ortho;
            float halfW = halfH * (16f / 9f);
            float clampMinX = camCtrl.boundsMin.x + halfW;
            float clampMaxX = camCtrl.boundsMax.x - halfW;
            float clampMinY = camCtrl.boundsMin.y + halfH;
            float clampMaxY = camCtrl.boundsMax.y - halfH;
            Vector2 cWest = new Vector2(Mathf.Clamp(-10.8f + camCtrl.offset.x, clampMinX, clampMaxX), Mathf.Clamp(0f + camCtrl.offset.y, clampMinY, clampMaxY));
            Vector2 cEast = new Vector2(Mathf.Clamp(48.8f + camCtrl.offset.x, clampMinX, clampMaxX), Mathf.Clamp(0f + camCtrl.offset.y, clampMinY, clampMaxY));
            Vector2 cSouth = new Vector2(Mathf.Clamp(15.0f + camCtrl.offset.x, clampMinX, clampMaxX), Mathf.Clamp(-18.5f + camCtrl.offset.y, clampMinY, clampMaxY));
            Vector2 cNorth = new Vector2(Mathf.Clamp(40.5f + camCtrl.offset.x, clampMinX, clampMaxX), Mathf.Clamp(15.8f + camCtrl.offset.y, clampMinY, clampMaxY));
            Debug.Log($"[CameraBounds] '{camCtrl.gameObject.name}' useBounds={camCtrl.useBounds} min={camCtrl.boundsMin} max={camCtrl.boundsMax} | 16:9 ortho={ortho} -> centerX=[{clampMinX:F2}..{clampMaxX:F2}], centerY=[{clampMinY:F2}..{clampMaxY:F2}] | EdgeClamps: W={cWest}, E={cEast}, S={cSouth}, N={cNorth}");
        }
        else
        {
            Debug.LogWarning("[CameraBounds] CameraController not found in Base.unity!");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"[BuildBaseMapEditor] Complete! trees={treesCount}, props={propsCount}, hoa={hoaPlaced}, groundDecor={groundDecorPlaced}, border={borderPropsPlaced}, saved={saved}");

        Physics2D.SyncTransforms();
        AuditAllHitboxes(scene, autoDecor, autoTrees, lakeTM, riverTM);

        if (captureScreenshots)
        {
            CaptureOverview(Path.Combine(ScratchDir, "base_after_full.png"), new Vector3(18f, -2f, -10f), 26f, 1920, 1080);
            CaptureOverview(Path.Combine(ScratchDir, "base_after_statue.png"), new Vector3(40.5f, 9.5f, -10f), 8.0f, 1280, 720);
            CaptureOverview(Path.Combine(ScratchDir, "base_after_portal.png"), new Vector3(37.0f, -5.5f, -10f), 8.0f, 1280, 720);
            CaptureOverview(Path.Combine(ScratchDir, "base_after_barn_bridge.png"), new Vector3(25.0f, 5.0f, -10f), 7.5f, 1280, 720);
            CaptureOverview(Path.Combine(ScratchDir, "base_after_camp_lakeside.png"), new Vector3(16.0f, -6.5f, -10f), 7.5f, 1280, 720);
            CaptureOverview(Path.Combine(ScratchDir, "base_after_farm_edge.png"), new Vector3(-4.0f, 3.0f, -10f), 7.5f, 1280, 720);
            CaptureHitboxOverlay(Path.Combine(ScratchDir, "base_hitbox_full.png"), new Vector3(18f, -2f, -10f), 26f, 1920, 1080);
            CaptureHitboxOverlay(Path.Combine(ScratchDir, "base_hitbox_east.png"), new Vector3(38f, 1.5f, -10f), 14.5f, 1440, 1080);
            CaptureHitboxOverlay(Path.Combine(ScratchDir, "base_hitbox_west.png"), new Vector3(16f, 1.5f, -10f), 12.5f, 1440, 1080);
            CaptureHitboxOverlay(Path.Combine(ScratchDir, "base_hitbox_lake.png"), new Vector3(5.0f, -13.0f, -10f), 6.5f, 1280, 720);
        }
    }

    private static void DisableLegacyEastBankClutter(Transform decorParent, Transform portalRoot, Tilemap wallTM, Tilemap bongTM, Tilemap portalGrassTM)
    {
        if (portalGrassTM != null)
        {
            portalGrassTM.ClearAllTiles();
            portalGrassTM.RefreshAllTiles();
        }
        for (int i = 0; i < decorParent.childCount; i++)
        {
            Transform child = decorParent.GetChild(i);
            if (child.name == "AutoMap_Decor") continue;
            if (child.position.x > 29f)
            {
                child.gameObject.SetActive(false);
            }
        }

        if (wallTM != null)
        {
            wallTM.ClearAllTiles();
            wallTM.RefreshAllTiles();
            foreach (Collider2D col in wallTM.GetComponents<Collider2D>())
            {
                col.enabled = false;
            }
        }

        if (bongTM != null)
        {
            bongTM.ClearAllTiles();
            bongTM.RefreshAllTiles();
        }

        if (portalRoot != null)
        {
            Transform kitu = portalRoot.Find("Ki tu");
            if (kitu != null && kitu.TryGetComponent<Tilemap>(out Tilemap ktm))
            {
                ktm.ClearAllTiles();
                ktm.RefreshAllTiles();
            }

            for (int i = 0; i < portalRoot.childCount; i++)
            {
                Transform c = portalRoot.GetChild(i);
                if (c.name == "EnterSpace" || c.name == "Grass" || c.name == "Wall" || c.name == "Bong" || c.name == "Ki tu")
                    continue;
                if (c.position.x > 29f)
                {
                    c.gameObject.SetActive(false);
                }
            }
        }
    }

    private static void ResetEastBankGrass(Tilemap grassTM, Tilemap portalGrassTM, TileBase grassMiddle)
    {
        for (int y = -18; y <= 16; y++)
        {
            for (int x = 30; x <= 49; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (portalGrassTM.HasTile(cell)) continue;
                grassTM.SetTile(cell, grassMiddle);
            }
        }
    }

    private static void FixGrassDefects(Tilemap grassTM, TileBase grassMiddle, TileBase grassPathTop, TileBase grassPathBottom)
    {
        grassTM.SetTile(new Vector3Int(12, -8, 0), grassMiddle);
        grassTM.SetTile(new Vector3Int(13, -8, 0), grassMiddle);
        grassTM.SetTile(new Vector3Int(26, -8, 0), grassPathBottom);
        grassTM.SetTile(new Vector3Int(36, -7, 0), grassPathTop);
        grassTM.SetTile(new Vector3Int(36, -8, 0), grassPathBottom);
    }

    private static HashSet<Vector3Int> FillMissingGrass(
        Tilemap grassTM, Tilemap lakeTM, Tilemap ruongTM, Tilemap portalGrassTM, TileBase grassMiddle)
    {
        var filled = new HashSet<Vector3Int>();
        for (int y = -32; y <= 28; y++)
        {
            for (int x = -30; x <= 68; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (grassTM.HasTile(cell) || lakeTM.HasTile(cell) || ruongTM.HasTile(cell) || portalGrassTM.HasTile(cell))
                    continue;
                grassTM.SetTile(cell, grassMiddle);
                filled.Add(cell);
            }
        }
        grassTM.CompressBounds();
        grassTM.RefreshAllTiles();
        return filled;
    }

    private static HashSet<Vector2Int> PaintNewConnectedDirtRoads(
        Tilemap grassTM, TileBase grassMiddle, TileBase pathMiddle, Dictionary<int, TileBase> dirtTiles)
    {
        // Build set of ALL existing dirt cells on Map/Grass (X<=29 preserved, X>=30 cleanly rebuilt)
        var dirtCells = new HashSet<Vector2Int>();
        for (int y = -20; y <= 14; y++)
        {
            for (int x = -15; x <= 29; x++)
            {
                TileBase t = grassTM.GetTile(new Vector3Int(x, y, 0));
                if (t != null && t != grassMiddle && !t.name.StartsWith("Grass_Tiles_2_65") && !t.name.StartsWith("Grass_Tiles_2_66") && !t.name.StartsWith("Grass_Tiles_2_67"))
                {
                    dirtCells.Add(new Vector2Int(x, y));
                }
            }
        }

        var newCells = new HashSet<Vector2Int>();
        var virtualPortalEdge = new HashSet<Vector2Int>();
        void AddRect(int x0, int x1, int y0, int y1)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2Int(x, y);
                    dirtCells.Add(p);
                    newCells.Add(p);
                }
        }

        // West Valley additions:
        AddRect(17, 18, -6, 6);    // North-East Barn & Camp Lane
        AddRect(19, 23, 5, 6);     // Barn Courtyard pad
        AddRect(23, 25, 4, 5);     // Approach onto Wooden Footbridge
        AddRect(15, 16, -10, -9);  // Lakeside Picnic Spur

        // East Bank clean roads:
        AddRect(29, 31, 4, 5);     // Wooden Bridge east ramp
        AddRect(30, 31, 0, 4);     // Scenic riverside path south to Cliff foot
        AddRect(31, 38, 0, 1);     // Scenic path east along Offering Cliff foot
        AddRect(30, 36, -8, -7);   // East Road from Stone Bridge to Portal Glade
        AddRect(39, 41, -5, 1);    // Pilgrimage Path north from Portal Glade to Offering Stairs

        // Virtual neighbor cells inside Portal Glade & Carved Stairs so roads flush-connect with zero end-caps
        for (int y = -8; y <= -7; y++)
        {
            var vp = new Vector2Int(37, y);
            dirtCells.Add(vp);
            virtualPortalEdge.Add(vp);
        }
        for (int x = 39; x <= 41; x++)
        {
            var vpBottom = new Vector2Int(x, -6);
            var vpTop = new Vector2Int(x, 2);
            dirtCells.Add(vpBottom);
            dirtCells.Add(vpTop);
            virtualPortalEdge.Add(vpBottom);
            virtualPortalEdge.Add(vpTop);
        }

        // Autotile newCells + 1-ring of adjacent dirtCells
        var toAutotile = new HashSet<Vector2Int>(newCells);
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right, new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1) };
        foreach (Vector2Int p in newCells)
        {
            foreach (Vector2Int d in dirs)
            {
                Vector2Int nb = p + d;
                if (dirtCells.Contains(nb) && !virtualPortalEdge.Contains(nb))
                {
                    toAutotile.Add(nb);
                }
            }
        }

        foreach (Vector2Int p in toAutotile)
        {
            if (virtualPortalEdge.Contains(p)) continue;

            bool n = dirtCells.Contains(p + Vector2Int.up);
            bool s = dirtCells.Contains(p + Vector2Int.down);
            bool w = dirtCells.Contains(p + Vector2Int.left);
            bool e = dirtCells.Contains(p + Vector2Int.right);

            TileBase chosen = pathMiddle;
            if (!n && !w) chosen = dirtTiles[32];
            else if (!n && !e) chosen = dirtTiles[34];
            else if (!s && !w) chosen = dirtTiles[47];
            else if (!s && !e) chosen = dirtTiles[49];
            else if (!n) chosen = dirtTiles[33];
            else if (!s) chosen = dirtTiles[48];
            else if (!w) chosen = dirtTiles[40];
            else if (!e) chosen = dirtTiles[42];
            else
            {
                bool nw = dirtCells.Contains(p + new Vector2Int(-1, 1));
                bool ne = dirtCells.Contains(p + new Vector2Int(1, 1));
                bool sw = dirtCells.Contains(p + new Vector2Int(-1, -1));
                bool se = dirtCells.Contains(p + new Vector2Int(1, -1));

                if (!nw) chosen = dirtTiles[62];
                else if (!ne) chosen = dirtTiles[61];
                else if (!sw) chosen = dirtTiles[56];
                else if (!se) chosen = dirtTiles[55];
            }

            grassTM.SetTile(new Vector3Int(p.x, p.y, 0), chosen);
        }

        grassTM.RefreshAllTiles();
        return dirtCells;
    }

    private static HashSet<Vector2Int> BuildRiverAndSacredPools(
        Tilemap riverTM, Tilemap grassTM, TileBase grassMiddle, TileBase waterMiddle, TileBase[] waterTiles)
    {
        var riverCells = new HashSet<Vector2Int>();
        void AddWaterRect(int x0, int x1, int y0, int y1)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    riverCells.Add(new Vector2Int(x, y));
        }

        // Northern mountain spring pond & main river channel
        AddWaterRect(25, 29, 10, 12);
        AddWaterRect(26, 28, -13, 9);
        AddWaterRect(25, 29, -18, -14);
        AddWaterRect(24, 30, -32, -19);

        // Two Sacred Reflecting Pools on the Elevated Offering Terrace
        AddWaterRect(34, 36, 8, 11);
        AddWaterRect(44, 46, 8, 11);

        foreach (Vector2Int p in riverCells)
        {
            bool n = riverCells.Contains(p + Vector2Int.up);
            bool s = riverCells.Contains(p + Vector2Int.down);
            bool w = riverCells.Contains(p + Vector2Int.left);
            bool e = riverCells.Contains(p + Vector2Int.right);

            TileBase tile = waterMiddle;
            if (!n && !w) tile = waterTiles[0];
            else if (!n && !e) tile = waterTiles[2];
            else if (!s && !w) tile = waterTiles[6];
            else if (!s && !e) tile = waterTiles[8];
            else if (!n) tile = waterTiles[1];
            else if (!s) tile = waterTiles[7];
            else if (!w) tile = waterTiles[3];
            else if (!e) tile = waterTiles[5];
            else
            {
                bool nw = riverCells.Contains(p + new Vector2Int(-1, 1));
                bool ne = riverCells.Contains(p + new Vector2Int(1, 1));
                bool sw = riverCells.Contains(p + new Vector2Int(-1, -1));
                bool se = riverCells.Contains(p + new Vector2Int(1, -1));

                if (!se) tile = waterTiles[9];
                else if (!sw) tile = waterTiles[10];
                else if (!ne) tile = waterTiles[11];
                else if (!nw) tile = waterTiles[12];
            }

            riverTM.SetTile(new Vector3Int(p.x, p.y, 0), tile);
            grassTM.SetTile(new Vector3Int(p.x, p.y, 0), grassMiddle);
        }

        riverTM.CompressBounds();
        riverTM.RefreshAllTiles();
        grassTM.RefreshAllTiles();
        return riverCells;
    }

    private static void RebuildOfferingSanctuaryAndPortalGlade(
        Tilemap stoneGroundTM, Tilemap portalGrassTM, Tilemap portalTM, Tilemap grassTM, Tilemap hoaTM,
        TileBase grassMiddle, Tilemap overlayTM, TileBase slabSq1, TileBase slabSq2, TileBase slabWideL, TileBase slabWideR,
        Dictionary<int, TileBase> grassEdgeTiles, TileBase[] cliffTiles, HashSet<Vector2Int> dirtCells)
    {
        void PaintLargeStoneSlabs(Tilemap tm, HashSet<Vector2Int> cells, Tilemap grassToClear)
        {
            var painted = new HashSet<Vector2Int>();
            foreach (Vector2Int p in cells)
            {
                if (painted.Contains(p)) continue;

                // Symmetrical 32x16 wide slab pairs around axis X=40
                int leftX = ((p.y & 1) == 0) ? 38 : 37;
                int rightX = ((p.y & 1) == 0) ? 41 : 42;
                if ((p.x == leftX || p.x == rightX) &&
                    cells.Contains(p) &&
                    cells.Contains(new Vector2Int(p.x + 1, p.y)) &&
                    !painted.Contains(new Vector2Int(p.x + 1, p.y)))
                {
                    tm.SetTile(new Vector3Int(p.x, p.y, 0), slabWideL ?? slabSq1);
                    tm.SetTile(new Vector3Int(p.x + 1, p.y, 0), slabWideR ?? slabSq2);
                    painted.Add(p);
                    painted.Add(new Vector2Int(p.x + 1, p.y));
                }
            }

            foreach (Vector2Int p in cells)
            {
                var cell = new Vector3Int(p.x, p.y, 0);
                if (!painted.Contains(p))
                {
                    TileBase sq = (((p.x + p.y) & 1) == 0 ? slabSq1 : slabSq2) ?? slabSq1 ?? slabSq2;
                    tm.SetTile(cell, sq);
                }
                hoaTM.SetTile(cell, null);
                if (grassToClear != null)
                {
                    grassToClear.SetTile(cell, null);
                }
            }
        }

        void PaintGrassEdgeRing(HashSet<Vector2Int> stoneCells, HashSet<Vector2Int> openCells)
        {
            foreach (Vector2Int p in stoneCells)
            {
                bool n = openCells.Contains(p + Vector2Int.up);
                bool s = openCells.Contains(p + Vector2Int.down);
                bool w = openCells.Contains(p + Vector2Int.left);
                bool e = openCells.Contains(p + Vector2Int.right);

                TileBase edgeTile = null;
                if (!n && !w) edgeTile = grassEdgeTiles[0];
                else if (!n && !e) edgeTile = grassEdgeTiles[2];
                else if (!s && !w) edgeTile = grassEdgeTiles[14];
                else if (!s && !e) edgeTile = grassEdgeTiles[16];
                else if (!n) edgeTile = grassEdgeTiles[1];
                else if (!s) edgeTile = grassEdgeTiles[15];
                else if (!w) edgeTile = grassEdgeTiles[8];
                else if (!e) edgeTile = grassEdgeTiles[9];
                else
                {
                    bool nw = openCells.Contains(p + new Vector2Int(-1, 1));
                    bool ne = openCells.Contains(p + new Vector2Int(1, 1));
                    bool sw = openCells.Contains(p + new Vector2Int(-1, -1));
                    bool se = openCells.Contains(p + new Vector2Int(1, -1));

                    if (!nw) edgeTile = grassEdgeTiles[29];
                    else if (!ne) edgeTile = grassEdgeTiles[28];
                    else if (!sw) edgeTile = grassEdgeTiles[23];
                    else if (!se) edgeTile = grassEdgeTiles[22];
                }

                if (edgeTile != null)
                {
                    overlayTM.SetTile(new Vector3Int(p.x, p.y, 0), edgeTile);
                }
            }
        }

        // 1. Rebuild Map/StoneGround as an Octagonal Kenmi Slate-Blue Offering Dais + Entry Walkway
        stoneGroundTM.ClearAllTiles();
        stoneGroundTM.color = Color.white;
        var daisCells = new HashSet<Vector2Int>();
        for (int y = 6; y <= 7; y++)
        {
            for (int x = 39; x <= 41; x++)
                daisCells.Add(new Vector2Int(x, y));
        }
        for (int y = 8; y <= 13; y++)
        {
            int xMin = (y >= 9 && y <= 12) ? 37 : 38;
            int xMax = (y >= 9 && y <= 12) ? 43 : 42;
            for (int x = xMin; x <= xMax; x++)
                daisCells.Add(new Vector2Int(x, y));
        }

        PaintLargeStoneSlabs(stoneGroundTM, daisCells, grassToClear: null);

        var daisOpen = new HashSet<Vector2Int>(daisCells);
        for (int x = 39; x <= 41; x++) daisOpen.Add(new Vector2Int(x, 5)); // Top of carved stairs
        PaintGrassEdgeRing(daisCells, daisOpen);

        stoneGroundTM.CompressBounds();
        stoneGroundTM.RefreshAllTiles();

        // 2. Rebuild Map/Portal/Grass as a Chamfered Octagonal Kenmi Slate-Blue Portal Glade centered on Portal (40,-8)
        portalGrassTM.ClearAllTiles();
        portalGrassTM.color = Color.white;
        if (portalTM != null) portalTM.color = PortalRingTint;

        var portalCells = new HashSet<Vector2Int>();
        for (int y = -10; y <= -6; y++)
        {
            int xMin = (y >= -9 && y <= -7) ? 37 : 38;
            int xMax = (y >= -9 && y <= -7) ? 43 : 42;
            for (int x = xMin; x <= xMax; x++)
                portalCells.Add(new Vector2Int(x, y));
        }

        PaintLargeStoneSlabs(portalGrassTM, portalCells, grassToClear: grassTM);

        // Ensure grass fills the 4 chamfered corners & clear any legacy Map/Hoa flowers under pillars
        Vector3Int[] chamferCorners =
        {
            new Vector3Int(37, -10, 0), new Vector3Int(43, -10, 0),
            new Vector3Int(37, -6, 0),  new Vector3Int(43, -6, 0),
        };
        foreach (var cc in chamferCorners)
        {
            grassTM.SetTile(cc, grassMiddle);
            hoaTM.SetTile(cc, null);
        }

        var portalOpen = new HashSet<Vector2Int>(portalCells);
        if (dirtCells != null)
        {
            foreach (Vector2Int d in dirtCells) portalOpen.Add(d);
        }
        PaintGrassEdgeRing(portalCells, portalOpen);

        portalGrassTM.CompressBounds();
        portalGrassTM.RefreshAllTiles();
        grassTM.RefreshAllTiles();
        hoaTM.RefreshAllTiles();

        // 3. Grand Carved 3-tile wide Kenmi Stone Staircase embedded into Offering Cliff (X=39..41, Y=2..5)
        int[] stairRow3 = { 8, 9, 10 };
        int[] stairRow2 = { 17, 18, 19 };
        int[] stairRow1 = { 24, 25, 26 };
        int[] stairRow0 = { 31, 32, 33 };
        for (int i = 0; i < 3; i++)
        {
            int sx = 39 + i;
            overlayTM.SetTile(new Vector3Int(sx, 5, 0), cliffTiles[stairRow3[i]]);
            overlayTM.SetTile(new Vector3Int(sx, 4, 0), cliffTiles[stairRow2[i]]);
            overlayTM.SetTile(new Vector3Int(sx, 3, 0), cliffTiles[stairRow1[i]]);
            overlayTM.SetTile(new Vector3Int(sx, 2, 0), cliffTiles[stairRow0[i]]);
        }
        overlayTM.CompressBounds();
        overlayTM.RefreshAllTiles();
    }

    private static HashSet<Vector2Int> BuildMountainCliffs(
        Tilemap cliffsTM, Tilemap grassTM, TileBase grassMiddle, TileBase[] cliffTiles, HashSet<Vector2Int> riverCells)
    {
        var cliffCells = new HashSet<Vector2Int>();

        void SetCliff(int x, int y, int tileIdx)
        {
            cliffsTM.SetTile(new Vector3Int(x, y, 0), cliffTiles[tileIdx]);
            cliffCells.Add(new Vector2Int(x, y));
        }

        // West & Central Northern Cliff Ridge (X=-30..31, base at Y=12, highland starts at Y=16)
        for (int x = -30; x <= 31; x++)
        {
            int baseY = (x >= 25 && x <= 29) ? 13 : 12;
            SetCliff(x, baseY, 36);
            SetCliff(x, baseY + 1, 29);
            SetCliff(x, baseY + 2, 22);
            SetCliff(x, baseY + 3, 13);
        }

        // Step-up vertical cliff face between Valley (Y=15) and Sanctuary Highland (Y=19) at X=32
        SetCliff(32, 16, 35);
        SetCliff(32, 17, 28);
        SetCliff(32, 18, 21);
        SetCliff(32, 19, 12);

        // Sanctuary Northern Cliff Ridge (X=33..68, base at Y=16, highland at Y=20)
        for (int x = 33; x <= 68; x++)
        {
            SetCliff(x, 16, 36);
            SetCliff(x, 17, 29);
            SetCliff(x, 18, 22);
            SetCliff(x, 19, 13);
        }

        // Wide Elevated Offering Terrace South Cliff Face (X=32..48, Y=2..5, split at X=39..41 for Carved Stairs)
        for (int x = 32; x <= 38; x++)
        {
            bool isLeft = (x == 32);
            SetCliff(x, 2, isLeft ? 35 : 36);
            SetCliff(x, 3, isLeft ? 28 : 29);
            SetCliff(x, 4, isLeft ? 21 : 22);
            SetCliff(x, 5, isLeft ? 12 : 13);
        }
        for (int x = 42; x <= 48; x++)
        {
            bool isRight = (x == 48);
            SetCliff(x, 2, isRight ? 37 : 36);
            SetCliff(x, 3, isRight ? 30 : 29);
            SetCliff(x, 4, isRight ? 23 : 22);
            SetCliff(x, 5, isRight ? 14 : 13);
        }
        // West Terrace Side Rim (X=32, Y=6..15) connecting seamlessly to Northern Sanctuary Cliff
        for (int y = 6; y <= 15; y++)
        {
            SetCliff(32, y, 3);
        }

        // Eastern Cliff Edge framing East side of Sanctuary & Portal (X=49, Y=-18..15)
        for (int y = -15; y <= 15; y++)
        {
            SetCliff(49, y, 3);
        }
        SetCliff(49, -16, 12);
        SetCliff(49, -17, 21);
        SetCliff(49, -18, 28);
        SetCliff(49, -19, 35);
        for (int x = 50; x <= 68; x++)
        {
            SetCliff(x, -19, 36);
            SetCliff(x, -18, 29);
            SetCliff(x, -17, 22);
            SetCliff(x, -16, 13);
        }

        // Western Cliff Edge framing far West side of valley (X=-12, Y=-18..11)
        for (int y = -15; y <= 11; y++)
        {
            SetCliff(-12, y, 5);
        }
        SetCliff(-12, -16, 14);
        SetCliff(-12, -17, 23);
        SetCliff(-12, -18, 30);
        SetCliff(-12, -19, 37);
        for (int x = -30; x <= -13; x++)
        {
            SetCliff(x, -19, 36);
            SetCliff(x, -18, 29);
            SetCliff(x, -17, 22);
            SetCliff(x, -16, 13);
        }

        // Ensure grass tiles behind cliff faces exist cleanly
        foreach (Vector2Int c in cliffCells)
        {
            if (!riverCells.Contains(c))
            {
                grassTM.SetTile(new Vector3Int(c.x, c.y, 0), grassMiddle);
            }
        }

        cliffsTM.CompressBounds();
        cliffsTM.RefreshAllTiles();
        return cliffCells;
    }

    private static void BuildBridgesAndGroundFeatures(
        Tilemap bridgesTM, Tilemap overlayTM, Tilemap barnFenceTM,
        Dictionary<int, TileBase> bridgeStone, Dictionary<int, TileBase> bridgeWood,
        Dictionary<int, TileBase> picnicBlanket, Dictionary<int, TileBase> fenceTiles)
    {
        // 1. Grand Stone Bridge across River at X=25..29, Y=-9..-6
        int[] rowTop = { 0, 1, 2, 3, 7 };
        int[] rowUp = { 8, 9, 10, 11, 15 };
        int[] rowLow = { 16, 17, 18, 19, 23 };
        int[] rowBot = { 24, 25, 26, 27, 31 };
        for (int i = 0; i < 5; i++)
        {
            int bx = 25 + i;
            bridgesTM.SetTile(new Vector3Int(bx, -6, 0), bridgeStone[rowTop[i]]);
            bridgesTM.SetTile(new Vector3Int(bx, -7, 0), bridgeStone[rowUp[i]]);
            bridgesTM.SetTile(new Vector3Int(bx, -8, 0), bridgeStone[rowLow[i]]);
            bridgesTM.SetTile(new Vector3Int(bx, -9, 0), bridgeStone[rowBot[i]]);
        }

        // 2. Wooden Footbridge across River at X=25..29, Y=4..5
        int[] woodTop = { 12, 13, 13, 13, 14 };
        int[] woodBot = { 21, 22, 22, 22, 23 };
        for (int i = 0; i < 5; i++)
        {
            int bx = 25 + i;
            bridgesTM.SetTile(new Vector3Int(bx, 5, 0), bridgeWood[woodTop[i]]);
            bridgesTM.SetTile(new Vector3Int(bx, 4, 0), bridgeWood[woodBot[i]]);
        }

        bridgesTM.CompressBounds();
        bridgesTM.RefreshAllTiles();

        // 3. Red Checkered Picnic Blanket (2x2 tiles at X=14..15, Y=-13..-12)
        int[,] blanketIds =
        {
            { 0, 1 },
            { 6, 7 },
        };
        for (int r = 0; r < 2; r++)
        {
            for (int c = 0; c < 2; c++)
            {
                int px = 14 + c;
                int py = -12 - r;
                overlayTM.SetTile(new Vector3Int(px, py, 0), picnicBlanket[blanketIds[r, c]]);
            }
        }
        overlayTM.CompressBounds();
        overlayTM.RefreshAllTiles();

        // 4. Fenced Barn Pasture (X=17..24, Y=6..12, open gate at X=20..22, Y=6)
        for (int x = 17; x <= 24; x++)
        {
            // North edge (Y=12)
            int topId = (x == 17) ? 5 : (x == 24 ? 7 : 2);
            barnFenceTM.SetTile(new Vector3Int(x, 12, 0), fenceTiles[topId]);

            // South edge (Y=6), leaving X=20..22 open
            if (x == 17) barnFenceTM.SetTile(new Vector3Int(x, 6, 0), fenceTiles[13]);
            else if (x == 18) barnFenceTM.SetTile(new Vector3Int(x, 6, 0), fenceTiles[2]);
            else if (x == 19) barnFenceTM.SetTile(new Vector3Int(x, 6, 0), fenceTiles[3]);
            else if (x == 23) barnFenceTM.SetTile(new Vector3Int(x, 6, 0), fenceTiles[1]);
            else if (x == 24) barnFenceTM.SetTile(new Vector3Int(x, 6, 0), fenceTiles[15]);
        }
        for (int y = 7; y <= 11; y++)
        {
            barnFenceTM.SetTile(new Vector3Int(17, y, 0), fenceTiles[4]);
            barnFenceTM.SetTile(new Vector3Int(24, y, 0), fenceTiles[4]);
        }
        barnFenceTM.CompressBounds();
        barnFenceTM.RefreshAllTiles();
    }

    private static void ApplyGrassTextureVariation(
        Tilemap grassTM, TileBase grassMiddle, TileBase[] variants,
        Tilemap lakeTM, Tilemap ruongTM, Tilemap fenceTM, Tilemap stoneGroundTM, Tilemap portalGrassTM,
        HashSet<Vector2Int> riverCells, HashSet<Vector2Int> cliffCells, HashSet<Vector2Int> dirtCells,
        System.Random rng)
    {
        if (variants.Length == 0 || variants[0] == null) return;
        for (int y = -30; y <= 26; y++)
        {
            for (int x = -28; x <= 66; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                var p = new Vector2Int(x, y);
                if (grassTM.GetTile(cell) != grassMiddle) continue;
                if (dirtCells.Contains(p) || riverCells.Contains(p) || cliffCells.Contains(p)) continue;
                if (lakeTM.HasTile(cell) || ruongTM.HasTile(cell) || stoneGroundTM.HasTile(cell) || portalGrassTM.HasTile(cell)) continue;
                if (fenceTM != null && fenceTM.HasTile(cell)) continue;
                if (x >= -9 && x <= 3 && y >= -4 && y <= 8) continue;

                if (rng.NextDouble() < 0.16)
                {
                    TileBase v = variants[rng.Next(variants.Length)];
                    if (v != null) grassTM.SetTile(cell, v);
                }
            }
        }
        grassTM.RefreshAllTiles();
    }

    private static int ScatterGroundDecor(
        Transform parent, Tilemap grassTM, TileBase grassMiddle, Tilemap fenceTM,
        Tilemap stoneGroundTM, Tilemap portalGrassTM, Tilemap wallTM, Tilemap ruongTM, Tilemap lakeTM,
        HashSet<Vector2Int> riverCells, HashSet<Vector2Int> cliffCells,
        List<Sprite> flowers, Sprite[] mushrooms, Sprite[] landBoulders, Sprite[] lilyPads, Sprite[] waterRocks,
        Sprite cattailSprite, Sprite[] stones, Sprite[] bricks, System.Random rng)
    {
        int count = 0;
        var placedPositions = new List<Vector2>();

        // 1. River water decor (lily pads & water rocks strictly inside center river water)
        var riverList = new List<Vector2Int>(riverCells);
        for (int i = 0; i < riverList.Count; i++)
        {
            Vector2Int p = riverList[i];
            // Only interior water cells (all 4 neighbors in river) and NOT under bridges (Y=-9..-6 and Y=4..5)
            if (p.y >= -9 && p.y <= -6) continue;
            if (p.y >= 4 && p.y <= 5) continue;
            if (!riverCells.Contains(p + Vector2Int.up) || !riverCells.Contains(p + Vector2Int.down) ||
                !riverCells.Contains(p + Vector2Int.left) || !riverCells.Contains(p + Vector2Int.right))
            {
                continue;
            }
            if (p.x >= 33 && p.y >= 8 && p.y <= 11) continue; // Handled symmetrically below for Sacred Reflecting Pools
            if (rng.NextDouble() < 0.25)
            {
                Vector2 pos = new Vector2(p.x + 0.5f, p.y + 0.5f);
                Sprite sp = (rng.NextDouble() < 0.65 && lilyPads.Length > 0)
                    ? lilyPads[rng.Next(lilyPads.Length)]
                    : (waterRocks.Length > 0 ? waterRocks[rng.Next(waterRocks.Length)] : null);
                if (sp != null)
                {
                    CreateSpriteProp($"RiverDecor_{count}", sp, pos, parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
                    count++;
                }
            }
        }

        // 1b. Symmetrical Lotus Lily Pads inside both Sacred Reflecting Pools
        if (lilyPads.Length > 0)
        {
            Sprite padA = lilyPads.Length > 1 ? lilyPads[1] : lilyPads[0];
            Sprite padB = lilyPads.Length > 3 ? lilyPads[3] : lilyPads[0];
            CreateSpriteProp("SacredPool_Lotus_WL", padA, new Vector2(35.3f, 9.4f), parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
            CreateSpriteProp("SacredPool_Lotus_WU", padB, new Vector2(35.7f, 10.6f), parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
            CreateSpriteProp("SacredPool_Lotus_EL", padA, new Vector2(45.7f, 9.4f), parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
            CreateSpriteProp("SacredPool_Lotus_EU", padB, new Vector2(45.3f, 10.6f), parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
            count += 4;
        }

        // 2. Riverbank & Sacred Pool cattails / reeds
        if (cattailSprite != null)
        {
            float[] reedYs = { 8.6f, 7.2f, 2.2f, -1.8f, -3.8f, -11.4f, -13.6f, -16.2f };
            for (int i = 0; i < reedYs.Length; i++)
            {
                float rx = (i % 2 == 0) ? 25.3f : 29.2f;
                Vector2 rPos = new Vector2(rx, reedYs[i]);
                CreateSpriteProp($"RiverReed_{i}", cattailSprite, rPos, parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
                placedPositions.Add(rPos);
                count++;
            }
            Vector2[] poolReeds =
            {
                new Vector2(33.8f, 8.3f), new Vector2(33.8f, 11.4f),
                new Vector2(46.9f, 8.3f), new Vector2(46.9f, 11.4f),
            };
            for (int i = 0; i < poolReeds.Length; i++)
            {
                CreateSpriteProp($"PoolReed_{i}", cattailSprite, poolReeds[i], parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
                placedPositions.Add(poolReeds[i]);
                count++;
            }
        }

        // 3. Stone-to-grass transition stones & mossy boulders around Portal Glade, Cliff Base & Southern Glade
        for (int i = 0; i < 32; i++)
        {
            float sx, sy;
            if (i < 10)
            {
                // Portal Glade & Stair Approach (X=30.5..38.0, avoiding road Y=-8..-6)
                sx = 30.5f + (float)(rng.NextDouble() * 7.2);
                sy = (i % 2 == 0) ? -4.8f - (float)(rng.NextDouble() * 1.1) : -9.4f - (float)(rng.NextDouble() * 1.4);
            }
            else if (i < 18)
            {
                // Foot of Offering Cliff (X=33..48, Y=1.2..2.0, avoiding Pilgrimage path X=38.5..42.5)
                sx = (i % 2 == 0) ? 33.2f + (float)(rng.NextDouble() * 4.5) : 43.2f + (float)(rng.NextDouble() * 4.5);
                sy = 1.2f + (float)(rng.NextDouble() * 0.8);
            }
            else
            {
                // Southern glade
                sx = 19.5f + (float)(rng.NextDouble() * 16.0);
                sy = -17.2f + (float)(rng.NextDouble() * 6.2);
            }

            Vector2 pos = new Vector2(sx, sy);
            if (TooClose(pos, placedPositions, 1.35f)) continue;

            Sprite sp;
            if (i >= 10 && i < 18 && landBoulders.Length > 0 && rng.NextDouble() < 0.55)
                sp = landBoulders[rng.Next(landBoulders.Length)];
            else if (bricks.Length > 0 && i < 10 && rng.NextDouble() < 0.35)
                sp = bricks[rng.Next(bricks.Length)];
            else if (stones.Length > 0)
                sp = stones[rng.Next(stones.Length)];
            else
                sp = null;

            if (sp != null)
            {
                CreateSpriteProp($"GroundStone_{i}", sp, pos, parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
                placedPositions.Add(pos);
                count++;
            }
        }

        // 3b. Curated Symmetrical Offering Flowerbeds & Stones on Elevated Terrace
        if (flowers.Count > 0)
        {
            Vector2[] leftBedSpots =
            {
                new Vector2(34.5f, 7.2f), new Vector2(36.1f, 7.2f), new Vector2(33.5f, 9.6f),
                new Vector2(34.8f, 12.6f), new Vector2(36.3f, 12.4f), new Vector2(37.1f, 8.2f),
                new Vector2(37.6f, 6.2f), new Vector2(36.0f, 6.0f),
            };
            for (int i = 0; i < leftBedSpots.Length; i++)
            {
                Sprite fsp = flowers[i % flowers.Count];
                Vector2 lp = leftBedSpots[i];
                Vector2 rp = new Vector2(81.0f - lp.x, lp.y); // Symmetrical mirror across X=40.5!
                CreateSpriteProp($"OfferingFlower_L_{i}", fsp, lp, parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
                CreateSpriteProp($"OfferingFlower_R_{i}", fsp, rp, parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
                placedPositions.Add(lp);
                placedPositions.Add(rp);
                count += 2;
            }
        }

        // 4. Mushroom clusters in shaded areas (near cliff bases, river edges, woods)
        if (mushrooms.Length > 0)
        {
            Vector2[] mushroomCenters =
            {
                new Vector2(-9.6f, 10.6f), new Vector2(1.5f, 11.2f), new Vector2(15.2f, 10.8f),
                new Vector2(30.4f, 10.6f), new Vector2(33.0f, 14.5f), new Vector2(47.2f, 14.2f),
                new Vector2(20.8f, -16.8f), new Vector2(32.5f, -16.8f), new Vector2(45.5f, -15.5f),
                new Vector2(-9.8f, -16.2f),
            };
            for (int c = 0; c < mushroomCenters.Length; c++)
            {
                int clusterSize = 2 + rng.Next(2);
                for (int k = 0; k < clusterSize; k++)
                {
                    Vector2 mp = mushroomCenters[c] + new Vector2((float)(rng.NextDouble() * 1.4 - 0.7), (float)(rng.NextDouble() * 1.0 - 0.5));
                    if (TooClose(mp, placedPositions, 0.7f)) continue;
                    CreateSpriteProp($"Mushroom_{c}_{k}", mushrooms[rng.Next(mushrooms.Length)], mp, parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
                    placedPositions.Add(mp);
                    count++;
                }
            }
        }

        // 5. Wildflowers strictly on pure grass tiles (never on roads, river, cliffs, lake, ruong, fence, picnic blanket)
        if (flowers.Count > 0)
        {
            for (int attempt = 0; attempt < 950 && count < 340; attempt++)
            {
                float fx = -11.2f + (float)(rng.NextDouble() * 59.5);
                float fy = -18.2f + (float)(rng.NextDouble() * 33.8);
                Vector3Int cell = new Vector3Int(Mathf.FloorToInt(fx), Mathf.FloorToInt(fy), 0);
                Vector2Int cell2 = new Vector2Int(cell.x, cell.y);

                if (ruongTM.HasTile(cell) || lakeTM.HasTile(cell) || stoneGroundTM.HasTile(cell) || portalGrassTM.HasTile(cell))
                    continue;
                if (fenceTM != null && fenceTM.HasTile(cell)) continue;
                if (wallTM.HasTile(cell) || riverCells.Contains(cell2) || cliffCells.Contains(cell2)) continue;
                // Keep Farm, Barn Yard, Picnic Blanket, Bridges, House/Campfire center, and Elevated Offering Terrace clear
                if (fx >= -10.0f && fx <= 4.0f && fy >= -5.0f && fy <= 9.0f) continue;
                if (fx >= 17.0f && fx <= 25.0f && fy >= 5.5f && fy <= 12.5f) continue;
                if (fx >= 24.5f && fx <= 30.2f && ((fy >= -9.5f && fy <= -5.5f) || (fy >= 3.5f && fy <= 6.2f))) continue;
                if (fx >= 12.8f && fx <= 16.2f && fy >= -13.5f && fy <= -10.5f) continue;
                if (fx >= 10.0f && fx <= 16.5f && fy >= -3.8f && fy <= 4.2f) continue;
                if (fx >= 32.0f && fx <= 49.0f && fy >= 2.0f && fy <= 16.0f) continue;
                if (fx >= 36.2f && fx <= 44.8f && fy >= -11.0f && fy <= -5.0f) continue;
                if (fx < 32.0f && fy > 11.4f) continue;

                // Must be on pure grass (Grass_2_Middle or Grass_Tiles_2_65..67), never dirt!
                TileBase gt = grassTM.GetTile(cell);
                if (gt == null || (gt != grassMiddle && !gt.name.StartsWith("Grass_Tiles_2_65") && !gt.name.StartsWith("Grass_Tiles_2_66") && !gt.name.StartsWith("Grass_Tiles_2_67")))
                    continue;

                Vector2 pos = new Vector2(fx, fy);
                if (TooClose(pos, placedPositions, 1.05f)) continue;

                CreateSpriteProp($"Wildflower_{count}", flowers[rng.Next(flowers.Count)], pos, parent, sortingOrder: 2, addCollider: false, Vector2.zero, Vector2.zero);
                placedPositions.Add(pos);
                count++;
            }
        }

        return count;
    }

    private static int SprinkleHoa(
        Tilemap hoaTM, Tilemap grassTM, TileBase grassMiddle, Tilemap stoneGroundTM, Tilemap portalGrassTM,
        Tilemap wallTM, Tilemap ruongTM, Tilemap lakeTM, HashSet<Vector3Int> newlyFilledGrassCells,
        List<TileBase> hoaTiles, HashSet<Vector2Int> riverCells, HashSet<Vector2Int> cliffCells, System.Random rng)
    {
        if (hoaTiles.Count == 0 || newlyFilledGrassCells.Count == 0) return 0;

        var candidates = new List<Vector3Int>();
        foreach (Vector3Int cell in newlyFilledGrassCells)
        {
            int x = cell.x;
            int y = cell.y;
            var c2 = new Vector2Int(x, y);
            if (x < -10 || x > 48 || y < -18 || y > 15) continue;
            if (riverCells.Contains(c2) || cliffCells.Contains(c2)) continue;
            if (x >= -10 && x <= 4 && y >= -5 && y <= 8) continue;
            if (x >= 18 && x <= 25 && y >= 5 && y <= 11) continue;
            if (x >= 9 && x <= 16 && y >= -3 && y <= 6) continue;
            if (x >= 35 && x <= 45 && y >= 7 && y <= 15) continue;
            if (x >= 37 && x <= 43 && y >= -11 && y <= -3) continue;
            if (grassTM.GetTile(cell) != grassMiddle) continue;

            if (hoaTM.HasTile(cell) || stoneGroundTM.HasTile(cell) || portalGrassTM.HasTile(cell) ||
                wallTM.HasTile(cell) || ruongTM.HasTile(cell) || lakeTM.HasTile(cell))
                continue;

            candidates.Add(cell);
        }

        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }

        int targetCount = Mathf.Min(110, candidates.Count);
        int placed = 0;
        for (int i = 0; i < candidates.Count && placed < targetCount; i++)
        {
            hoaTM.SetTile(candidates[i], hoaTiles[rng.Next(hoaTiles.Count)]);
            placed++;
        }

        hoaTM.CompressBounds();
        hoaTM.RefreshAllTiles();
        return placed;
    }

    private static int BuildOuterBorderForest(
        Transform parent, TreeOption[] allSpecies, GameObject[] bushes,
        List<Sprite> flowers, Sprite[] mushrooms, Sprite[] landBoulders, Sprite[] fallenLogs,
        HashSet<Vector2Int> riverCells, HashSet<Vector2Int> cliffCells, System.Random rng)
    {
        int count = 0;
        var placed = new List<Vector2>();

        for (float y = -28.5f; y <= 24.5f; y += 2.15f)
        {
            for (float x = -27.5f; x <= 64.5f; x += 2.2f)
            {
                if (IsInsidePlayableMargin(x, y)) continue;

                float jx = x + (float)(rng.NextDouble() * 1.1 - 0.55);
                float jy = y + (float)(rng.NextDouble() * 1.1 - 0.55);
                if (IsInsidePlayableMargin(jx, jy)) continue;

                Vector2Int cell = new Vector2Int(Mathf.FloorToInt(jx), Mathf.FloorToInt(jy));
                // Do not spawn border forest on river estuary or directly on cliff face tiles
                if (riverCells.Contains(cell) || cliffCells.Contains(cell)) continue;
                // Also keep 1-tile lip right on cliff face clear (Y=12..15.8 west, Y=16..19.8 sanctuary)
                if (jx < 32.5f && jy >= 11.5f && jy <= 16.2f) continue;
                if (jx >= 32.0f && jy >= 15.5f && jy <= 20.2f) continue;
                // Keep river estuary margins X=23..31 south clear
                if (jx >= 23.0f && jx <= 31.0f && jy < -17.5f) continue;

                Vector2 pos = new Vector2(jx, jy);
                if (TooClose(pos, placed, 1.85f)) continue;

                SpawnBorderTree(allSpecies[rng.Next(allSpecies.Length)], pos, parent);
                placed.Add(pos);
                count++;

                if (rng.NextDouble() < 0.28)
                {
                    Vector2 bushPos = pos + new Vector2((float)(rng.NextDouble() * 1.4 - 0.7), -0.85f);
                    Vector2Int bCell = new Vector2Int(Mathf.FloorToInt(bushPos.x), Mathf.FloorToInt(bushPos.y));
                    if (!IsInsidePlayableMargin(bushPos.x, bushPos.y) && !riverCells.Contains(bCell) && !cliffCells.Contains(bCell))
                    {
                        GameObject bInst = (GameObject)PrefabUtility.InstantiatePrefab(bushes[rng.Next(bushes.Length)], parent);
                        bInst.transform.position = new Vector3(bushPos.x, bushPos.y, 0f);
                        StripCollidersAndSetOrder(bInst, 4);
                        count++;
                    }
                }

                if (flowers.Count > 0 && rng.NextDouble() < 0.30)
                {
                    Vector2 fPos = pos + new Vector2((float)(rng.NextDouble() * 1.6 - 0.8), -1.05f);
                    Vector2Int fCell = new Vector2Int(Mathf.FloorToInt(fPos.x), Mathf.FloorToInt(fPos.y));
                    if (!IsInsidePlayableMargin(fPos.x, fPos.y) && !riverCells.Contains(fCell) && !cliffCells.Contains(fCell))
                    {
                        CreateSpriteProp($"BorderFlower_{count}", flowers[rng.Next(flowers.Count)], fPos, parent, 2, false, Vector2.zero, Vector2.zero);
                        count++;
                    }
                }
                else if (mushrooms.Length > 0 && rng.NextDouble() < 0.14)
                {
                    Vector2 mPos = pos + new Vector2((float)(rng.NextDouble() * 1.2 - 0.6), -0.95f);
                    Vector2Int mCell = new Vector2Int(Mathf.FloorToInt(mPos.x), Mathf.FloorToInt(mPos.y));
                    if (!IsInsidePlayableMargin(mPos.x, mPos.y) && !riverCells.Contains(mCell) && !cliffCells.Contains(mCell))
                    {
                        CreateSpriteProp($"BorderMushroom_{count}", mushrooms[rng.Next(mushrooms.Length)], mPos, parent, 2, false, Vector2.zero, Vector2.zero);
                        count++;
                    }
                }
                else if (landBoulders.Length > 0 && rng.NextDouble() < 0.08)
                {
                    Vector2 bPos = pos + new Vector2((float)(rng.NextDouble() * 1.4 - 0.7), -0.9f);
                    Vector2Int bCell = new Vector2Int(Mathf.FloorToInt(bPos.x), Mathf.FloorToInt(bPos.y));
                    if (!IsInsidePlayableMargin(bPos.x, bPos.y) && !riverCells.Contains(bCell) && !cliffCells.Contains(bCell))
                    {
                        CreateSpriteProp($"BorderBoulder_{count}", landBoulders[rng.Next(landBoulders.Length)], bPos, parent, 2, false, Vector2.zero, Vector2.zero);
                        count++;
                    }
                }
            }
        }
        return count;
    }

    private static bool IsInsidePlayableMargin(float x, float y)
    {
        float northMax = (x >= 31.5f && x <= 50.5f) ? 16.4f : 12.6f;
        return x >= -11.4f && x <= 48.8f && y >= -18.8f && y <= northMax;
    }

    private static void SpawnBorderTree(TreeOption opt, Vector2 worldPos, Transform parent)
    {
        if (opt.prefab != null)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(opt.prefab, parent);
            inst.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            StripCollidersAndSetOrder(inst, 4);
        }
        else if (opt.sprite != null)
        {
            CreateSpriteProp(opt.name, opt.sprite, worldPos, parent, sortingOrder: 4, addCollider: false, Vector2.zero, Vector2.zero);
        }
    }

    private static void StripCollidersAndSetOrder(GameObject go, int order)
    {
        foreach (Collider2D col in go.GetComponentsInChildren<Collider2D>(true))
        {
            UnityEngine.Object.DestroyImmediate(col);
        }
        foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            sr.sortingOrder = order;
        }
    }

    private static bool TryPlaceTreeOption(
        TreeOption opt, Vector2 worldPos, Transform parent,
        List<Vector2> placedTrees, List<Vector2> placedDecor,
        float minDist, bool allowWallOverlap = false)
    {
        if (!allowWallOverlap && IsBlockedByPlayableStructure(worldPos, isTree: true)) return false;
        if (TooClose(worldPos, placedTrees, minDist)) return false;
        if (TooClose(worldPos, placedDecor, 1.3f)) return false;

        if (opt.prefab != null)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(opt.prefab, parent);
            inst.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
        }
        else if (opt.sprite != null)
        {
            Vector2 colSize;
            Vector2 colOffset;
            if (opt.name == "Birch_Tree_1")
            {
                colSize = new Vector2(0.55f, 0.48f);
                colOffset = new Vector2(0f, -1.62f);
            }
            else if (opt.name == "Spruce_tree_1")
            {
                colSize = new Vector2(0.70f, 0.52f);
                colOffset = new Vector2(0f, -1.72f);
            }
            else
            {
                colSize = new Vector2(0.65f, 0.48f);
                colOffset = new Vector2(0f, opt.sprite.bounds.min.y + 0.70f);
            }
            CreateSpriteProp(opt.name, opt.sprite, worldPos, parent,
                sortingOrder: 4, addCollider: true, colliderSize: colSize, colliderOffset: colOffset);
        }
        else
        {
            return false;
        }

        placedTrees.Add(worldPos);
        return true;
    }

    private static bool TryPlacePlayablePrefab(
        GameObject prefab, Vector2 worldPos, Transform parent,
        List<Vector2> placedTrees, List<Vector2> placedDecor,
        float minDist, bool allowWallOverlap = false, Color? tint = null)
    {
        if (prefab == null) return false;
        if (!allowWallOverlap && IsBlockedByPlayableStructure(worldPos, isTree: false)) return false;
        if (TooClose(worldPos, placedTrees, 1.3f)) return false;
        if (TooClose(worldPos, placedDecor, minDist)) return false;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        inst.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
        if (tint.HasValue) ApplyTint(inst, tint.Value);
        placedDecor.Add(worldPos);
        return true;
    }

    private static int PlaceDecorSpriteSafe(
        string name, Sprite sprite, Vector2 worldPos, Transform parent,
        List<Vector2> placedDecor, bool addCollider, Vector2 colSize, bool allowWallOverlap = false, Color? tint = null, Vector2? colOffset = null)
    {
        if (sprite == null) return 0;
        if (!allowWallOverlap && IsBlockedByPlayableStructure(worldPos, isTree: false)) return 0;
        if (TooClose(worldPos, placedDecor, 0.85f)) return 0;

        CreateSpriteProp(name, sprite, worldPos, parent, sortingOrder: 3, addCollider: addCollider, colliderSize: colSize, colliderOffset: colOffset ?? Vector2.zero, tint: tint);
        placedDecor.Add(worldPos);
        return 1;
    }

    private static GameObject CreateSpriteProp(
        string name, Sprite sprite, Vector2 worldPos, Transform parent,
        int sortingOrder, bool addCollider, Vector2 colliderSize, Vector2 colliderOffset, Color? tint = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        if (tint.HasValue) sr.color = tint.Value;

        if (addCollider)
        {
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = colliderSize;
            col.offset = colliderOffset;
        }
        return go;
    }

    private static void ApplyTint(GameObject go, Color tint)
    {
        foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            sr.color = tint;
        }
    }

    private static bool IsBlockedByPlayableStructure(Vector2 p, bool isTree)
    {
        float pad = isTree ? 1.1f : 0.6f;

        // Farm + Fence: X=[-9.5..3.5], Y=[-4.5..8.5]
        if (p.x >= -9.5f - pad && p.x <= 3.5f + pad && p.y >= -4.5f - pad && p.y <= 8.5f + pad) return true;
        // Well: ~(5.5, 0.5)
        if (Vector2.Distance(p, new Vector2(5.5f, 0.5f)) < 2.0f + pad) return true;
        // House + Player spawn + HomeChest + Campfire: X=[8.5..16.2], Y=[-4.0..5.2]
        if (p.x >= 8.5f - pad && p.x <= 16.2f + pad && p.y >= -4.0f - pad && p.y <= 5.2f + pad) return true;
        // North-East Barn Lane (X=17..19, Y=-7..7) & Barn Yard (X=18..24.5, Y=5..11.5)
        if (isTree && p.x >= 16.5f - pad && p.x <= 19.5f + pad && p.y >= -7.0f && p.y <= 7.0f) return true;
        if (isTree && p.x >= 17.5f - pad && p.x <= 25.0f + pad && p.y >= 4.0f - pad && p.y <= 11.8f + pad) return true;
        // River & Bridges: X=[25..29.5]
        if (p.x >= 25.0f - pad && p.x <= 29.5f + pad && p.y >= -19.0f && p.y <= 13.0f) return true;
        // Main east-west road & Portal approach: X=[-6..44], Y=[-9.0..-6.0]
        if (p.x >= -6.0f && p.x <= 44.0f && p.y >= -9.0f - (isTree ? 0.8f : 0.3f) && p.y <= -6.0f + (isTree ? 0.8f : 0.3f)) return true;
        // Branch path to Lake dock: X=[8.8..11.2], Y=[-13.5..-8.5]
        if (p.x >= 8.8f - pad && p.x <= 11.2f + pad && p.y >= -13.5f - pad && p.y <= -8.5f + pad) return true;
        // Picnic Blanket & Spur: X=[12.8..16.5], Y=[-13.2..-8.5]
        if (p.x >= 12.8f - pad && p.x <= 16.5f + pad && p.y >= -13.2f - pad && p.y <= -8.5f + pad) return true;
        // Lake & Dock: X=[-4.5..9.8], Y=[-17.5..-9.5]
        if (p.x >= -4.5f - pad && p.x <= 9.8f + pad && p.y >= -17.5f - pad && p.y <= -9.5f + pad) return true;
        // Octagonal Portal Glade & EnterSpace: X=[36.5..44.0], Y=[-11.0..-5.5]
        if (p.x >= 36.5f - pad && p.x <= 44.0f + pad && p.y >= -11.0f - pad && p.y <= -5.5f + pad) return true;
        // Pilgrimage Path north from Portal to Carved Stairs: X=[38.5..42.5], Y=[-6.0..2.0]
        if (p.x >= 38.5f - pad && p.x <= 42.5f + pad && p.y >= -6.0f - pad && p.y <= 2.0f + pad) return true;
        // Scenic Riverside Path from Wooden Bridge to Offering Stairs: X=[29.5..39.5], Y=[-0.2..6.0]
        if (p.x >= 29.5f - pad && p.x <= 39.5f + pad && p.y >= -0.2f - pad && p.y <= 2.2f + pad) return true;
        if (p.x >= 29.5f - pad && p.x <= 32.2f + pad && p.y >= 0.0f - pad && p.y <= 6.0f + pad) return true;
        // Elevated Offering Terrace & Cliff: X=[32.0..48.5], Y=[2.0..15.8]
        if (p.x >= 32.0f - pad && p.x <= 48.5f + pad && p.y >= 2.0f - pad && p.y <= 15.8f + pad) return true;

        return false;
    }

    private static bool TooClose(Vector2 pos, List<Vector2> others, float minDist)
    {
        float minSq = minDist * minDist;
        for (int i = 0; i < others.Count; i++)
        {
            if ((pos - others[i]).sqrMagnitude < minSq) return true;
        }
        return false;
    }

    private static void BuildPlayableBoundsAndWaterColliders(Transform parent)
    {
        // Outer Cliff & Forest Boundaries
        CreateBoxBound(parent, "Bound_West", new Vector2(-11.8f, 0f), new Vector2(2f, 52f));
        CreateBoxBound(parent, "Bound_East", new Vector2(49.8f, 0f), new Vector2(2f, 52f));
        CreateBoxBound(parent, "Bound_South", new Vector2(20f, -19.5f), new Vector2(80f, 2f));
        CreateBoxBound(parent, "Bound_North_Valley", new Vector2(10.0f, 13.0f), new Vector2(44.0f, 2f));
        CreateBoxBound(parent, "Bound_North_Step", new Vector2(32.5f, 14.2f), new Vector2(1.0f, 4.4f));
        CreateBoxBound(parent, "Bound_North_Sanctuary", new Vector2(41.25f, 16.8f), new Vector2(17.5f, 2f));

        // Snug 5-box Lake colliders (wooden dock X=[7..9], Y=[-14..-12] stays 100% walkable!)
        CreateBoxBound(parent, "Bound_Lake_MainWest", new Vector2(1.65f, -13.10f), new Vector2(10.7f, 4.8f));
        CreateBoxBound(parent, "Bound_Lake_North", new Vector2(2.00f, -10.15f), new Vector2(7.6f, 1.3f));
        CreateBoxBound(parent, "Bound_Lake_NorthEast", new Vector2(7.80f, -11.00f), new Vector2(3.8f, 1.5f));
        CreateBoxBound(parent, "Bound_Lake_SouthEast", new Vector2(5.90f, -15.35f), new Vector2(7.6f, 2.7f));
        CreateBoxBound(parent, "Bound_Lake_SouthWest", new Vector2(-0.20f, -15.45f), new Vector2(5.6f, 1.1f));

        // Snug 5-segment River colliders (leaving BOTH Wooden Footbridge Y=[4..6] & Grand Stone Bridge Y=[-9..-5.6] walkable!)
        CreateBoxBound(parent, "Bound_River_Spring", new Vector2(27.5f, 11.4f), new Vector2(4.6f, 2.8f));
        CreateBoxBound(parent, "Bound_River_North", new Vector2(27.5f, 8.1f), new Vector2(2.8f, 4.2f));
        CreateBoxBound(parent, "Bound_River_Mid", new Vector2(27.5f, -1.0f), new Vector2(2.8f, 9.2f));
        CreateBoxBound(parent, "Bound_River_South", new Vector2(27.5f, -11.5f), new Vector2(2.8f, 4.6f));
        CreateBoxBound(parent, "Bound_River_Estuary", new Vector2(27.5f, -16.25f), new Vector2(4.6f, 5.7f));

        // Barn Fence Colliders (X=17..24, Y=6..12, leaving open gate X=20..22, Y=6)
        CreateBoxBound(parent, "Bound_BarnFence_N", new Vector2(21.0f, 12.5f), new Vector2(8.0f, 0.8f));
        CreateBoxBound(parent, "Bound_BarnFence_W", new Vector2(17.5f, 9.5f), new Vector2(0.8f, 6.6f));
        CreateBoxBound(parent, "Bound_BarnFence_E", new Vector2(24.5f, 9.5f), new Vector2(0.8f, 6.6f));
        CreateBoxBound(parent, "Bound_BarnFence_SW", new Vector2(18.5f, 6.5f), new Vector2(2.8f, 0.8f));
        CreateBoxBound(parent, "Bound_BarnFence_SE", new Vector2(24.0f, 6.5f), new Vector2(1.8f, 0.8f));

        // Elevated Offering Cliff Terrace Colliders (leaving Carved Stone Stairs X=[38.9..42.1], Y=[2..6] 100% open!)
        CreateBoxBound(parent, "Bound_OfferingCliff_SW", new Vector2(35.4f, 4.0f), new Vector2(6.8f, 3.6f));
        CreateBoxBound(parent, "Bound_OfferingCliff_SE", new Vector2(45.6f, 4.0f), new Vector2(6.8f, 3.6f));
        CreateBoxBound(parent, "Bound_OfferingCliff_W", new Vector2(32.3f, 10.8f), new Vector2(1.0f, 10.6f));

        // Two Sacred Reflecting Pools on the Offering Terrace
        CreateBoxBound(parent, "Bound_Pool_West", new Vector2(35.5f, 10.0f), new Vector2(2.8f, 3.8f));
        CreateBoxBound(parent, "Bound_Pool_East", new Vector2(45.5f, 10.0f), new Vector2(2.8f, 3.8f));
    }

    private static void CreateBoxBound(Transform parent, string name, Vector2 worldCenter, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(worldCenter.x, worldCenter.y, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = false;
        col.size = size;
    }

    private static Tilemap GetOrRecreateTilemap(Transform mapRoot, string name, int sortingOrder)
    {
        Transform existing = mapRoot.Find(name);
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }
        var go = new GameObject(name);
        go.transform.SetParent(mapRoot, false);
        go.transform.localPosition = Vector3.zero;
        var tm = go.AddComponent<Tilemap>();
        var tmr = go.AddComponent<TilemapRenderer>();
        tmr.sortingOrder = sortingOrder;
        return tm;
    }

    private static void CaptureOverview(string outputPath, Vector3 center, float orthoSize, int width, int height)
    {
        var camGO = new GameObject("__TempOverviewCam__");
        camGO.hideFlags = HideFlags.HideAndDontSave;
        camGO.transform.position = center;

        var cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.19215687f, 0.3019608f, 0.4745098f, 1f);
        cam.cullingMask = ~LayerMask.GetMask("UI");
        cam.transparencySortMode = TransparencySortMode.CustomAxis;
        cam.transparencySortAxis = new Vector3(0, 1, 0);

        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var prevRT = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();

        File.WriteAllBytes(outputPath, tex.EncodeToPNG());
        Debug.Log($"[BuildBaseMapEditor] Captured screenshot: {outputPath}");

        cam.targetTexture = null;
        RenderTexture.active = prevRT;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(camGO);
    }

    private static void AuditAllHitboxes(Scene scene, Transform autoDecor, Transform autoTrees, Tilemap lakeTM, Tilemap riverTM)
    {
        int checkedCount = 0;
        int outOfBoundsCount = 0;
        var autoPropCols = new List<Collider2D>();

        void CheckGroup(Transform group)
        {
            if (group == null) return;
            foreach (Collider2D col in group.GetComponentsInChildren<Collider2D>(false))
            {
                if (!col.isTrigger) autoPropCols.Add(col);
                var sr = col.GetComponent<SpriteRenderer>();
                if (sr == null) continue;
                checkedCount++;
                Bounds cb = col.bounds;
                Bounds sb = sr.bounds;
                if (cb.min.x < sb.min.x - 0.05f || cb.max.x > sb.max.x + 0.05f ||
                    cb.min.y < sb.min.y - 0.05f || cb.max.y > sb.max.y + 0.05f)
                {
                    outOfBoundsCount++;
                    Debug.LogError($"[HitboxAudit] OUT_OF_SPRITE '{col.gameObject.name}' colBounds={cb} spriteBounds={sb}");
                }
            }
        }

        CheckGroup(autoDecor);
        CheckGroup(autoTrees);
        Debug.Log($"[HitboxAudit] Checked {checkedCount} AutoMap prop/tree colliders against SpriteRenderer bounds -> outOfBounds={outOfBoundsCount}");

        int propOverlaps = 0;
        for (int i = 0; i < autoPropCols.Count; i++)
        {
            Bounds a = autoPropCols[i].bounds;
            for (int j = i + 1; j < autoPropCols.Count; j++)
            {
                Bounds b = autoPropCols[j].bounds;
                if (a.min.x < b.max.x && a.max.x > b.min.x && a.min.y < b.max.y && a.max.y > b.min.y)
                {
                    propOverlaps++;
                    Debug.LogError($"[OverlapAudit] OVERLAP '{autoPropCols[i].gameObject.name}' ({a}) <-> '{autoPropCols[j].gameObject.name}' ({b})");
                }
            }
        }
        Debug.Log($"[OverlapAudit] propOverlaps={propOverlaps}");

        bool IsSolidAt(Vector2 pt)
        {
            foreach (Collider2D h in Physics2D.OverlapPointAll(pt))
            {
                if (h != null && h.enabled && !h.isTrigger) return true;
            }
            return false;
        }

        int uncoveredLake = 0;
        if (lakeTM != null)
        {
            foreach (Vector3Int c in lakeTM.cellBounds.allPositionsWithin)
            {
                if (!lakeTM.HasTile(c)) continue;
                if (c.x >= 7 && c.x <= 9 && c.y >= -14 && c.y <= -12) continue; // Wooden dock
                bool isInterior = lakeTM.HasTile(c + Vector3Int.up) && lakeTM.HasTile(c + Vector3Int.down) &&
                                  lakeTM.HasTile(c + Vector3Int.left) && lakeTM.HasTile(c + Vector3Int.right);
                if (!isInterior) continue;
                Vector2 center = (Vector2)lakeTM.GetCellCenterWorld(c);
                if (!IsSolidAt(center))
                {
                    uncoveredLake++;
                    Debug.LogError($"[WaterAudit] Uncovered interior Lake tile {c} world={center}");
                }
            }
        }

        int uncoveredRiver = 0;
        if (riverTM != null)
        {
            foreach (Vector3Int c in riverTM.cellBounds.allPositionsWithin)
            {
                if (!riverTM.HasTile(c) || c.y < -18) continue;
                if (c.x >= 25 && c.x <= 29 && ((c.y >= 4 && c.y <= 5) || (c.y >= -9 && c.y <= -6))) continue; // Bridges
                Vector2 center = (Vector2)riverTM.GetCellCenterWorld(c);
                if (!IsSolidAt(center))
                {
                    uncoveredRiver++;
                    Debug.LogError($"[WaterAudit] Uncovered River/Pool tile {c} world={center}");
                }
            }
        }
        Debug.Log($"[WaterAudit] uncoveredLake={uncoveredLake}, uncoveredRiver={uncoveredRiver}");

        var walkCheckpoints = new (string label, Vector2 pt)[]
        {
            ("Player spawn",       new Vector2(12.0f, 0.5f)),
            ("House door",         new Vector2(12.2f, 1.0f)),
            ("Well front",         new Vector2(5.5f, -0.4f)),
            ("Lake dock entry",    new Vector2(9.4f, -12.8f)),
            ("Lake dock",          new Vector2(8.0f, -13.0f)),
            ("Lake dock tip",      new Vector2(7.5f, -12.8f)),
            ("Barn gate",          new Vector2(21.0f, 6.5f)),
            ("Barn interior",      new Vector2(21.0f, 7.0f)),
            ("Campfire walkway",   new Vector2(14.5f, -4.5f)),
            ("Wooden Bridge",      new Vector2(27.5f, 4.7f)),
            ("Stone Bridge",       new Vector2(27.5f, -7.5f)),
            ("Portal center",      new Vector2(40.5f, -7.8f)),
            ("Portal EnterSpace",  new Vector2(40.5f, -6.3f)),
            ("Pilgrimage path",    new Vector2(40.5f, -2.0f)),
            ("Offering stairs",    new Vector2(40.5f, 3.8f)),
            ("Offering dais front",new Vector2(40.5f, 9.5f)),
        };

        foreach (var wp in walkCheckpoints)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(wp.pt, 0.18f);
            var blockers = new List<string>();
            foreach (Collider2D h in hits)
            {
                if (h == null || !h.enabled || h.isTrigger) continue;
                if (h.gameObject.name == "Player") continue;
                blockers.Add(h.gameObject.name);
            }
            if (blockers.Count == 0)
                Debug.Log($"[WalkCheck] [OK] {wp.label} ({wp.pt.x:F1},{wp.pt.y:F1}) clear");
            else
                Debug.LogError($"[WalkCheck] [BLOCKED] {wp.label} ({wp.pt.x:F1},{wp.pt.y:F1}) by {string.Join(", ", blockers)}");
        }
    }

    private static void CaptureHitboxOverlay(string outputPath, Vector3 center, float orthoSize, int width, int height)
    {
        var camGO = new GameObject("__TempHitboxCam__");
        camGO.hideFlags = HideFlags.HideAndDontSave;
        camGO.transform.position = center;

        var cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.19215687f, 0.3019608f, 0.4745098f, 1f);
        cam.cullingMask = ~LayerMask.GetMask("UI");
        cam.transparencySortMode = TransparencySortMode.CustomAxis;
        cam.transparencySortAxis = new Vector3(0, 1, 0);

        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var prevRT = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);

        void DrawRectOutline(int x0, int y0, int x1, int y1, Color col, int thickness)
        {
            for (int t = 0; t < thickness; t++)
            {
                int lx = Mathf.Clamp(x0 + t, 0, width - 1);
                int rx = Mathf.Clamp(x1 - t, 0, width - 1);
                int by = Mathf.Clamp(y0 + t, 0, height - 1);
                int ty = Mathf.Clamp(y1 - t, 0, height - 1);
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(width - 1, x1); x++)
                {
                    tex.SetPixel(x, by, col);
                    tex.SetPixel(x, ty, col);
                }
                for (int y = Mathf.Max(0, y0); y <= Mathf.Min(height - 1, y1); y++)
                {
                    tex.SetPixel(lx, y, col);
                    tex.SetPixel(rx, y, col);
                }
            }
        }

        Color solidColor = new Color(0.25f, 1.0f, 0.2f, 1f);
        Color boundColor = new Color(0.15f, 0.9f, 1.0f, 1f);
        Color triggerColor = new Color(1.0f, 0.92f, 0.15f, 1f);

        Collider2D[] allCols = UnityEngine.Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Collider2D col in allCols)
        {
            if (!col.enabled) continue;
            Bounds b = col.bounds;
            if (b.size.sqrMagnitude < 0.0001f) continue;

            Vector3 pMin = cam.WorldToScreenPoint(b.min);
            Vector3 pMax = cam.WorldToScreenPoint(b.max);
            if (pMax.x < 0 || pMin.x >= width || pMax.y < 0 || pMin.y >= height) continue;

            Color c = col.isTrigger ? triggerColor
                : (col.transform.parent != null && col.transform.parent.name == "AutoMap_Bounds") ? boundColor
                : solidColor;

            DrawRectOutline(
                Mathf.RoundToInt(pMin.x), Mathf.RoundToInt(pMin.y),
                Mathf.RoundToInt(pMax.x), Mathf.RoundToInt(pMax.y),
                c, thickness: 2);
        }

        tex.Apply();

        // Draw CameraController bounds in magenta if enabled
        CameraController camCtrl = UnityEngine.Object.FindFirstObjectByType<CameraController>();
        if (camCtrl != null && camCtrl.useBounds)
        {
            Vector3 cbMin = cam.WorldToScreenPoint(new Vector3(camCtrl.boundsMin.x, camCtrl.boundsMin.y, 0f));
            Vector3 cbMax = cam.WorldToScreenPoint(new Vector3(camCtrl.boundsMax.x, camCtrl.boundsMax.y, 0f));
            DrawRectOutline(
                Mathf.RoundToInt(cbMin.x), Mathf.RoundToInt(cbMin.y),
                Mathf.RoundToInt(cbMax.x), Mathf.RoundToInt(cbMax.y),
                Color.magenta, thickness: 3);
            tex.Apply();
        }

        File.WriteAllBytes(outputPath, tex.EncodeToPNG());
        Debug.Log($"[BuildBaseMapEditor] Captured hitbox overlay: {outputPath}");

        cam.targetTexture = null;
        RenderTexture.active = prevRT;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(camGO);
    }

    private static List<TileBase> CollectHoaTiles(Tilemap hoaTM)
    {
        var seen = new HashSet<TileBase>();
        var result = new List<TileBase>();
        BoundsInt b = hoaTM.cellBounds;
        foreach (Vector3Int pos in b.allPositionsWithin)
        {
            TileBase t = hoaTM.GetTile(pos);
            if (t != null && seen.Add(t)) result.Add(t);
        }
        if (result.Count == 0)
        {
            for (int i = 0; i <= 5; i++)
            {
                TileBase t = LoadAsset<TileBase>($"{CainosTexDir}/Outdoor_Decor_{i}.asset");
                if (t != null && seen.Add(t)) result.Add(t);
            }
        }
        return result;
    }

    private static Sprite LoadSubSprite(string sheetPath, string spriteName)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
        foreach (var a in assets)
        {
            if (a is Sprite s && s.name == spriteName) return s;
        }
        Debug.LogWarning($"[BuildBaseMapEditor] Sub-sprite '{spriteName}' not found in '{sheetPath}'.");
        return null;
    }

    private static Dictionary<string, Sprite> LoadAllSubSprites(string sheetPath)
    {
        var dict = new Dictionary<string, Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
        {
            if (a is Sprite s) dict[s.name] = s;
        }
        return dict;
    }

    private static Sprite[] GetSprites(Dictionary<string, Sprite> dict, params string[] names)
    {
        var list = new List<Sprite>();
        foreach (string n in names)
        {
            if (dict.TryGetValue(n, out Sprite s)) list.Add(s);
        }
        return list.ToArray();
    }

    private static List<Sprite> LoadUnpottedFlowerSprites(string sheetPath)
    {
        var result = new List<Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
        {
            if (a is Sprite s && s.rect.x < 80f) result.Add(s);
        }
        return result;
    }

    private static Sprite GetTileSprite(string tileAssetPath)
    {
        Tile t = AssetDatabase.LoadAssetAtPath<Tile>(tileAssetPath);
        if (t != null && t.sprite != null) return t.sprite;
        Debug.LogWarning($"[BuildBaseMapEditor] Could not extract Sprite from Tile '{tileAssetPath}'.");
        return null;
    }

    private static Sprite[] LoadTileSprites(string dir, string prefix, int startIdx, int endIdx)
    {
        var list = new List<Sprite>();
        for (int i = startIdx; i <= endIdx; i++)
        {
            Sprite s = GetTileSprite($"{dir}/{prefix}{i}.asset");
            if (s != null) list.Add(s);
        }
        return list.ToArray();
    }

    private static List<Vector2> CollectChildWorldPositions(Transform parent, string skipName)
    {
        var result = new List<Vector2>();
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (!child.gameObject.activeSelf || child.name == skipName) continue;
            result.Add(child.position);
        }
        return result;
    }

    private static Transform RecreateChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero;
        return go.transform;
    }

    private static GameObject FindRootObject(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.name == name) return go;
        }
        return null;
    }

    private static Tilemap GetTilemap(Transform root, string relativePath)
    {
        Transform t = root.Find(relativePath);
        return t != null ? t.GetComponent<Tilemap>() : null;
    }

    private static T LoadAsset<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            Debug.LogWarning($"[BuildBaseMapEditor] Missing asset at path: {path}");
        }
        return asset;
    }
}
#endif
