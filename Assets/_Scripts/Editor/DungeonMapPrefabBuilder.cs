#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Builds 6 real Kenmi 16x16 Top-Down Dungeon Map Layout Prefabs under
/// Assets/_Assets/_Prefabs/DungeonMaps/ using Unity Tilemaps, Wall Colliders,
/// and DungeonSpawnMarker placements.
/// </summary>
[InitializeOnLoad]
public static class DungeonMapPrefabBuilder
{
    private const string MapsFolder = "Assets/_Assets/_Prefabs/DungeonMaps";
    private const string TilesFolder = "Assets/_Assets/_Prefabs/DungeonMaps/Tiles";

    private const string CaveFloorMidPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cave/Cave_Floor_Middle.png";
    private const string CaveWallsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cave/Cave_Walls.png";
    private const string CaveFloorPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cave/Cave_Floor.png";
    private const string GrassMidPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Grass/Grass_1_Middle.png";
    private const string WaterMidPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Water/Water_Middle.png";
    private const string StoneFloorPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Walls/Stone_Floor_1.png";
    private const string CaveDecorPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Outdoor decoration/Cave_Decorations.png";

    static DungeonMapPrefabBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), MapsFolder, "MapLayout_Exploration_A.prefab")) ||
                !File.Exists(Path.Combine(Directory.GetCurrentDirectory(), MapsFolder, "MapLayout_EcosystemFarm.prefab")))
            {
                BuildAllMapPrefabs();
            }
        };
    }

    [MenuItem("Tools/Rebuild/Generate Dungeon Map Prefabs")]
    public static void BuildAllMapPrefabs()
    {
        EnsureFolder(MapsFolder);
        EnsureFolder(TilesFolder);

        TileBase caveFloorTile = CreateTile("Tile_CaveFloor", LoadFirstSprite(CaveFloorMidPath) ?? LoadFirstSprite(CaveFloorPath));
        TileBase stoneFloorTile = CreateTile("Tile_StoneFloor", LoadFirstSprite(StoneFloorPath) ?? LoadFirstSprite(CaveFloorMidPath));
        TileBase grassFloorTile = CreateTile("Tile_GrassFloor", LoadFirstSprite(GrassMidPath) ?? LoadFirstSprite(CaveFloorMidPath));
        TileBase wallTile = CreateTile("Tile_CaveWall", PickSprite(CaveWallsPath, "Cave_Walls_1") ?? LoadFirstSprite(CaveWallsPath), Tile.ColliderType.Grid);
        TileBase waterTile = CreateTile("Tile_Water", LoadFirstSprite(WaterMidPath), Tile.ColliderType.Grid);
        TileBase decorTile = CreateTile("Tile_CaveDecor", PickSprite(CaveDecorPath, "Cave_Decorations_0") ?? LoadFirstSprite(CaveDecorPath), Tile.ColliderType.None);

        BuildExplorationA(caveFloorTile, wallTile, waterTile, decorTile);
        BuildExplorationB(stoneFloorTile, wallTile, waterTile, decorTile);
        BuildEventSanctuary(stoneFloorTile, wallTile, decorTile);
        BuildMineCavern(caveFloorTile, wallTile, decorTile);
        BuildEcosystemFarm(grassFloorTile, caveFloorTile, wallTile, waterTile);
        BuildBossArena(stoneFloorTile, wallTile, decorTile);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        RuntimeAssetRegistryBuilder.RebuildRegistry();

        Debug.Log("[DungeonMapPrefabBuilder] Built all 6 Top-Down Dungeon Map Layout Prefabs in " + MapsFolder);
    }

    private static void BuildExplorationA(TileBase floorTile, TileBase wallTile, TileBase waterTile, TileBase decorTile)
    {
        // 28x22 multi-chamber layout: West entrance -> Central room -> North wing -> South ore pocket -> East exit
        int w = 28, h = 22;
        int[,] grid = CreateWalledGrid(w, h);
        // Inner dividing walls with doorways
        CarveWallV(grid, 9, 2, 7);
        CarveWallV(grid, 9, 13, 19);
        CarveWallH(grid, 14, 10, 17); // North wing divider with gap at x=13..15
        grid[13, 14] = 0; grid[14, 14] = 0; grid[15, 14] = 0;
        CarveWallV(grid, 19, 3, 8);
        CarveWallV(grid, 19, 14, 18);

        var ctx = CreateLayoutRoot("MapLayout_Exploration_A", MapLayoutCategory.ExplorationA, w, h);
        PaintGrid(ctx, grid, w, h, floorTile, wallTile, waterTile);
        SprinkleDecor(ctx.decorTilemap, grid, w, h, decorTile, 0.05f);

        AddMarker(ctx.markersRoot, DungeonMarkerType.PlayerSpawn, grid, w, h, 3, 11);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EntrancePortal, grid, w, h, 2, 11);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ExitPortal, grid, w, h, 25, 11);

        // Enemies in central & east rooms
        AddMarker(ctx.markersRoot, DungeonMarkerType.EnemyPatrol, grid, w, h, 13, 11);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EnemyPatrol, grid, w, h, 16, 6);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EnemyPatrol, grid, w, h, 22, 14);
        AddMarker(ctx.markersRoot, DungeonMarkerType.BossSpawn, grid, w, h, 22, 11);

        // Ores & Chests
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 4, 4);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 6, 3);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 14, 3);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 24, 4);
        AddMarker(ctx.markersRoot, DungeonMarkerType.TreasureChest, grid, w, h, 24, 18);

        SavePrefab(ctx.root, "MapLayout_Exploration_A");
    }

    private static void BuildExplorationB(TileBase floorTile, TileBase wallTile, TileBase waterTile, TileBase decorTile)
    {
        // 30x24 grand hall with 4 stone pillars and side alcoves
        int w = 30, h = 24;
        int[,] grid = CreateWalledGrid(w, h);
        // 4 pillars in central hall
        PaintRect(grid, 11, 8, 2, 2, 1);
        PaintRect(grid, 17, 8, 2, 2, 1);
        PaintRect(grid, 11, 14, 2, 2, 1);
        PaintRect(grid, 17, 14, 2, 2, 1);
        // Side alcove walls
        CarveWallH(grid, 6, 3, 8);
        CarveWallH(grid, 17, 21, 26);

        var ctx = CreateLayoutRoot("MapLayout_Exploration_B", MapLayoutCategory.ExplorationB, w, h);
        PaintGrid(ctx, grid, w, h, floorTile, wallTile, waterTile);
        SprinkleDecor(ctx.decorTilemap, grid, w, h, decorTile, 0.05f);

        AddMarker(ctx.markersRoot, DungeonMarkerType.PlayerSpawn, grid, w, h, 4, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EntrancePortal, grid, w, h, 2, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ExitPortal, grid, w, h, 27, 12);

        AddMarker(ctx.markersRoot, DungeonMarkerType.EnemyPatrol, grid, w, h, 14, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EnemyPatrol, grid, w, h, 14, 5);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EnemyPatrol, grid, w, h, 23, 8);
        AddMarker(ctx.markersRoot, DungeonMarkerType.BossSpawn, grid, w, h, 23, 12);

        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 5, 3);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 24, 20);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 15, 20);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceTree, grid, w, h, 5, 20);
        AddMarker(ctx.markersRoot, DungeonMarkerType.TreasureChest, grid, w, h, 25, 3);

        SavePrefab(ctx.root, "MapLayout_Exploration_B");
    }

    private static void BuildEventSanctuary(TileBase floorTile, TileBase wallTile, TileBase decorTile)
    {
        // Multi-zone 28x22 Sanctuary matching DungeonGridGenerator.GenerateSanctuary
        int w = 28, h = 22;
        int[,] grid = new int[w, h];
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) grid[x, y] = 1;

        PaintRect(grid, 2, 7, 5, 8, 0);
        PaintRect(grid, 7, 9, 2, 4, 0);
        PaintRect(grid, 9, 4, 11, 14, 0);
        PaintRect(grid, 12, 2, 5, 2, 0);
        PaintRect(grid, 12, 18, 5, 2, 0);
        PaintRect(grid, 20, 9, 2, 4, 0);
        PaintRect(grid, 22, 7, 4, 8, 0);

        grid[10, 5] = 1; grid[18, 5] = 1; grid[10, 16] = 1; grid[18, 16] = 1;

        var ctx = CreateLayoutRoot("MapLayout_EventSanctuary", MapLayoutCategory.EventSanctuary, w, h);
        PaintGrid(ctx, grid, w, h, floorTile, wallTile, null);
        SprinkleDecor(ctx.decorTilemap, grid, w, h, decorTile, 0.03f);

        AddMarker(ctx.markersRoot, DungeonMarkerType.PlayerSpawn, grid, w, h, 5, 11);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EntrancePortal, grid, w, h, 3, 11);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ExitPortal, grid, w, h, 24, 11);
        AddMarker(ctx.markersRoot, DungeonMarkerType.MerchantNPC, grid, w, h, 14, 18);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EventAltar, grid, w, h, 14, 3);
        AddMarker(ctx.markersRoot, DungeonMarkerType.Campfire, grid, w, h, 14, 11);
        AddMarker(ctx.markersRoot, DungeonMarkerType.TreasureChest, grid, w, h, 24, 8);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 24, 13);
        AddMarker(ctx.markersRoot, DungeonMarkerType.LandmarkProp, grid, w, h, 12, 17, 2);
        AddMarker(ctx.markersRoot, DungeonMarkerType.LandmarkProp, grid, w, h, 16, 17, 2);

        SavePrefab(ctx.root, "MapLayout_EventSanctuary");
    }

    private static void BuildMineCavern(TileBase floorTile, TileBase wallTile, TileBase decorTile)
    {
        int w = 28, h = 24;
        int[,] grid = CreateWalledGrid(w, h);
        PaintRect(grid, 8, 10, 2, 4, 1);
        PaintRect(grid, 18, 10, 2, 4, 1);

        var ctx = CreateLayoutRoot("MapLayout_MineCavern", MapLayoutCategory.MineCavern, w, h);
        PaintGrid(ctx, grid, w, h, floorTile, wallTile, null);
        SprinkleDecor(ctx.decorTilemap, grid, w, h, decorTile, 0.06f);

        AddMarker(ctx.markersRoot, DungeonMarkerType.PlayerSpawn, grid, w, h, 4, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EntrancePortal, grid, w, h, 2, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.MineDescent, grid, w, h, 25, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ExitPortal, grid, w, h, 14, 21);

        // Rich ore pockets all around the mine
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 5, 19);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 9, 20);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 19, 20);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 23, 19);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 5, 4);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 11, 4);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 17, 4);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 23, 4);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 14, 16);

        // Mine defenders (spawned when depth >= 1)
        AddMarker(ctx.markersRoot, DungeonMarkerType.EnemyPatrol, grid, w, h, 14, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EnemyPatrol, grid, w, h, 21, 17);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EnemyPatrol, grid, w, h, 21, 7);

        SavePrefab(ctx.root, "MapLayout_MineCavern");
    }

    private static void BuildEcosystemFarm(TileBase grassTile, TileBase stoneTile, TileBase wallTile, TileBase waterTile)
    {
        // Multi-zone 32x26 EcoFarm preserving world (-4.5..-1.5, -1.5..1.5) for all 16 FarmPlots
        int w = 32, h = 26;
        int[,] grid = new int[w, h];
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) grid[x, y] = 1;

        PaintRect(grid, 2, 10, 7, 9, 0);
        PaintRect(grid, 9, 8, 9, 10, 0);
        PaintRect(grid, 18, 3, 12, 10, 0);
        PaintRect(grid, 15, 16, 15, 8, 0);
        PaintRect(grid, 26, 11, 4, 7, 0);

        for (int x = 21; x <= 25; x++)
        {
            for (int y = 4; y <= 7; y++)
            {
                if ((x == 21 || x == 25) && (y == 4 || y == 7)) continue;
                grid[x, y] = 2;
            }
        }

        var ctx = CreateLayoutRoot("MapLayout_EcosystemFarm", MapLayoutCategory.EcosystemFarm, w, h);
        PaintGrid(ctx, grid, w, h, grassTile, wallTile, waterTile);

        AddMarker(ctx.markersRoot, DungeonMarkerType.PlayerSpawn, grid, w, h, 5, 13);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EntrancePortal, grid, w, h, 3, 13);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ExitPortal, grid, w, h, 28, 21);
        AddMarker(ctx.markersRoot, DungeonMarkerType.Campfire, grid, w, h, 5, 17);
        AddMarker(ctx.markersRoot, DungeonMarkerType.WaterSource, grid, w, h, 23, 6);
        AddMarker(ctx.markersRoot, DungeonMarkerType.LandmarkProp, grid, w, h, 10, 16, 2);
        AddMarker(ctx.markersRoot, DungeonMarkerType.LandmarkProp, grid, w, h, 15, 16, 2);

        for (int x = 11; x <= 14; x++)
        {
            for (int y = 11; y <= 14; y++)
            {
                AddMarker(ctx.markersRoot, DungeonMarkerType.FarmPlot, grid, w, h, x, y);
            }
        }

        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceTree, grid, w, h, 4, 11);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceTree, grid, w, h, 17, 21);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceTree, grid, w, h, 22, 22);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 28, 13);
        AddMarker(ctx.markersRoot, DungeonMarkerType.TreasureChest, grid, w, h, 28, 5);

        SavePrefab(ctx.root, "MapLayout_EcosystemFarm");
    }

    private static void BuildBossArena(TileBase floorTile, TileBase wallTile, TileBase decorTile)
    {
        // Multi-zone 34x24 Boss Arena: Vantage Antechamber -> Grand Boss Hall -> East Reward Vault
        int w = 34, h = 24;
        int[,] grid = new int[w, h];
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) grid[x, y] = 1;

        PaintRect(grid, 2, 7, 6, 10, 0);
        PaintRect(grid, 8, 10, 2, 4, 0);
        PaintRect(grid, 10, 2, 17, 20, 0);
        PaintRect(grid, 27, 10, 2, 4, 0);
        PaintRect(grid, 29, 7, 3, 10, 0);

        PaintRect(grid, 13, 5, 2, 2, 1);
        PaintRect(grid, 13, 17, 2, 2, 1);
        PaintRect(grid, 21, 5, 2, 2, 1);
        PaintRect(grid, 21, 17, 2, 2, 1);

        var ctx = CreateLayoutRoot("MapLayout_BossArena", MapLayoutCategory.BossArena, w, h);
        PaintGrid(ctx, grid, w, h, floorTile, wallTile, null);
        SprinkleDecor(ctx.decorTilemap, grid, w, h, decorTile, 0.04f);

        AddMarker(ctx.markersRoot, DungeonMarkerType.PlayerSpawn, grid, w, h, 5, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.EntrancePortal, grid, w, h, 3, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.BossSpawn, grid, w, h, 20, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ExitPortal, grid, w, h, 30, 12);
        AddMarker(ctx.markersRoot, DungeonMarkerType.TreasureChest, grid, w, h, 30, 15);
        AddMarker(ctx.markersRoot, DungeonMarkerType.ResourceOre, grid, w, h, 30, 8);
        AddMarker(ctx.markersRoot, DungeonMarkerType.LandmarkProp, grid, w, h, 6, 15, 4);
        AddMarker(ctx.markersRoot, DungeonMarkerType.LandmarkProp, grid, w, h, 11, 4, 2);
        AddMarker(ctx.markersRoot, DungeonMarkerType.LandmarkProp, grid, w, h, 11, 19, 2);

        SavePrefab(ctx.root, "MapLayout_BossArena");
    }

    private struct LayoutContext
    {
        public GameObject root;
        public DungeonMapLayout layout;
        public Tilemap floorTilemap;
        public Tilemap wallTilemap;
        public Tilemap waterTilemap;
        public Tilemap decorTilemap;
        public Transform markersRoot;
    }

    private static LayoutContext CreateLayoutRoot(string name, MapLayoutCategory category, int w, int h)
    {
        GameObject root = new GameObject(name);
        Grid grid = root.AddComponent<Grid>();
        grid.cellSize = Vector3.one;

        Tilemap floorTM = CreateTilemapChild(root.transform, "FloorTilemap", -10, addCollider: false);
        Tilemap waterTM = CreateTilemapChild(root.transform, "WaterTilemap", -8, addCollider: true);
        Tilemap decorTM = CreateTilemapChild(root.transform, "DecorTilemap", -6, addCollider: false);
        Tilemap wallTM = CreateTilemapChild(root.transform, "WallTilemap", 2, addCollider: true);

        GameObject markersGO = new GameObject("Markers");
        markersGO.transform.SetParent(root.transform, false);

        DungeonMapLayout layout = root.AddComponent<DungeonMapLayout>();
        layout.layoutId = name;
        layout.layoutCategory = category;
        layout.boundsMin = new Vector2(-w * 0.5f, -h * 0.5f);
        layout.boundsMax = new Vector2(w * 0.5f, h * 0.5f);
        layout.floorTilemap = floorTM;
        layout.wallTilemap = wallTM;
        layout.waterTilemap = waterTM;
        layout.decorTilemap = decorTM;

        return new LayoutContext
        {
            root = root,
            layout = layout,
            floorTilemap = floorTM,
            wallTilemap = wallTM,
            waterTilemap = waterTM,
            decorTilemap = decorTM,
            markersRoot = markersGO.transform
        };
    }

    private static Tilemap CreateTilemapChild(Transform parent, string name, int sortingOrder, bool addCollider)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Tilemap tm = go.AddComponent<Tilemap>();
        TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
        tr.sortingOrder = sortingOrder;
        if (addCollider)
        {
            go.AddComponent<TilemapCollider2D>();
        }
        return tm;
    }

    private static int[,] CreateWalledGrid(int w, int h)
    {
        int[,] grid = new int[w, h];
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                bool isBorder = (x == 0 || y == 0 || x == w - 1 || y == h - 1);
                grid[x, y] = isBorder ? 1 : 0;
            }
        }
        return grid;
    }

    private static void CarveWallV(int[,] grid, int x, int yStart, int yEnd)
    {
        for (int y = yStart; y <= yEnd; y++) grid[x, y] = 1;
    }

    private static void CarveWallH(int[,] grid, int y, int xStart, int xEnd)
    {
        for (int x = xStart; x <= xEnd; x++) grid[x, y] = 1;
    }

    private static void PaintRect(int[,] grid, int x0, int y0, int rw, int rh, int val)
    {
        for (int x = x0; x < x0 + rw; x++)
            for (int y = y0; y < y0 + rh; y++)
                grid[x, y] = val;
    }

    private static void PaintGrid(LayoutContext ctx, int[,] grid, int w, int h, TileBase floorTile, TileBase wallTile, TileBase waterTile)
    {
        int ox = -w / 2;
        int oy = -h / 2;
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                Vector3Int cell = new Vector3Int(ox + x, oy + y, 0);
                int val = grid[x, y];
                if (val == 1)
                {
                    ctx.wallTilemap.SetTile(cell, wallTile);
                }
                else if (val == 2 && waterTile != null)
                {
                    ctx.waterTilemap.SetTile(cell, waterTile);
                }
                else
                {
                    ctx.floorTilemap.SetTile(cell, floorTile);
                }
            }
        }
    }

    private static void SprinkleDecor(Tilemap decorTM, int[,] grid, int w, int h, TileBase decorTile, float chance)
    {
        if (decorTM == null || decorTile == null) return;
        int ox = -w / 2;
        int oy = -h / 2;
        System.Random rng = new System.Random(w * 31 + h);
        for (int x = 2; x < w - 2; x++)
        {
            for (int y = 2; y < h - 2; y++)
            {
                if (grid[x, y] == 0 && rng.NextDouble() < chance)
                {
                    decorTM.SetTile(new Vector3Int(ox + x, oy + y, 0), decorTile);
                }
            }
        }
    }

    private static void AddMarker(Transform parent, DungeonMarkerType type, int[,] grid, int w, int h, int gx, int gy, int subIndex = 0)
    {
        float wx = (-w / 2) + gx + 0.5f;
        float wy = (-h / 2) + gy + 0.5f;
        GameObject go = new GameObject($"{type}_{gx}_{gy}");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(wx, wy, 0f);
        DungeonSpawnMarker marker = go.AddComponent<DungeonSpawnMarker>();
        marker.markerType = type;
        marker.subIndex = subIndex;
    }

    private static TileBase CreateTile(string tileName, Sprite sprite, Tile.ColliderType colliderType = Tile.ColliderType.None)
    {
        string path = $"{TilesFolder}/{tileName}.asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprite;
        tile.colliderType = colliderType;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static void SavePrefab(GameObject root, string prefabName)
    {
        string path = $"{MapsFolder}/{prefabName}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    private static Sprite LoadFirstSprite(string assetPath)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (s != null) return s;
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        if (all != null)
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sp) return sp;
            }
        }
        return null;
    }

    private static Sprite PickSprite(string assetPath, string spriteName)
    {
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        if (all != null)
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sp && sp.name == spriteName) return sp;
            }
        }
        return null;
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
}
#endif
