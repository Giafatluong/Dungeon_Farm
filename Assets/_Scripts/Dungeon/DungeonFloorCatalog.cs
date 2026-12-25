using System;
using UnityEngine;

public enum DungeonFloorType
{
    Exploration,
    Event,
    EcosystemFarm,
    MineHub,
    MerchantHub,
    Boss
}

public enum DungeonBiome
{
    AncientRuins,
    MushroomCavern,
    GeothermalDepths,
    MoonlightSanctum,
    CrystalCitadel
}

public enum FloorUnlockConditionType
{
    None,
    ResourceOffering,
    DefeatBoss
}

public enum MapLayoutCategory
{
    ExplorationA,
    ExplorationB,
    EventSanctuary,
    MineCavern,
    EcosystemFarm,
    BossArena
}

[Serializable]
public class DungeonFloorDescriptor
{
    public int floorNumber;
    public string floorName;
    public string subTitle;
    public DungeonBiome biome;
    public DungeonFloorType floorType;
    public FloorUnlockConditionType unlockCondition;
    public MapLayoutCategory layoutCategory;
    public string bossName;
    public string biomeBonusDescription;
    public int effectiveOreDepth;
    public int enemyPowerLevel;
}

public static class DungeonFloorCatalog
{
    /// <summary>
    /// Number of floors currently playable. Floors above it are kept in code (Boss Arena 15, Ecosystem Farm 20...)
    /// but cannot be reached; raise this value to bring them back.
    /// </summary>
    public const int MaxFloor = 10;
    public const int MerchantHubFloor = 5;
    public const int MineHubFloor = 10;

    public static bool IsEcosystemFarmFloor(int floor)
    {
        return floor == 20 || floor == 40 || floor == 60 || floor == 80;
    }

    public static bool IsBossMilestoneFloor(int floor)
    {
        return floor == 15 || floor == 30 || floor == 50 || floor == 70 || floor == 90 || floor == 100;
    }

    public static bool IsSafeHubFloor(int floor)
    {
        return floor == MerchantHubFloor || IsEcosystemFarmFloor(floor) || GetFloorType(floor) == DungeonFloorType.Event;
    }

    public static DungeonBiome GetBiomeForFloor(int floor)
    {
        if (floor <= 19) return DungeonBiome.AncientRuins;
        if (floor <= 39) return DungeonBiome.MushroomCavern;
        if (floor <= 59) return DungeonBiome.GeothermalDepths;
        if (floor <= 79) return DungeonBiome.MoonlightSanctum;
        return DungeonBiome.CrystalCitadel;
    }

    public static DungeonFloorType GetFloorType(int floor)
    {
        if (floor <= 0) return DungeonFloorType.Exploration;
        if (floor == MerchantHubFloor) return DungeonFloorType.MerchantHub;
        if (floor == MineHubFloor) return DungeonFloorType.MineHub;
        if (IsEcosystemFarmFloor(floor)) return DungeonFloorType.EcosystemFarm;
        if (IsBossMilestoneFloor(floor)) return DungeonFloorType.Boss;

        // Every floor ending in 4 or 8 (except special hubs) is a safe Event Sanctuary floor
        int mod10 = floor % 10;
        if (mod10 == 4 || mod10 == 8)
            return DungeonFloorType.Event;

        return DungeonFloorType.Exploration;
    }

    public static FloorUnlockConditionType GetUnlockCondition(int floor)
    {
        if (floor <= 0) return FloorUnlockConditionType.None;
        DungeonFloorType type = GetFloorType(floor);
        if (type == DungeonFloorType.Event || type == DungeonFloorType.EcosystemFarm ||
            type == DungeonFloorType.MerchantHub || type == DungeonFloorType.MineHub)
        {
            return FloorUnlockConditionType.None;
        }

        if (type == DungeonFloorType.Boss || floor == 1 || floor % 10 == 9)
        {
            return FloorUnlockConditionType.DefeatBoss;
        }

        return FloorUnlockConditionType.ResourceOffering;
    }

    public static MapLayoutCategory GetLayoutCategory(int floor)
    {
        DungeonFloorType type = GetFloorType(floor);
        switch (type)
        {
            case DungeonFloorType.Event:
            case DungeonFloorType.MerchantHub:
                return MapLayoutCategory.EventSanctuary;
            case DungeonFloorType.MineHub:
                return MapLayoutCategory.MineCavern;
            case DungeonFloorType.EcosystemFarm:
                return MapLayoutCategory.EcosystemFarm;
            case DungeonFloorType.Boss:
                return MapLayoutCategory.BossArena;
            default:
                return (floor % 2 == 1) ? MapLayoutCategory.ExplorationA : MapLayoutCategory.ExplorationB;
        }
    }

    public static DungeonFloorDescriptor GetFloorDescriptor(int floor)
    {
        int clamped = Mathf.Clamp(floor, 0, MaxFloor);
        DungeonBiome biome = GetBiomeForFloor(clamped);
        DungeonFloorType type = GetFloorType(clamped);
        FloorUnlockConditionType cond = GetUnlockCondition(clamped);
        MapLayoutCategory layout = GetLayoutCategory(clamped);

        int oreDepth = GetEffectiveOreDepthForFloor(clamped);
        string biomeLabel = GetBiomeDisplayName(biome);
        string typeLabel = GetFloorTypeDisplayName(type);

        string name;
        string subTitle;
        string bossName = "";
        string bonusDesc = "";

        if (clamped == MerchantHubFloor)
        {
            name = $"TẦNG {clamped}: TRẠM THƯƠNG NHÂN CỐ ĐỊNH";
            subTitle = "Khu An Toàn • Mua hạt giống cơ bản & Bán nông sản / tài nguyên dư";
            bonusDesc = "Không có quái vật. Thương nhân luôn túc trực mọi ngày.";
        }
        else if (clamped == MineHubFloor)
        {
            name = $"TẦNG {clamped}: HẦM MỎ TRUNG TÂM (MINE HUB)";
            subTitle = "Trạm Khai Khoáng • Đi sâu nhiều tầng mỏ (Độ sâu 1, 2, 3...)";
            bonusDesc = "Càng xuống sâu quái càng mạnh, quặng hiếm (Vàng, Lục Bảo, Mythril, Hồng Ngọc, Tử Tinh) càng nhiều.";
        }
        else if (clamped == 20)
        {
            name = "TẦNG 20: HANG NẤM ẨM (KHU FARM 2)";
            subTitle = "Khu Farm Hệ Sinh Thái • Độ ẩm tự nhiên vĩnh viễn";
            bonusDesc = "Đất luôn tự động giữ ẩm sau mỗi ngày! Trồng Nấm Phát Sáng & câu Lươn Hang Động.";
        }
        else if (clamped == 40)
        {
            name = "TẦNG 40: VƯỜN ĐỊA NHIỆT NÓNG (KHU FARM 3)";
            subTitle = "Khu Farm Hệ Sinh Thái • Đất ấm tăng tốc sinh trưởng x2";
            bonusDesc = "Cây được tưới tăng +2 ngày sinh trưởng mỗi ngày! Trồng Ớt Địa Nhiệt & câu Cá Koi Dung Nham.";
        }
        else if (clamped == 60)
        {
            name = "TẦNG 60: VƯỜN ÁNH TRĂNG BAN ĐÊM (KHU FARM 4)";
            subTitle = "Khu Farm Hệ Sinh Thái • Ánh trăng vĩnh cửu cả ngày lẫn đêm";
            bonusDesc = "Luôn tính là ban đêm: câu được Cá Ánh Trăng mọi lúc! Trồng Hoa Ánh Trăng.";
        }
        else if (clamped == 80)
        {
            name = "TẦNG 80: VƯỜN TINH THỂ & CỔ THỤ (KHU FARM 5)";
            subTitle = "Khu Farm Hệ Sinh Thái • Đất cộng hưởng tăng sản lượng thu hoạch";
            bonusDesc = "Mọi cây thu hoạch nhận thêm +1 sản lượng! Trồng Quả Tinh Thể & câu Cá Hồi Tinh Thể.";
        }
        else if (clamped == 100)
        {
            name = "TẦNG 100: ĐỈNH THÁP VĨNH CỬU (BOSS CUỐI)";
            subTitle = $"{biomeLabel} • Trận Chiến Cuối Cùng";
            bossName = "Chúa Tể Hư Không Tối Thượng";
            bonusDesc = "Đỉnh cao 100 tầng Hầm Ngục.";
        }
        else if (type == DungeonFloorType.Boss)
        {
            name = $"TẦNG {clamped}: ĐẠI SẢNH THỦ LĨNH";
            subTitle = $"{biomeLabel} • Boss Mốc Quan Trọng";
            bossName = GetMilestoneBossName(clamped);
            bonusDesc = "Hạ gục Thủ Lĩnh để mở vĩnh viễn Cổng Dịch Chuyển lên cụm tầng tiếp theo.";
        }
        else if (type == DungeonFloorType.Event)
        {
            name = $"TẦNG {clamped}: THÁNH ĐỊA SỰ KIỆN";
            subTitle = $"{biomeLabel} • Khu An Toàn (Bệ Sự Kiện & Thương Nhân Đặc Biệt)";
            bonusDesc = "Không có quái vật. Đổi bản vẽ chế tạo, hạt giống hiếm hoặc thử thách vận may.";
        }
        else
        {
            name = $"TẦNG {clamped}: {biomeLabel.ToUpper()}";
            subTitle = $"{typeLabel} • Điều kiện mở cổng: {GetConditionDisplayName(cond)}";
            if (cond == FloorUnlockConditionType.DefeatBoss)
            {
                bossName = GetGatekeeperName(biome, clamped);
            }
            bonusDesc = $"Quặng cấp {oreDepth} • Độ khó quái cấp {clamped}.";
        }

        return new DungeonFloorDescriptor
        {
            floorNumber = clamped,
            floorName = name,
            subTitle = subTitle,
            biome = biome,
            floorType = type,
            unlockCondition = cond,
            layoutCategory = layout,
            bossName = bossName,
            biomeBonusDescription = bonusDesc,
            effectiveOreDepth = oreDepth,
            enemyPowerLevel = Mathf.Max(1, clamped)
        };
    }

    public static int GetEffectiveOreDepthForFloor(int floor)
    {
        if (floor <= 15) return 1;
        if (floor <= 30) return 2;
        if (floor <= 50) return 3;
        if (floor <= 70) return 4;
        if (floor <= 85) return 5;
        return 6;
    }

    public static string GetBiomeDisplayName(DungeonBiome biome)
    {
        switch (biome)
        {
            case DungeonBiome.AncientRuins: return "Di Tích Cổ Xưa";
            case DungeonBiome.MushroomCavern: return "Hang Nấm Phát Quang";
            case DungeonBiome.GeothermalDepths: return "Vực Địa Nhiệt";
            case DungeonBiome.MoonlightSanctum: return "Thánh Điện Ánh Trăng";
            case DungeonBiome.CrystalCitadel: return "Thành Trì Tinh Thể";
            default: return "Hầm Ngục";
        }
    }

    public static string GetFloorTypeDisplayName(DungeonFloorType type)
    {
        switch (type)
        {
            case DungeonFloorType.Exploration: return "Thám Hiểm & Dâng Lễ";
            case DungeonFloorType.Event: return "Sự Kiện An Toàn";
            case DungeonFloorType.EcosystemFarm: return "Khu Farm Hệ Sinh Thái";
            case DungeonFloorType.MineHub: return "Hầm Mỏ (Mine Hub)";
            case DungeonFloorType.MerchantHub: return "Thương Nhân Cố Định";
            case DungeonFloorType.Boss: return "Tầng Thủ Lĩnh";
            default: return "Hầm Ngục";
        }
    }

    public static string GetConditionDisplayName(FloorUnlockConditionType cond)
    {
        switch (cond)
        {
            case FloorUnlockConditionType.None: return "Mở sẵn";
            case FloorUnlockConditionType.ResourceOffering: return "Dâng Lễ Vật mở cổng";
            case FloorUnlockConditionType.DefeatBoss: return "Hạ gục Thủ Lĩnh gác cổng";
            default: return "Mở cổng";
        }
    }

    public static void GetBiomePalette(DungeonBiome biome, out Color floorTint, out Color wallTint, out Color ambientLight)
    {
        switch (biome)
        {
            case DungeonBiome.MushroomCavern:
                floorTint = new Color(0.76f, 0.90f, 0.88f, 1f);
                wallTint = new Color(0.60f, 0.78f, 0.82f, 1f);
                ambientLight = new Color(0.78f, 0.94f, 0.92f, 1f);
                break;
            case DungeonBiome.GeothermalDepths:
                floorTint = new Color(0.95f, 0.76f, 0.68f, 1f);
                wallTint = new Color(0.78f, 0.56f, 0.52f, 1f);
                ambientLight = new Color(1.0f, 0.84f, 0.72f, 1f);
                break;
            case DungeonBiome.MoonlightSanctum:
                floorTint = new Color(0.72f, 0.78f, 0.98f, 1f);
                wallTint = new Color(0.56f, 0.62f, 0.86f, 1f);
                ambientLight = new Color(0.72f, 0.78f, 1.0f, 1f);
                break;
            case DungeonBiome.CrystalCitadel:
                floorTint = new Color(0.86f, 0.80f, 1.0f, 1f);
                wallTint = new Color(0.72f, 0.64f, 0.96f, 1f);
                ambientLight = new Color(0.92f, 0.86f, 1.0f, 1f);
                break;
            default:
                floorTint = new Color(0.90f, 0.90f, 0.92f, 1f);
                wallTint = new Color(0.78f, 0.78f, 0.82f, 1f);
                ambientLight = new Color(0.92f, 0.92f, 0.96f, 1f);
                break;
        }
    }

    private static string GetMilestoneBossName(int floor)
    {
        switch (floor)
        {
            case 15: return "Bạo Chúa Hầm Mộ";
            case 30: return "Nấm Chúa Bào Tử Cổ Đại";
            case 50: return "Hỏa Ngục Cự Thú";
            case 70: return "Kỵ Sĩ Nguyệt Thực";
            case 90: return "Vệ Thần Tử Tinh";
            case 100: return "Chúa Tể Hư Không Tối Thượng";
            default: return $"Thủ Lĩnh Tầng {floor}";
        }
    }

    private static string GetGatekeeperName(DungeonBiome biome, int floor)
    {
        if (floor == 1) return "Vua Xương Khởi Nguyên";
        switch (biome)
        {
            case DungeonBiome.AncientRuins: return "Cận Vệ Xương Gác Cổng";
            case DungeonBiome.MushroomCavern: return "Nấm Độc Khổng Lồ";
            case DungeonBiome.GeothermalDepths: return "Quỷ Dơi Dung Nham";
            case DungeonBiome.MoonlightSanctum: return "Xạ Thủ Hư Vô";
            case DungeonBiome.CrystalCitadel: return "Hộ Vệ Tinh Thể";
            default: return "Thủ Lĩnh Gác Cổng";
        }
    }
}
