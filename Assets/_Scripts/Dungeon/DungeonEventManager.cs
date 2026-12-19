using UnityEngine;
using System.Collections.Generic;

public class DungeonEventManager : MonoBehaviour
{
    #region Singleton & Events
    public static DungeonEventManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [Header("Event Configuration")]
    [SerializeField] private List<DungeonEvent> customEvents = new();
    [Tooltip("If true, specialized merchant archetypes (Botanist, Chef, Quartermaster) can also appear dynamically in the random Event pool when the merchant calendar cycle is active.")]
    [SerializeField] private bool includeMerchantInRandomEvents = true;

    private readonly List<DungeonEvent> runtimeEvents = new();
    private string lastEventID = string.Empty;
    private StatEffectData cachedAtkEffect;
    private StatEffectData cachedDefEffect;
    private StatEffectData cachedSpdEffect;

    private void EnsureCachedStatEffects()
    {
        if (cachedAtkEffect != null && cachedDefEffect != null && cachedSpdEffect != null) return;

        StatEffectData[] allEffects = GameAssetHelper.LoadAll<StatEffectData>();
        for (int i = 0; i < allEffects.Length; i++)
        {
            if (allEffects[i] == null) continue;
            string n = allEffects[i].name;
            if (n.IndexOf("increaseatk", System.StringComparison.OrdinalIgnoreCase) >= 0) cachedAtkEffect = allEffects[i];
            else if (n.IndexOf("increasedef", System.StringComparison.OrdinalIgnoreCase) >= 0) cachedDefEffect = allEffects[i];
            else if (n.IndexOf("increasespeed", System.StringComparison.OrdinalIgnoreCase) >= 0) cachedSpdEffect = allEffects[i];
        }
    }

    private int lastBuiltFloor = -999;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializeDefaultEvents();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
    #endregion

    #region Event Templates Setup
    public void InitializeDefaultEvents()
    {
        runtimeEvents.Clear();

        if (customEvents != null && customEvents.Count > 0)
        {
            runtimeEvents.AddRange(customEvents);
            return;
        }

        // Dynamically find all tiered items in project for floor-appropriate event trades
        ItemData wheatSeed = null, carrotSeed = null, tomatoSeed = null, cornSeed = null, cabbageSeed = null, cucumberSeed = null, chilliSeed = null;
        ItemData wheat = null, carrot = null, cabbage = null, tomato = null, corn = null, chilli = null;
        FoodData carrotSoup = null, tomatoSoup = null, cabbageSalad = null, cornButter = null, cornSpicy = null, spicyStew = null;

        ItemData[] allItems = GameAssetHelper.LoadAll<ItemData>();
        for (int i = 0; i < allItems.Length; i++)
        {
            ItemData it = allItems[i];
            if (it == null) continue;
            string n = it.name.ToLower();
            if (n.Contains("wheatseed")) wheatSeed = it;
            else if (n.Contains("carrotseed")) carrotSeed = it;
            else if (n.Contains("tomatoseed")) tomatoSeed = it;
            else if (n.Contains("cornseed")) cornSeed = it;
            else if (n.Contains("cabbageseed")) cabbageSeed = it;
            else if (n.Contains("cucumberseed")) cucumberSeed = it;
            else if (n.Contains("chilliseed") || n.Contains("chiliseed")) chilliSeed = it;
            else if (n == "wheat") wheat = it;
            else if (n == "carrot") carrot = it;
            else if (n == "cabbage") cabbage = it;
            else if (n == "tomato") tomato = it;
            else if (n == "corn") corn = it;
            else if (n == "chilli" || n == "chili") chilli = it;
            else if (it is FoodData fd)
            {
                if (n.Contains("carrot") && n.Contains("soup")) carrotSoup = fd;
                else if (n.Contains("tomato") && n.Contains("soup")) tomatoSoup = fd;
                else if (tomatoSoup == null && n.Contains("soup") && !n.Contains("bone") && !n.Contains("monster")) tomatoSoup = fd;
                else if (n.Contains("cabbage") && n.Contains("salad")) cabbageSalad = fd;
                else if (n.Contains("corn") && n.Contains("butter")) cornButter = fd;
                else if (n.Contains("corn") && n.Contains("spicy")) cornSpicy = fd;
                else if (n.Contains("spicy") && n.Contains("cabbage")) spicyStew = fd;
            }
        }

        int curFloor = ProgressionManager.Instance != null ? Mathf.Max(1, ProgressionManager.Instance.currentFloor) : 1;
        lastBuiltFloor = curFloor;

        PlayerStats psRef = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
        int pMaxHp = psRef != null && psRef.maxHealth > 0 ? psRef.maxHealth : 50;

        // Floor-scaled buff magnitudes & HP values (so choiceDetails always matches exact runtime outcome)
        int atkEvtBuff = 3 + (curFloor / 3);          // F1-2: +3, F3-5: +4, F6-8: +5, F9-10: +6
        int defEvtBuff = 3 + (curFloor / 3);          // F1-2: +3, F3-5: +4, F6-8: +5, F9-10: +6
        int spdEvtBuff = 2 + (curFloor / 4);          // F1-3: +2, F4-7: +3, F8-10: +4
        int shrineDefBuff = 2 + (curFloor / 4);       // F1-3: +2, F4-7: +3, F8-10: +4
        int prayAllBuff = 2 + (curFloor / 4);         // F1-3: +2, F4-7: +3, F8-10: +4

        int hpSacrifice = Mathf.Max(8, Mathf.RoundToInt(pMaxHp * 0.16f));
        int trapDmg = Mathf.Max(10, Mathf.RoundToInt(pMaxHp * 0.20f));
        int healSmall = Mathf.Max(10, Mathf.RoundToInt(pMaxHp * 0.20f));
        int healMed = Mathf.Max(18, Mathf.RoundToInt(pMaxHp * 0.35f));
        int healLarge = Mathf.Max(23, Mathf.RoundToInt(pMaxHp * 0.45f));

        // Tiered rewards based on current floor
        FoodData tierFood = curFloor >= 7
            ? (spicyStew ?? cornSpicy ?? cornButter ?? tomatoSoup)
            : (curFloor >= 4 ? (cornButter ?? cabbageSalad ?? tomatoSoup) : (tomatoSoup ?? carrotSoup));
        ItemData tierSeedIn = curFloor >= 6
            ? (cornSeed ?? tomatoSeed ?? wheatSeed)
            : (curFloor >= 3 ? (tomatoSeed ?? wheatSeed) : (wheatSeed ?? carrotSeed));
        ItemData tierSeedOut = curFloor >= 6
            ? (chilliSeed ?? cucumberSeed ?? cornSeed)
            : (curFloor >= 3 ? (cornSeed ?? cabbageSeed ?? tomatoSeed) : (tomatoSeed ?? cornSeed ?? wheatSeed));
        ItemData foragerSeedReward = curFloor >= 7
            ? (chilliSeed ?? cucumberSeed ?? cornSeed)
            : (curFloor >= 4 ? (cornSeed ?? cucumberSeed ?? cabbageSeed) : (curFloor >= 2 ? (tomatoSeed ?? cabbageSeed ?? carrotSeed) : (carrotSeed ?? wheatSeed)));
        ItemData tierProduce = curFloor >= 6
            ? (chilli ?? corn ?? carrot)
            : (curFloor >= 3 ? (corn ?? tomato ?? carrot) : (carrot ?? wheat));

        // 1. DIVERSE MERCHANT ARCHETYPES (Appears in Random Events when merchant calendar is active)
        if (includeMerchantInRandomEvents)
        {
            // Archetype A: The Mystic Seed Botanist
            DungeonEvent botanistEvt = new()
            {
                eventID = "Event_Merchant_Seeds",
                eventTitle = "Nhà Thực Vật Học Kỳ Bí",
                eventCategory = "THƯƠNG NHÂN",
                narrativeStory = "Một nhà thực vật học lập dị trong chiếc áo choàng phủ rêu đang chăm chú quan sát những mầm cây phát quang trong khe đá hầm ngục.\n\"Chào người nông dân! Hạt giống mặt đất thích nghi rất tốt với tinh hoa hầm ngục. Hãy trao đổi hạt giống với ta nào!\""
            };
            ItemData reqSeed = tierSeedIn;
            ItemData rewSeed = tierSeedOut;
            string reqSeedName = reqSeed != null ? reqSeed.itemName : "Hạt Giống";
            string rewSeedName = rewSeed != null ? rewSeed.itemName : "Hạt Giống Hiếm";
            botanistEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Đổi Hạt Giống Hiếm]",
                choiceDetails = $"Giao 2x {reqSeedName} -> Nhận 2x {rewSeedName}",
                requiredItem = reqSeed,
                requiredItemAmount = 2,
                rewardItem = rewSeed,
                rewardItemAmount = 2,
                outcomeNarrative = "\"Chất lượng tuyệt hảo! Hãy gieo trồng chúng cẩn thận trên mặt đất để thu hoạch bội thu.\""
            });
            botanistEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Chiết Xuất Vỏ Cây Rừng]",
                choiceDetails = $"Giao 1x Nông Sản -> Uống thảo dược (+{defEvtBuff} Thủ trong 2 trận, +18 Độ No)",
                requiredItem = wheat != null ? wheat : (carrot != null ? carrot : cabbage),
                requiredItemAmount = 1,
                acceptAnyProduce = true,
                defBuff = defEvtBuff,
                buffDuration = 2,
                hungerRecovery = 18,
                outcomeNarrative = "Bạn uống cạn chén thuốc thảo mộc. Làn da bạn trở nên cứng cáp như vỏ cây cổ thụ nghìn năm!"
            });
            botanistEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Mở Túi Giao Thương]",
                choiceDetails = "Xem toàn bộ hàng hóa (Công Thức, Hạt Giống và Lương Khô)",
                opensMerchantShop = true,
                outcomeNarrative = "Nhà thực vật học mở ba lô du hành, bày ra các gói hạt giống quý và công thức nấu nướng."
            });
            botanistEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Rời Đi]",
                choiceDetails = "Chào tạm biệt và tiếp tục hành trình",
                isLeaveChoice = true,
                outcomeNarrative = "\"Cầu mong linh hồn vụ mùa dẫn lối thanh kiếm của bạn, nhà thám hiểm!\""
            });
            runtimeEvents.Add(botanistEvt);

            // Archetype B: The Wandering Dungeon Gourmet
            DungeonEvent chefEvt = new()
            {
                eventID = "Event_Merchant_Chef",
                eventTitle = "Đầu Bếp Du Mục",
                eventCategory = "THƯƠNG NHÂN",
                narrativeStory = "Hương thơm ngào ngạt của thảo mộc nướng và canh hầm sưởi ấm hành lang ẩm ướt.\nMột đầu bếp vui tính đang khuấy chiếc nồi gang lớn trên bếp lửa rực hồng.\n\"Đừng bao giờ thám hiểm với cái bụng đói, bạn ơi! Hãy đổi chút nông sản để thưởng thức bữa tiệc nóng hổi nào!\""
            };
            ItemData chefFeastReward = tierFood != null ? tierFood : cabbage;
            string chefFeastBonus = chefFeastReward != null ? $" + 1x {chefFeastReward.itemName}" : "";
            chefEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Thưởng Thức Đại Tiệc Nóng]",
                choiceDetails = $"Giao 2x Nông Sản -> Hồi {healLarge} Máu, 30 Độ No{chefFeastBonus}",
                requiredItem = carrot != null ? carrot : (wheat != null ? wheat : cabbage),
                requiredItemAmount = 2,
                acceptAnyProduce = true,
                rewardItem = chefFeastReward,
                rewardItemAmount = 1,
                hpRecovery = healLarge,
                hungerRecovery = 30,
                outcomeNarrative = "Món hầm nóng hổi, thơm ngon phục hồi thể lực và sưởi ấm toàn thân bạn! Sức sống tuôn trào trở lại."
            });
            chefEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Canh Ớt Chiến Binh]",
                choiceDetails = $"Giao 1x Nông Sản -> Uống nước hầm ớt (+{atkEvtBuff} Công trong 2 trận, hồi {healSmall} Máu)",
                requiredItem = carrot != null ? carrot : (wheat != null ? wheat : cabbage),
                requiredItemAmount = 1,
                acceptAnyProduce = true,
                atkBuff = atkEvtBuff,
                buffDuration = 2,
                hpRecovery = healSmall,
                outcomeNarrative = "Vị cay nồng bùng cháy tiếp thêm sinh lực cho từng thớ cơ! Bạn cảm thấy sẵn sàng đập vỡ đá tảng!"
            });
            chefEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Xem Công Thức & Quầy Hàng]",
                choiceDetails = "Mở sổ tay ẩm thực của đầu bếp (Mở Quầy Hàng)",
                opensMerchantShop = true,
                outcomeNarrative = "Đầu bếp hào hứng biểu diễn các công thức nấu ăn đặc sắc và nguyên liệu tươi ngon."
            });
            chefEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Rời Đi]",
                choiceDetails = "Lịch sự từ chối và tiếp tục lên đường",
                isLeaveChoice = true,
                outcomeNarrative = "\"Chúc ngon miệng và đi đường bình an, người nông dân dũng cảm!\""
            });
            runtimeEvents.Add(chefEvt);

            // Archetype C: Dungeon Quartermaster
            DungeonEvent quartermasterEvt = new()
            {
                eventID = "Event_Merchant_Quartermaster",
                eventTitle = "Sĩ Quan Hậu Cần Hầm Ngục",
                eventCategory = "THƯƠNG NHÂN",
                narrativeStory = "Một viên sĩ quan hậu cần kỳ cựu mặc giáp sắt đứng gác cạnh những kiện hàng tiếp tế.\n\"Đội tiền tiêu của hội đang cần nông sản làm lương khô. Hãy bán nông sản cho chúng tôi, chúng tôi sẽ cấp quân nhu chiến thuật cho bạn.\""
            };
            ItemData qmRationReward = tierFood != null ? tierFood : cabbageSalad;
            string qmRationName = qmRationReward != null ? qmRationReward.itemName : "Lương Khô";
            quartermasterEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Đổi Quân Nhu Chiến Thuật]",
                choiceDetails = $"Giao 2x Nông Sản -> Nhận 1x {qmRationName}, Hồi {healSmall} Máu & +{spdEvtBuff} Tốc (2 trận)",
                requiredItem = wheat != null ? wheat : (carrot != null ? carrot : cabbage),
                requiredItemAmount = 2,
                acceptAnyProduce = true,
                rewardItem = qmRationReward,
                rewardItemAmount = 1,
                speedBuff = spdEvtBuff,
                buffDuration = 2,
                hpRecovery = healSmall,
                outcomeNarrative = "Sĩ quan đóng dấu phiếu quân nhu và trao tận tay phần lương thực quân sự. Bạn cảm thấy đôi chân thoăn thoắt nhẹ nhàng!"
            });
            quartermasterEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Băng Gạc Chiến Trường]",
                choiceDetails = $"Giao 1x Nông Sản -> Làm sạch và băng bó vết thương (Hồi {healMed} Máu)",
                requiredItem = carrot != null ? carrot : (wheat != null ? wheat : cabbage),
                requiredItemAmount = 1,
                acceptAnyProduce = true,
                hpRecovery = healMed,
                outcomeNarrative = "Dùng băng gạc vô trùng chiến trường, bạn cầm máu các vết cắt và làm dịu các cơ bắp đau nhức."
            });
            quartermasterEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Mở Kho Quân Nhu]",
                choiceDetails = "Xem toàn bộ kho tiếp tế (Mở Quầy Hàng)",
                opensMerchantShop = true,
                outcomeNarrative = "Sĩ quan hậu cần mở khóa hòm đồ lớn để bạn kiểm tra quân trang tiếp tế."
            });
            quartermasterEvt.choices.Add(new DungeonEventChoice
            {
                choiceLabel = "[Rời Đi]",
                choiceDetails = "Chào từ biệt và tiến sâu vào hầm ngục",
                isLeaveChoice = true,
                outcomeNarrative = "\"Luôn giữ vững cảnh giác, tân binh. Đừng để kỹ năng huấn luyện của bạn uổng phí.\""
            });
            runtimeEvents.Add(quartermasterEvt);
        }

        // 2. EVENT: The Ancient Altar (Shrine)
        DungeonEvent shrineEvt = new()
        {
            eventID = "Event_Shrine",
            eventTitle = "Bàn Thờ Cổ Xưa",
            eventCategory = "TƯỢNG THẦN",
            narrativeStory = "Được tạc từ đá hắc diện thạch đen nhánh, bàn thờ cổ rung lên với ma thuật cổ xưa đã bị lãng quên.\nDòng chữ khắc ghi: 'Dâng hiến cho đá thiêng, linh hồn hầm ngục sẽ lắng nghe tiếng gọi của bạn.'"
        };
        shrineEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Hiến Tế Máu]",
            choiceDetails = $"Hy sinh {hpSacrifice} Máu -> Nhận Phước Lành Cổ Xưa (+{atkEvtBuff} Công, +{shrineDefBuff} Thủ trong 2 trận)",
            hpCost = hpSacrifice,
            atkBuff = atkEvtBuff,
            defBuff = shrineDefBuff,
            buffDuration = 2,
            outcomeNarrative = "Những giọt máu đỏ chạm vào văn tự cổ. Một luồng sức mạnh huyền bí chảy rực qua huyết quản của bạn!\nĐòn đánh và phòng thủ được cường hóa mạnh mẽ trong 2 trận chiến tiếp theo!"
        });
        shrineEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Cầu Nguyện Thành Tâm]",
            choiceDetails = $"Tiêu tốn 12 Độ No tĩnh tâm thiền định -> Hồi phục {healMed} Máu",
            hungerCost = 12,
            hpRecovery = healMed,
            outcomeNarrative = "Bạn quỳ gối thành tâm cầu nguyện. Hơi ấm dịu nhẹ xoa dịu vết thương, khép miệng các vết rách trên cơ thể."
        });
        shrineEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Rời Đi]",
            choiceDetails = "Cúi đầu kính cẩn và bước qua bàn thờ",
            isLeaveChoice = true,
            outcomeNarrative = "Bạn quyết định không can thiệp vào thánh tích cổ và tiếp tục hành trình."
        });
        runtimeEvents.Add(shrineEvt);

        // 3. EVENT: Fountain of Life
        DungeonEvent fountainEvt = new()
        {
            eventID = "Event_Fountain",
            eventTitle = "Suối Nguồn Sự Sống",
            eventCategory = "THÁNH ĐỊA",
            narrativeStory = "Ẩn sau những cây cột phủ đầy dây leo, một dòng suối trong vắt sủi bọt với làn nước xanh biếc phát quang.\nKhông khí ngọt ngào và thanh khiết, hoàn toàn không bị vấy bẩn bởi bóng tối hầm ngục."
        };
        fountainEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Uống Nước Suối]",
            choiceDetails = $"Uống làn nước suối tinh khiết -> Hồi phục {healLarge} Máu và 25 Độ No",
            hpRecovery = healLarge,
            hungerRecovery = 25,
            outcomeNarrative = "Làn nước mát lạnh hồi sinh cơ thể và làm sáng tỏ tâm trí bạn!\nBạn cảm thấy hoàn toàn tràn đầy sinh lực và sẵn sàng chiến đấu."
        });
        fountainEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Thanh Tẩy Vũ Khí]",
            choiceDetails = $"Nhúng vũ khí vào dòng nước thánh -> Nhận Buff +{atkEvtBuff} Công trong 3 trận",
            atkBuff = atkEvtBuff,
            buffDuration = 3,
            outcomeNarrative = "Lưỡi kiếm ánh lên ánh sáng rực rỡ! Các đòn đánh của bạn sẽ giáng xuống với uy lực khủng khiếp trong 3 trận tới."
        });
        fountainEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Rời Đi]",
            choiceDetails = "Hít thở sâu và tiếp tục lên đường",
            isLeaveChoice = true,
            outcomeNarrative = "Bạn hít một hơi thật sâu trong góc thanh bình này trước khi dấn thân sâu hơn vào bóng tối."
        });
        runtimeEvents.Add(fountainEvt);

        // 4. EVENT: The Cursed Relic (Gambler's Mystery)
        DungeonEvent relicEvt = new()
        {
            eventID = "Event_Relic",
            eventTitle = "Bảo Vật Nguyền Rủa",
            eventCategory = "BÍ ẨN",
            narrativeStory = "Bạn bắt gặp một chiếc rương nạm ngọc tinh xảo đang phát ra ánh sáng tím ma quái.\nMột then cài giữ chặt nắp rương, nhưng làn khói đen u tối đang rỉ qua các khe hở."
        };
        FoodData relicFood = tierFood != null ? tierFood : cabbageSalad;
        string relicFoodName = relicFood != null ? relicFood.itemName : "Lương Khô";
        relicEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Cạy Mở Rương]",
            choiceDetails = $"70% Tỉ lệ: Nhận 2x {relicFoodName} / 30% Tỉ lệ: Bẫy nổ (-{trapDmg} Máu)",
            gambleSuccessChance = 0.70f,
            rewardItem = relicFood,
            rewardItemAmount = 2,
            failureDamage = trapDmg,
            failureNarrative = $"KÍCH HOẠT BẪY! Nắp rương bật mở, phun ra khí độc chết người! Bạn nhận {trapDmg} sát thương!",
            outcomeNarrative = "THÀNH CÔNG! Bạn vô hiệu hóa cơ quan kịp thời! Bên trong, bạn tìm thấy những phần lương thực quý giá."
        });
        int safeProduceAmt = curFloor >= 6 ? 3 : 2;
        string safeProduceName = tierProduce != null ? tierProduce.itemName : "Nông Sản";
        relicEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Cẩn Thận Giải Trừ]",
            choiceDetails = $"Dùng 10 Độ No cẩn thận phá giải cổ tự -> Nhận an toàn {safeProduceAmt}x {safeProduceName}",
            hungerCost = 10,
            rewardItem = tierProduce,
            rewardItemAmount = safeProduceAmt,
            outcomeNarrative = "Với sự kiên nhẫn và tập trung cao độ, bạn hóa giải lời nguyền an toàn và lấy được nông sản bên trong."
        });
        relicEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Tránh Xa Rương]",
            choiceDetails = "Quá nguy hiểm, quay lưng bước đi",
            isLeaveChoice = true,
            outcomeNarrative = "Sự thận trọng đã chiến thắng. Bạn để chiếc rương khả nghi nằm yên tại chỗ."
        });
        runtimeEvents.Add(relicEvt);

        // 5. EVENT: The Lost Forager (NPC Encounter)
        DungeonEvent foragerEvt = new()
        {
            eventID = "Event_Forager",
            eventTitle = "Kẻ Hái Lượm Lạc Lối",
            eventCategory = "GẶP GỠ",
            narrativeStory = "Một nhà thám hiểm kiệt sức ngồi co ro bên vách đá, ôm chặt chiếc bao tải rỗng tuếch.\n\"Làm ơn... Tôi bị lũ yêu tinh cướp sạch lương thảo ở tầng trên rồi. Bạn có chút thức ăn thừa nào không?\""
        };
        string foragerSeedName = foragerSeedReward != null ? foragerSeedReward.itemName : "Hạt Giống";
        foragerEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Chia Sẻ Thức Ăn]",
            choiceDetails = $"Tặng 1x Nông Sản -> Nhận lại túi 3x {foragerSeedName}",
            requiredItem = carrot != null ? carrot : (wheat != null ? wheat : cabbage),
            requiredItemAmount = 1,
            acceptAnyProduce = true,
            rewardItem = foragerSeedReward,
            rewardItemAmount = 3,
            outcomeNarrative = "Nước mắt lăn dài trên má nhà thám hiểm. \"Cảm ơn bạn hiền! Hãy nhận túi hạt giống tôi cất giấu này - nó sẽ hữu ích với bạn hơn!\""
        });
        foragerEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Chỉ Đường Đến Trạm Nghỉ]",
            choiceDetails = $"Chỉ hướng đến Lửa Trại an toàn -> Nhận +{spdEvtBuff} Tốc (3 trận) & +10 Độ No",
            speedBuff = spdEvtBuff,
            buffDuration = 3,
            hungerRecovery = 10,
            outcomeNarrative = "\"Có khu trại gần đây ư? Đội ơn bạn!\" Nhà thám hiểm vội vã gom đồ đạc và tặng bạn một mẩu bánh nhỏ thay lời cảm ơn."
        });
        foragerEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Tiếp Tục Bước Đi]",
            choiceDetails = "Phớt lờ và tiếp tục đi tiếp",
            isLeaveChoice = true,
            outcomeNarrative = "Bạn ngoảnh mặt đi và tiếp tục dấn bước vào sâu trong hầm ngục."
        });
        runtimeEvents.Add(foragerEvt);

        // 6. EVENT: The Lost Shrine of Blessings
        DungeonEvent blessingEvt = new()
        {
            eventID = "Event_Divine_Blessing",
            eventTitle = "Tượng Thần Phước Lành Cổ Xưa",
            eventCategory = "TƯỢNG THẦN",
            narrativeStory = "Một bức tượng cổ tỏa ra vầng hào quang vàng ấm áp giữa hầm ngục tăm tối u uất.\nCổ tự ghi chép: 'Dâng hiến lòng thành, nhận lấy hồng ân hộ mệnh của các vị thần bảo hộ.'"
        };
        blessingEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Dâng Lễ Nhận Phước Lành]",
            choiceDetails = "Hiến tế 2x Nông Sản -> Nhận 1 Phước Lành đã mở khóa ngẫu nhiên cho chuyến đi này",
            requiredItem = wheat != null ? wheat : (carrot != null ? carrot : cabbage),
            requiredItemAmount = 2,
            acceptAnyProduce = true,
            grantRandomBlessing = true,
            outcomeNarrative = "Ánh hào quang thần thánh bao bọc cơ thể bạn! Nguồn năng lượng cổ xưa cuộn trào trong huyết quản!"
        });
        blessingEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Cầu Nguyện Chân Thành]",
            choiceDetails = $"Thiền định (-10 Độ No) -> Buff +{prayAllBuff} Công/Thủ, +{spdEvtBuff} Tốc (2 trận), hồi {healSmall} Máu",
            hungerCost = 10,
            hpRecovery = healSmall,
            atkBuff = prayAllBuff,
            defBuff = prayAllBuff,
            speedBuff = spdEvtBuff,
            buffDuration = 2,
            outcomeNarrative = "Tâm trí bạn hòa làm một với thánh địa thiêng liêng. Sức chiến đấu và sức bền được gia tăng vượt bậc!"
        });
        blessingEvt.choices.Add(new DungeonEventChoice
        {
            choiceLabel = "[Cúi Đầu Rời Đi]",
            choiceDetails = "Bày tỏ lòng tôn kính và tiếp tục tiến bước",
            isLeaveChoice = true,
            outcomeNarrative = "Bạn kính cẩn cúi đầu trước pho tượng thánh rồi vững bước tiến sâu hơn vào hầm ngục."
        });
        runtimeEvents.Add(blessingEvt);
    }
    #endregion

    #region Event Resolution
    public DungeonEvent GetRandomEvent()
    {
        int curFloor = ProgressionManager.Instance != null ? Mathf.Max(1, ProgressionManager.Instance.currentFloor) : 1;
        if (runtimeEvents == null || runtimeEvents.Count == 0 || lastBuiltFloor != curFloor)
        {
            InitializeDefaultEvents();
        }

        if (runtimeEvents == null || runtimeEvents.Count == 0) return null;

        // Check if merchant cycle is currently active via DayManager
        bool isMerchantActive = MerchantEvent.IsMerchantActive();

        List<DungeonEvent> candidateEvents = new();
        for (int i = 0; i < runtimeEvents.Count; i++)
        {
            DungeonEvent evt = runtimeEvents[i];
            if (evt == null) continue;

            // When merchant has departed (stay duration expired), exclude all merchant archetypes
            bool isMerchantCategory = evt.eventCategory == "MERCHANT" || evt.eventCategory == "THƯƠNG NHÂN";
            if (!isMerchantActive && isMerchantCategory)
            {
                continue;
            }

            candidateEvents.Add(evt);
        }

        if (candidateEvents.Count == 0)
        {
            candidateEvents.AddRange(runtimeEvents);
        }

        int pick = Random.Range(0, candidateEvents.Count);
        if (candidateEvents.Count > 1 && candidateEvents[pick].eventID == lastEventID)
        {
            pick = (pick + 1) % candidateEvents.Count;
        }

        lastEventID = candidateEvents[pick].eventID;
        return candidateEvents[pick];
    }

    private static bool HasSpaceForChoiceReward(ItemContainer backpack, DungeonEventChoice choice)
    {
        if (backpack == null || choice == null || choice.rewardItem == null || choice.rewardItemAmount <= 0)
            return false;

        if (backpack.CanAddItem(choice.rewardItem, choice.rewardItemAmount))
            return true;

        if (choice.requiredItemAmount > 0 && backpack.itemSlots != null && (choice.acceptAnyProduce || choice.requiredItem != null))
        {
            int freedSlots = 0;
            if (!choice.acceptAnyProduce && !choice.requiredItem.isStackable)
            {
                freedSlots = Mathf.Min(choice.requiredItemAmount, backpack.GetItemCount(choice.requiredItem));
            }
            else
            {
                int remainingToRemove = choice.requiredItemAmount;
                for (int i = 0; i < backpack.itemSlots.Length && remainingToRemove > 0; i++)
                {
                    ItemSlot slot = backpack.itemSlots[i];
                    if (slot == null || slot.itemData == null || slot.amount <= 0) continue;
                    bool matches = choice.acceptAnyProduce
                        ? slot.itemData.itemType == ItemData.ItemType.Produce
                        : ItemContainer.IsItemMatch(slot.itemData, choice.requiredItem);
                    if (!matches) continue;

                    if (slot.amount <= remainingToRemove)
                    {
                        remainingToRemove -= slot.amount;
                        freedSlots++;
                    }
                    else
                    {
                        remainingToRemove = 0;
                    }
                }
            }

            if (freedSlots > 0 && (choice.rewardItem.isStackable || choice.rewardItemAmount <= freedSlots))
                return true;
        }

        return false;
    }

    public bool ExecuteChoice(
        DungeonEventChoice choice,
        PlayerStats player,
        ItemContainer backpack,
        out string resultNarrative,
        out bool isSuccess)
    {
        resultNarrative = choice.outcomeNarrative;
        isSuccess = true;

        if (choice.isLeaveChoice)
        {
            return true;
        }

        if (!choice.CanPlayerSelect(player, backpack, out string failReason))
        {
            resultNarrative = $"Không thể thực hiện: {failReason}";
            isSuccess = false;
            return false;
        }

        // Verify backpack capacity BEFORE deducting costs or applying effects whenever a reward item can drop
        if (choice.rewardItem != null && choice.rewardItemAmount > 0)
        {
            if (backpack == null)
            {
                resultNarrative = "<color=#FF9900>Không tìm thấy ba lô để nhận vật phẩm!</color>";
                isSuccess = false;
                return false;
            }
            if (!HasSpaceForChoiceReward(backpack, choice))
            {
                resultNarrative = $"<color=#FF9900>Ba lô đã đầy! Không đủ chỗ cho {choice.rewardItem.itemName} x{choice.rewardItemAmount}. Hãy dọn chỗ trước.</color>";
                isSuccess = false;
                return false;
            }
        }

        // Deduct costs using exact helper matching CanPlayerSelect
        int effectiveHpCost = choice.GetEffectiveHpCost(player);
        if (effectiveHpCost > 0 && player != null)
        {
            int safeCost = Mathf.Min(effectiveHpCost, Mathf.Max(1, player.currentHealth - 1));
            player.TakeDamage(safeCost);
        }

        if (choice.hungerCost > 0 && player != null)
        {
            player.ReduceHunger(choice.hungerCost);
        }

        if (choice.requiredItemAmount > 0 && backpack != null)
        {
            if (choice.acceptAnyProduce)
            {
                RemoveAnyProduce(backpack, choice.requiredItemAmount);
                PlayerStats.Instance?.SaveBackpack(false);
            }
            else if (choice.requiredItem != null)
            {
                backpack.RemoveItem(choice.requiredItem, choice.requiredItemAmount);
                PlayerStats.Instance?.SaveBackpack(false);
            }
        }

        // Handle Gamble / Risk
        if (choice.gambleSuccessChance > 0f)
        {
            float roll = Random.value;
            if (roll > choice.gambleSuccessChance)
            {
                // Failed gamble
                isSuccess = false;
                if (choice.failureDamage > 0 && player != null)
                {
                    int scaledTrapDmg = choice.GetEffectiveFailureDamage(player);
                    player.TakeDamage(scaledTrapDmg);
                }
                resultNarrative = choice.failureNarrative;
                return true;
            }
        }

        // Grant Recoveries using exact helper matching choiceDetails
        if (choice.hpRecovery > 0 && player != null)
        {
            player.Heal(choice.GetEffectiveHpRecovery(player));
        }

        if (choice.hungerRecovery > 0 && player != null)
        {
            player.AddHunger(choice.hungerRecovery);
        }

        // Grant Buffs (Combat-duration so buffs do not tick down during room walking transitions)
        if (player != null && (choice.atkBuff > 0 || choice.defBuff > 0 || choice.speedBuff > 0))
        {
            EnsureCachedStatEffects();
            int combatDur = choice.buffDuration > 4 ? 2 : Mathf.Max(1, choice.buffDuration);

            if (choice.atkBuff > 0 && cachedAtkEffect != null)
            {
                player.AddBuff(cachedAtkEffect, choice.atkBuff, combatDur, FoodData.BuffDurationType.Combat);
            }
            if (choice.defBuff > 0 && cachedDefEffect != null)
            {
                player.AddBuff(cachedDefEffect, choice.defBuff, combatDur, FoodData.BuffDurationType.Combat);
            }
            if (choice.speedBuff > 0 && cachedSpdEffect != null)
            {
                player.AddBuff(cachedSpdEffect, choice.speedBuff, combatDur, FoodData.BuffDurationType.Combat);
            }
        }

        // Grant Reward Item
        if (choice.rewardItem != null && choice.rewardItemAmount > 0)
        {
            if (backpack == null)
            {
                Debug.LogWarning("[DungeonEventManager] Backpack is null - reward item could not be granted.");
                resultNarrative += "\n<color=#FF9900>(Mất phần thưởng: không tìm thấy ba lô!)</color>";
            }
            else if (!backpack.CanAddItem(choice.rewardItem, choice.rewardItemAmount))
            {
                Debug.LogWarning($"[DungeonEventManager] Backpack is full - '{choice.rewardItem.itemName}' could not be added.");
                resultNarrative += $"\n<color=#FF9900>(Ba lô đã đầy! Không thể nhận {choice.rewardItem.itemName} x{choice.rewardItemAmount}.)</color>";
            }
            else
            {
                backpack.AddItem(choice.rewardItem, choice.rewardItemAmount);
                PlayerStats.Instance?.SaveBackpack(false);
                if (choice.rewardItem.name.ToLower().Contains("seed") && ProgressionManager.Instance != null)
                {
                    ProgressionManager.Instance.UnlockSeed(choice.rewardItem);
                }
                Debug.Log($"[DungeonEventManager] Granted reward: {choice.rewardItem.itemName} x{choice.rewardItemAmount}");
            }
        }

        // Grant Blessing Rewards (restricted to unlocked blessings so players cannot bypass progression)
        if (choice.grantRandomBlessing && ProgressionManager.Instance != null)
        {
            var allBlessings = BlessingDatabase.GetAllBlessings();
            var unlockedPool = new List<BlessingInfo>();
            for (int i = 0; i < allBlessings.Count; i++)
            {
                var b = allBlessings[i];
                if (b != null && ProgressionManager.Instance.IsBlessingUnlocked(b.type) && b.type != ProgressionManager.Instance.activeBlessing)
                {
                    unlockedPool.Add(b);
                }
            }
            if (unlockedPool.Count == 0 && allBlessings.Count > 0)
            {
                for (int i = 0; i < allBlessings.Count; i++)
                {
                    if (allBlessings[i] != null && ProgressionManager.Instance.IsBlessingUnlocked(allBlessings[i].type))
                    {
                        unlockedPool.Add(allBlessings[i]);
                    }
                }
            }

            if (unlockedPool.Count > 0)
            {
                var granted = unlockedPool[Random.Range(0, unlockedPool.Count)];
                ProgressionManager.Instance.SetBlessing(granted.type);
                resultNarrative += $"\n<color=#55FF88>[OK] Thần linh ban tặng Phước Lành: [{granted.iconSymbol} {granted.title}] cho chuyến đi này!</color>";
            }
        }
        else if (choice.grantedBlessing != BlessingType.None && ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.UnlockBlessing(choice.grantedBlessing);
            ProgressionManager.Instance.SetBlessing(choice.grantedBlessing);
            var info = BlessingDatabase.GetBlessingInfo(choice.grantedBlessing);
            string title = info != null ? $"{info.iconSymbol} {info.title}" : choice.grantedBlessing.ToString();
            resultNarrative += $"\n<color=#55FF88>[OK] Thần linh ban tặng Phước Lành: [{title}] cho chuyến đi này!</color>";
        }

        return true;
    }

    private static void RemoveAnyProduce(ItemContainer backpack, int totalAmount)
    {
        if (backpack == null || backpack.itemSlots == null || totalAmount <= 0) return;

        int remaining = totalAmount;
        while (remaining > 0)
        {
            ItemData target = null;
            int targetCount = 0;
            for (int i = 0; i < backpack.itemSlots.Length; i++)
            {
                ItemSlot slot = backpack.itemSlots[i];
                if (slot != null && slot.itemData != null && slot.amount > 0 && slot.itemData.itemType == ItemData.ItemType.Produce)
                {
                    target = slot.itemData;
                    targetCount = slot.amount;
                    break;
                }
            }

            if (target == null || targetCount <= 0) break;
            int toRemove = Mathf.Min(remaining, targetCount);
            backpack.RemoveItem(target, toRemove);
            remaining -= toRemove;
        }
    }
    #endregion
}
