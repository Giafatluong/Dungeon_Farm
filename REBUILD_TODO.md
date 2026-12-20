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
- **Quy tắc kiểm tra định kỳ:** **Mỗi 7 bước làm việc** sẽ thực hiện **1 lượt rà soát & kiểm tra lại** toàn bộ code/logic/tích hợp của 7 bước vừa làm trước khi đi tiếp (Tiến độ chu kỳ hiện tại: **0/7 bước** — vừa hoàn tất rà soát chu kỳ 2). Làm theo từng cụm tính năng hoàn chỉnh, không chia quá nhỏ.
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
- [ ] Tạo dữ liệu `WeaponData` / `ToolData` và công thức chế tạo (`CraftingRecipeData`: nguyên liệu Gỗ, Quặng, Nông sản/Cá).
- [ ] Xây dựng hệ thống & UI **Craft đồ** (chế tạo Công cụ nâng cấp, Vũ khí, **Rương chứa đồ đặt thêm tại Base/Khu Farm**, Vật phẩm hỗ trợ).
- [ ] Làm lại giao diện **Inventory (`InventoryPanel`)**: Khi mở túi đồ sẽ hiển thị kèm **Giao diện nhân vật + Chỉ số (`PlayerStats`) + Các ô Trang bị (Vũ khí, Công cụ, Phụ kiện/Giáp)**.
- [ ] Liên kết **Nấu ăn (`CookingManager`)**: Thêm công thức dùng Cá & cây trồng đặc sản để tạo món **Buff Combat / Kháng hiệu ứng / Tăng tỉ lệ rơi quặng**.

---

## 🗺️ 3. Dungeon Top-Down, Điểm Dịch Chuyển & Khu Farm Đặc Biệt (`Dungeon/`, `FloorGenerator`)

### 3.1. Kiến trúc Map Top-Down & Phân loại tầng
- [ ] Chuyển từ đi ải tuyến tính sang **Map Top-Down tự do** trong 1 Scene Dungeon chung (sử dụng hệ thống **Map Prefab Layout** + spawn ngẫu nhiên tài nguyên/quái/event tại các điểm đánh dấu).
- [ ] Thiết kế quy mô **100 tầng** (dùng Map Prefab Layout theo cụm chủ đề + scale độ khó/tài nguyên theo số tầng):
  1. **Tầng Khám phá & Giải đố:** Có quái đi tuần, tài nguyên và câu đố/điều kiện mở Cổng Cuối.
  2. **Tầng Event:** Không có quái vật, tập trung sự kiện tương tác (dùng gỗ/quặng/đồ ăn để đổi thưởng, mở lối tắt, gặp thương nhân, nhặt bản vẽ craft).
  3. **Tầng Farm Hệ Sinh Thái (mỗi 20 tầng — Tầng 20, 40, 60, 80):** Không có quái vật, mỗi khu có điều kiện môi trường & cây/cá đặc sản riêng (Tầng 20: Hang Nấm ẩm; Tầng 40: Vườn Địa Nhiệt nóng; Tầng 60: Vườn Ánh Trăng ban đêm; Tầng 80: Vườn Tinh Thể / Cổ Thụ) — **Tầng 100** là tầng Đỉnh / Boss cuối.
  4. **Tầng Hầm Mỏ — Tầng 10 (Mine Hub duy nhất):** Mở khóa sớm để Teleport từ Base; bên trong có lối đi sâu xuống nhiều tầng mỏ (Độ sâu 1, 2, 3...) — **càng xuống sâu quái càng mạnh, quặng càng hiếm**.
  5. **Tầng Thương Nhân Cố Định (Merchant Hub):** Tầng an toàn cố định để mua hạt giống cơ bản, bán nông sản/tài nguyên dư; khác với **Thương Nhân Đặc Biệt** xuất hiện ngẫu nhiên ở các Tầng Event (bán/đổi bản vẽ craft, hạt giống hiếm, vật phẩm độc quyền).

### 3.2. Điểm Dịch Chuyển & Cơ chế Giải đố / Mở khóa qua tầng
- [ ] Xây dựng **Cổng Đầu tầng (1 chiều: Base → Dungeon)** và **Cổng Cuối tầng (Exit: lên tầng tiếp theo hoặc dịch chuyển về Base)**.
- [ ] Lưu trạng thái **mở khóa vĩnh viễn**: Lần đầu giải đố/nộp nguyên liệu/đánh boss để kích hoạt Cổng Cuối tầng N sẽ mở khóa dịch chuyển từ Base tới tầng kế tiếp (hoặc Khu Farm đặc biệt); quay lại tầng đã mở thì Cổng Cuối vẫn mở sẵn, không bắt giải đố lại.
- [ ] Đa dạng hóa điều kiện mở khóa Điểm Dịch Chuyển (không chỉ đánh Boss gác cổng):
  - **Giải đố (Puzzle):** Đạp công tắc/bàn áp lực, thắp đuốc, đẩy khối/tượng vào đúng vị trí hoặc kích hoạt trụ theo thứ tự.
  - **Thu thập nguyên liệu:** Nộp đủ nguyên liệu tìm/đào được trên tầng (hoặc nguyên liệu mang từ farm) để nạp năng lượng cho cổng.
  - **Boss / Mini-boss:** Giữ lại cho các tầng mốc quan trọng.

### 3.3. Phân bố Quặng theo độ sâu Hầm Mỏ & Lưu trạng thái Khu Farm
- [ ] Thiết lập bảng phân bố quặng theo **độ sâu Hầm Mỏ** (và độ cao Dungeon): Càng xuống sâu trong Hầm Mỏ tỉ lệ xuất hiện quặng cấp cao càng lớn, đi kèm quái mạnh hơn.
- [ ] Cho phép lưu trạng thái cây trồng/tài nguyên ở **các Tầng Farm Hệ Sinh Thái (20, 40, 60...)** qua các ngày (`GameSaveManager`), kèm điều kiện sinh trưởng riêng của từng hệ sinh thái.

---

## ⚔️ 4. Nâng cấp Combat (Chuyển cảnh tại chỗ sang Turn-based)
- [ ] **Luồng chuyển đổi Top-down ↔ Turn-based trong cùng Scene:** Khi chạm/đánh lén quái trên map → khóa `PlayerMovement`, đóng băng map, bật `CombatManager` + `CombatUI`; đánh xong (hoặc Rút lui) → giữ nguyên trạng thái map (quặng đã đào, câu đố đã giải) và đi tiếp.
- [ ] **Trang bị & Kỹ năng Vũ khí:** Mở rộng `CombatManager` & `CombatUI.Actions` để hiển thị và dùng các **Skill** riêng của vũ khí đang mặc (tốn AP, cooldown, hiệu ứng: Phá giáp, Choáng, Đánh lan, Độc/Chảy máu...).
- [ ] **Tương tác trước trận (Stealth / Ambush):** Quái đi tuần hoặc canh mỏ quặng ngoài map — đánh lén từ sau lưng được lợi thế lượt đầu/AP; bị phát hiện sẽ bị Ambush (`isAmbushCurrent`); cho phép lén đào quặng hoặc giải đố né quái.
- [ ] **Điểm yếu quái & Phá giáp:** Quái tầng cao có giáp/điểm yếu cụ thể (VD: quái đá cần skill Phá giáp hoặc vũ khí cấp cao) để khuyến khích craft đồ & dùng đồ ăn buff.
- [ ] **Tùy chọn Rút lui (Flee):** Cho phép rút lui khỏi trận nếu gặp quái quá mạnh khi đi farm quặng tầng cao.

---

## 🧹 5. Save/Load, Tutorial & Hoàn thiện
- [x] Tạm tắt hoặc cập nhật `TutorialManager` để không khóa input (`IsInputBlocked`) với cơ chế Farm 5 bước & Hotbar mới. *(Đã thêm `disableTutorial = true` trong `TutorialManager.cs` để bỏ qua toàn bộ tutorial cũ, không khóa input/tương tác)*
- [ ] Cập nhật `GameSaveManager` lưu đầy đủ: Trạng thái ô đất 5 bước (cả khu farm 1 và tầng 20/40/60/80), lượng nước, công cụ/vũ khí/trang bị đang mặc, các Rương đã xây thêm, công thức đã mở khóa, trạng thái mở cổng tầng.
- [ ] Kiểm tra toàn bộ Scene không còn `Missing Script` hoặc `Missing Reference`.
- [ ] Test trọn vẹn vòng lặp liên kết: **Farm 5 bước + Thu thập → Craft Công cụ/Vũ khí & Nấu món buff → Leo tầng (Event / Farm đặc biệt / Combat lấy quặng cao) → Craft vũ khí mạnh hơn**.

---

## 📝 Nhật ký thực hiện (AI tự cập nhật)
- *[2026-12-20]* Đã thống nhất lộ trình rebuild tập trung vào cơ chế liên kết: giữ Turn-based Combat nhưng mở rộng Vũ khí + Skill + Ambush/Flee, bổ sung Farming 5 bước, Gathering (chặt cây/đào quặng/câu cá), Crafting, Tầng Event & Khu Farm thứ 2–3 (100 tầng, Mine Hub ở tầng 10, Thương nhân cố định).
- *[2026-12-20]* **Hoàn thành Mục 1.1 (Bước 1):** Nâng cấp `DayManager.cs` sang thời gian trôi thực (Morning/Afternoon/Evening/Night), lưu/reset đồng bộ trong `GameSaveManager.cs`, thêm trạng thái **Thiếu ngủ** khi qua 00:00 không ngủ (giảm 15% tốc độ di chuyển ở `PlayerMovement.cs`, không hồi HP miễn phí).
- *[2026-12-20]* **Hoàn thành Mục 1.1 (Bước 2):** Thêm hệ thống **Stamina** vào `PlayerStats.cs` (tốn thêm 50% khi Thiếu ngủ, hồi khi ăn đồ ăn & ngủ qua ngày), kết nối `DayManager.cs` & `GameSaveManager.cs`, và tạo `ExplorationStatusHUD.cs` hiển thị Đồng hồ thời gian thực + cảnh báo Thiếu ngủ + Thanh Thể lực.
- *[2026-12-20]* **Hoàn thành Mục 1.1 (Bước 3 — Xong toàn bộ Mục 1.1):** Triển khai **Trồng trọt tuần tự 5 bước** (`ItemData.cs` thêm `ToolType` Cuốc/Bình tưới/Rìu/Cuốc chim/Cần câu; `FarmPlot.cs` thêm `State.Tilled`, `Till()`, `Water()`, `isWatered`, chỉ lớn qua ngày khi đã tưới; `PlayerStats.cs` quản lý dung lượng nước; `WaterSource.cs` múc nước; `PlayerInteraction.cs` hỗ trợ click/sweep đúng bước; `ExplorationStatusHUD.cs` hiển thị lượng nước bình tưới).
- *[2026-12-20]* **Hoàn thành Mục 1.2 (Bước 4, 5, 6 — Xong toàn bộ Mục 1):** Tạo `ResourceNodeData.cs` & `ResourceNode.cs` (Chặt cây / Đào quặng theo cấp công cụ & hồi theo ngày), `FishingSpot.cs` & `FishingMiniUI.cs` (Câu cá timing minigame, hỗ trợ cá ban đêm), và nối vào `PlayerInteraction.cs` + `PlayerMovement.cs`.
- *[2026-12-20]* **Rà soát định kỳ 7 bước (Chu kỳ 1 — Bước 7/7):** Kiểm tra toàn bộ chỗ dùng `ItemData.ItemType` và phát hiện + cập nhật `FarmCursorHighlight.cs` để highlight đúng màu cho từng bước (`Empty` + Cuốc, `Tilled` + Hạt giống/Bình tưới, `Planted` + Bình tưới). Đã hoàn tất **toàn bộ Mục 1**!
- *[2026-12-20]* **Chu kỳ 2 — Bước 1/7:** Tắt Tutorial cũ (`disableTutorial = true` mặc định trong `TutorialManager.cs`) để không chặn input, không ép trồng cây mẫu và mở toàn quyền tương tác Farm 5 bước / Hotbar.
- *[2026-12-20]* **Chu kỳ 2 — Bước 2/7:** Chỉnh tốc độ thời gian trôi trong `DayManager.cs` chậm lại hợp lý (`realSecondsPerGameDay = 1440f` = 1 giây thực / 1 phút game) và tạo `StarterToolsBootstrap.cs` tự động cấp bộ 5 công cụ khởi đầu (**Cuốc, Bình Tưới, Rìu, Cuốc Chim, Cần Câu**) vào túi đồ để test ngay.
- *[2026-12-20]* **Chu kỳ 2 — Bước 3/7 (Đồng nhất hệ thống):** Đăng ký item runtime vào `ItemContainerPersistence.cs` (sửa lỗi mất công cụ khi save/load), đảm bảo `StarterToolsBootstrap` chạy sau `LoadBackpack()` & trong `GameSaveManager.ResetAllData()`, cập nhật `ItemTooltipUI.cs` (hiển thị loại/cấp/Stamina/lượng nước công cụ, +Stamina đồ ăn, trạng thái Đã tưới/Chưa tưới trên ô đất), `FarmCursorHighlight.cs` và `ChestUI.cs` (`ItemType.Tool`).
- *[2026-12-20]* **Chu kỳ 2 — Bước 4/7 (Sprite đất & Icon công cụ Kenmi thật):** Tự động tạo `SoilVisual` (`soilRenderer`) cho mọi `FarmPlot` (do scene `Base.unity` đang override `soilRenderer = null`), nạp sprite đất thật từ `FarmLand_Tile.png` (`FarmLand_Tile_0` khi đã cuốc, `FarmLand_Tile_25` + màu đất ẩm khi đã tưới, ẩn lớp phủ khi `Empty` để lộ nền đất gốc), nạp icon công cụ pixel art từ `Tool_Icons_Outline.png` vào `StarterToolsBootstrap.cs` và đồng bộ `RuntimeAssetRegistry`.
- *[2026-12-20]* **Chu kỳ 2 — Bước 5/7 (Kết nối Câu cá, Múc nước & Chặt cây vào Base.unity):** Cập nhật `WaterSource.cs` và `FishingSpot.cs` hỗ trợ cả `Tilemap` và `Collider2D` (kèm pool cá mặc định 4 loài dùng icon Kenmi, gồm `Cá Ánh Trăng` ban đêm); tạo `BaseWorldBootstrap.cs` tự gắn `WaterSource` vào `Well`, `FishingSpot` + `WaterSource` vào `AutoMap_River` & `Bound_River_*`, và `ResourceNode` (rơi `Gỗ Thô`) vào các cây trong `Base`; cập nhật `PlayerInteraction.cs` nhận diện click trực tiếp trên Tilemap sông/giếng.
- *[2026-12-20]* **Chu kỳ 2 — Bước 6/7 (Tạo đồng bộ bộ Asset Kenmi còn thiếu):** Tạo `RebuildAssetGenerator.cs` (tự sinh khi mở Unity Editor hoặc qua menu `Tools > Rebuild > Generate Missing Kenmi Assets`): 5 Công cụ Tier 1, Gỗ & Đá, 7 loại Quặng + 7 loại Thỏi tinh luyện (Đồng/Sắt/Vàng/Lục Bảo/Mythril/Hồng Ngọc/Tử Tinh), 4 loài Cá, 9 `ResourceNodeData`, 7 Prefab mỏ quặng (`Assets/_Assets/_Prefabs/Resources/`) đồng nhất theo style Kenmi 16x16 và tự sync `RuntimeAssetRegistry`.
- *[2026-12-20]* **Rà soát định kỳ 7 bước (Chu kỳ 2 — Bước 7/7):** Kiểm tra lại toàn bộ 6 bước vừa làm (`TutorialManager`, `DayManager`, `StarterToolsBootstrap`, `ItemContainerPersistence`, `ItemTooltipUI`, `FarmCursorHighlight`, `ChestUI`, `FarmPlot` sprite đất thật, `FishingSpot`, `WaterSource`, `BaseWorldBootstrap`, `RebuildAssetGenerator`). Đã bổ sung khởi tạo trực tiếp `node.currentHealth` trong `BaseWorldBootstrap.cs` và xác nhận `FishingSpot`/`BaseWorldBootstrap` ưu tiên dùng `.asset` thật trước fallback runtime.
- *[2026-12-20]* **Chỉnh sửa thẩm mỹ khu đất nông trại:** Tạo 3 texture 16x16 pixel-art đồng bộ bảng màu Kenmi (`FarmSoil_Untilled.png`, và bộ Auto-Tile 16 biến thể `FarmSoil_TilledSheet.png` / `FarmSoil_WateredSheet.png` tự liên kết 4 hướng N/E/S/W giữa các ô đất liền kề) trong `RebuildAssetGenerator.cs`, nối vào `FarmPlot.cs` & `RuntimeAssetRegistry`, và ẩn/xóa lớp nền luống nâu cũ (`Ruong` tilemap) trong `BaseWorldBootstrap.cs`.
- *[2026-12-20]* **Hoàn thiện trọn vẹn Mục 1:** Bổ sung `Lake` (`Bound_Lake_*`), `Birch_Tree`, `Spruce_tree`, `GroundStone_*` và hỗ trợ phím `E` ở `BaseWorldBootstrap.cs` / `PlayerInteraction.cs`; thêm lưu/tải & hồi sinh theo ngày + popup rơi đồ cho `ResourceNode.cs` (và reset ở `GameSaveManager.cs`); thêm hiệu ứng ánh sáng Hoàng hôn/Ban đêm vào `ExplorationStatusHUD.cs`; cập nhật nhắc tưới nước trong `DayTransitionUI.cs`.
- *[2026-12-20]* **Animation từng hành động cho Player:** Tạo `PlayerActionAnimator.cs` phát chuỗi sprite từ `Player_Actions.png` (Cuốc đất, Tưới nước, Chặt cây, Đào đá/quặng theo 4 hướng) và `Player_Fishing.png` (Quăng cần, Chờ cá, Giật cần); gắn vào `FarmPlot.cs`, `WaterSource.cs`, `ResourceNode.cs`, `FishingSpot.cs`, `PlayerMovement.cs` và đồng bộ `RuntimeAssetRegistry`.
- *[2026-12-20]* **Chuyển đất Auto-Tile sang 100% asset gốc Kenmi (`FarmLand_Tile.png` + `Path_Middle.png`):** Ánh xạ chính xác 16 biến thể bitmask 4 hướng (`FarmLand_Tile_0, 1, 2, 3, 7, 8, 9, 10, 14, 15, 16, 17, 21, 22, 23, 24`) trong `FarmPlot.cs`, nền mặc định dùng `Path_Middle.png`, đất tưới dùng tông đất ẩm trên chính sprite gốc Kenmi.
- *[2026-12-20]* **Git Backup & Push (`rebuild/v2`):** Tách nhánh `rebuild/v2` và đẩy toàn bộ thành quả Mục 1 lên remote `origin/rebuild/v2` (loại trừ `Source Code.zip`).
