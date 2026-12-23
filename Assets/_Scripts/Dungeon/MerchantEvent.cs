using UnityEngine;
using System.Collections.Generic;

public class MerchantEvent : MonoBehaviour
{
    public static MerchantEvent Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [System.Serializable]
    public class FloorMerchantStatus
    {
        public int floorNumber;
        public bool hasMet;
        public int remainingDays = 5;
        public int cooldownDays = 0;
        public bool isPresent => hasMet ? (remainingDays > 0 && cooldownDays <= 0) : true;
    }

    public const int DefaultStayDuration = 5;
    public const int DefaultCooldownDuration = 3;

    [Header("Merchant State (Current Floor Dynamic Properties)")]
    public bool merchantActive
    {
        get => IsMerchantActiveForFloor(GetCurrentOrSelectedFloor());
        set { }
    }

    public int remainingDays
    {
        get => GetRemainingDaysForFloor(GetCurrentOrSelectedFloor());
        set { }
    }

    public int merchantCooldown
    {
        get => GetCooldownForFloor(GetCurrentOrSelectedFloor());
        set { }
    }

    public enum MerchantMode
    {
        Standard,
        FixedHub,
        SpecialEvent
    }

    [Header("Calendar Cycle Settings")]
    public MerchantMode currentMode = MerchantMode.Standard;
    [Tooltip("How many consecutive days the merchant remains stationed in the dungeon.")]
    public int stayDurationDays = 5;
    [Tooltip("How many days the merchant is away exploring/restocking before returning.")]
    public int cooldownDurationDays = 3;

    [Header("Seed Exchange")]
    public SeedTrade[] seedTrades;

    [Header("Ration Supplies")]
    public RationTrade[] rationTrades;

    [Header("Hub & Special Trades")]
    public GeneralBarterTrade[] generalTrades;
    public BlueprintTrade[] blueprintTrades;

    public event System.Action<SeedTrade> OnSeedTradeSuccess;
    public event System.Action<RationTrade> OnRationTradeSuccess;
    public event System.Action OnGeneralTradeSuccess;
    public event System.Action<string> OnTradeFailed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        RefreshCalendarStatus();
    }

    public static int GetCurrentOrSelectedFloor()
    {
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor >= 0)
            return ProgressionManager.Instance.currentFloor;
        return 1;
    }

    public static FloorMerchantStatus GetFloorMerchantStatus(int floor)
    {
        if (floor <= 0) floor = 1;
        FloorMerchantStatus status = new FloorMerchantStatus();
        status.floorNumber = floor;
        status.hasMet = PlayerPrefs.GetInt($"Merchant_Floor_{floor}_HasMet", 0) == 1;
        status.remainingDays = PlayerPrefs.GetInt($"Merchant_Floor_{floor}_RemainingDays", DefaultStayDuration);
        status.cooldownDays = PlayerPrefs.GetInt($"Merchant_Floor_{floor}_CooldownDays", 0);
        return status;
    }

    public static void SaveFloorMerchantStatus(FloorMerchantStatus status)
    {
        if (status == null) return;
        PlayerPrefs.SetInt($"Merchant_Floor_{status.floorNumber}_HasMet", status.hasMet ? 1 : 0);
        PlayerPrefs.SetInt($"Merchant_Floor_{status.floorNumber}_RemainingDays", status.remainingDays);
        PlayerPrefs.SetInt($"Merchant_Floor_{status.floorNumber}_CooldownDays", status.cooldownDays);
        PlayerPrefs.Save();
    }

    public static void RecordMerchantEncounter(int floor)
    {
        if (floor <= 0) return;
        FloorMerchantStatus status = GetFloorMerchantStatus(floor);
        if (!status.hasMet)
        {
            status.hasMet = true;
            if (status.remainingDays <= 0) status.remainingDays = DefaultStayDuration;
            status.cooldownDays = 0;
            SaveFloorMerchantStatus(status);
            Debug.Log($"[MerchantEvent] First encounter with Merchant on Floor {floor}! Registered with {status.remainingDays} days remaining.");
        }
    }

    public static bool HasMetMerchant(int floor)
    {
        if (floor <= 0) floor = 1;
        return PlayerPrefs.GetInt($"Merchant_Floor_{floor}_HasMet", 0) == 1;
    }

    public static bool HasMetAnyMerchant()
    {
        int maxFloor = GetMaxFloorsToCheck();
        for (int f = 1; f <= maxFloor; f++)
        {
            if (HasMetMerchant(f)) return true;
        }
        return false;
    }

    public static List<FloorMerchantStatus> GetAllDiscoveredMerchants()
    {
        List<FloorMerchantStatus> list = new List<FloorMerchantStatus>();
        int maxFloor = GetMaxFloorsToCheck();
        for (int f = 1; f <= maxFloor; f++)
        {
            if (HasMetMerchant(f))
            {
                list.Add(GetFloorMerchantStatus(f));
            }
        }
        return list;
    }

    public static int GetMaxFloorsToCheck()
    {
        int maxUnlocked = ProgressionManager.Instance != null ? ProgressionManager.Instance.highestUnlockedFloor : 1;
        return Mathf.Max(5, maxUnlocked + 1);
    }

    public static bool IsMerchantActiveForFloor(int floor)
    {
        if (floor == 0 || floor == DungeonFloorCatalog.MerchantHubFloor || DungeonFloorCatalog.GetFloorType(floor) == DungeonFloorType.Event) return true;
        if (floor < 0) floor = 1;
        FloorMerchantStatus status = GetFloorMerchantStatus(floor);
        // When unmet: always available for player to discover (remaining days do not decrease)
        if (!status.hasMet) return true;
        // When already met: active if days remain and not in cooldown
        return status.remainingDays > 0 && status.cooldownDays <= 0;
    }

    public static int GetRemainingDaysForFloor(int floor)
    {
        if (floor == 0) return DefaultStayDuration;
        if (floor < 0) floor = 1;
        FloorMerchantStatus status = GetFloorMerchantStatus(floor);
        return status.remainingDays;
    }

    public static int GetCooldownForFloor(int floor)
    {
        if (floor == 0) return 0;
        if (floor < 0) floor = 1;
        FloorMerchantStatus status = GetFloorMerchantStatus(floor);
        return status.cooldownDays;
    }

    public static void AdvanceCalendarStatus(int newDay)
    {
        int lastProcessedDay = PlayerPrefs.GetInt("Merchant_LastProcessedDay", 0);
        if (lastProcessedDay == 0)
        {
            PlayerPrefs.SetInt("Merchant_LastProcessedDay", newDay);
            PlayerPrefs.Save();
            return;
        }

        if (newDay < lastProcessedDay)
        {
            PlayerPrefs.SetInt("Merchant_LastProcessedDay", newDay);
            PlayerPrefs.Save();
            return;
        }

        if (newDay == lastProcessedDay) return;

        int daysAdvanced = newDay - lastProcessedDay;
        PlayerPrefs.SetInt("Merchant_LastProcessedDay", newDay);
        PlayerPrefs.Save();

        int maxFloor = GetMaxFloorsToCheck();
        for (int f = 1; f <= maxFloor; f++)
        {
            if (!HasMetMerchant(f))
            {
                // IMPORTANT: "when merchant is unmet, days do not decrement"
                continue;
            }

            FloorMerchantStatus status = GetFloorMerchantStatus(f);
            for (int d = 0; d < daysAdvanced; d++)
            {
                if (status.remainingDays > 0)
                {
                    status.remainingDays--;
                    if (status.remainingDays <= 0)
                    {
                        status.cooldownDays = DefaultCooldownDuration;
                    }
                }
                else if (status.cooldownDays > 0)
                {
                    status.cooldownDays--;
                    if (status.cooldownDays <= 0)
                    {
                        status.remainingDays = DefaultStayDuration;
                    }
                }
            }
            SaveFloorMerchantStatus(status);
        }
    }

    /// <summary>
    /// Synchronizes merchant active status and remaining days with the farm calendar (DayManager / PlayerPrefs).
    /// </summary>
    public void RefreshCalendarStatus()
    {
        int currentDay = 1;
        DayManager dm = cachedDayManager != null ? cachedDayManager : DayManager.Instance;
        if (dm != null && dm.currentDay > 0)
        {
            currentDay = dm.currentDay;
        }
        else
        {
            currentDay = PlayerPrefs.GetInt("Farm_CurrentDay", 1);
        }

        AdvanceCalendarStatus(currentDay);
        EnsureDefaultTrades();
    }

    /// <summary>
    /// Checks if a merchant is currently present and active in the dungeon on the current floor.
    /// </summary>
    public static bool IsMerchantActive()
    {
        int floor = GetCurrentOrSelectedFloor();
        return IsMerchantActiveForFloor(floor);
    }

    /// <summary>
    /// Ends merchant visit duration (time expired).
    /// Transitions into cooldown status.
    /// </summary>
    public void ExpireMerchant()
    {
        int floor = GetCurrentOrSelectedFloor();
        FloorMerchantStatus status = GetFloorMerchantStatus(floor);
        status.remainingDays = 0;
        status.cooldownDays = cooldownDurationDays > 0 ? cooldownDurationDays : DefaultCooldownDuration;
        SaveFloorMerchantStatus(status);
        Debug.Log($"[MerchantEvent] Merchant on Floor {floor} expired! Cooldown set to {status.cooldownDays} days.");
    }

    /// <summary>
    /// Decrements cooldown days. When reaching 0, merchant reappears normally.
    /// </summary>
    public void DecrementCooldown(int amount = 1)
    {
        int floor = GetCurrentOrSelectedFloor();
        FloorMerchantStatus status = GetFloorMerchantStatus(floor);
        if (status.cooldownDays > 0)
        {
            status.cooldownDays = Mathf.Max(0, status.cooldownDays - amount);
            if (status.cooldownDays == 0)
            {
                status.remainingDays = stayDurationDays > 0 ? stayDurationDays : DefaultStayDuration;
            }
            SaveFloorMerchantStatus(status);
            Debug.Log($"[MerchantEvent] Floor {floor} Cooldown decremented to {status.cooldownDays}.");
        }
    }

    /// <summary>
    /// Restores or resets the merchant's stay duration (e.g. for a new merchant arrival cycle).
    /// </summary>
    public void ResetMerchant(int days = 5)
    {
        int floor = GetCurrentOrSelectedFloor();
        FloorMerchantStatus status = GetFloorMerchantStatus(floor);
        status.remainingDays = days;
        status.cooldownDays = 0;
        status.hasMet = true;
        SaveFloorMerchantStatus(status);
        EnsureDefaultTrades();
        Debug.Log($"[MerchantEvent] Merchant on Floor {floor} has arrived! Active for {days} days.");
    }

    public void EnsureDefaultTrades()
    {
        ItemData wheatSeed = null, carrotSeed = null, tomatoSeed = null, cornSeed = null, cucumberSeed = null, cabbageSeed = null, chilliSeed = null;
        ItemData wheat = null, carrot = null, cabbage = null, cucumber = null, tomato = null, corn = null, chilli = null;
        FoodData tomatoSoup = null, carrotSoup = null, cabbageSalad = null, cucumberSalad = null, cornButter = null;

        ItemData[] allItems = GameAssetHelper.LoadAll<ItemData>();
        for (int i = 0; i < allItems.Length; i++)
        {
            ItemData it = allItems[i];
            if (it == null) continue;
            string n = it.name.ToLower();
            string iname = it.itemName != null ? it.itemName.ToLower() : "";

            if (it.itemType == ItemData.ItemType.Seed || n.Contains("seed") || iname.Contains("seed") || iname.Contains("hạt giống"))
            {
                if (n.Contains("wheat") || iname.Contains("wheat")) wheatSeed = it;
                else if (n.Contains("carrot") || iname.Contains("carrot")) carrotSeed = it;
                else if (n.Contains("tomato") || iname.Contains("tomato")) tomatoSeed = it;
                else if (n.Contains("corn") || iname.Contains("corn")) cornSeed = it;
                else if (n.Contains("cucumber") || iname.Contains("cucumber")) cucumberSeed = it;
                else if (n.Contains("cabbage") || iname.Contains("cabbage")) cabbageSeed = it;
                else if (n.Contains("chilli") || iname.Contains("chilli") || n.Contains("chili")) chilliSeed = it;
            }
            else if (n == "wheat") wheat = it;
            else if (n == "carrot") carrot = it;
            else if (n == "cabbage") cabbage = it;
            else if (n == "cucumber") cucumber = it;
            else if (n == "tomato") tomato = it;
            else if (n == "corn") corn = it;
            else if (n == "chilli" || n == "chili") chilli = it;
            else if (it is FoodData fd)
            {
                if (n.Contains("tomato") && n.Contains("soup")) tomatoSoup = fd;
                else if (n.Contains("carrot") && n.Contains("soup")) carrotSoup = fd;
                else if (n.Contains("cabbage") && n.Contains("salad")) cabbageSalad = fd;
                else if (n.Contains("cucumber") && n.Contains("salad")) cucumberSalad = fd;
                else if (n.Contains("corn") && n.Contains("butter")) cornButter = fd;
                else if (tomatoSoup == null && n.Contains("soup") && !n.Contains("bone") && !n.Contains("monster")) tomatoSoup = fd;
            }
        }

        // Fallbacks for food items
        if (carrotSoup == null) carrotSoup = tomatoSoup;
        if (cabbageSalad == null) cabbageSalad = tomatoSoup;
        if (cucumberSalad == null) cucumberSalad = cabbageSalad ?? tomatoSoup;
        if (cornButter == null) cornButter = tomatoSoup;

        // 1. Default seed trades if empty or broken
        bool needsSeedTrades = seedTrades == null || seedTrades.Length == 0;
        if (!needsSeedTrades)
        {
            for (int i = 0; i < seedTrades.Length; i++)
            {
                if (seedTrades[i] == null || seedTrades[i].inputSeed == null || seedTrades[i].outputSeed == null)
                {
                    needsSeedTrades = true;
                    break;
                }
            }
        }

        if (needsSeedTrades)
        {
            List<SeedTrade> trades = new();
            if (wheatSeed != null && tomatoSeed != null)
            {
                trades.Add(new SeedTrade
                {
                    tradeName = "Wheat Seed -> Tomato Seed",
                    inputSeed = wheatSeed,
                    inputAmount = 2,
                    outputSeed = tomatoSeed,
                    outputAmount = 2
                });
            }
            if (carrotSeed != null && cornSeed != null)
            {
                trades.Add(new SeedTrade
                {
                    tradeName = "Carrot Seed -> Corn Seed",
                    inputSeed = carrotSeed,
                    inputAmount = 2,
                    outputSeed = cornSeed,
                    outputAmount = 1
                });
            }
            if (cornSeed != null && cabbageSeed != null)
            {
                trades.Add(new SeedTrade
                {
                    tradeName = "Corn Seed -> Cabbage Seed",
                    inputSeed = cornSeed,
                    inputAmount = 2,
                    outputSeed = cabbageSeed,
                    outputAmount = 1
                });
            }
            if (cabbageSeed != null && cucumberSeed != null)
            {
                trades.Add(new SeedTrade
                {
                    tradeName = "Cabbage Seed -> Cucumber Seed",
                    inputSeed = cabbageSeed,
                    inputAmount = 2,
                    outputSeed = cucumberSeed,
                    outputAmount = 1
                });
            }
            if (cucumberSeed != null && chilliSeed != null)
            {
                trades.Add(new SeedTrade
                {
                    tradeName = "Cucumber Seed -> Chilli Seed",
                    inputSeed = cucumberSeed,
                    inputAmount = 2,
                    outputSeed = chilliSeed,
                    outputAmount = 1
                });
            }
            seedTrades = trades.ToArray();
        }

        // 2. Default ration trades if empty or broken
        bool needsRationTrades = rationTrades == null || rationTrades.Length == 0;
        if (!needsRationTrades)
        {
            for (int i = 0; i < rationTrades.Length; i++)
            {
                if (rationTrades[i] == null || rationTrades[i].inputProduce == null || rationTrades[i].outputFood == null)
                {
                    needsRationTrades = true;
                    break;
                }
            }
        }

        if (needsRationTrades)
        {
            List<RationTrade> rTrades = new();
            if (tomatoSoup != null && tomato != null)
            {
                rTrades.Add(new RationTrade
                {
                    tradeName = "Tomato -> Tomato Soup",
                    inputProduce = tomato,
                    inputAmount = 1,
                    outputFood = tomatoSoup,
                    outputAmount = 1
                });
            }
            if (carrotSoup != null && carrot != null)
            {
                rTrades.Add(new RationTrade
                {
                    tradeName = "Carrot -> Carrot Soup",
                    inputProduce = carrot,
                    inputAmount = 2,
                    outputFood = carrotSoup,
                    outputAmount = 1
                });
            }
            if (cabbageSalad != null && cabbage != null)
            {
                rTrades.Add(new RationTrade
                {
                    tradeName = "Cabbage -> Cabbage Salad",
                    inputProduce = cabbage,
                    inputAmount = 2,
                    outputFood = cabbageSalad,
                    outputAmount = 1
                });
            }
            if (cucumberSalad != null && cucumber != null)
            {
                rTrades.Add(new RationTrade
                {
                    tradeName = "Cucumber -> Cucumber Salad",
                    inputProduce = cucumber,
                    inputAmount = 2,
                    outputFood = cucumberSalad,
                    outputAmount = 1
                });
            }
            if (cornButter != null && corn != null)
            {
                rTrades.Add(new RationTrade
                {
                    tradeName = "Corn -> Corn Butter",
                    inputProduce = corn,
                    inputAmount = 2,
                    outputFood = cornButter,
                    outputAmount = 1
                });
            }
            if (tomatoSoup != null && wheat != null)
            {
                rTrades.Add(new RationTrade
                {
                    tradeName = "Wheat -> Tomato Soup",
                    inputProduce = wheat,
                    inputAmount = 2,
                    outputFood = tomatoSoup,
                    outputAmount = 1
                });
            }
            rationTrades = rTrades.ToArray();
        }

        BuildModeSpecificTrades(allItems);
    }

    public void ConfigureForFloor(int floorNumber, MerchantMode mode)
    {
        currentMode = mode;
        seedTrades = null;
        rationTrades = null;
        generalTrades = null;
        blueprintTrades = null;
        EnsureDefaultTrades();
    }

    private void BuildModeSpecificTrades(ItemData[] allItems)
    {
        ItemData wood = FindByName(allItems, "Res_Wood");
        ItemData stone = FindByName(allItems, "Res_Stone");
        ItemData copperOre = FindByName(allItems, "Ore_Copper");
        ItemData ironOre = FindByName(allItems, "Ore_Iron");
        ItemData copperIngot = FindByName(allItems, "Ingot_Copper");
        ItemData goldOre = FindByName(allItems, "Ore_Gold");
        ItemData wheat = FindByName(allItems, "Wheat");
        ItemData carrot = FindByName(allItems, "Carrot");
        ItemData corn = FindByName(allItems, "Corn");
        ItemData tomato = FindByName(allItems, "Tomato");
        ItemData wheatSeed = FindByName(allItems, "WheatSeed");
        ItemData carrotSeed = FindByName(allItems, "CarrotSeed");
        ItemData tomatoSeed = FindByName(allItems, "TomatoSeed");
        ItemData cornSeed = FindByName(allItems, "CornSeed");
        ItemData cabbageSeed = FindByName(allItems, "CabbageSeed");

        if (currentMode == MerchantMode.FixedHub)
        {
            var gList = new List<GeneralBarterTrade>();
            // Buy basic seeds with Wood/Stone
            if (wood != null && wheatSeed != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Mua Hạt Lúa Mì", inputItem = wood, inputAmount = 2, outputItem = wheatSeed, outputAmount = 3, categoryLabel = "Hạt Giống Cơ Bản" });
            if (wood != null && carrotSeed != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Mua Hạt Cà Rốt", inputItem = wood, inputAmount = 2, outputItem = carrotSeed, outputAmount = 3, categoryLabel = "Hạt Giống Cơ Bản" });
            if (stone != null && tomatoSeed != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Mua Hạt Cà Chua", inputItem = stone, inputAmount = 2, outputItem = tomatoSeed, outputAmount = 2, categoryLabel = "Hạt Giống Cơ Bản" });
            if (stone != null && cornSeed != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Mua Hạt Bắp", inputItem = stone, inputAmount = 3, outputItem = cornSeed, outputAmount = 2, categoryLabel = "Hạt Giống Cơ Bản" });
            if (copperOre != null && cabbageSeed != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Mua Hạt Bắp Cải", inputItem = copperOre, inputAmount = 2, outputItem = cabbageSeed, outputAmount = 2, categoryLabel = "Hạt Giống Cơ Bản" });

            // Sell excess produce/resources for Ores & Ingots
            if (wheat != null && copperOre != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Bán Lúa Mì dư", inputItem = wheat, inputAmount = 3, outputItem = copperOre, outputAmount = 2, categoryLabel = "Khoáng Sản" });
            if (carrot != null && copperOre != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Bán Cà Rốt dư", inputItem = carrot, inputAmount = 3, outputItem = copperOre, outputAmount = 2, categoryLabel = "Khoáng Sản" });
            if (tomato != null && ironOre != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Bán Cà Chua dư", inputItem = tomato, inputAmount = 3, outputItem = ironOre, outputAmount = 2, categoryLabel = "Khoáng Sản" });
            if (corn != null && copperIngot != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Bán Bắp dư", inputItem = corn, inputAmount = 4, outputItem = copperIngot, outputAmount = 1, categoryLabel = "Thỏi Kim Loại" });
            if (wood != null && stone != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Đổi Gỗ lấy Đá", inputItem = wood, inputAmount = 4, outputItem = stone, outputAmount = 4, categoryLabel = "Vật Liệu" });

            generalTrades = gList.ToArray();
            blueprintTrades = System.Array.Empty<BlueprintTrade>();
        }
        else if (currentMode == MerchantMode.SpecialEvent)
        {
            // Rare ecosystem seeds & exclusive items
            var gList = new List<GeneralBarterTrade>();
            ItemData seedGlow = FindByName(allItems, "Seed_GlowMushroom");
            ItemData seedEmber = FindByName(allItems, "Seed_EmberPepper");
            ItemData seedMoon = FindByName(allItems, "Seed_MoonBlossom");
            ItemData seedCrystal = FindByName(allItems, "Seed_CrystalBerry");

            if (seedGlow != null && (copperOre ?? wood) != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Hạt Nấm Phát Sáng (Tầng 20)", inputItem = copperOre ?? wood, inputAmount = 3, outputItem = seedGlow, outputAmount = 2, categoryLabel = "Hạt Giống Hiếm" });
            if (seedEmber != null && (ironOre ?? stone) != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Hạt Ớt Địa Nhiệt (Tầng 40)", inputItem = ironOre ?? stone, inputAmount = 3, outputItem = seedEmber, outputAmount = 2, categoryLabel = "Hạt Giống Hiếm" });
            if (seedMoon != null && (goldOre ?? ironOre ?? wood) != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Hạt Hoa Ánh Trăng (Tầng 60)", inputItem = goldOre ?? ironOre ?? wood, inputAmount = 2, outputItem = seedMoon, outputAmount = 2, categoryLabel = "Hạt Giống Hiếm" });
            if (seedCrystal != null && (goldOre ?? ironOre ?? wood) != null)
                gList.Add(new GeneralBarterTrade { tradeName = "Hạt Quả Tinh Thể (Tầng 80)", inputItem = goldOre ?? ironOre ?? wood, inputAmount = 3, outputItem = seedCrystal, outputAmount = 2, categoryLabel = "Hạt Giống Hiếm" });
            generalTrades = gList.ToArray();

            // Locked Crafting Blueprints
            var bpList = new List<BlueprintTrade>();
            if (CraftingManager.Instance != null)
            {
                var allCraft = CraftingManager.Instance.GetAllRecipes();
                for (int i = 0; i < allCraft.Count; i++)
                {
                    var r = allCraft[i];
                    if (r == null || r.isDefaultUnlocked || CraftingManager.Instance.IsRecipeUnlocked(r)) continue;
                    ItemData costItem = goldOre ?? ironOre ?? copperOre ?? wood;
                    if (costItem == null) continue;
                    bpList.Add(new BlueprintTrade
                    {
                        recipe = r,
                        inputItem = costItem,
                        inputAmount = 3
                    });
                }
            }
            blueprintTrades = bpList.ToArray();
        }
        else
        {
            if (generalTrades == null) generalTrades = System.Array.Empty<GeneralBarterTrade>();
            if (blueprintTrades == null) blueprintTrades = System.Array.Empty<BlueprintTrade>();
        }
    }

    private static ItemData FindByName(ItemData[] all, string assetName)
    {
        if (all == null) return null;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && string.Equals(all[i].name, assetName, System.StringComparison.OrdinalIgnoreCase))
                return all[i];
        }
        return null;
    }

    private DayManager cachedDayManager;

    private void Start()
    {
        cachedDayManager = DayManager.Instance != null ? DayManager.Instance : FindFirstObjectByType<DayManager>();
        if (cachedDayManager != null)
        {
            cachedDayManager.OnNewDay += HandleNewDay;
        }
    }

    private void OnDestroy()
    {
        if (cachedDayManager != null)
        {
            cachedDayManager.OnNewDay -= HandleNewDay;
            cachedDayManager = null;
        }
        if (Instance == this) Instance = null;
    }

    private void HandleNewDay()
    {
        RefreshCalendarStatus();
    }

    public bool CanTradeSeed(SeedTrade trade, ItemContainer container)
    {
        if (!merchantActive) return false;
        if (trade == null || container == null) return false;
        if (trade.inputSeed == null || trade.inputAmount <= 0) return false;
        if (trade.outputSeed == null || trade.outputAmount <= 0) return false;

        if (GetItemCount(container, trade.inputSeed) < trade.inputAmount)
            return false;

        return HasContainerSpaceFor(container, trade.inputSeed, trade.inputAmount, trade.outputSeed, trade.outputAmount);
    }

    public bool TradeSeed(SeedTrade trade, ItemContainer container)
    {
        if (trade == null || container == null || trade.inputSeed == null || trade.outputSeed == null || trade.inputAmount <= 0 || trade.outputAmount <= 0)
        {
            OnTradeFailed?.Invoke("Dữ liệu trao đổi không hợp lệ.");
            return false;
        }

        if (!merchantActive)
        {
            OnTradeFailed?.Invoke("Thương nhân đã rời đi.");
            return false;
        }

        if (GetItemCount(container, trade.inputSeed) < trade.inputAmount)
        {
            OnTradeFailed?.Invoke($"Không đủ {trade.inputSeed.itemName} (cần {trade.inputAmount}) để đổi lấy {trade.outputSeed.itemName}.");
            return false;
        }

        if (!HasContainerSpaceFor(container, trade.inputSeed, trade.inputAmount, trade.outputSeed, trade.outputAmount))
        {
            OnTradeFailed?.Invoke("Ba lô đã đầy! Không thể nhận hạt giống mới.");
            return false;
        }

        container.RemoveItem(trade.inputSeed, trade.inputAmount);
        container.AddItem(trade.outputSeed, trade.outputAmount);
        PlayerStats.Instance?.SaveBackpack(false);

        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.UnlockSeed(trade.outputSeed);
        }

        Debug.Log($"Seed trade successful: {trade.inputAmount}x {trade.inputSeed.itemName} -> {trade.outputAmount}x {trade.outputSeed.itemName}!");
        OnSeedTradeSuccess?.Invoke(trade);
        return true;
    }

    public bool CanTradeRation(RationTrade trade, ItemContainer container)
    {
        if (!merchantActive) return false;
        if (trade == null || container == null) return false;
        if (trade.inputProduce == null || trade.inputAmount <= 0) return false;
        if (trade.outputFood == null || trade.outputAmount <= 0) return false;

        if (GetItemCount(container, trade.inputProduce) < trade.inputAmount)
            return false;

        return HasContainerSpaceFor(container, trade.inputProduce, trade.inputAmount, trade.outputFood, trade.outputAmount);
    }

    public bool TradeRation(RationTrade trade, ItemContainer container)
    {
        if (trade == null || container == null || trade.inputProduce == null || trade.outputFood == null || trade.inputAmount <= 0 || trade.outputAmount <= 0)
        {
            OnTradeFailed?.Invoke("Dữ liệu trao đổi không hợp lệ.");
            return false;
        }

        if (!merchantActive)
        {
            OnTradeFailed?.Invoke("Thương nhân đã rời đi.");
            return false;
        }

        if (GetItemCount(container, trade.inputProduce) < trade.inputAmount)
        {
            OnTradeFailed?.Invoke($"Không đủ {trade.inputProduce.itemName} (cần {trade.inputAmount}) để đổi lương thảo.");
            return false;
        }

        if (!HasContainerSpaceFor(container, trade.inputProduce, trade.inputAmount, trade.outputFood, trade.outputAmount))
        {
            OnTradeFailed?.Invoke("Ba lô đã đầy! Không thể nhận lương thảo mới.");
            return false;
        }

        container.RemoveItem(trade.inputProduce, trade.inputAmount);
        container.AddItem(trade.outputFood, trade.outputAmount);
        PlayerStats.Instance?.SaveBackpack(false);

        Debug.Log($"Ration trade successful: {trade.inputAmount}x {trade.inputProduce.itemName} -> {trade.outputAmount}x {trade.outputFood.itemName}!");
        OnRationTradeSuccess?.Invoke(trade);
        return true;
    }

    private bool HasContainerSpaceFor(ItemContainer container, ItemData inputItem, int inputAmount, ItemData outputItem, int outputAmount = 1)
    {
        if (container == null || outputItem == null || outputAmount <= 0) return false;

        container.EnsureSlots();
        if (container.CanAddItem(outputItem, outputAmount)) return true;

        if (inputItem != null && inputAmount > 0 && container.itemSlots != null && (outputItem.isStackable || outputAmount == 1))
        {
            for (int i = 0; i < container.itemSlots.Length; i++)
            {
                if (container.itemSlots[i] != null && ItemContainer.IsItemMatch(container.itemSlots[i].itemData, inputItem) && container.itemSlots[i].amount > 0)
                {
                    if (container.itemSlots[i].amount <= inputAmount)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private int GetItemCount(ItemContainer container, ItemData item)
    {
        if (container == null || item == null) return 0;
        return container.GetItemCount(item);
    }

    public bool CanTradeGeneral(GeneralBarterTrade trade, ItemContainer container)
    {
        if (trade == null || container == null || trade.inputItem == null || trade.outputItem == null) return false;
        if (GetItemCount(container, trade.inputItem) < trade.inputAmount) return false;
        return HasContainerSpaceFor(container, trade.inputItem, trade.inputAmount, trade.outputItem, trade.outputAmount);
    }

    public bool TradeGeneral(GeneralBarterTrade trade, ItemContainer container)
    {
        if (!CanTradeGeneral(trade, container))
        {
            OnTradeFailed?.Invoke("Không đủ nguyên liệu hoặc ba lô đã đầy!");
            return false;
        }
        container.RemoveItem(trade.inputItem, trade.inputAmount);
        container.AddItem(trade.outputItem, trade.outputAmount);
        PlayerStats.Instance?.SaveBackpack(false);
        if (trade.outputItem.itemType == ItemData.ItemType.Seed)
        {
            ProgressionManager.Instance?.UnlockSeed(trade.outputItem);
        }
        OnGeneralTradeSuccess?.Invoke();
        return true;
    }

    public bool CanTradeBlueprint(BlueprintTrade trade, ItemContainer container)
    {
        if (trade == null || trade.recipe == null || container == null || trade.inputItem == null) return false;
        if (CraftingManager.Instance != null && CraftingManager.Instance.IsRecipeUnlocked(trade.recipe)) return false;
        return GetItemCount(container, trade.inputItem) >= trade.inputAmount;
    }

    public bool TradeBlueprint(BlueprintTrade trade, ItemContainer container)
    {
        if (!CanTradeBlueprint(trade, container))
        {
            OnTradeFailed?.Invoke("Không đủ nguyên liệu hoặc đã sở hữu bản vẽ này!");
            return false;
        }
        container.RemoveItem(trade.inputItem, trade.inputAmount);
        CraftingManager.Instance?.UnlockRecipe(trade.recipe);
        PlayerStats.Instance?.SaveBackpack(false);
        OnGeneralTradeSuccess?.Invoke();
        return true;
    }
}

[System.Serializable]
public class GeneralBarterTrade
{
    public string tradeName;
    public ItemData inputItem;
    public int inputAmount = 2;
    public ItemData outputItem;
    public int outputAmount = 1;
    public string categoryLabel = "Vật phẩm";
}

[System.Serializable]
public class BlueprintTrade
{
    public CraftingRecipeData recipe;
    public ItemData inputItem;
    public int inputAmount = 3;
}

[System.Serializable]
public class SeedTrade
{
    public string tradeName;
    public ItemData inputSeed;
    public int inputAmount = 2;
    public ItemData outputSeed;
    public int outputAmount = 1;
}

[System.Serializable]
public class RationTrade
{
    public string tradeName;
    public ItemData inputProduce;
    public int inputAmount = 2;
    public ItemData outputFood;
    public int outputAmount = 1;
}
