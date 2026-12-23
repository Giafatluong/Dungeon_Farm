# 📋 Kế Hoạch Đập Đi Xây Lại Dự Án (Rebuild Checklist)

> **Cách dùng:**
> - `- [ ]` Chưa làm | `- [/]` Đang làm | `- [x]` Đã xong
> - Khi bạn bảo làm mục nào, tôi sẽ đọc file này, thực hiện và đánh dấu tiến độ tại đây.

---

## ⚙️ 0. Thiết lập chung & Quy chuẩn
- **Tình trạng Asset:** Hiện tại chưa cần thay đổi (giữ nguyên bộ asset hiện có).
- **Cách dùng Công cụ:** Phải chọn đúng công cụ trên Hotbar/Inventory để sử dụng.
- **Thời gian & Thể lực:** Thời gian trôi liên tục (hỗ trợ Ngày/Đêm & sự kiện ban đêm) + Có thanh **Stamina**. Không ép ngất theo giờ; thức qua đêm sẽ bị debuff **Thiếu ngủ** (không hồi Stamina, giảm tốc/tốn thêm Stamina) đến khi về ngủ; thua trận (`HP = 0`) đưa về Base và mất một phần tài nguyên chuyến đi.
- **Dịch chuyển (Teleport):** Có cổng Teleport ngay tại Base; kích hoạt được cổng ở cuối tầng nào thì có thể dịch chuyển thẳng tới tầng đó (bao gồm cả Khu Farm thứ 2, 3) bất cứ lúc nào.
- **Định hướng Co-op tương lai (2–4 người):** Chỉ làm Co-op (không PvP). Khi viết code mới từ Mục 4 trở đi, ưu tiên truyền tham chiếu Player từ sự kiện/va chạm thay vì gọi cứng `PlayerStats.Instance` / `PlayerMovement.Instance`, và tránh phụ thuộc `Time.timeScale` toàn cục để sau này lên Co-op không phải viết lại từ đầu.
- **Quy tắc kiểm tra định kỳ:** **Mỗi 7 bước làm việc** sẽ thực hiện **1 lượt rà soát & kiểm tra lại** toàn bộ code/logic/tích hợp của 7 bước vừa làm trước khi đi tiếp (Tiến độ chu kỳ hiện tại: **0/7 bước** — *vừa hoàn thành lượt rà soát 7/7 toàn dự án*). Làm theo từng cụm tính năng hoàn chỉnh, không chia quá nhỏ.
- **Quy tắc kiểm tra trước & sau khi code:** Trước khi sửa tính năng gắn với Scene/Prefab, **bắt buộc đọc danh sách object thật trong Scene/Prefab** (không đoán tên/component); sau khi code xong, kiểm tra cả biên dịch lẫn đủ các điểm tương tác đầu-cuối rồi mới báo hoàn thành.
- [x] Tạo bản sao lưu / Git branch mới (`rebuild/v2`) trước khi sửa code/scene lớn. *(Đã tạo branch `rebuild/v2` giữ nguyên `master` làm bản dự phòng)*

---

## 🌱 1. Farming & Gathering (Nông trại & Thu thập tài nguyên)

### 1.1. Thời gian thực, Stamina & Trồng trọt tuần tự 5 bước (`DayManager`, `PlayerStats`, `FarmPlot`)
- [x] Nâng cấp `DayManager`: Thời gian trôi liên tục (Sáng / Chiều / Tối / Đêm), hỗ trợ sự kiện ban đêm và vẫn giữ ngủ để qua ngày mới (kèm debuff Thiếu ngủ nếu thức qua đêm). *(Đã làm xong `DayManager.cs`, `GameSaveManager.cs`, và giảm tốc khi Thiếu ngủ trong `PlayerMovement.cs`)*
- [x] Thêm hệ thống **Stamina** (`PlayerStats` + UI thanh thể lực): Trừ Stamina khi xới đất, tưới nước, chặt cây, đào quặng, câu cá; hồi khi ăn đồ ăn hoặc ngủ qua ngày. *(Đã xong core Stamina trong `PlayerStats.cs` + `ExplorationStatusHUD.cs` hiển thị Đồng hồ/Pha ngày/Cảnh báo Thiếu ngủ/Thanh Thể lực)*
- [x] Thêm trạng thái đất & công cụ tương tác (chọn trên Hotbar): **Xới đất** (Cuốc) → **Gieo hạt** → **Múc nước** (từ nguồn nước/giếng) → **Tưới nước** (Bình tưới có dung lượng nước) → **Đợi qua ngày**. *(Đã cập nhật `ItemData.cs`, `FarmPlot.cs`, `WaterSource.cs`, `PlayerStats.cs`, `PlayerInteraction.cs`)*
- [x] Ràng buộc đúng thứ tự bước (chưa xới không gieo được; chưa múc nước không tưới được; chỉ cây đã tưới mới lớn khi qua ngày). *(Đã ràng buộc trong `FarmPlot.cs`)*
- [x] Cập nhật UI/hiển thị trực quan trạng thái ô đất & lượng nước trong bình tưới. *(Đã thêm `UpdateSoilVisual()` trên `FarmPlot.cs` và hiển thị lượng nước bình tưới trên `ExplorationStatusHUD.cs`)*

### 1.2. Thu thập tài nguyên (Chặt cây, Đào quặng, Câu cá)
- [x] Thiết kế dữ liệu tài nguyên mới (`ResourceNodeData.cs`: Gỗ, các loại Quặng theo cấp, yêu cầu `toolTier`).
- [x] Cơ chế **Chặt cây**: Tương tác dùng Rìu (`ResourceNode.cs` + `PlayerInteraction.cs`), tốn Stamina, rơi gỗ/vật phẩm, hồi theo ngày.
- [x] Cơ chế **Đào quặng**: Tương tác dùng Cuốc chim (`ResourceNode.cs` + `PlayerInteraction.cs`), phân cấp độ cứng theo `requiredToolTier`.
- [x] Cơ chế **Câu cá**: Tương tác tại vùng nước bằng Cần câu (`FishingSpot.cs` + `FishingMiniUI.cs`), hỗ trợ cá theo cấp cần & ngày/đêm, minigame timing nhẹ, tốn Stamina.

---

## ⚒️ 2. Hệ thống Craft đồ & Vũ khí/Công cụ (`Cooking` / `Crafting`)
- [x] Tạo dữ liệu `WeaponData` / `ToolData` và công thức chế tạo (`CraftingRecipeData`: nguyên liệu Gỗ, Quặng, Nông sản/Cá).
- [x] Xây dựng hệ thống & UI **Craft đồ** (chế tạo Công cụ nâng cấp, Vũ khí, **Rương chứa đồ đặt thêm tại Base/Khu Farm**, Vật phẩm hỗ trợ).
- [x] Làm lại giao diện **Inventory (`InventoryPanel`)**: Khi mở túi đồ sẽ hiển thị kèm **Giao diện nhân vật + Chỉ số (`PlayerStats`) + Các ô Trang bị (Vũ khí, Công cụ, Phụ kiện/Giáp)**.
- [x] Liên kết **Nấu ăn (`CookingManager`)**: Thêm công thức dùng Cá & cây trồng đặc sản để tạo món **Buff Combat / Kháng hiệu ứng / Tăng tỉ lệ rơi quặng**.

---

## 🗺️ 3. Dungeon Top-Down, Điểm Dịch Chuyển & Khu Farm Đặc Biệt (`Dungeon/`, `FloorGenerator`)

### 3.1. Kiến trúc Map Top-Down & Phân loại tầng
- [x] Chuyển từ đi ải tuyến tính sang **Map Top-Down tự do** trong 1 Scene Dungeon chung (tích hợp **Thuật toán sinh tầng thủ tục (Procedural Generation)** + **Map Prefab Layout** + BFS kiểm chứng thông đường 100%). *(Đã triển khai `DungeonGridGenerator` với BSP/Room-Corridor, Cellular Automata Hang Mỏ, EcoFarm cố định tọa độ, `DungeonProceduralMapBuilder`, `DungeonTopDownManager`)*
- [x] Thu gọn quy mô triển khai thực tế giai đoạn hiện tại về **20 tầng chuẩn** (`DungeonFloorCatalog.MaxFloor = 20`, mở rộng lên 100 sau khi hoàn thiện cân bằng Combat Mục 4) gồm đủ 5 nhóm tầng:
  1. **Tầng Khám phá & Dâng Lễ Vật:** Có quái đi tuần, tài nguyên và điều kiện **Dâng Lễ Vật** (nông sản, cá, gỗ/quặng) hoặc **Hạ Thủ Lĩnh** để mở Cổng Cuối.
  2. **Tầng Event (`4, 8, 14, 18`):** Không có quái vật, tập trung sự kiện tương tác (dùng gỗ/quặng/đồ ăn để đổi thưởng, mở lối tắt, gặp Thương Nhân Đặc Biệt bán bản vẽ craft & hạt hiếm).
  3. **Tầng Farm Hệ Sinh Thái (`Tầng 20: Hang Nấm Ẩm` — nền tảng cho mốc 40/60/80 sau này):** Không có quái vật, tự giữ ẩm, trồng Nấm Phát Sáng & câu Lươn Hang Động.
  4. **Tầng Hầm Mỏ — Tầng 10 (Mine Hub duy nhất):** Mở khóa sớm để Teleport từ Base; bên trong dùng Cellular Automata sinh nhiều độ sâu (Độ sâu 1, 2, 3...) — **càng xuống sâu quái càng mạnh, quặng càng hiếm**.
  5. **Tầng Thương Nhân Cố Định (`Tầng 5`):** Tầng an toàn cố định để mua hạt giống cơ bản, bán nông sản/tài nguyên dư; khác với **Thương Nhân Đặc Biệt** xuất hiện ở các Tầng Event.

### 3.2. Điểm Dịch Chuyển & Cơ chế Giải đố / Mở khóa qua tầng
- [x] Xây dựng **Cổng Đầu tầng (1 chiều: Base → Dungeon)** và **Cổng Cuối tầng (Exit: lên tầng tiếp theo hoặc dịch chuyển về Base)**. *(`DungeonEntranceUI` nâng cấp 100 tầng + Quick Hubs; `DungeonPortalInteractable` cho cổng vào/ra)*
- [x] Lưu trạng thái **mở khóa vĩnh viễn**: Lần đầu giải đố/nộp nguyên liệu/đánh boss để kích hoạt Cổng Cuối tầng N sẽ mở khóa dịch chuyển từ Base tới tầng kế tiếp (hoặc Khu Farm đặc biệt); quay lại tầng đã mở thì Cổng Cuối vẫn mở sẵn, không bắt giải đố lại. *(`ProgressionManager.unlockedExitFloors` + `IsMineHubUnlocked()`)*
- [x] Đa dạng hóa điều kiện mở khóa Điểm Dịch Chuyển *(đã triển khai nền tảng `DungeonPuzzleController` / `DungeonPortalInteractable`, sẽ tinh gọn ở Mục 3.4 để bỏ 4 mini-puzzle rời rạc, chỉ giữ **Dâng Lễ Vật** & **Boss**)*:
  - ~~**Giải đố (Puzzle):**~~ *(Quyết định bỏ Switches/Torches/PushBlocks/Sequence vì không sát vòng lặp Farming)*
  - **Dâng Lễ Vật (`ResourceOffering`):** Nộp đúng nông sản, cá, món ăn hoặc tài nguyên đào/tìm được trên tầng để mở khóa cổng.
  - **Boss / Mini-boss:** Giữ lại cho tầng khởi đầu & các tầng mốc quan trọng.

### 3.3. Phân bố Quặng theo độ sâu Hầm Mỏ & Lưu trạng thái Khu Farm
- [x] Thiết lập bảng phân bố quặng theo **độ sâu Hầm Mỏ** (và độ cao Dungeon): Càng xuống sâu trong Hầm Mỏ tỉ lệ xuất hiện quặng cấp cao càng lớn, đi kèm quái mạnh hơn. *(`DungeonOreTable` & `MineDescentInteractable`)*
- [x] Cho phép lưu trạng thái cây trồng/tài nguyên ở **các Tầng Farm Hệ Sinh Thái (20, 40, 60...)** qua các ngày (`GameSaveManager`), kèm điều kiện sinh trưởng riêng của từng hệ sinh thái. *(`FarmPlot.ecosystemFloor`, `FishingSpot.ConfigureForEcosystemFloor`, `PlaceableChestManager` hỗ trợ rương đặt thêm tại các tầng EcoFarm)*

### 3.4. Bổ sung Level Design, Visual Language & Cấu trúc Phi tuyến tính *(Rà soát từ 3 tài liệu Level Design)*
- [x] **Tinh gọn cơ chế mở cổng — Bỏ hết 4 mini-puzzle, chỉ giữ Dâng Lễ Vật (`ResourceOffering`) & Boss:** Gỡ bỏ `PuzzleSwitches`, `PuzzleTorches`, `PuzzlePushBlocks`, `PuzzleSequence` khỏi `DungeonFloorCatalog`, `DungeonGridGenerator`, `DungeonTopDownManager`, `WorldInteractionRouter`, `DungeonSpawnMarker`, `DungeonMapPrefabBuilder` và xóa `DungeonPuzzleInteractable.cs`; thiết kế bảng lễ vật theo từng tầng (nông sản, cá, gỗ/quặng) trong `DungeonOreTable` kèm hiển thị trên banner tầng.
- [x] **Xander hóa cấu trúc & mở rộng tỷ lệ tầng (`DungeonGridGenerator`):** Nới kích thước tầng Khám phá lên `44..50 × 32..36` và Mine Hub `38 × 30`, nâng hành lang chính lên **`3` tiles** (đủ *Space to move* cho Co-op 2–4 người); thêm phòng chữ L & cột chiến thuật; hỗ trợ **Midpoint Entry** (tầng chẵn), **3 đường vòng lặp (Loops)**, **phòng bí mật (Secret Alcove)** nối hành lang hẹp, **Fake dead-end có thưởng**, và **liên kết nhảy tầng (`ShortcutPortal`)** (Mine Depth 3+ nhảy tới Tầng 12; Event 8/18 nối về Tầng 5).
- [x] **Thay placeholder & chữ nổi bằng Visual Language + Ánh sáng (`DungeonProceduralMapBuilder`, `DungeonPortalInteractable`, `DungeonMapLayout`):**
  - Bệ Dâng Lễ Vật dùng sprite `TX Props Altar` / `Altar Rune 4`; Đệ/Rương/Lửa trại/Sự kiện gắn **`Light2D` cục bộ** (kèm phát sáng quặng hiếm từ Gold trở lên); hạ `Global Light 2D` theo biome để tạo tương phản dẫn đường tự nhiên.
  - Bổ sung **Auto-tiling tường đá `Cave_Walls_0..10`** (lõi tối `Cave_Walls_4` giảm nhiễu), biến thể nền (`Cave_Floor_Decoration`, `Stone_Floor_2`), trang trí mép tường, và **`LandmarkProp`** (`Statue`, `GlowingRunePillar`, `StoneLantern`, `BrokenRuins`, `BossGraveWarning`, `SupplyBarrels`) để phân biệt từng phòng.
  - Chuyển nhãn `TextMeshPro` cố định trên Cổng / NPC / Thang mỏ sang chỉ hiện khi người chơi lại gần (`<= 4.6..5.2` units), giữ map sạch thoáng.
- [x] **Layout đa tiểu khu cho các tầng mốc cố định (`DungeonGridGenerator` & `DungeonMapPrefabBuilder`):** Nâng cấp **Tầng 5/Event (`28×22` 3 tiểu khu)**, **Tầng 15 Boss Arena (`34×24`: Tiền sảnh Vantage Point + Bia mộ cảnh báo → Đại sảnh 4 cụm cột → Hậu sảnh kho báu)** và **Tầng 20 EcoFarm (`32×26` 4 tiểu khu, giữ nguyên tọa độ world `-4.5..-1.5, -1.5..1.5` của 16 `FarmPlot`)**.
- [x] **Hiển thị rõ yêu cầu Dâng Lễ Vật trước khi vào tầng (`DungeonEntranceUI`):** Hiển thị loại & số lượng lễ vật cần tìm/farm kèm số lượng đang có trong túi (`Có/Cần`) ngay trên thẻ tầng và khung chi tiết ở Base.

---

## ⚔️ 4. Nâng cấp Combat (Chuyển cảnh tại chỗ sang Turn-based)
- [x] **Luồng chuyển đổi Top-down ↔ Turn-based trong cùng Scene:** Khi chạm/đánh lén quái trên map → khóa `PlayerMovement`, đóng băng map, bật `CombatManager` + `CombatUI`; đánh xong (hoặc Rút lui) → giữ nguyên trạng thái map (quặng đã đào, lễ vật đã dâng) và đi tiếp. *(`DungeonTopDownManager.StartMapCombat` / `RestoreTopDownAfterCombat`, tự đồng bộ `DungeonBackgroundController.SetFloorTheme`)*
- [x] **Trang bị & Kỹ năng Vũ khí:** Mở rộng `CombatManager` & `CombatUI.Actions` để hiển thị và dùng các **Skill** riêng của vũ khí đang mặc (tốn AP, cooldown, hiệu ứng: Phá giáp, Choáng, Đánh lan, Độc/Chảy máu...). *(`WeaponSkillsBar` `[Q]/[R]`, `PlayerUseWeaponSkill`, `EnemyStats.ApplySkillStatus` & `ProcessTurnStartStatuses`)*
- [ ] **Tương tác trước trận (Stealth / Ambush):** Quái đi tuần hoặc canh mỏ quặng ngoài map — đánh lén từ sau lưng được lợi thế lượt đầu/AP; bị phát hiện sẽ bị Ambush (`isAmbushCurrent`); cho phép lén đào quặng hoặc lẻn tới Bệ Dâng Lễ Vật né quái.
- [ ] **Điểm yếu quái & Phá giáp:** Quái tầng cao có giáp/điểm yếu cụ thể (VD: quái đá cần skill Phá giáp hoặc vũ khí cấp cao) để khuyến khích craft đồ & dùng đồ ăn buff.
- [x] **Tùy chọn Rút lui (Flee):** Cho phép rút lui khỏi trận nếu gặp quái quá mạnh khi đi farm quặng tầng cao. *(Nút `Rút Lui [F]` trong `CombatUI`, `CombatManager.PlayerFlee`, `DungeonMapEnemy.ResetAfterFlee`, khóa khi đánh Boss)*
- [ ] **Tầm nhìn quái theo Line-of-Sight & Telegraphing (`DungeonMapEnemy`):** Thêm `Physics2D.Linecast` kiểm tra tường (`WallTilemap`) để quái không nhìn xuyên tường; thêm chỉ báo hướng nhìn / trạng thái cảnh giác (`?` nghi ngờ → `!` phát hiện) hỗ trợ lối chơi đánh lén & né quái chủ động.
- [ ] **Soft Cover, Interactables & Bối cảnh tại chỗ trên map Top-Down:** Bổ sung bụi nấm/cỏ ẩn thân (**Soft Cover** che tầm nhìn quái) và vật tương tác môi trường (**Opportunist**: tinh thể nổ/đá rơi gây choáng hoặc phá giáp trước trận); khi vào trận cân nhắc giữ nền tilemap quanh vị trí chạm trán (zoom/overlay tại chỗ) thay vì tắt `activeMapRoot` sang 1 ảnh nền tĩnh duy nhất.

---

## 🧹 5. Save/Load, Tutorial & Hoàn thiện
- [x] Tạm tắt hoặc cập nhật `TutorialManager` để không khóa input (`IsInputBlocked`) với cơ chế Farm 5 bước & Hotbar mới. *(Đã thêm `disableTutorial = true` trong `TutorialManager.cs` và tắt tự động `DungeonTutorialController` khi chạy Top-Down)*
- [ ] **Dẫn dắt không lời ở Base & Tầng 1 (Breadcrumbs + Affordance):** Thiết kế lại chuỗi gợi ý tự nhiên trong môi trường (vật phẩm/cụm tương tác dẫn dắt người chơi mới thử Farm 5 bước, Craft và chiến đấu) thay cho tutorial khóa phím cứng.
- [x] Cập nhật `GameSaveManager` lưu đầy đủ: Trạng thái ô đất 5 bước (cả khu farm 1 và tầng 20/40/60/80), lượng nước, công cụ/vũ khí/trang bị đang mặc, các Rương đã xây thêm, công thức đã mở khóa, trạng thái mở cổng tầng. *(Đã đồng bộ lưu `Stamina`, `Water`, `PlacedChest` ở cả Base & Dungeon, giữ nguyên đồng hồ thời gian thực khi dịch chuyển về Base)*
- [x] Kiểm tra toàn bộ Scene không còn `Missing Script` hoặc `Missing Reference`. *(Đã quét tự động 81 Prefab + 2132 object ở `Base.unity` + 489 object ở `Dungeon.unity`, dọn sạch 11 `Missing Sprite` trên `DungeonBackground/GroundLayer` → `0 issue`)*
- [ ] Test trọn vẹn vòng lặp liên kết: **Farm 5 bước + Thu thập → Craft Công cụ/Vũ khí & Nấu món buff → Leo tầng (Event / Farm đặc biệt / Combat lấy quặng cao) → Craft vũ khí mạnh hơn**.

---

## 🚀 6. Mở rộng tương lai (Post-V2 — Làm sau khi hoàn thành Mục 4 & 5)
> *Không làm ngay lúc này để tránh phình phạm vi; chỉ triển khai theo thứ tự ưu tiên sau khi vòng lặp 20 tầng + Combat chạy mượt.*

- [ ] **Minimap tự vẽ (Auto-Mapper / Fog-of-War):** Tự vẽ các phòng đã bước vào, đánh dấu cổng ra/vào, quái và mỏ quặng đã thấy để hỗ trợ cấu trúc Xander hóa nhiều nhánh & vòng lặp.
- [ ] **Tường nứt & Đường bí mật phá hủy được (`Brute Force`):** Dùng Cuốc chim tier cao hoặc Bom ném mở phòng kho báu ẩn / lối tắt nhảy qua phòng quái.
- [ ] **Tiện ích Nông trại chế tạo được (`PlaceableItemData`):** Thêm **Vòi tưới tự động (Sprinkler)** (tự tưới ô xung quanh mỗi sáng), **Đuốc cắm đất**, **Bù nhìn** cho Base & các tầng EcoFarm.
- [ ] **Thời tiết động & Sự kiện Ban đêm (`DayManager`):** Ngày mưa tự tưới toàn bộ ruộng ở Base & tăng cá hiếm; sương mù giảm tầm nhìn quái; sự kiện/tài nguyên ban đêm tại Base tạo lựa chọn rủi ro–phần thưởng khi thức khuya.
- [ ] **Vật phẩm tiêu hao chiến thuật & Tương tác chuỗi (`Opportunist`):** Chế Bom thô / Bột Ớt / Bẫy ném dùng trực tiếp ngoài map Top-Down (choáng quái, phá tường nứt); tinh thể nổ / cột đá yếu làm suy yếu quái trước trận.
- [ ] **Điểm yếu theo Loại Vũ khí & Khảm Ngọc:** Mở rộng `EnemyData` với kháng/yếu theo `WeaponCategory` (`Sword`, `AxeWeapon`, `Spear`, `Bow`, `Staff`) để tạo động lực craft nhiều vũ khí; dùng Quặng hiếm (Lục Bảo, Mythril, Hồng Ngọc, Tử Tinh) để khảm ngọc/cường hóa trang bị.
- [ ] **Bảng Nhiệm vụ hằng ngày & Sổ tay Khám phá (Bestiary/Compendium):** Đơn đặt hàng hằng ngày nối Farming ↔ Dungeon và sổ lưu điểm yếu quái, cá theo ngày/đêm, công thức & bảng quặng từng tầng.
- [ ] **Mở rộng quy mô lên 100 tầng:** Mở khóa lại `DungeonFloorCatalog.MaxFloor = 100` cùng các Biome & EcoFarm mốc `40, 60, 80` và Boss mốc `30, 50, 70, 90, 100`.
- [ ] **Co-op Multiplayer (2–4 người cùng làm nông & đi Dungeon):**
  - **Tách dữ liệu & Save JSON (thay `PlayerPrefs`):** Tách **World State** (Host đồng bộ: `DayManager`, thời tiết, `FarmPlot`, `ResourceNode`, `PlacedChest`, `runSeed` map, trạng thái Puzzle/ExitPortal) và **Player State** (riêng từng người: `Inventory`, `Equipment`, `PlayerStats`, vị trí).
  - **Co-op Dungeon & Turn-based Combat:** Đồng bộ quái đi tuần & chuyển tầng (Party Ready hoặc tách tầng độc lập), tắt va chạm cứng Player–Player trong không gian hẹp, hỗ trợ nhiều Player cùng vào 1 trận Turn-based (không đóng băng người đang ở Base bằng `Time.timeScale`) và chia/nhặt Loot an toàn.

---

## 📝 Nhật ký thực hiện (AI tự cập nhật)
- *[2026-12-20]* Chốt kế hoạch Rebuild tổng thể (100 tầng Top-Down, Farm Hệ Sinh Thái mỗi 20 tầng, Mine Hub tầng 10, Thương nhân cố định, Turn-based Vũ khí + Skill).
- *[2026-12-20]* **Hoàn thành Mục 0 & Mục 1:** Tách branch `rebuild/v2`; nâng cấp `DayManager` thời gian thực + ánh sáng Ngày/Đêm + debuff Thiếu ngủ; thêm `PlayerStats` Stamina + HUD; triển khai Trồng trọt 5 bước (`FarmPlot` Auto-Tile 16 hướng dùng `FarmLand_Tile.png` + `Path_Middle.png`, `WaterSource`); thêm Chặt cây / Đào đá-quặng (`ResourceNode`) + Câu cá (`FishingSpot`, `FishingMiniUI`); tạo bộ asset đồng bộ Kenmi (`RebuildAssetGenerator`) và gắn đủ animation hành động (`PlayerActionAnimator`).
- *[2026-12-21]* **Hoàn thiện & kiểm tra Mục 1:** Nâng cấp `ItemDrop` cột sáng theo độ hiếm kiểu Diablo + cá nhảy vòng cung khi câu (`FishingSpot` / `ItemDropSpawner`); bổ sung cây hoang mọc tự nhiên nhiều giai đoạn ngoài vùng ruộng (`WildTreeManager` / `WildTreeNode`); sửa overlay đất tưới nước (`WaterOverlay`), animation múc nước, khóa chặt dùng sai dụng cụ/tụt stamina oan, hỗ trợ phá cây trồng bằng Cuốc/Rìu và dọn popup chữ thừa (nông trại & buff Combat).
- *[2026-12-22]* **Hoàn thành Mục 2:** Tạo dữ liệu `ToolData`, `WeaponData`, `EquipmentData`, `PlaceableItemData`, `CraftingRecipeData`; triển khai `CraftingManager`, `CraftingUI`, `CraftingStation` (Anvil tại Base), `PlacedChest` & `PlaceableChestManager` (đặt/thu hồi rương phụ lưu vĩnh viễn); nâng cấp `InventoryPanel` kèm `InventoryCharacterSheetUI` + 4 ô trang bị (`PlayerEquipmentManager`) + chỉ số `PlayerStats`; mở rộng `StatEffectData.BuffType` (`StatusResist`, `OreDropBonus`, `CritChance`, `StaminaEfficiency`), giữ Floor buff qua cảnh, và thêm 4 công thức nấu từ Cá & nông sản trong `CookingManager` / `RebuildAssetGenerator`.
- *[2026-12-22]* **Hoàn thành Mục 3 & Rà soát chu kỳ 7/7:** Xây dựng **thuật toán sinh tầng thủ tục** (`DungeonGridGenerator`, `DungeonProceduralMapBuilder`) gồm BSP/Room-Corridor + loop cho tầng Khám Phá, Cellular Automata cho Hầm Mỏ Tầng 10 (đa độ sâu), Sanctuary cho Event/Thương Nhân, Glade cố định tọa độ cho EcoFarm Tầng 20, Boss Arena Tầng 15, kèm **kiểm chứng BFS thông đường 100%**. Thu gọn phạm vi ổn định hiện tại về **20 tầng chuẩn** (`DungeonFloorCatalog.MaxFloor = 20`, mở rộng lên 100 sau khi làm xong Combat Mục 4). Đã stress-test **220 tầng sinh ngẫu nhiên (0 lỗi)** và biên dịch sạch Runtime/Editor.
- *[2026-12-22]* **Rà soát Level Design:** Đối chiếu dự án với 3 tài liệu (*In Pursuit of Better Levels*, *Xandering the Dungeon*, *Building Levels in RPG Maker*) và bổ sung các thiếu sót cần hoàn thiện vào **Mục 3.4**, **Mục 4** và **Mục 5**; ghi danh sách ý tưởng mở rộng hậu-V2 vào **Mục 6**; chốt bỏ 4 mini-puzzle rời rạc để tập trung 100% vào **Dâng Lễ Vật (`ResourceOffering`)** & **Boss**.
- *[2026-12-22]* **Tinh gọn cơ chế mở tầng (Mục 3.4 bước 1):** Đã xóa bỏ hoàn toàn 4 mini-puzzle (`PuzzleSwitches`, `PuzzleTorches`, `PuzzlePushBlocks`, `PuzzleSequence`) và file `DungeonPuzzleInteractable.cs`; chuyển toàn bộ tầng Khám phá (trừ các tầng Boss) sang dùng `ResourceOffering` với bảng lễ vật Nông sản / Cá / Quặng theo từng tầng (`DungeonOreTable.GetOfferingRequirementsForFloor`) và hiển thị yêu cầu trên banner tầng (`DungeonTopDownManager`). *(Tiến độ chu kỳ: **1/7 bước**)*
- *[2026-12-22]* **Hoàn thành toàn bộ Mục 3.4 (Level Design & Visual Language):** Xander hóa `DungeonGridGenerator` (map `44..50 × 32..36`, hành lang `3` tiles, Midpoint Entry, 3 Loops, Secret Alcove, `ShortcutPortal` nhảy tầng kèm `ProgressionManager.UnlockShortcutFloor`), auto-tiling tường `Cave_Walls_0..10` + `LandmarkProp` + `Light2D` cục bộ + ẩn chữ nổi khi ở xa (`DungeonProceduralMapBuilder`, `DungeonPortalInteractable`, `DungeonMapNpcInteractable`, `MineDescentInteractable`), nâng cấp layout 3–4 tiểu khu cho Tầng 5/15/20 (giữ nguyên tọa độ save EcoFarm), và hiển thị lễ vật `(Có/Cần)` trên `DungeonEntranceUI`. Đã stress-test **240 tầng (0 lỗi BFS)** và build sạch Runtime/Editor (`0 Error`). *(Tiến độ chu kỳ: **5/7 bước**)*
- *[2026-12-23]* **Hoàn thiện UI xuyên cảnh, Combat Skills/Flee & Rà soát tổng thể chu kỳ 7/7:** Bổ sung fallback xuyên cảnh cho `ChestUI`, `ItemTooltipUI`, `LootUI`, `DamagePopupManager`, `DayTransitionUI` + đồng bộ `RuntimeAssetRegistry`; tạo modal `DungeonOfferingUI` cho cổng Dâng Lễ Vật; triển khai `WeaponSkillsBar` (`[Q]/[R]`) & `Rút Lui [F]` trong `CombatUI`/`CombatManager`/`EnemyStats`; sửa 7 lỗi tích hợp hậu-Rebuild (`StarterToolsBootstrap` khóa chặt Tier 1 & kiểm tra `HomeChest`, bắt buộc cầm đúng công cụ trên Hotbar cho `ResourceNode`/`WaterSource`, giữ nguyên đồng hồ thời gian thực `DayManager` khi dịch chuyển về Base thay vì nhảy +1 ngày oan, `Camp` hồi cả HP + Stamina & tắt nguy cơ phục kích ở Safe Camp, `GameSaveManager` lưu đủ Stamina/Water/PlacedChest ở cả Dungeon, tắt `DungeonTutorialController` dư thừa ở chế độ Top-Down, sửa sạch 11 `Missing Sprite` ở `Dungeon.unity`). Kiểm chứng tự động bằng Unity Batchmode đạt **`0 issue` / `ExitCode = 0`**. *(Tiến độ chu kỳ: **0/7 bước**)*
