using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Weighted Ore distribution & Enemy scaling table across Mine Hub depths (1..10+)
/// and Dungeon floors (1..100).
/// </summary>
public static class DungeonOreTable
{
    public struct OreWeight
    {
        public string prefabName;
        public string nodeDataName;
        public float weight;
    }

    public static OreWeight[] GetOreWeightsForDepth(int effectiveDepth)
    {
        if (effectiveDepth <= 1)
        {
            return new[]
            {
                new OreWeight { prefabName = "OreNode_Copper", nodeDataName = "Node_Ore_Copper", weight = 50f },
                new OreWeight { prefabName = "OreNode_Iron",   nodeDataName = "Node_Ore_Iron",   weight = 25f },
                new OreWeight { prefabName = "Node_Stone",     nodeDataName = "Node_Stone",      weight = 25f }
            };
        }

        if (effectiveDepth == 2)
        {
            return new[]
            {
                new OreWeight { prefabName = "OreNode_Copper", nodeDataName = "Node_Ore_Copper", weight = 30f },
                new OreWeight { prefabName = "OreNode_Iron",   nodeDataName = "Node_Ore_Iron",   weight = 40f },
                new OreWeight { prefabName = "OreNode_Gold",   nodeDataName = "Node_Ore_Gold",   weight = 20f },
                new OreWeight { prefabName = "Node_Stone",     nodeDataName = "Node_Stone",      weight = 10f }
            };
        }

        if (effectiveDepth == 3)
        {
            return new[]
            {
                new OreWeight { prefabName = "OreNode_Iron",    nodeDataName = "Node_Ore_Iron",    weight = 30f },
                new OreWeight { prefabName = "OreNode_Gold",    nodeDataName = "Node_Ore_Gold",    weight = 35f },
                new OreWeight { prefabName = "OreNode_Emerald", nodeDataName = "Node_Ore_Emerald", weight = 25f },
                new OreWeight { prefabName = "OreNode_Copper",  nodeDataName = "Node_Ore_Copper",  weight = 10f }
            };
        }

        if (effectiveDepth == 4)
        {
            return new[]
            {
                new OreWeight { prefabName = "OreNode_Gold",    nodeDataName = "Node_Ore_Gold",    weight = 25f },
                new OreWeight { prefabName = "OreNode_Emerald", nodeDataName = "Node_Ore_Emerald", weight = 35f },
                new OreWeight { prefabName = "OreNode_Mythril", nodeDataName = "Node_Ore_Mythril", weight = 30f },
                new OreWeight { prefabName = "OreNode_Iron",    nodeDataName = "Node_Ore_Iron",    weight = 10f }
            };
        }

        if (effectiveDepth == 5)
        {
            return new[]
            {
                new OreWeight { prefabName = "OreNode_Emerald", nodeDataName = "Node_Ore_Emerald", weight = 25f },
                new OreWeight { prefabName = "OreNode_Mythril", nodeDataName = "Node_Ore_Mythril", weight = 35f },
                new OreWeight { prefabName = "OreNode_Ruby",    nodeDataName = "Node_Ore_Ruby",    weight = 30f },
                new OreWeight { prefabName = "OreNode_Gold",    nodeDataName = "Node_Ore_Gold",    weight = 10f }
            };
        }

        // Depth 6+
        return new[]
        {
            new OreWeight { prefabName = "OreNode_Mythril",  nodeDataName = "Node_Ore_Mythril",  weight = 25f },
            new OreWeight { prefabName = "OreNode_Ruby",     nodeDataName = "Node_Ore_Ruby",     weight = 35f },
            new OreWeight { prefabName = "OreNode_Amethyst", nodeDataName = "Node_Ore_Amethyst", weight = 30f },
            new OreWeight { prefabName = "OreNode_Emerald",  nodeDataName = "Node_Ore_Emerald",  weight = 10f }
        };
    }

    public static int GetEffectiveDepthForMineDepth(int mineDepth)
    {
        if (mineDepth <= 1) return 1;
        if (mineDepth == 2) return 2;
        if (mineDepth <= 4) return 3;
        if (mineDepth <= 6) return 4;
        if (mineDepth <= 8) return 5;
        return 6;
    }

    public static string GetOreSummaryLabel(int effectiveDepth)
    {
        switch (effectiveDepth)
        {
            case 1: return "Đá, Đồng, Sắt";
            case 2: return "Đồng, Sắt, Vàng";
            case 3: return "Sắt, Vàng, Lục Bảo";
            case 4: return "Vàng, Lục Bảo, Mythril";
            case 5: return "Lục Bảo, Mythril, Hồng Ngọc";
            default: return "Mythril, Hồng Ngọc, Tử Tinh";
        }
    }

    public static OreWeight RollOreWeight(int effectiveDepth)
    {
        OreWeight[] pool = GetOreWeightsForDepth(effectiveDepth);
        float total = 0f;
        for (int i = 0; i < pool.Length; i++) total += pool[i].weight;

        float roll = Random.Range(0f, total);
        float acc = 0f;
        for (int i = 0; i < pool.Length; i++)
        {
            acc += pool[i].weight;
            if (roll <= acc) return pool[i];
        }
        return pool[0];
    }

    public static string[] GetEnemyPrefabCandidates(DungeonBiome biome, int powerLevel, bool isBoss)
    {
        if (isBoss)
        {
            if (powerLevel >= 70 || biome == DungeonBiome.CrystalCitadel || biome == DungeonBiome.MoonlightSanctum)
                return new[] { "Boss_Skeleton_King", "Flying Rider", "Slime_Boss" };
            if (biome == DungeonBiome.MushroomCavern || powerLevel == 30)
                return new[] { "Slime_Boss", "Boss_Skeleton_King" };
            return new[] { "Boss_Skeleton_King", "Slime_Boss" };
        }

        switch (biome)
        {
            case DungeonBiome.AncientRuins:
                return powerLevel >= 8
                    ? new[] { "Skeleton_0", "Skeleton_Bowman", "Bat", "Slime_0" }
                    : new[] { "Slime_0", "Rat", "Bat", "Skeleton_0" };
            case DungeonBiome.MushroomCavern:
                return new[] { "Slime_0", "ME1", "Bat", "Range" };
            case DungeonBiome.GeothermalDepths:
                return new[] { "Bat", "Flying", "ME2", "Skeleton_Bowman" };
            case DungeonBiome.MoonlightSanctum:
                return new[] { "Skeleton_Bowman", "Range", "Flying", "Skeleton_0" };
            case DungeonBiome.CrystalCitadel:
                return new[] { "ME2", "Flying Rider", "Skeleton_Bowman", "Range" };
            default:
                return new[] { "Slime_0", "Skeleton_0", "Bat" };
        }
    }

    /// <summary>
    /// Scales EnemyStats cleanly to match floor 1..100 or Mine Depth 1..10+.
    /// </summary>
    public static void ApplyPowerScaling(EnemyStats enemy, int powerLevel, bool isBoss)
    {
        if (enemy == null || enemy.enemyData == null) return;
        int lvl = Mathf.Clamp(powerLevel, 1, 120);
        float hpScale = 1f + (lvl - 1) * 0.14f;
        int baseHp = Mathf.Max(5, enemy.enemyData.maxHealth);
        int atkBonus = Mathf.RoundToInt((lvl - 1) * (isBoss ? 2.1f : 1.7f));
        int defBonus = (lvl - 1) / 4;
        int spdBonus = (lvl - 1) / 6;

        if (isBoss)
        {
            hpScale *= 1.35f;
            atkBonus += 3;
            defBonus += 1;
        }

        enemy.maxHealthScaled = Mathf.Max(8, Mathf.RoundToInt(baseHp * hpScale));
        enemy.currentHealth = enemy.maxHealthScaled;
        enemy.scaledATKBonus = atkBonus;
        enemy.scaledDEFBonus = defBonus;
        enemy.scaledSpeedBonus = spdBonus;
    }

    public static ItemRequirement[] GetOfferingRequirementsForFloor(int floor)
    {
        ItemData[] all = GameAssetHelper.LoadAll<ItemData>();
        ItemData wood = FindItem(all, "Res_Wood");
        ItemData stone = FindItem(all, "Res_Stone");
        ItemData copper = FindItem(all, "Ore_Copper");
        ItemData iron = FindItem(all, "Ore_Iron");
        ItemData gold = FindItem(all, "Ore_Gold");
        ItemData emerald = FindItem(all, "Ore_Emerald");
        ItemData mythril = FindItem(all, "Ore_Mythril");
        ItemData wheat = FindItem(all, "Wheat");
        ItemData carrot = FindItem(all, "Carrot");
        ItemData cabbage = FindItem(all, "Cabbage");
        ItemData cucumber = FindItem(all, "Cucumber");
        ItemData tomato = FindItem(all, "Tomato");
        ItemData corn = FindItem(all, "Corn");
        ItemData chilli = FindItem(all, "Chilli");
        ItemData carp = FindItem(all, "Fish_Carp");
        ItemData goldfish = FindItem(all, "Fish_Goldfish");
        ItemData perch = FindItem(all, "Fish_Perch");

        var list = new List<ItemRequirement>();
        void AddReq(ItemData item, int amount)
        {
            if (item != null && amount > 0) list.Add(new ItemRequirement { item = item, amount = amount });
        }

        switch (floor)
        {
            case 2:
                AddReq(wood, 4); AddReq(stone, 3);
                break;
            case 3:
                AddReq(wheat, 3); AddReq(copper, 3);
                break;
            case 6:
                AddReq(carrot, 3); AddReq(carp, 2);
                break;
            case 7:
                AddReq(tomato, 3); AddReq(copper, 4);
                break;
            case 11:
                AddReq(cabbage, 3); AddReq(iron, 3);
                break;
            case 12:
                AddReq(cucumber, 3); AddReq(goldfish, 2);
                break;
            case 13:
                AddReq(corn, 3); AddReq(iron, 4);
                break;
            case 16:
                AddReq(chilli, 3); AddReq(gold, 3);
                break;
            case 17:
                AddReq(perch, 2); AddReq(gold, 4);
                break;
            default:
                int depth = DungeonFloorCatalog.GetEffectiveOreDepthForFloor(floor);
                if (depth <= 1) { AddReq(wood, 4); AddReq(stone, 3); }
                else if (depth == 2) { AddReq(copper, 3); AddReq(carrot, 3); }
                else if (depth == 3) { AddReq(iron, 4); AddReq(corn, 3); }
                else if (depth == 4) { AddReq(gold, 4); AddReq(chilli ?? wood, 3); }
                else { AddReq(emerald ?? mythril ?? gold ?? iron, 3); AddReq(stone, 5); }
                break;
        }

        return list.ToArray();
    }

    public static string FormatOfferingSummary(ItemRequirement[] reqs)
    {
        if (reqs == null || reqs.Length == 0) return string.Empty;
        var parts = new List<string>(reqs.Length);
        for (int i = 0; i < reqs.Length; i++)
        {
            if (reqs[i] != null && reqs[i].item != null && reqs[i].amount > 0)
            {
                parts.Add($"{reqs[i].amount} {reqs[i].item.itemName}");
            }
        }
        return string.Join(", ", parts);
    }

    private static ItemData FindItem(ItemData[] items, string name)
    {
        if (items == null) return null;
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null && string.Equals(items[i].name, name, System.StringComparison.OrdinalIgnoreCase))
                return items[i];
        }
        return null;
    }
}
