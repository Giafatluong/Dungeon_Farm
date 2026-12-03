# Harvest Hollow — Hướng Dẫn Import & Lắp Ráp Bộ UI Hoàn Chỉnh (60 Assets RGBA)

> **Vị trí bộ asset hoàn chỉnh:** `Assets/_Assets/UI_New/02_Production_Ready/`
> **Bảng tổng quan tất cả 60 asset:** [HarvestHollow_UI_MasterSheet.png](file:///c:/Users/dohuu/Documents/Unity/2D/Farming/Assets/_Assets/UI_New/02_Production_Ready/HarvestHollow_UI_MasterSheet.png)

![Harvest Hollow Complete Production UI Pack](02_Production_Ready/HarvestHollow_UI_MasterSheet.png)

---

## 1. Cấu Hình Unity TextureImporter Chuẩn

| Thư mục | Texture Type | Mesh Type | Filter Mode | Compression | Ghi chú |
|---|---|---|---|---|---|
| `01_Frames/` | `Sprite (2D and UI)` | `Full Rect` | `Bilinear` | `None` / `High Quality` | Khung 9-Slice & Sổ Bếp |
| `02_Buttons_Bars/` | `Sprite (2D and UI)` | `Full Rect` | `Bilinear` | `None` / `High Quality` | Nút, Slot, Tab, Scrollbar, Badge, Ribbon & Thanh HP/Risk |
| `03_Icons/` | `Sprite (2D and UI)` | `Tight` | `Point (no filter)` | `None` | Giữ pixel art sắc nét 100% (gồm cả 5 icon Camp khóa) |
| `04_Specials/` | `Sprite (2D and UI)` | `Full Rect` | `Point (no filter)` | `None` | Banner Trại đêm, Tượng thần, Thương nhân |

---

## 2. Danh Sách 60 Asset & Thông Số 9-Slice Border `(L, B, R, T)`

### A. `01_Frames/` (6 files)
| File | Kích thước | Image Type | 9-Slice `(L, B, R, T)` | Dùng cho màn hình nào |
|---|---|---|---|---|
| `Panel_WoodDark_9Slice.png` | `554x456` | `Sliced` | `(32, 32, 32, 31)` | HUD, Combat Log, Enemy Intent, Camp, Confirm Dialog |
| `Panel_WoodDark_Hollow_9Slice.png` | `554x456` | `Sliced` | `(32, 32, 32, 31)` | Viền gỗ tối rỗng ruột (đặt đè lên `ScrollView`, `raycastTarget = false`) |
| `Panel_Parchment_9Slice.png` | `611x455` | `Sliced` | `(37, 34, 40, 35)` | `InventoryPanel`, `ChestUI`, `Food` list, `HowToPlay` |
| `Panel_Parchment_Hollow_9Slice.png` | `611x455` | `Sliced` | `(37, 34, 40, 35)` | Viền sổ kem rỗng ruột (đè lên danh sách vật phẩm) |
| `Kitchen_RecipeBook_Open.png` | `586x408` | `Simple` *(Preserve Aspect)* | — | Nền Sổ Công Thức 2 trang trong `KitchenUI` |
| `Card_RewardBlessing_9Slice.png` | `316x431` | `Sliced` | `(40, 37, 40, 34)` | Thẻ chọn thưởng `RewardUI`, thẻ chúc phúc `BlessingCardUI` |

### B. `02_Buttons_Bars/` (28 files)
| File | Kích thước | Image Type | 9-Slice `(L, B, R, T)` | Công dụng |
|---|---|---|---|---|
| `Btn_Wood_Normal.png` | `690x156` | `Sliced` | `(80, 36, 59, 30)` | Nút mặc định (`MainMenu`, `Settings`, `Kitchen`, `Camp`) |
| `Btn_Wood_Hover.png` | `694x156` | `Sliced` | `(83, 34, 80, 31)` | Trạng thái Hover (`SpriteSwap` viền vàng lì) |
| `Btn_Wood_Pressed.png` | `690x156` | `Sliced` | `(80, 36, 59, 30)` | Trạng thái Nhấn |
| `Btn_Wood_Disabled.png` | `694x155` | `Sliced` | `(80, 36, 59, 30)` | Trạng thái Khóa / không đủ nguyên liệu |
| `Btn_Wood_Wide.png` | `696x154` | `Sliced` | `(80, 36, 59, 30)` | Thanh button dài / row nền trong danh sách |
| `Btn_Danger_Normal.png` | `690x156` | `Sliced` | `(34, 31, 33, 31)` | Nút đỏ rượu lì khớp pixel với `Btn_Wood_Normal` (`Quit`, `Confirm`, `Abandon`) |
| `Btn_Danger_Hover.png` | `694x156` | `Sliced` | `(34, 31, 33, 31)` | Hover nút đỏ viền vàng lì khớp `Btn_Wood_Hover` |
| `Btn_Danger_Pixel.png` | `332x112` | `Sliced` | `(28, 26, 28, 26)` | Nút đỏ pixel nhỏ (nếu cần cho badge/combat) |
| `Btn_CloseX.png` | `186x159` | `Simple` | — | Nút đóng `[X]` |
| `Slot_CombatAction.png` | `196x159` | `Sliced` | `(37, 34, 39, 30)` | 4 ô hành động Combat (ghép kèm Icon + TMP text) |
| `Slot_Item_Empty.png` | `200x159` | `Sliced` | `(42, 34, 41, 43)` | Ô đồ Inventory / Toolbar / Chest / Recipe |
| `Slot_Item_Selected.png` | `200x159` | `Sliced` | `(42, 34, 41, 43)` | Ô đồ đang chọn (viền vàng lì khớp nút Hover) |
| `Tab_Active.png` | `295x114` | `Sliced` | `(29, 25, 29, 26)` | Tab đang chọn trong `KitchenUI` / `StatueUI` |
| `Tab_Inactive.png` | `331x114` | `Sliced` | `(27, 27, 28, 27)` | Tab chưa chọn |
| `Badge_KeyPrompt.png` | `137x126` | `Sliced` | `(32, 30, 31, 30)` | Nền phím tương tác `[E]`, `[F]`, `[ESC]` (`InteractionPromptUI`) |
| `Badge_IntentPill.png` | `272x95` | `Sliced` | `(27, 27, 27, 27)` | Nhãn ý định quái (`CombatUI`), badge tầng / số lượng |
| `Scroll_Track.png` | `85x279` | `Sliced` | `(26, 25, 25, 25)` | Rãnh thanh cuộn dọc (`ScrollRect`) |
| `Scroll_Thumb.png` | `59x144` | `Sliced` | `(15, 19, 16, 20)` | Con trượt thanh cuộn dọc |
| `Ribbon_Victory.png` | `693x114` | `Sliced` | `(144, 37, 92, 24)` | Ruy-băng chiến thắng (`FloorVictoryUI` / `CombatUI`) |
| `Ribbon_Victory_Alt.png` | `637x110` | `Sliced` | `(130, 34, 90, 24)` | Ruy-băng xanh phụ (Banner/Title phụ) |
| `Ribbon_Defeat.png` | `693x113` | `Sliced` | `(81, 37, 108, 24)` | Ruy-băng thất bại (`CombatUI` / `DungeonSummaryUI`) |
| `Bar_Track.png` | `687x109` | `Sliced` | `(90, 34, 61, 36)` | Rãnh thanh HP / Volume / Ambush Risk |
| `Bar_Track_Alt.png` | `654x106` | `Sliced` | `(85, 34, 60, 38)` | Rãnh thanh phụ |
| `Bar_Fill_HP.png` | `641x33` | `Simple` (`Filled - Horizontal`) | — | Ruột thanh máu đỏ (đặt bên trong `Bar_Track`) |
| `Bar_Fill_Ghost.png` | `641x33` | `Simple` (`Filled - Horizontal`) | — | Ruột thanh HP trễ màu kem (`CombatUI` ghost bar) |
| `Bar_Fill_Amber.png` | `638x29` | `Simple` (`Filled - Horizontal`) | — | Ruột thanh Ambush Risk / EXP / Volume vàng cam |
| `Bar_HP_Composite.png` | `687x76` | `Sliced` | `(50, 24, 50, 24)` | Thanh HP nguyên khối tham chiếu |
| `Bar_Amber_Composite.png` | `688x75` | `Sliced` | `(50, 24, 50, 24)` | Thanh vàng cam nguyên khối tham chiếu |

### C. `03_Icons/` (23 files — `Point Filter`)
- **Combat Actions & Speed:** `Icon_Attack`, `Icon_Defend`, `Icon_Eat`, `Icon_EndTurn`, `Icon_Speed_FastForward` (`>>`)
- **Stats:** `Icon_Heart_HP`, `Icon_Speed_Boot`, `Icon_Shield_DEF`
- **Base / Merchant / Blessing:** `Icon_Backpack`, `Icon_CookingPot`, `Icon_Arrow_Trade`, `Icon_Blessing_Star`, `Icon_Ambush_Warning`
- **Camp Actions (Idle + Locked):**
  - `Icon_Campfire_A` / `B` + `Icon_Camp_Locked_Campfire`
  - `Icon_CookingPot` + `Icon_Camp_Locked_CookingPot`
  - `Icon_Camp_EatTable` + `Icon_Camp_Locked_EatTable`
  - `Icon_Camp_Exercise` + `Icon_Camp_Locked_Exercise`
  - `Icon_Camp_ReturnDoor` + `Icon_Camp_Locked_ReturnDoor`

### D. `04_Specials/` (3 files — `Point Filter`)
- `Camp_NightBanner.png` (`611x836`): Banner trại lửa ban đêm cho `CampUI` (đặt text cảnh báo Ambush vào vùng trời sao phía trên).
- `Statue_AltarPlaque.png` (`775x356`): Bảng tiêu đề bàn thờ đá rêu cho `StatueUI`.
- `Merchant_StallPlaque.png` (`787x265`): Bảng tiêu đề quầy gỗ treo đèn lồng cho `MerchantUI`.

*(Ghi chú: 8 icon kỹ năng Blessing của `StatueUI` giữ nguyên bộ hiện tại của dự án.)*
