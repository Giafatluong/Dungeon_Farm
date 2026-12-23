using System;
using System.Collections.Generic;

public struct GridPoint : IEquatable<GridPoint>
{
    public int x;
    public int y;

    public GridPoint(int x, int y)
    {
        this.x = x;
        this.y = y;
    }

    public bool Equals(GridPoint other) => x == other.x && y == other.y;
    public override bool Equals(object obj) => obj is GridPoint p && Equals(p);
    public override int GetHashCode() => (x * 397) ^ y;
}

public struct GridMarker
{
    public DungeonMarkerType type;
    public int x;
    public int y;
    public int subIndex;
}

public class DungeonGridData
{
    public const int CellFloor = 0;
    public const int CellWall = 1;
    public const int CellWater = 2;
    public const int CellBridge = 3;

    public const int FloorCave = 0;
    public const int FloorStone = 1;
    public const int FloorMoss = 2;

    public int width;
    public int height;
    public int[,] cells;
    public int[,] floorStyle;
    public List<GridMarker> markers = new List<GridMarker>();
    public int seedUsed;

    public DungeonGridData(int w, int h, int seed)
    {
        width = w;
        height = h;
        seedUsed = seed;
        cells = new int[w, h];
        floorStyle = new int[w, h];
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                cells[x, y] = CellWall;
            }
        }
    }

    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < width && y < height;
    public bool IsWalkable(int x, int y) => InBounds(x, y) && (cells[x, y] == CellFloor || cells[x, y] == CellBridge);
}

/// <summary>
/// Pure procedural dungeon floor generator (Xandered Room-Corridor + Loops + Midpoint Entry + Secret Rooms,
/// Cellular Automata Caves with Discontinuous Shortcuts, and multi-zone Hand-Crafted Milestone layouts)
/// with 3-tile Co-op friendly corridors and guaranteed BFS connectivity repair.
/// </summary>
public static class DungeonGridGenerator
{
    public enum LandmarkKind
    {
        AncientStatue = 0,
        GlowingRunePillar = 1,
        StoneLantern = 2,
        BrokenRuins = 3,
        BossGraveWarning = 4,
        SupplyBarrels = 5,
        GiantMushroom = 6,
        CrystalCluster = 7,
        FireBrazier = 8,
        BannerPost = 9,
        UrnCluster = 10,
        BonePile = 11,
        MineCart = 12
    }

    private struct RoomRect
    {
        public int x, y, w, h;
        public int CenterX => x + w / 2;
        public int CenterY => y + h / 2;

        public bool OverlapsWithMargin(RoomRect other, int margin)
        {
            return x - margin < other.x + other.w &&
                   x + w + margin > other.x &&
                   y - margin < other.y + other.h &&
                   y + h + margin > other.y;
        }
    }

    public static DungeonGridData Generate(int floorNumber, int mineDepth, DungeonFloorDescriptor desc, int runSeed)
    {
        // EcosystemFarm floors MUST remain spatially deterministic so saved FarmPlot coordinates stay aligned across days
        int seed = desc.floorType == DungeonFloorType.EcosystemFarm
            ? floorNumber * 7919 + 1337
            : unchecked(floorNumber * 7919 + mineDepth * 104729 + runSeed * 31);

        var rng = new Random(seed);
        DungeonGridData data;

        switch (desc.floorType)
        {
            case DungeonFloorType.EcosystemFarm:
                data = GenerateEcosystemFarm(rng, seed);
                break;
            case DungeonFloorType.MineHub:
                data = GenerateMineCavern(rng, mineDepth, seed);
                break;
            case DungeonFloorType.MerchantHub:
            case DungeonFloorType.Event:
                data = GenerateSanctuary(floorNumber, desc.floorType, seed);
                break;
            case DungeonFloorType.Boss:
                data = GenerateBossArena(seed);
                break;
            default:
                data = GenerateExploration(rng, floorNumber, desc.unlockCondition, seed);
                break;
        }

        EnsureConnectivityAndValidate(data);
        return data;
    }

    private static DungeonGridData GenerateExploration(Random rng, int floorNumber, FloorUnlockConditionType unlockCond, int seed)
    {
        int w = 58 + (floorNumber % 3) * 4; // 58..66
        int h = 42 + (floorNumber % 2) * 4; // 42..46
        var data = new DungeonGridData(w, h, seed);

        // 1. Place spacious non-overlapping rooms (varied sizes + L-shape alcoves)
        var rooms = new List<RoomRect>();
        int targetRooms = rng.Next(10, 14);
        for (int attempt = 0; attempt < 340 && rooms.Count < targetRooms; attempt++)
        {
            int rw = rng.Next(7, 13);
            int rh = rng.Next(6, 10);
            int rx = rng.Next(3, w - rw - 3);
            int ry = rng.Next(3, h - rh - 3);
            var candidate = new RoomRect { x = rx, y = ry, w = rw, h = rh };

            bool overlaps = false;
            for (int i = 0; i < rooms.Count; i++)
            {
                if (candidate.OverlapsWithMargin(rooms[i], 3))
                {
                    overlaps = true;
                    break;
                }
            }
            if (!overlaps)
            {
                rooms.Add(candidate);
                CarveRect(data, rx, ry, rw, rh, DungeonGridData.CellFloor);

                // Optional L-shape / alcove variation on some rooms for non-boxy silhouettes
                if (rng.Next(5) < 2)
                {
                    int ax = Math.Max(3, rx - (rng.Next(2) == 0 ? 2 : 0));
                    int ay = Math.Max(3, ry - (rng.Next(2) == 0 ? 2 : 0));
                    int aw = Math.Min(w - 3 - ax, rw / 2 + 2);
                    int ah = Math.Min(h - 3 - ay, rh / 2 + 2);
                    if (aw >= 3 && ah >= 3) CarveRect(data, ax, ay, aw, ah, DungeonGridData.CellFloor);
                }
            }
        }

        // Fallback guarantee if random placement got fewer than 5 rooms
        if (rooms.Count < 5)
        {
            rooms.Clear();
            rooms.Add(new RoomRect { x = 4, y = h / 2 - 4, w = 9, h = 8 });
            rooms.Add(new RoomRect { x = w / 2 - 6, y = h / 2 - 5, w = 12, h = 10 });
            rooms.Add(new RoomRect { x = w / 2 - 5, y = 4, w = 10, h = 8 });
            rooms.Add(new RoomRect { x = w / 2 - 5, y = h - 13, w = 10, h = 8 });
            rooms.Add(new RoomRect { x = w - 14, y = h / 2 - 4, w = 10, h = 8 });
            foreach (var r in rooms) CarveRect(data, r.x, r.y, r.w, r.h, DungeonGridData.CellFloor);
        }

        rooms.Sort((a, b) => a.CenterX.CompareTo(b.CenterX));

        // 2. Connect rooms with 3-tile wide Co-op friendly corridors (MST + up to 3 loops)
        for (int i = 1; i < rooms.Count; i++)
        {
            int bestPrev = 0;
            int bestDist = int.MaxValue;
            for (int j = 0; j < i; j++)
            {
                int d = Math.Abs(rooms[i].CenterX - rooms[j].CenterX) + Math.Abs(rooms[i].CenterY - rooms[j].CenterY);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestPrev = j;
                }
            }
            CarveWideCorridor(data, rooms[bestPrev].CenterX, rooms[bestPrev].CenterY, rooms[i].CenterX, rooms[i].CenterY, rng.Next(2) == 0, radius: 1);
        }

        // Extra loop corridors for nonlinear Xandered exploration (avoiding featureless sprawl)
        if (rooms.Count >= 5)
        {
            CarveWideCorridor(data, rooms[0].CenterX, rooms[0].CenterY, rooms[rooms.Count / 2].CenterX, rooms[rooms.Count / 2].CenterY, true, radius: 1);
            CarveWideCorridor(data, rooms[1].CenterX, rooms[1].CenterY, rooms[rooms.Count - 1].CenterX, rooms[rooms.Count - 1].CenterY, false, radius: 1);
            int midA = rooms.Count / 3;
            int midB = Math.Max(midA + 1, rooms.Count - 2);
            CarveWideCorridor(data, rooms[midA].CenterX, rooms[midA].CenterY, rooms[midB].CenterX, rooms[midB].CenterY, true, radius: 1);
        }

        // 3. Midpoint Entry on even floors vs Edge Entry on odd floors
        int startIdx = (floorNumber % 2 == 0 && rooms.Count >= 5) ? rooms.Count / 2 : 0;
        RoomRect startRoom = rooms[startIdx];

        int exitRoomIdx = (startIdx == 0) ? rooms.Count - 1 : 0;
        int maxDist = -1;
        for (int i = 0; i < rooms.Count; i++)
        {
            if (i == startIdx) continue;
            int d = Math.Abs(rooms[i].CenterX - startRoom.CenterX) + Math.Abs(rooms[i].CenterY - startRoom.CenterY);
            if (d > maxDist)
            {
                maxDist = d;
                exitRoomIdx = i;
            }
        }
        RoomRect exitRoom = rooms[exitRoomIdx];

        // Pick a separate Reward / Fake Dead-End room far from Exit when Midpoint Entry is active
        int rewardRoomIdx = -1;
        int bestRewardScore = -1;
        for (int i = 0; i < rooms.Count; i++)
        {
            if (i == startIdx || i == exitRoomIdx) continue;
            int score = Math.Abs(rooms[i].CenterX - exitRoom.CenterX) + Math.Abs(rooms[i].CenterY - exitRoom.CenterY);
            if (score > bestRewardScore)
            {
                bestRewardScore = score;
                rewardRoomIdx = i;
            }
        }

        // Carve 2x2 tactical pillars only in spacious rooms so Cave_Walls 4-corner auto-tiling looks crisp
        for (int i = 0; i < rooms.Count; i++)
        {
            if (i == startIdx || i == exitRoomIdx) continue;
            RoomRect r = rooms[i];
            if (r.w >= 9 && r.h >= 8)
            {
                CarveRect(data, r.CenterX - 1, r.CenterY - 1, 2, 2, DungeonGridData.CellWall);
            }
        }

        var occupied = new HashSet<GridPoint>();
        AddUniqueMarker(data, occupied, DungeonMarkerType.PlayerSpawn, startRoom.CenterX, startRoom.CenterY);
        AddUniqueMarker(data, occupied, DungeonMarkerType.EntrancePortal, Math.Max(startRoom.x + 1, startRoom.CenterX - 1), startRoom.y + 1);
        AddUniqueMarker(data, occupied, DungeonMarkerType.ExitPortal, exitRoom.CenterX, exitRoom.CenterY);

        // Warm Stone Lantern landmarks at Start and Exit so sightlines draw the eye
        var startLantern = FindFreeFloorInRoom(data, startRoom, occupied, preferOffset: true);
        if (startLantern.HasValue)
            AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, startLantern.Value.x, startLantern.Value.y, (int)LandmarkKind.StoneLantern);

        var exitLantern = FindFreeFloorInRoom(data, exitRoom, occupied, preferOffset: true);
        if (exitLantern.HasValue)
            AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, exitLantern.Value.x, exitLantern.Value.y, (int)LandmarkKind.GlowingRunePillar);

        if (unlockCond == FloorUnlockConditionType.DefeatBoss)
        {
            GridPoint bossPt = FindFreeFloorInRoom(data, exitRoom, occupied, preferOffset: true) ?? new GridPoint(exitRoom.x + 1, exitRoom.CenterY);
            AddUniqueMarker(data, occupied, DungeonMarkerType.BossSpawn, bossPt.x, bossPt.y);

            // Place Graveyard / Broken Pillar warning in the room physically closest to ExitRoom (Implicit Narrative)
            int approachIdx = -1;
            int bestApproachDist = int.MaxValue;
            for (int i = 0; i < rooms.Count; i++)
            {
                if (i == startIdx || i == exitRoomIdx) continue;
                int d = Math.Abs(rooms[i].CenterX - exitRoom.CenterX) + Math.Abs(rooms[i].CenterY - exitRoom.CenterY);
                if (d < bestApproachDist)
                {
                    bestApproachDist = d;
                    approachIdx = i;
                }
            }
            if (approachIdx >= 0)
            {
                var warnPt = FindFreeFloorInRoom(data, rooms[approachIdx], occupied, preferOffset: false);
                if (warnPt.HasValue)
                    AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, warnPt.Value.x, warnPt.Value.y, (int)LandmarkKind.BossGraveWarning);
            }
        }

        // 4. Secret / Contrasting Path Room (optional hidden alcove branching off Reward room or a middle room)
        int anchorIdx = rewardRoomIdx >= 0 ? rewardRoomIdx : (rooms.Count > 2 ? 1 : 0);
        RoomRect anchor = rooms[anchorIdx];
        TryAddSecretAlcove(data, occupied, anchor, w, h, rng);

        // 5. Paint distinct Room Themes (Stone Shrines, Mossy Springs, Camp Outpost) so every room feels distinct
        PaintRoomFloorStyle(data, startRoom, DungeonGridData.FloorStone, inset: 1);
        PaintRoomFloorStyle(data, exitRoom, DungeonGridData.FloorStone, inset: 1);
        if (rewardRoomIdx >= 0) PaintRoomFloorStyle(data, rooms[rewardRoomIdx], DungeonGridData.FloorStone, inset: 1);

        int groveRoomIdx = -1;
        int campRoomIdx = -1;
        LandmarkKind[] roomThemePool =
        {
            LandmarkKind.AncientStatue,
            LandmarkKind.GlowingRunePillar,
            LandmarkKind.StoneLantern,
            LandmarkKind.BrokenRuins,
            LandmarkKind.SupplyBarrels,
            LandmarkKind.GiantMushroom,
            LandmarkKind.CrystalCluster,
            LandmarkKind.FireBrazier,
            LandmarkKind.UrnCluster
        };
        for (int i = 0; i < rooms.Count; i++)
        {
            if (i == startIdx || i == exitRoomIdx) continue;
            RoomRect r = rooms[i];

            if (groveRoomIdx < 0 && i != rewardRoomIdx && r.w >= 8 && r.h >= 7)
            {
                groveRoomIdx = i;
                PaintRoomFloorStyle(data, r, DungeonGridData.FloorMoss, inset: 0);
                // Organic underground stream across the grove with a 2-tile wooden bridge in the middle
                int streamY = r.y + 2;
                for (int wx = r.x + 1; wx <= r.x + r.w - 2; wx++)
                {
                    if (wx == r.CenterX || wx == r.CenterX - 1)
                        data.cells[wx, streamY] = DungeonGridData.CellBridge;
                    else
                        data.cells[wx, streamY] = DungeonGridData.CellWater;
                }
                var treePt = FindFreeFloorInRoom(data, r, occupied, preferOffset: true);
                if (treePt.HasValue) AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceTree, treePt.Value.x, treePt.Value.y);
                var mushPt = FindFreeFloorInRoom(data, r, occupied, preferOffset: false);
                if (mushPt.HasValue) AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, mushPt.Value.x, mushPt.Value.y, (int)LandmarkKind.GiantMushroom);
                continue;
            }
            else if (campRoomIdx < 0 && floorNumber >= 3 && i != rewardRoomIdx && i != groveRoomIdx && r.w >= 7)
            {
                campRoomIdx = i;
                PaintRoomFloorStyle(data, r, DungeonGridData.FloorStone, inset: 1);
                AddUniqueMarker(data, occupied, DungeonMarkerType.Campfire, r.CenterX, r.CenterY);
                var cratePt = FindFreeFloorInRoom(data, r, occupied, preferOffset: true);
                if (cratePt.HasValue) AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, cratePt.Value.x, cratePt.Value.y, (int)LandmarkKind.SupplyBarrels);
                continue;
            }
            else if ((i + floorNumber) % 3 == 0)
            {
                PaintRoomFloorStyle(data, r, DungeonGridData.FloorStone, inset: 1);
            }

            var lmPt = FindFreeFloorInRoom(data, r, occupied, preferOffset: false);
            if (lmPt.HasValue)
            {
                LandmarkKind kind = roomThemePool[(i + floorNumber) % roomThemePool.Length];
                AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, lmPt.Value.x, lmPt.Value.y, (int)kind);
            }
            if (unlockCond == FloorUnlockConditionType.DefeatBoss && i == rewardRoomIdx)
            {
                var bonePt = FindFreeFloorInRoom(data, r, occupied, preferOffset: true);
                if (bonePt.HasValue) AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, bonePt.Value.x, bonePt.Value.y, (int)LandmarkKind.BonePile);
            }
        }

        // 6. Enemies (never in startRoom or campRoom), richer Ores, Trees, TreasureChests
        int enemyCount = 0;
        for (int i = 0; i < rooms.Count && enemyCount < 7; i++)
        {
            if (i == startIdx || i == campRoomIdx) continue;
            if (i == exitRoomIdx && unlockCond == FloorUnlockConditionType.DefeatBoss) continue;
            var pt = FindFreeFloorInRoom(data, rooms[i], occupied, preferOffset: true);
            if (pt.HasValue)
            {
                AddUniqueMarker(data, occupied, DungeonMarkerType.EnemyPatrol, pt.Value.x, pt.Value.y);
                enemyCount++;
            }
        }

        for (int o = 0; o < 11; o++)
        {
            // Bias first 3 ores toward reward/side wings as exploration breadcrumbs
            int rIdx = (o < 3 && rewardRoomIdx >= 0) ? rewardRoomIdx : rng.Next(rooms.Count);
            if (rIdx == startIdx && rooms.Count > 1) rIdx = (rIdx + 1) % rooms.Count;
            var pt = FindFreeFloorInRoom(data, rooms[rIdx], occupied, preferOffset: true);
            if (pt.HasValue) AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceOre, pt.Value.x, pt.Value.y);
        }

        for (int t = 0; t < 4; t++)
        {
            int rIdx = (t == 0 && groveRoomIdx >= 0) ? groveRoomIdx : rng.Next(rooms.Count);
            if (rIdx == startIdx || rIdx == exitRoomIdx) continue;
            var pt = FindFreeFloorInRoom(data, rooms[rIdx], occupied, preferOffset: true);
            if (pt.HasValue) AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceTree, pt.Value.x, pt.Value.y);
        }

        if (rewardRoomIdx >= 0)
        {
            var chestPt = FindFreeFloorInRoom(data, rooms[rewardRoomIdx], occupied, preferOffset: true);
            if (chestPt.HasValue) AddUniqueMarker(data, occupied, DungeonMarkerType.TreasureChest, chestPt.Value.x, chestPt.Value.y);
        }

        return data;
    }

    private static void TryAddSecretAlcove(DungeonGridData data, HashSet<GridPoint> occupied, RoomRect anchor, int w, int h, Random rng)
    {
        // Try placing a small 5x5 chamber north or south of anchor connected by a contrasting narrow 2-tile passage
        int[] yDirs = rng.Next(2) == 0 ? new[] { 1, -1 } : new[] { -1, 1 };
        foreach (int dir in yDirs)
        {
            int sx = Math.Max(2, Math.Min(w - 7, anchor.CenterX - 2));
            int sy = dir > 0 ? anchor.y + anchor.h + 3 : anchor.y - 8;
            if (sy < 2 || sy + 5 >= h - 2) continue;

            // Check that area is currently solid wall
            bool clear = true;
            for (int x = sx - 1; x <= sx + 5 && clear; x++)
            {
                for (int y = sy - 1; y <= sy + 5; y++)
                {
                    if (!data.InBounds(x, y) || data.cells[x, y] != DungeonGridData.CellWall)
                    {
                        clear = false;
                        break;
                    }
                }
            }
            if (!clear) continue;

            CarveRect(data, sx, sy, 5, 5, DungeonGridData.CellFloor);
            CarveNarrowCorridor(data, anchor.CenterX, anchor.CenterY, sx + 2, sy + 2);
            AddUniqueMarker(data, occupied, DungeonMarkerType.TreasureChest, sx + 2, sy + 2);
            AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceOre, sx + 1, sy + 3);
            AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, sx + 3, sy + 3, (int)LandmarkKind.StoneLantern);
            return;
        }
    }

    private static DungeonGridData GenerateMineCavern(Random rng, int mineDepth, int seed)
    {
        int w = 48;
        int h = 36;
        var data = new DungeonGridData(w, h, seed);

        // 1. Random cave noise
        for (int x = 2; x < w - 2; x++)
        {
            for (int y = 2; y < h - 2; y++)
            {
                data.cells[x, y] = rng.NextDouble() < 0.39 ? DungeonGridData.CellWall : DungeonGridData.CellFloor;
            }
        }

        // 2. Cellular Automata 4 smoothing passes
        int[,] next = new int[w, h];
        for (int pass = 0; pass < 4; pass++)
        {
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    if (x <= 1 || y <= 1 || x >= w - 2 || y >= h - 2)
                    {
                        next[x, y] = DungeonGridData.CellWall;
                        continue;
                    }
                    int wallCount = CountWallNeighbors(data, x, y);
                    next[x, y] = wallCount >= 5 ? DungeonGridData.CellWall : (wallCount <= 3 ? DungeonGridData.CellFloor : data.cells[x, y]);
                }
            }
            Array.Copy(next, data.cells, next.Length);
        }

        // 3. Guarantee West entrance pocket, East descent pocket, North exit pocket
        CarveRect(data, 2, h / 2 - 4, 7, 8, DungeonGridData.CellFloor);
        CarveRect(data, w - 9, h / 2 - 4, 7, 8, DungeonGridData.CellFloor);
        CarveRect(data, w / 2 - 4, h - 8, 8, 6, DungeonGridData.CellFloor);

        var occupied = new HashSet<GridPoint>();
        AddUniqueMarker(data, occupied, DungeonMarkerType.PlayerSpawn, 5, h / 2);
        AddUniqueMarker(data, occupied, DungeonMarkerType.EntrancePortal, 3, h / 2);
        AddUniqueMarker(data, occupied, DungeonMarkerType.MineDescent, w - 5, h / 2);
        AddUniqueMarker(data, occupied, DungeonMarkerType.ExitPortal, w / 2, h - 5);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 7, h / 2 + 2, (int)LandmarkKind.StoneLantern);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, w - 7, h / 2 + 2, (int)LandmarkKind.StoneLantern);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 7, h / 2 - 2, (int)LandmarkKind.MineCart);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, w - 7, h / 2 - 2, (int)LandmarkKind.MineCart);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, w / 2 - 2, h - 4, (int)LandmarkKind.SupplyBarrels);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, w / 2 + 2, h - 4, (int)LandmarkKind.CrystalCluster);

        // Discontinuous Level Connection: Mine Depth 3+ opens a hidden shortcut to Floor 12
        if (mineDepth >= 3)
        {
            CarveRect(data, w / 2 - 4, 3, 8, 6, DungeonGridData.CellFloor);
            AddUniqueMarker(data, occupied, DungeonMarkerType.ShortcutPortal, w / 2, 5, subIndex: 12);
            AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, w / 2 - 2, 5, (int)LandmarkKind.GlowingRunePillar);
        }

        // Connect all isolated cave pockets via BFS with 3-tile corridors
        ConnectAllFloorRegions(data, 5, h / 2);

        // 4. Spawn rich ore pockets near walls (skipping entrance pocket)
        int oreTarget = 16;
        for (int attempt = 0; attempt < 420 && oreTarget > 0; attempt++)
        {
            int x = rng.Next(9, w - 3);
            int y = rng.Next(3, h - 3);
            var pt = new GridPoint(x, y);
            if (!data.IsWalkable(x, y) || occupied.Contains(pt)) continue;
            if (CountWallNeighbors(data, x, y) >= 1)
            {
                AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceOre, x, y);
                oreTarget--;
            }
        }

        int defenders = Math.Min(5, 2 + mineDepth / 2);
        for (int d = 0; d < defenders; d++)
        {
            var pt = FindAnyFreeFloor(data, occupied, rng, minX: 12);
            if (pt.HasValue) AddUniqueMarker(data, occupied, DungeonMarkerType.EnemyPatrol, pt.Value.x, pt.Value.y);
        }

        return data;
    }

    /// <summary>
    /// Hand-crafted 3-zone Merchant Hub (Floor 5) and Event Sanctuary (Floors 4, 8, 14, 18):
    /// West Arrival Vestibule -> Central Market/Shrine Courtyard -> East Exit Hall.
    /// </summary>
    private static DungeonGridData GenerateSanctuary(int floorNumber, DungeonFloorType floorType, int seed)
    {
        int w = 36;
        int h = 28;
        var data = new DungeonGridData(w, h, seed);

        // West Vestibule
        CarveRect(data, 2, 10, 7, 8, DungeonGridData.CellFloor);
        CarveRect(data, 9, 12, 3, 4, DungeonGridData.CellFloor);
        // Central Courtyard + North Market Alcove + South Shrine Alcove
        CarveRect(data, 12, 6, 13, 16, DungeonGridData.CellFloor);
        CarveRect(data, 15, 2, 7, 4, DungeonGridData.CellFloor);
        CarveRect(data, 15, 22, 7, 4, DungeonGridData.CellFloor);
        // East Exit Archway & Hall
        CarveRect(data, 25, 12, 3, 4, DungeonGridData.CellFloor);
        CarveRect(data, 28, 9, 6, 10, DungeonGridData.CellFloor);

        PaintRoomFloorStyle(data, new RoomRect { x = 12, y = 6, w = 13, h = 16 }, DungeonGridData.FloorStone, inset: 0);
        PaintRoomFloorStyle(data, new RoomRect { x = 15, y = 2, w = 7, h = 4 }, DungeonGridData.FloorStone, inset: 0);
        PaintRoomFloorStyle(data, new RoomRect { x = 15, y = 22, w = 7, h = 4 }, DungeonGridData.FloorMoss, inset: 0);

        var occupied = new HashSet<GridPoint>();
        AddUniqueMarker(data, occupied, DungeonMarkerType.PlayerSpawn, 6, 14);
        AddUniqueMarker(data, occupied, DungeonMarkerType.EntrancePortal, 4, 14);
        AddUniqueMarker(data, occupied, DungeonMarkerType.ExitPortal, 31, 14);
        AddUniqueMarker(data, occupied, DungeonMarkerType.Campfire, 18, 14);
        // Centered cleanly in North Alcove with 1+ tile margin from north wall so Merchant tent never clips walls
        AddUniqueMarker(data, occupied, DungeonMarkerType.MerchantNPC, 18, 23);

        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 13, 8, (int)LandmarkKind.BrokenRuins);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 23, 8, (int)LandmarkKind.BrokenRuins);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 13, 19, (int)LandmarkKind.GlowingRunePillar);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 23, 19, (int)LandmarkKind.GlowingRunePillar);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 15, 20, (int)LandmarkKind.FireBrazier);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 21, 20, (int)LandmarkKind.FireBrazier);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 14, 15, (int)LandmarkKind.SupplyBarrels);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 22, 15, (int)LandmarkKind.UrnCluster);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 29, 17, (int)LandmarkKind.BannerPost);

        if (floorType == DungeonFloorType.Event)
        {
            AddUniqueMarker(data, occupied, DungeonMarkerType.EventAltar, 18, 4);
            AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 16, 4, (int)LandmarkKind.GlowingRunePillar);
            AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceOre, 31, 17);

            // Event Floors 8 & 18 offer a quick return shortcut to Fixed Merchant Hub (Floor 5)
            if (floorNumber == 8 || floorNumber == 18)
            {
                AddUniqueMarker(data, occupied, DungeonMarkerType.ShortcutPortal, 22, 8, subIndex: DungeonFloorCatalog.MerchantHubFloor);
            }
        }
        else
        {
            AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 18, 4, (int)LandmarkKind.AncientStatue);
        }

        AddUniqueMarker(data, occupied, DungeonMarkerType.TreasureChest, 30, 11);
        return data;
    }

    /// <summary>
    /// Hand-crafted 4-zone Ecosystem Farm (Floor 20 Mushroom Cavern):
    /// Preserves exact world coordinates (-4.5..-1.5, -1.5..1.5) for all 16 FarmPlots so saves never drift!
    /// </summary>
    private static DungeonGridData GenerateEcosystemFarm(Random rng, int seed)
    {
        int w = 32;
        int h = 26;
        // ox = -16, oy = -13 -> grid (11..14, 11..14) maps to world (-4.5..-1.5, -1.5..1.5)
        var data = new DungeonGridData(w, h, seed);

        // West Arrival Camp
        CarveRect(data, 2, 10, 7, 9, DungeonGridData.CellFloor);
        // Central Farm Terrace
        CarveRect(data, 9, 8, 9, 10, DungeonGridData.CellFloor);
        // South-East Pond Basin + Perimeter Loop
        CarveRect(data, 18, 3, 12, 10, DungeonGridData.CellFloor);
        // North-East Foraging Grove & Exit
        CarveRect(data, 15, 16, 15, 8, DungeonGridData.CellFloor);
        // Connect East side loop around pond and grove
        CarveRect(data, 26, 11, 4, 7, DungeonGridData.CellFloor);

        // East Foraging Grove uses MossGrass; Arrival camp uses Stone
        PaintRoomFloorStyle(data, new RoomRect { x = 2, y = 10, w = 7, h = 9 }, DungeonGridData.FloorStone, inset: 0);
        PaintRoomFloorStyle(data, new RoomRect { x = 9, y = 8, w = 20, h = 16 }, DungeonGridData.FloorMoss, inset: 0);

        // Organic pond in South-East corner (x=21..25, y=4..7)
        for (int x = 21; x <= 25; x++)
        {
            for (int y = 4; y <= 7; y++)
            {
                if ((x == 21 || x == 25) && (y == 4 || y == 7) && rng.NextDouble() < 0.5) continue;
                data.cells[x, y] = DungeonGridData.CellWater;
            }
        }

        var occupied = new HashSet<GridPoint>();
        AddUniqueMarker(data, occupied, DungeonMarkerType.PlayerSpawn, 5, 13);
        AddUniqueMarker(data, occupied, DungeonMarkerType.EntrancePortal, 3, 13);
        AddUniqueMarker(data, occupied, DungeonMarkerType.ExitPortal, 28, 21);
        AddUniqueMarker(data, occupied, DungeonMarkerType.Campfire, 5, 17);
        AddUniqueMarker(data, occupied, DungeonMarkerType.WaterSource, 23, 6);

        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 10, 16, (int)LandmarkKind.StoneLantern);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 15, 16, (int)LandmarkKind.GiantMushroom);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 19, 9, (int)LandmarkKind.GiantMushroom);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 7, 17, (int)LandmarkKind.SupplyBarrels);

        // Deterministic 4x4 FarmPlot grid at world (-4.5..-1.5, -1.5..1.5)
        for (int x = 11; x <= 14; x++)
        {
            for (int y = 11; y <= 14; y++)
            {
                AddUniqueMarker(data, occupied, DungeonMarkerType.FarmPlot, x, y);
            }
        }

        AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceTree, 4, 11);
        AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceTree, 17, 21);
        AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceTree, 22, 22);
        AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceOre, 28, 13);
        AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceOre, 20, 19);
        AddUniqueMarker(data, occupied, DungeonMarkerType.TreasureChest, 28, 5);

        return data;
    }

    /// <summary>
    /// Hand-crafted 3-zone Boss Arena (Floor 15):
    /// West Vantage Antechamber (with Graveyard Warning) -> Central Grand Boss Hall -> East Reward Vault.
    /// </summary>
    private static DungeonGridData GenerateBossArena(int seed)
    {
        int w = 42;
        int h = 30;
        var data = new DungeonGridData(w, h, seed);

        // West Vantage Antechamber
        CarveRect(data, 2, 10, 7, 10, DungeonGridData.CellFloor);
        // Wide Observation Archway
        CarveRect(data, 9, 13, 3, 4, DungeonGridData.CellFloor);
        // Central Grand Boss Hall
        CarveRect(data, 12, 3, 20, 24, DungeonGridData.CellFloor);
        // East Reward Vault Archway & Chamber
        CarveRect(data, 32, 13, 2, 4, DungeonGridData.CellFloor);
        CarveRect(data, 34, 9, 6, 12, DungeonGridData.CellFloor);

        PaintRoomFloorStyle(data, new RoomRect { x = 15, y = 7, w = 14, h = 16 }, DungeonGridData.FloorStone, inset: 0);
        PaintRoomFloorStyle(data, new RoomRect { x = 34, y = 9, w = 6, h = 12 }, DungeonGridData.FloorStone, inset: 0);

        // 4 tactical 2x2 arena pillars for kiting & cover
        CarveRect(data, 16, 6, 2, 2, DungeonGridData.CellWall);
        CarveRect(data, 16, 22, 2, 2, DungeonGridData.CellWall);
        CarveRect(data, 26, 6, 2, 2, DungeonGridData.CellWall);
        CarveRect(data, 26, 22, 2, 2, DungeonGridData.CellWall);

        var occupied = new HashSet<GridPoint>();
        AddUniqueMarker(data, occupied, DungeonMarkerType.PlayerSpawn, 6, 15);
        AddUniqueMarker(data, occupied, DungeonMarkerType.EntrancePortal, 4, 15);
        // Placed at x=20 so players standing in the Vantage archway (x=10..12) can spot the Boss within camera half-width (~8.9)
        AddUniqueMarker(data, occupied, DungeonMarkerType.BossSpawn, 20, 15);
        AddUniqueMarker(data, occupied, DungeonMarkerType.ExitPortal, 37, 15);
        AddUniqueMarker(data, occupied, DungeonMarkerType.TreasureChest, 37, 19);
        AddUniqueMarker(data, occupied, DungeonMarkerType.ResourceOre, 37, 11);

        // Environmental Storytelling: Graveyard & Bone warning in Antechamber + Braziers & Banners in Arena
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 7, 18, (int)LandmarkKind.BossGraveWarning);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 7, 12, (int)LandmarkKind.BannerPost);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 8, 16, (int)LandmarkKind.BonePile);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 13, 5, (int)LandmarkKind.FireBrazier);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 13, 24, (int)LandmarkKind.FireBrazier);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 30, 5, (int)LandmarkKind.GlowingRunePillar);
        AddUniqueMarker(data, occupied, DungeonMarkerType.LandmarkProp, 30, 24, (int)LandmarkKind.GlowingRunePillar);

        return data;
    }

    /// <summary>
    /// Guarantees via BFS flood-fill that every single marker is reachable from PlayerSpawn.
    /// If any region/marker is unreachable, carves a 3-tile wide corridor to connect it.
    /// </summary>
    public static void EnsureConnectivityAndValidate(DungeonGridData data)
    {
        GridPoint spawn = new GridPoint(data.width / 2, data.height / 2);
        for (int i = 0; i < data.markers.Count; i++)
        {
            if (data.markers[i].type == DungeonMarkerType.PlayerSpawn)
            {
                spawn = new GridPoint(data.markers[i].x, data.markers[i].y);
                break;
            }
        }
        data.cells[spawn.x, spawn.y] = DungeonGridData.CellFloor;

        var visited = RunBFS(data, spawn);

        for (int i = 0; i < data.markers.Count; i++)
        {
            var m = data.markers[i];
            if (m.type == DungeonMarkerType.WaterSource) continue;

            data.cells[m.x, m.y] = DungeonGridData.CellFloor;
            var target = new GridPoint(m.x, m.y);
            if (!visited.Contains(target))
            {
                GridPoint nearest = FindNearestPoint(visited, target);
                CarveWideCorridor(data, nearest.x, nearest.y, target.x, target.y, true, radius: 1);
                visited = RunBFS(data, spawn);
            }
        }
    }

    private static void ConnectAllFloorRegions(DungeonGridData data, int startX, int startY)
    {
        var mainSet = RunBFS(data, new GridPoint(startX, startY));
        for (int x = 2; x < data.width - 2; x++)
        {
            for (int y = 2; y < data.height - 2; y++)
            {
                if (data.cells[x, y] != DungeonGridData.CellFloor) continue;
                var pt = new GridPoint(x, y);
                if (mainSet.Contains(pt)) continue;

                GridPoint nearest = FindNearestPoint(mainSet, pt);
                CarveWideCorridor(data, nearest.x, nearest.y, pt.x, pt.y, true, radius: 1);
                mainSet = RunBFS(data, new GridPoint(startX, startY));
            }
        }
    }

    public static HashSet<GridPoint> RunBFS(DungeonGridData data, GridPoint start)
    {
        var visited = new HashSet<GridPoint>();
        if (!data.IsWalkable(start.x, start.y)) return visited;

        var queue = new Queue<GridPoint>();
        queue.Enqueue(start);
        visited.Add(start);

        int[] dx = { 1, -1, 0, 0 };
        int[] dy = { 0, 0, 1, -1 };

        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            for (int d = 0; d < 4; d++)
            {
                int nx = cur.x + dx[d];
                int ny = cur.y + dy[d];
                var np = new GridPoint(nx, ny);
                if (data.IsWalkable(nx, ny) && visited.Add(np))
                {
                    queue.Enqueue(np);
                }
            }
        }
        return visited;
    }

    private static GridPoint FindNearestPoint(HashSet<GridPoint> set, GridPoint target)
    {
        GridPoint best = target;
        int bestDist = int.MaxValue;
        foreach (var p in set)
        {
            int d = Math.Abs(p.x - target.x) + Math.Abs(p.y - target.y);
            if (d < bestDist)
            {
                bestDist = d;
                best = p;
            }
        }
        return best;
    }

    private static void CarveRect(DungeonGridData data, int rx, int ry, int rw, int rh, int cellVal)
    {
        for (int x = rx; x < rx + rw; x++)
        {
            for (int y = ry; y < ry + rh; y++)
            {
                if (x > 0 && y > 0 && x < data.width - 1 && y < data.height - 1)
                {
                    data.cells[x, y] = cellVal;
                }
            }
        }
    }

    private static void CarveWideCorridor(DungeonGridData data, int x0, int y0, int x1, int y1, bool horizFirst, int radius = 1)
    {
        int x = x0;
        int y = y0;

        void CarveBrush(int cx, int cy)
        {
            for (int ox = -radius; ox <= radius; ox++)
            {
                for (int oy = -radius; oy <= radius; oy++)
                {
                    int tx = cx + ox;
                    int ty = cy + oy;
                    if (tx > 0 && ty > 0 && tx < data.width - 1 && ty < data.height - 1)
                    {
                        data.cells[tx, ty] = DungeonGridData.CellFloor;
                    }
                }
            }
        }

        if (horizFirst)
        {
            while (x != x1) { CarveBrush(x, y); x += Math.Sign(x1 - x); }
            while (y != y1) { CarveBrush(x, y); y += Math.Sign(y1 - y); }
        }
        else
        {
            while (y != y1) { CarveBrush(x, y); y += Math.Sign(y1 - y); }
            while (x != x1) { CarveBrush(x, y); x += Math.Sign(x1 - x); }
        }
        CarveBrush(x1, y1);
    }

    private static void CarveNarrowCorridor(DungeonGridData data, int x0, int y0, int x1, int y1)
    {
        int x = x0;
        int y = y0;
        void Brush2(int cx, int cy)
        {
            for (int ox = 0; ox <= 1; ox++)
            {
                for (int oy = 0; oy <= 1; oy++)
                {
                    int tx = cx + ox;
                    int ty = cy + oy;
                    if (tx > 0 && ty > 0 && tx < data.width - 1 && ty < data.height - 1)
                    {
                        data.cells[tx, ty] = DungeonGridData.CellFloor;
                    }
                }
            }
        }
        while (x != x1) { Brush2(x, y); x += Math.Sign(x1 - x); }
        while (y != y1) { Brush2(x, y); y += Math.Sign(y1 - y); }
        Brush2(x1, y1);
    }

    private static int CountWallNeighbors(DungeonGridData data, int cx, int cy)
    {
        int count = 0;
        for (int ox = -1; ox <= 1; ox++)
        {
            for (int oy = -1; oy <= 1; oy++)
            {
                if (ox == 0 && oy == 0) continue;
                int nx = cx + ox;
                int ny = cy + oy;
                if (!data.InBounds(nx, ny) || data.cells[nx, ny] == DungeonGridData.CellWall) count++;
            }
        }
        return count;
    }

    private static void PaintRoomFloorStyle(DungeonGridData data, RoomRect room, int style, int inset)
    {
        int x0 = Math.Max(1, room.x + inset);
        int y0 = Math.Max(1, room.y + inset);
        int x1 = Math.Min(data.width - 2, room.x + room.w - 1 - inset);
        int y1 = Math.Min(data.height - 2, room.y + room.h - 1 - inset);
        for (int x = x0; x <= x1; x++)
        {
            for (int y = y0; y <= y1; y++)
            {
                if (data.cells[x, y] == DungeonGridData.CellFloor)
                {
                    data.floorStyle[x, y] = style;
                }
            }
        }
    }

    private static GridPoint? FindFreeFloorInRoom(DungeonGridData data, RoomRect room, HashSet<GridPoint> occupied, bool preferOffset)
    {
        // Pass 0: strictly prefer room interior (>=1 tile from outer wall) so bosses/props never clip corners
        int ix0 = room.w >= 4 ? room.x + 1 : room.x;
        int ix1 = room.w >= 4 ? room.x + room.w - 2 : room.x + room.w - 1;
        int iy0 = room.h >= 4 ? room.y + 1 : room.y;
        int iy1 = room.h >= 4 ? room.y + room.h - 2 : room.y + room.h - 1;

        int sx = preferOffset ? ix0 : room.CenterX;
        int sy = preferOffset ? iy0 : room.CenterY;
        var preferred = new GridPoint(sx, sy);
        if (data.IsWalkable(preferred.x, preferred.y) && !occupied.Contains(preferred))
        {
            return preferred;
        }

        for (int pass = 0; pass < 2; pass++)
        {
            int x0 = pass == 0 ? ix0 : room.x;
            int x1 = pass == 0 ? ix1 : room.x + room.w - 1;
            int y0 = pass == 0 ? iy0 : room.y;
            int y1 = pass == 0 ? iy1 : room.y + room.h - 1;

            for (int x = x0; x <= x1; x++)
            {
                for (int y = y0; y <= y1; y++)
                {
                    var p = new GridPoint(x, y);
                    if (data.IsWalkable(x, y) && !occupied.Contains(p))
                        return p;
                }
            }
        }
        return null;
    }

    private static GridPoint? FindAnyFreeFloor(DungeonGridData data, HashSet<GridPoint> occupied, Random rng, int minX = 2)
    {
        for (int attempt = 0; attempt < 200; attempt++)
        {
            int x = rng.Next(minX, data.width - 2);
            int y = rng.Next(2, data.height - 2);
            var p = new GridPoint(x, y);
            if (data.IsWalkable(x, y) && !occupied.Contains(p)) return p;
        }
        return null;
    }

    private static void AddUniqueMarker(DungeonGridData data, HashSet<GridPoint> occupied, DungeonMarkerType type, int x, int y, int subIndex = 0)
    {
        x = Math.Max(1, Math.Min(data.width - 2, x));
        y = Math.Max(1, Math.Min(data.height - 2, y));
        var p = new GridPoint(x, y);
        if (occupied.Contains(p) && type != DungeonMarkerType.WaterSource)
        {
            int[] dx = { 1, -1, 0, 0, 1, -1 };
            int[] dy = { 0, 0, 1, -1, 1, -1 };
            for (int d = 0; d < dx.Length; d++)
            {
                var alt = new GridPoint(x + dx[d], y + dy[d]);
                if (alt.x > 0 && alt.y > 0 && alt.x < data.width - 1 && alt.y < data.height - 1 && !occupied.Contains(alt))
                {
                    p = alt;
                    break;
                }
            }
        }

        if (type != DungeonMarkerType.WaterSource)
        {
            data.cells[p.x, p.y] = DungeonGridData.CellFloor;
            occupied.Add(p);
        }

        data.markers.Add(new GridMarker
        {
            type = type,
            x = p.x,
            y = p.y,
            subIndex = subIndex
        });
    }
}
