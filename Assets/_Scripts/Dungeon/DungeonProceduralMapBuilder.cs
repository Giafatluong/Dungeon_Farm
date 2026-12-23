using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

/// <summary>
/// Instantiates a live Unity Tilemap + Auto-Tiler + Landmarks + Local Light2D + Collider
/// from procedural DungeonGridData using Kenmi & Cainos sprites.
/// </summary>
public static class DungeonProceduralMapBuilder
{
    private const string CaveFloorMidPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cave/Cave_Floor_Middle.png";
    private const string CaveFloorDecorPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cave/Cave_Floor_Decoration.png";
    private const string CaveWallsPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cave/Cave_Walls.png";
    private const string GrassMidPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Grass/Grass_1_Middle.png";
    private const string WaterMidPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Water/Water_Middle.png";
    private const string StoneFloorPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Walls/Stone_Floor_1.png";
    private const string StoneFloor2Path = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Walls/Stone_Floor_2.png";
    private const string CaveDecorPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Outdoor decoration/Cave_Decorations.png";
    private const string GeneratedDungeonDir = "Assets/_Assets/GeneratedSprites/Dungeon";

    private static Tile _caveFloorTile;
    private static Tile[] _caveFloorDecorTiles;
    private static Tile _stoneFloorTile;
    private static Tile _stoneFloor2Tile;
    private static Tile _grassFloorTile;
    private static Tile[] _wallTiles; // Indices matching Cave_Walls_0..18
    private static Tile _wallDropShadowTile;
    private static Tile _bridgeTile;
    private static Tile[] _brickCrackedTiles;
    private static Tile[] _mossStoneTiles;
    private static Tile[] _mushroomPatchTiles;
    private static Tile[] _emberCrackTiles;
    private static Tile[] _crystalTiles;
    private static Tile _waterTile;
    private static Tile[] _decorTiles;

    public static GameObject BuildProceduralMap(int floorNumber, int mineDepth, DungeonFloorDescriptor desc, int runSeed)
    {
        DungeonGridData gridData = DungeonGridGenerator.Generate(floorNumber, mineDepth, desc, runSeed);
        EnsureRuntimeTiles();

        bool isStoneDefault = desc.floorType == DungeonFloorType.Event ||
                              desc.floorType == DungeonFloorType.MerchantHub ||
                              desc.floorType == DungeonFloorType.Boss ||
                              (desc.floorType == DungeonFloorType.Exploration && floorNumber % 2 == 0);

        TileBase defaultCaveOrStone = desc.floorType == DungeonFloorType.EcosystemFarm
            ? (_grassFloorTile ?? _caveFloorTile)
            : (isStoneDefault ? (_stoneFloorTile ?? _caveFloorTile) : _caveFloorTile);

        GameObject root = new GameObject($"ProceduralMap_F{floorNumber}_D{mineDepth}");
        Grid grid = root.AddComponent<Grid>();
        grid.cellSize = Vector3.one;

        Tilemap floorTM = CreateTilemapLayer(root.transform, "FloorTilemap", -10, withCollider: false, Vector3.one * 0.5f);
        Tilemap waterTM = CreateTilemapLayer(root.transform, "WaterTilemap", -8, withCollider: true, Vector3.one * 0.5f);
        Tilemap decorTM = CreateTilemapLayer(root.transform, "DecorTilemap", -6, withCollider: false, Vector3.one * 0.5f);

        // Cave_Walls_0..18 slices have (0,0) pivot; setting tileAnchor to (0,0,0) aligns sprite with Grid cell collider!
        // Keep WallTilemap at sortingOrder = -2 (below ContactShadow = 6 and Y-sorted entities = 10)
        bool zeroWallPivot = _wallTiles != null && _wallTiles[4] != null && _wallTiles[4].sprite != null &&
                             _wallTiles[4].sprite.pivot.x < 1f && _wallTiles[4].sprite.pivot.y < 1f;
        Vector3 wallAnchor = zeroWallPivot ? Vector3.zero : new Vector3(0.5f, 0.5f, 0f);
        Tilemap wallTM = CreateTilemapLayer(root.transform, "WallTilemap", -2, withCollider: true, wallAnchor);

        int ox = -gridData.width / 2;
        int oy = -gridData.height / 2;
        var rng = new System.Random(gridData.seedUsed + 99);

        for (int x = 0; x < gridData.width; x++)
        {
            for (int y = 0; y < gridData.height; y++)
            {
                Vector3Int cellPos = new Vector3Int(ox + x, oy + y, 0);
                int val = gridData.cells[x, y];
                if (val == DungeonGridData.CellWall)
                {
                    Tile wallTile = SelectAutoWallTile(gridData, x, y, out bool needsUnderFloor);
                    wallTM.SetTile(cellPos, wallTile);
                    if (needsUnderFloor)
                    {
                        int st = gridData.floorStyle != null ? gridData.floorStyle[x, y] : 0;
                        TileBase under = st == DungeonGridData.FloorStone ? (_stoneFloorTile ?? defaultCaveOrStone)
                                       : (st == DungeonGridData.FloorMoss ? (_grassFloorTile ?? defaultCaveOrStone) : defaultCaveOrStone);
                        floorTM.SetTile(cellPos, under);
                    }
                }
                else if (val == DungeonGridData.CellWater)
                {
                    waterTM.SetTile(cellPos, _waterTile);
                }
                else if (val == DungeonGridData.CellBridge)
                {
                    floorTM.SetTile(cellPos, _bridgeTile ?? _stoneFloorTile ?? defaultCaveOrStone);
                }
                else
                {
                    int st = gridData.floorStyle != null ? gridData.floorStyle[x, y] : 0;
                    TileBase pickedFloor = defaultCaveOrStone;
                    double roll = rng.NextDouble();

                    if (st == DungeonGridData.FloorMoss)
                    {
                        if (roll < 0.14 && _mushroomPatchTiles != null && _mushroomPatchTiles[0] != null)
                            pickedFloor = _mushroomPatchTiles[rng.Next(_mushroomPatchTiles.Length)];
                        else if (roll < 0.34 && _mossStoneTiles != null && _mossStoneTiles[0] != null)
                            pickedFloor = _mossStoneTiles[rng.Next(_mossStoneTiles.Length)];
                        else if (_grassFloorTile != null)
                            pickedFloor = _grassFloorTile;
                    }
                    else if (st == DungeonGridData.FloorStone)
                    {
                        if ((desc.biome == DungeonBiome.CrystalCitadel || desc.biome == DungeonBiome.MoonlightSanctum || floorNumber >= 12) &&
                            roll < 0.18 && _crystalTiles != null && _crystalTiles[0] != null)
                            pickedFloor = _crystalTiles[rng.Next(_crystalTiles.Length)];
                        else if (roll < 0.24 && _brickCrackedTiles != null && _brickCrackedTiles[0] != null)
                            pickedFloor = _brickCrackedTiles[rng.Next(_brickCrackedTiles.Length)];
                        else if (roll < 0.40 && _stoneFloor2Tile != null)
                            pickedFloor = _stoneFloor2Tile;
                        else if (_stoneFloorTile != null)
                            pickedFloor = _stoneFloorTile;
                    }
                    else if (desc.floorType != DungeonFloorType.EcosystemFarm)
                    {
                        if (desc.biome == DungeonBiome.MushroomCavern && roll < 0.14 && _mushroomPatchTiles != null && _mushroomPatchTiles[0] != null)
                            pickedFloor = _mushroomPatchTiles[rng.Next(_mushroomPatchTiles.Length)];
                        else if ((desc.biome == DungeonBiome.GeothermalDepths || floorNumber >= 10) && roll < 0.12 && _emberCrackTiles != null && _emberCrackTiles[0] != null)
                            pickedFloor = _emberCrackTiles[rng.Next(_emberCrackTiles.Length)];
                        else if (roll < 0.22 && _brickCrackedTiles != null && _brickCrackedTiles[0] != null)
                            pickedFloor = _brickCrackedTiles[rng.Next(_brickCrackedTiles.Length)];
                        else if (roll < 0.34 && _mossStoneTiles != null && _mossStoneTiles[0] != null)
                            pickedFloor = _mossStoneTiles[rng.Next(_mossStoneTiles.Length)];
                        else if (!isStoneDefault && _caveFloorDecorTiles != null && _caveFloorDecorTiles.Length > 0 && roll < 0.50)
                            pickedFloor = _caveFloorDecorTiles[rng.Next(_caveFloorDecorTiles.Length)];
                    }
                    floorTM.SetTile(cellPos, pickedFloor);

                    // Place visual cave rocks/stalagmites near walls or 3/4 wall drop shadow along south cliff base
                    bool hasNorthWall = gridData.InBounds(x, y + 1) && gridData.cells[x, y + 1] == DungeonGridData.CellWall;
                    bool placedDecor = false;
                    if (desc.floorType != DungeonFloorType.EcosystemFarm && _decorTiles != null && _decorTiles.Length > 0)
                    {
                        bool nearWall = IsAdjacentToWall(gridData, x, y);
                        if (nearWall && rng.NextDouble() < 0.08 && !IsNearAnyMarker(gridData, x, y))
                        {
                            decorTM.SetTile(cellPos, _decorTiles[rng.Next(_decorTiles.Length)]);
                            placedDecor = true;
                        }
                    }
                    if (!placedDecor && hasNorthWall && _wallDropShadowTile != null)
                    {
                        decorTM.SetTile(cellPos, _wallDropShadowTile);
                    }
                }
            }
        }

        GameObject markersRoot = new GameObject("Markers");
        markersRoot.transform.SetParent(root.transform, false);

        for (int i = 0; i < gridData.markers.Count; i++)
        {
            GridMarker gm = gridData.markers[i];
            GameObject mGO = new GameObject($"{gm.type}_{gm.x}_{gm.y}");
            mGO.transform.SetParent(markersRoot.transform, false);
            mGO.transform.localPosition = new Vector3(ox + gm.x + 0.5f, oy + gm.y + 0.5f, 0f);
            DungeonSpawnMarker marker = mGO.AddComponent<DungeonSpawnMarker>();
            marker.markerType = gm.type;
            marker.subIndex = gm.subIndex;
        }

        DungeonMapLayout layout = root.AddComponent<DungeonMapLayout>();
        layout.layoutId = $"Procedural_F{floorNumber}_S{gridData.seedUsed}";
        layout.layoutCategory = desc.layoutCategory;
        layout.boundsMin = new Vector2(-gridData.width * 0.5f, -gridData.height * 0.5f);
        layout.boundsMax = new Vector2(gridData.width * 0.5f, gridData.height * 0.5f);
        layout.floorTilemap = floorTM;
        layout.wallTilemap = wallTM;
        layout.waterTilemap = waterTM;
        layout.decorTilemap = decorTM;

        return root;
    }

    private static Tile SelectAutoWallTile(DungeonGridData data, int x, int y, out bool needsUnderFloor)
    {
        bool upOpen = data.InBounds(x, y + 1) && data.cells[x, y + 1] != DungeonGridData.CellWall;
        bool downOpen = data.InBounds(x, y - 1) && data.cells[x, y - 1] != DungeonGridData.CellWall;
        bool leftOpen = data.InBounds(x - 1, y) && data.cells[x - 1, y] != DungeonGridData.CellWall;
        bool rightOpen = data.InBounds(x + 1, y) && data.cells[x + 1, y] != DungeonGridData.CellWall;

        needsUnderFloor = upOpen || downOpen || leftOpen || rightOpen;

        bool southIsCliffBase = !downOpen && data.InBounds(x, y - 1) && data.cells[x, y - 1] == DungeonGridData.CellWall &&
                                (!data.InBounds(x, y - 2) || data.cells[x, y - 2] != DungeonGridData.CellWall);

        int idx = 4; // Solid dark rock center (low visual noise)
        if (upOpen && downOpen) idx = 9; // Clean 1-tile rounded wall cap without cut-off cliff edge
        else if (downOpen && leftOpen) idx = 16;
        else if (downOpen && rightOpen) idx = 18;
        else if (downOpen) idx = 17; // 3/4 South-facing vertical cliff face + shadow
        else if (upOpen && leftOpen) idx = 0;
        else if (upOpen && rightOpen) idx = 2;
        else if (upOpen) idx = 1;
        else if (southIsCliffBase && leftOpen) idx = 8;
        else if (southIsCliffBase && rightOpen) idx = 10;
        else if (southIsCliffBase) idx = 9;
        else if (leftOpen) idx = 3;
        else if (rightOpen) idx = 5;
        else
        {
            // Inner concave corners (Kenmi Cave_Walls_6, 7, 11, 12) when surrounded on 4 cardinal sides
            bool dl = data.InBounds(x - 1, y - 1) && data.cells[x - 1, y - 1] != DungeonGridData.CellWall;
            bool dr = data.InBounds(x + 1, y - 1) && data.cells[x + 1, y - 1] != DungeonGridData.CellWall;
            bool ul = data.InBounds(x - 1, y + 1) && data.cells[x - 1, y + 1] != DungeonGridData.CellWall;
            bool ur = data.InBounds(x + 1, y + 1) && data.cells[x + 1, y + 1] != DungeonGridData.CellWall;
            if (dr) { idx = 6; needsUnderFloor = true; }
            else if (dl) { idx = 7; needsUnderFloor = true; }
            else if (ur) { idx = 11; needsUnderFloor = true; }
            else if (ul) { idx = 12; needsUnderFloor = true; }
        }

        return (_wallTiles != null && idx < _wallTiles.Length && _wallTiles[idx] != null)
            ? _wallTiles[idx]
            : (_wallTiles != null && _wallTiles.Length > 1 ? _wallTiles[1] : null);
    }

    private static bool IsAdjacentToWall(DungeonGridData data, int x, int y)
    {
        return (data.InBounds(x + 1, y) && data.cells[x + 1, y] == DungeonGridData.CellWall) ||
               (data.InBounds(x - 1, y) && data.cells[x - 1, y] == DungeonGridData.CellWall) ||
               (data.InBounds(x, y + 1) && data.cells[x, y + 1] == DungeonGridData.CellWall) ||
               (data.InBounds(x, y - 1) && data.cells[x, y - 1] == DungeonGridData.CellWall);
    }

    private static bool IsNearAnyMarker(DungeonGridData data, int x, int y)
    {
        for (int i = 0; i < data.markers.Count; i++)
        {
            if (Mathf.Abs(data.markers[i].x - x) <= 1 && Mathf.Abs(data.markers[i].y - y) <= 1)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Shared URP Light2D helper for portals, campfires, lanterns, and rare ore veins.
    /// </summary>
    public static Light2D AttachPointLight2D(GameObject target, Color color, float intensity, float outerRadius, float innerRadius = 0.25f)
    {
        if (target == null) return null;
        Light2D existing = target.GetComponent<Light2D>() ?? target.GetComponentInChildren<Light2D>(true);
        if (existing == null)
        {
            GameObject lightGO = new GameObject("PointLight2D");
            lightGO.transform.SetParent(target.transform, false);
            existing = lightGO.AddComponent<Light2D>();
        }
        existing.lightType = Light2D.LightType.Point;
        existing.color = color;
        existing.intensity = intensity;
        existing.pointLightInnerRadius = innerRadius;
        existing.pointLightOuterRadius = outerRadius;
        existing.falloffIntensity = 0.55f;
        return existing;
    }

    /// <summary>
    /// Instantiates a visual room landmark prop (Statue, Glowing Rune Pillar, Stone Lantern,
    /// Boss Graveyard warning, Supply Barrels) for player orientation and environmental storytelling.
    /// </summary>
    public static GameObject SpawnLandmarkProp(Transform parent, int subIndex, Vector3 worldPos)
    {
        var kind = (DungeonGridGenerator.LandmarkKind)Mathf.Clamp(subIndex, 0, 12);
        int hash = Mathf.Abs(Mathf.RoundToInt(worldPos.x * 7f + worldPos.y * 13f));
        string spriteName = kind switch
        {
            DungeonGridGenerator.LandmarkKind.AncientStatue => "Dng_Prop_AncientStatue",
            DungeonGridGenerator.LandmarkKind.GlowingRunePillar => (hash % 2 == 0) ? "Dng_Prop_RunePillar_Cyan" : "Dng_Prop_RunePillar_Amber",
            DungeonGridGenerator.LandmarkKind.StoneLantern => "Dng_Prop_StoneLantern",
            DungeonGridGenerator.LandmarkKind.BrokenRuins => "Dng_Prop_BrokenPillar",
            DungeonGridGenerator.LandmarkKind.BossGraveWarning => "Dng_Prop_GraveWarning",
            DungeonGridGenerator.LandmarkKind.GiantMushroom => (hash % 2 == 0) ? "Dng_Prop_GiantMushroom_Cyan" : "Dng_Prop_GiantMushroom_Amber",
            DungeonGridGenerator.LandmarkKind.CrystalCluster => (hash % 2 == 0) ? "Dng_Prop_CrystalCluster_Cyan" : "Dng_Prop_CrystalCluster_Violet",
            DungeonGridGenerator.LandmarkKind.FireBrazier => "Dng_Prop_BrazierLit",
            DungeonGridGenerator.LandmarkKind.BannerPost => "Dng_Prop_BannerPost",
            DungeonGridGenerator.LandmarkKind.UrnCluster => "Dng_Prop_UrnCluster",
            DungeonGridGenerator.LandmarkKind.BonePile => "Dng_Prop_BonePile",
            DungeonGridGenerator.LandmarkKind.MineCart => "Dng_Prop_MineCart",
            _ => (hash % 2 == 0) ? "Dng_Prop_Barrel" : "Dng_Prop_Crate"
        };

        Sprite sp = LoadGeneratedSprite(spriteName) ?? LoadSprite("Cave_Decorations_0", CaveDecorPath);

        GameObject go = new GameObject($"Landmark_{kind}");
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.spriteSortPoint = SpriteSortPoint.Pivot;
        // Ground clutter (BonePile) stays below standing actors (order 3); upright props Y-sort with Player/Enemies (order 10)
        sr.sortingOrder = kind == DungeonGridGenerator.LandmarkKind.BonePile ? 3 : 10;

        // Keep collider compact so props never snag players in Co-op lanes
        if (kind != DungeonGridGenerator.LandmarkKind.BossGraveWarning && kind != DungeonGridGenerator.LandmarkKind.BonePile)
        {
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.55f, 0.42f);
            col.offset = new Vector2(0f, -0.10f);
        }

        if (kind == DungeonGridGenerator.LandmarkKind.StoneLantern || kind == DungeonGridGenerator.LandmarkKind.FireBrazier)
        {
            AttachPointLight2D(go, new Color(1f, 0.72f, 0.34f), 1.2f, 4.6f, 0.4f);
        }
        else if (kind == DungeonGridGenerator.LandmarkKind.GlowingRunePillar || kind == DungeonGridGenerator.LandmarkKind.CrystalCluster)
        {
            AttachPointLight2D(go, new Color(0.50f, 0.82f, 1f), 1.05f, 3.8f, 0.3f);
        }
        else if (kind == DungeonGridGenerator.LandmarkKind.GiantMushroom)
        {
            Color glow = spriteName.EndsWith("Cyan") ? new Color(0.30f, 0.95f, 0.88f) : new Color(1f, 0.65f, 0.25f);
            AttachPointLight2D(go, glow, 0.95f, 3.5f, 0.25f);
        }

        return go;
    }

    private static Tilemap CreateTilemapLayer(Transform parent, string name, int sortingOrder, bool withCollider, Vector3 tileAnchor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Tilemap tm = go.AddComponent<Tilemap>();
        tm.tileAnchor = tileAnchor;
        TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
        tr.sortingOrder = sortingOrder;
        if (withCollider)
        {
            go.AddComponent<TilemapCollider2D>();
        }
        return tm;
    }

    private static void EnsureRuntimeTiles()
    {
        if (_caveFloorTile == null)
            _caveFloorTile = CreateTileFromSprite(LoadSprite("Cave_Floor_Middle", CaveFloorMidPath), Tile.ColliderType.None, new Color(0.28f, 0.28f, 0.34f));

        if (_caveFloorDecorTiles == null)
        {
            _caveFloorDecorTiles = new Tile[3];
            for (int i = 0; i < 3; i++)
            {
                Sprite s = LoadSprite($"Cave_Floor_Decoration_{i}", CaveFloorDecorPath);
                if (s != null) _caveFloorDecorTiles[i] = CreateTileFromSprite(s, Tile.ColliderType.None, Color.clear);
            }
        }

        if (_stoneFloorTile == null)
            _stoneFloorTile = CreateTileFromSprite(LoadSprite("Stone_Floor_1", StoneFloorPath), Tile.ColliderType.None, new Color(0.34f, 0.34f, 0.38f));
        if (_stoneFloor2Tile == null)
        {
            Sprite s2 = LoadSprite("Stone_Floor_2", StoneFloor2Path);
            if (s2 != null) _stoneFloor2Tile = CreateTileFromSprite(s2, Tile.ColliderType.None, Color.clear);
        }
        if (_grassFloorTile == null)
            _grassFloorTile = CreateTileFromSprite(LoadSprite("Grass_1_Middle", GrassMidPath), Tile.ColliderType.None, new Color(0.24f, 0.48f, 0.28f));

        if (_wallTiles == null || _wallTiles.Length < 19)
        {
            _wallTiles = new Tile[19];
            for (int i = 0; i <= 18; i++)
            {
                Sprite ws = LoadSprite($"Cave_Walls_{i}", CaveWallsPath);
                Color fallback = i == 4 ? new Color(0.11f, 0.10f, 0.15f) : new Color(0.22f, 0.20f, 0.26f);
                _wallTiles[i] = CreateTileFromSprite(ws, Tile.ColliderType.Grid, fallback, pivotZero: true);
            }
        }

        if (_wallDropShadowTile == null)
        {
            Sprite shadowSp = LoadGeneratedSprite("Dng_Wall_DropShadow");
            if (shadowSp != null) _wallDropShadowTile = CreateTileFromSprite(shadowSp, Tile.ColliderType.None, Color.clear);
        }

        if (_bridgeTile == null)
        {
            Sprite brSp = LoadGeneratedSprite("Dng_Bridge_Plank");
            if (brSp != null) _bridgeTile = CreateTileFromSprite(brSp, Tile.ColliderType.None, Color.clear);
        }

        _brickCrackedTiles ??= LoadGeneratedTilePair("Dng_Floor_BrickCracked");
        _mossStoneTiles ??= LoadGeneratedTilePair("Dng_Floor_MossStone");
        _mushroomPatchTiles ??= LoadGeneratedTilePair("Dng_Floor_MushroomPatch");
        _emberCrackTiles ??= LoadGeneratedTilePair("Dng_Floor_EmberCrack");
        _crystalTiles ??= LoadGeneratedTilePair("Dng_Floor_CrystalTile");

        if (_waterTile == null)
            _waterTile = CreateTileFromSprite(LoadSprite("Water_Middle", WaterMidPath), Tile.ColliderType.Grid, new Color(0.22f, 0.55f, 0.85f));

        if (_decorTiles == null)
        {
            _decorTiles = new Tile[4];
            for (int i = 0; i < 4; i++)
            {
                Sprite ds = LoadSprite($"Cave_Decorations_{i}", CaveDecorPath);
                if (ds != null) _decorTiles[i] = CreateTileFromSprite(ds, Tile.ColliderType.None, Color.clear);
            }
        }
    }

    private static Tile CreateTileFromSprite(Sprite sprite, Tile.ColliderType colliderType, Color fallbackColor, bool pivotZero = false)
    {
        Tile t = ScriptableObject.CreateInstance<Tile>();
        if (sprite == null && fallbackColor.a > 0f)
        {
            sprite = CreateSolid16Sprite(fallbackColor, pivotZero ? Vector2.zero : new Vector2(0.5f, 0.5f));
        }
        t.sprite = sprite;
        t.colliderType = colliderType;
        return t;
    }

    private static Tile[] LoadGeneratedTilePair(string baseName)
    {
        var arr = new Tile[2];
        for (int i = 0; i < 2; i++)
        {
            Sprite s = LoadGeneratedSprite($"{baseName}_{i}");
            if (s != null) arr[i] = CreateTileFromSprite(s, Tile.ColliderType.None, Color.clear);
        }
        return arr;
    }

    public static Sprite LoadGeneratedSprite(string spriteName)
    {
        return LoadSprite(spriteName, $"{GeneratedDungeonDir}/{spriteName}.png");
    }

    public static void AttachContactShadow(GameObject parent, float localY = -0.35f, float scaleX = 1.0f, float scaleY = 1.0f)
    {
        if (parent == null) return;
        Sprite shadowSp = LoadGeneratedSprite("Dng_ContactShadow");
        if (shadowSp == null) return;
        Transform existing = parent.transform.Find("ContactShadow");
        if (existing != null) return;

        GameObject shadowGO = new GameObject("ContactShadow");
        shadowGO.transform.SetParent(parent.transform, false);
        shadowGO.transform.localPosition = new Vector3(0f, localY, 0f);
        shadowGO.transform.localScale = new Vector3(scaleX, scaleY, 1f);
        SpriteRenderer sr = shadowGO.AddComponent<SpriteRenderer>();
        sr.sprite = shadowSp;
        sr.sortingOrder = 6; // Above terrain/soil (<=4), below Y-sorted entities (10)
    }

    public static Sprite LoadSprite(string spriteName, string editorPath)
    {
        if (RuntimeAssetRegistry.Instance != null)
        {
            Sprite s = RuntimeAssetRegistry.Instance.FindSprite(spriteName);
            if (s != null) return s;
        }
#if UNITY_EDITOR
        Sprite single = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(editorPath);
        if (single != null && (string.IsNullOrEmpty(spriteName) || single.name == spriteName)) return single;
        Object[] all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(editorPath);
        if (all != null)
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sp && sp.name == spriteName) return sp;
            }
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sp) return sp;
            }
        }
#endif
        return null;
    }

    private static Sprite CreateSolid16Sprite(Color c, Vector2 pivot)
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        Color[] px = new Color[256];
        for (int i = 0; i < 256; i++) px[i] = c;
        tex.SetPixels(px);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), pivot, 16f);
    }
}
