# ĐẶC TẢ CÁC ASSET CÒN THIẾU TRONG GAME (MISSING ASSETS ONLY)
**Dự án:** Harvest & Hollow (Dungeon Farm)  
**Engine:** Unity 2D (URP)  
**Mục đích:** Tài liệu này chỉ liệt kê **đúng 29 asset hình ảnh còn thiếu thực sự trong game** để bạn đưa trực tiếp cho AI tạo ảnh (Retro Diffusion, PixelLab, Midjourney, GPT-Image, Gemini...).

> **Tổng quan nhanh:**  
> * **Đã có đủ trong project (không cần tạo lại):** 35/35 file âm thanh FMOD, 294 icon/dữ liệu ScriptableObject, 13/13 prefab quái & Boss, 12/12 BuffIcons, 8/8 BlessingCards, toàn bộ UI/VFX/Player.  
> * **Còn thiếu thực sự (29 file PNG):**
>   1. **28 sprite Background Parallax & Ground cho Tầng 4–10** (hiện đang dùng tạm ảnh của Tầng 1–3 rồi nhuộm màu).
>   2. **1 sprite sự kiện `TX Props Rune Pillar X3 Glow.png`** trong `Assets/Resources/DungeonEvents/` (hiện code `Resources.Load` tìm trực tiếp nhưng chưa có file trong thư mục này).

---

## 0. QUY CHUẨN PIXEL ART CHUNG (BẮT BUỘC KHI ĐƯA CHO AI)

* **Phong cách:** 16-bit / 32-bit Crisp Pixel Art (khớp với *Fantasy Adventure Pack*, *Cute Fantasy RPG*, *Cainos Pixel Art Top Down*).
* **Quy tắc nét vẽ:**
  * Pixel sắc nét theo lưới (**crisp pixel clusters / nearest-neighbor**).
  * **KHÔNG** anti-aliasing (làm mờ viền), **KHÔNG** gradient mượt kiểu vector/tranh vẽ, **KHÔNG** nhân vật hay UI trong ảnh.
* **Nối mép ngang (Seamless Horizontal Tile):** Cạnh trái và cạnh phải của cả 4 lớp nền tầng 4–10 phải nối khít liền mạch 100% khi cuộn ngang vô tận (`Parallax`).
* **Quy tắc 4 lớp của mỗi tầng:**
  * `E{N}_BackgroundLayer.png` (**480 × 370 px**, nền đục/Opaque, `speed = 0.22`): Tường hang / bầu trời sâu phía xa, tương phản dịu để không chọi với nhân vật.
  * `E{N}_MidLayer.png` (**240 × 370 px**, PNG **nền trong suốt**, `speed = 0.52`): Trụ đá, tàn tích, tinh thể, nấm/cây tầng trung.
  * `E{N}_FrontLayer.png` (**480 × 370 px**, PNG **nền trong suốt**, `speed = 1.00`): **Chỉ vẽ ở 30% phía trên** (vòm trần hang, xích sắt, thạch nhũ, rễ cây rủ); **70% phần giữa & dưới bắt buộc phải trong suốt hoàn toàn** để không che nhân vật, quái và thanh máu.
  * `DungeonGround_Floor{N}.png` (**256 × 480 px**, nền đục/Opaque, `speed = 1.00`): **32 px trên cùng** là mặt sàn phẳng để nhân vật & quái đứng (có viền sáng rõ); **448 px bên dưới** là địa tầng đất/đá ngầm tối dần về đáy.

---

## PHẦN 1 — 28 SPRITE BACKGROUND PARALLAX CHO TẦNG 4–10

### 1.1. Tầng 4 — Hang Động Nham Thạch (*Magma Caverns*)
* **4 file cần xuất:** `E4_BackgroundLayer.png`, `E4_MidLayer.png`, `E4_FrontLayer.png`, `DungeonGround_Floor4.png`
* **Bảng màu chuẩn:** `#240F0D` (bóng tối than), `#52291F` (đá bazan nâu đỏ), `#EB8538` (hổ phách), `#FFA673` (cam nham thạch)
* **Prompt copy-paste:**
  * **`E4_BackgroundLayer.png` (480×370, Opaque):**
    > `16-bit pixel art 2D side-scrolling game background, 480x370 pixels, seamless horizontal tiling, deep subterranean volcanic magma caverns, distant glowing molten lava rivers and dark basalt rock walls, warm ember mist, muted contrast for background depth, palette #240F0D #52291F #EB8538 #FFA673, crisp pixel clusters, no anti-aliasing, no blur, no characters, no UI`
  * **`E4_MidLayer.png` (240×370, Transparent PNG):**
    > `16-bit pixel art 2D game midground parallax layer, 240x370 pixels, transparent background PNG, seamless horizontal tiling, jagged obsidian stone pillars with glowing orange magma veins and ruined stone bridges in silhouette, palette #240F0D #52291F #EB8538 #FFA673, crisp pixels, no anti-aliasing, no characters`
  * **`E4_FrontLayer.png` (480×370, Transparent PNG):**
    > `16-bit pixel art 2D game foreground ceiling layer, 480x370 pixels, transparent background PNG, seamless horizontal tiling, only top 30 percent filled with dark volcanic stalactites, hanging iron chains and glowing ember particles, bottom 70 percent completely empty transparent space, palette #240F0D #52291F #FFA673, crisp pixel art, no anti-aliasing`
  * **`DungeonGround_Floor4.png` (256×480, Opaque):**
    > `16-bit pixel art 2D platformer ground tile, 256x480 pixels, seamless horizontal tiling, top 32 pixels flat walkable dark basalt stone floor with bright warm orange rim highlight #EB8538, lower 448 pixels deep subterranean volcanic rock bricks and cracked magma strata fading into dark shadow #240F0D, crisp pixel art, no anti-aliasing`

---

### 1.2. Tầng 5 — Hầm Mộ Băng Giá (*Frost Catacombs*)
* **4 file cần xuất:** `E5_BackgroundLayer.png`, `E5_MidLayer.png`, `E5_FrontLayer.png`, `DungeonGround_Floor5.png`
* **Bảng màu chuẩn:** `#141F2E` (xanh đen), `#2E4761` (đá lạnh), `#99D9FA` (băng lam), `#A6E0FF` (tuyết sáng)
* **Prompt copy-paste:**
  * **`E5_BackgroundLayer.png` (480×370, Opaque):**
    > `16-bit pixel art 2D side-scrolling game background, 480x370 pixels, seamless horizontal tiling, ancient frozen underground catacombs, distant frosted stone arches, ice-covered walls and pale blue glacial mist, low contrast background depth, palette #141F2E #2E4761 #99D9FA #A6E0FF, crisp pixel art, no anti-aliasing, no characters, no UI`
  * **`E5_MidLayer.png` (240×370, Transparent PNG):**
    > `16-bit pixel art 2D game midground parallax layer, 240x370 pixels, transparent background PNG, seamless horizontal tiling, frozen tomb pillars, translucent cyan ice crystal formations and snow-dusted stone statues, palette #141F2E #2E4761 #99D9FA #A6E0FF, crisp pixels, no anti-aliasing, no characters`
  * **`E5_FrontLayer.png` (480×370, Transparent PNG):**
    > `16-bit pixel art 2D game foreground ceiling layer, 480x370 pixels, transparent background PNG, seamless horizontal tiling, only top 30 percent filled with sharp hanging icicles and frozen stone arches, bottom 70 percent completely empty transparent space, palette #141F2E #2E4761 #A6E0FF, crisp pixel art, no anti-aliasing`
  * **`DungeonGround_Floor5.png` (256×480, Opaque):**
    > `16-bit pixel art 2D platformer ground tile, 256x480 pixels, seamless horizontal tiling, top 32 pixels flat walkable ancient stone floor topped with crisp frost and cyan ice highlight #99D9FA, lower 448 pixels deep frozen catacomb masonry and dark glacial stone strata #2E4761 to #141F2E, crisp pixel art, no anti-aliasing`

---

### 1.3. Tầng 6 — Rừng Nấm Độc (*Toxic Spore Hollow*)
* **4 file cần xuất:** `E6_BackgroundLayer.png`, `E6_MidLayer.png`, `E6_FrontLayer.png`, `DungeonGround_Floor6.png`
* **Bảng màu chuẩn:** `#0F2412` (rừng đêm), `#244D29` (rêu tối), `#66D973` (cỏ độc), `#8CF2A6` (bào tử phát sáng)
* **Prompt copy-paste:**
  * **`E6_BackgroundLayer.png` (480×370, Opaque):**
    > `16-bit pixel art 2D side-scrolling game background, 480x370 pixels, seamless horizontal tiling, subterranean bioluminescent toxic mushroom hollow, misty cavern walls with distant glowing emerald spores and twisted giant roots, muted contrast, palette #0F2412 #244D29 #66D973 #8CF2A6, crisp pixel art, no anti-aliasing, no characters`
  * **`E6_MidLayer.png` (240×370, Transparent PNG):**
    > `16-bit pixel art 2D game midground parallax layer, 240x370 pixels, transparent background PNG, seamless horizontal tiling, oversized glowing toxic mushrooms, mossy gnarled roots and spore pods in silhouette, palette #0F2412 #244D29 #66D973 #8CF2A6, crisp pixels, no anti-aliasing, no characters`
  * **`E6_FrontLayer.png` (480×370, Transparent PNG):**
    > `16-bit pixel art 2D game foreground ceiling layer, 480x370 pixels, transparent background PNG, seamless horizontal tiling, only top 30 percent filled with hanging toxic vines, dripping moss and small glowing shelf fungi, bottom 70 percent completely empty transparent space, palette #0F2412 #244D29 #8CF2A6, crisp pixel art, no anti-aliasing`
  * **`DungeonGround_Floor6.png` (256×480, Opaque):**
    > `16-bit pixel art 2D platformer ground tile, 256x480 pixels, seamless horizontal tiling, top 32 pixels flat walkable mossy cavern earth with bright toxic green grass rim #66D973, lower 448 pixels dense subterranean soil, intertwined dark roots and damp stone strata #244D29 to #0F2412, crisp pixel art, no anti-aliasing`

---

### 1.4. Tầng 7 — Cấm Địa Huyết Quái (*Bloodfang Lair*)
* **4 file cần xuất:** `E7_BackgroundLayer.png`, `E7_MidLayer.png`, `E7_FrontLayer.png`, `DungeonGround_Floor7.png`
* **Bảng màu chuẩn:** `#240A0D` (đen đỏ), `#521A1F` (huyết thạch), `#D94D4D` (đỏ thẫm), `#F27373` (huyết quang)
* **Prompt copy-paste:**
  * **`E7_BackgroundLayer.png` (480×370, Opaque):**
    > `16-bit pixel art 2D side-scrolling game background, 480x370 pixels, seamless horizontal tiling, dark crimson bloodfang monster lair cavern, distant jagged bone arches, bloodstone walls and dim red haze, muted background contrast, palette #240A0D #521A1F #D94D4D #F27373, crisp pixel art, no anti-aliasing, no characters`
  * **`E7_MidLayer.png` (240×370, Transparent PNG):**
    > `16-bit pixel art 2D game midground parallax layer, 240x370 pixels, transparent background PNG, seamless horizontal tiling, massive ancient ribcage bone pillars, spiked crimson stone totems and iron cages, palette #240A0D #521A1F #D94D4D #F27373, crisp pixels, no anti-aliasing, no characters`
  * **`E7_FrontLayer.png` (480×370, Transparent PNG):**
    > `16-bit pixel art 2D game foreground ceiling layer, 480x370 pixels, transparent background PNG, seamless horizontal tiling, only top 30 percent filled with hanging fang-like stalactites, rusted chains and spiked iron hooks, bottom 70 percent completely empty transparent space, palette #240A0D #521A1F #F27373, crisp pixel art, no anti-aliasing`
  * **`DungeonGround_Floor7.png` (256×480, Opaque):**
    > `16-bit pixel art 2D platformer ground tile, 256x480 pixels, seamless horizontal tiling, top 32 pixels flat walkable cracked bloodstone floor with crimson rim highlight #D94D4D, lower 448 pixels deep dark crimson dungeon masonry and bone-embedded earth strata #521A1F to #240A0D, crisp pixel art, no anti-aliasing`

---

### 1.5. Tầng 8 — Tàn Tích Hư Vô (*Ruins of the Void*)
* **4 file cần xuất:** `E8_BackgroundLayer.png`, `E8_MidLayer.png`, `E8_FrontLayer.png`, `DungeonGround_Floor8.png`
* **Bảng màu chuẩn:** `#1A0F26` (tím đen), `#3D2957` (cẩm thạch tím), `#AD7AE6` (tím ma thuật), `#BF99F2` (oải hương)
* **Prompt copy-paste:**
  * **`E8_BackgroundLayer.png` (480×370, Opaque):**
    > `16-bit pixel art 2D side-scrolling game background, 480x370 pixels, seamless horizontal tiling, surreal twilight void ruins, shattered floating marble temples against a misty violet dimensional rift, distant arcane stars, low contrast, palette #1A0F26 #3D2957 #AD7AE6 #BF99F2, crisp pixel art, no anti-aliasing, no characters`
  * **`E8_MidLayer.png` (240×370, Transparent PNG):**
    > `16-bit pixel art 2D game midground parallax layer, 240x370 pixels, transparent background PNG, seamless horizontal tiling, broken ancient columns with glowing violet rune engravings and levitating stone monolith fragments, palette #1A0F26 #3D2957 #AD7AE6 #BF99F2, crisp pixels, no anti-aliasing, no characters`
  * **`E8_FrontLayer.png` (480×370, Transparent PNG):**
    > `16-bit pixel art 2D game foreground ceiling layer, 480x370 pixels, transparent background PNG, seamless horizontal tiling, only top 30 percent filled with floating broken stone archways and faint violet crystal shards, bottom 70 percent completely empty transparent space, palette #1A0F26 #3D2957 #BF99F2, crisp pixel art, no anti-aliasing`
  * **`DungeonGround_Floor8.png` (256×480, Opaque):**
    > `16-bit pixel art 2D platformer ground tile, 256x480 pixels, seamless horizontal tiling, top 32 pixels flat walkable ancient purple marble tiles with glowing lavender edge #AD7AE6, lower 448 pixels deep cracked void-temple stone blocks fading into abyssal violet shadow #3D2957 to #1A0F26, crisp pixel art, no anti-aliasing`

---

### 1.6. Tầng 9 — Vực Sâu Hắc Ám (*Abyssal Depths*)
* **4 file cần xuất:** `E9_BackgroundLayer.png`, `E9_MidLayer.png`, `E9_FrontLayer.png`, `DungeonGround_Floor9.png`
* **Bảng màu chuẩn:** `#0D1424` (đen sâu), `#1F334D` (đá phiến xanh), `#5999CC` (lân quang), `#6699D9` (xanh biển lạnh)
* **Prompt copy-paste:**
  * **`E9_BackgroundLayer.png` (480×370, Opaque):**
    > `16-bit pixel art 2D side-scrolling game background, 480x370 pixels, seamless horizontal tiling, deep subterranean abyssal trench, towering dark slate cliff walls disappearing into cold midnight blue fog, subtle bioluminescent blue streaks, palette #0D1424 #1F334D #5999CC #6699D9, crisp pixel art, no anti-aliasing, no characters`
  * **`E9_MidLayer.png` (240×370, Transparent PNG):**
    > `16-bit pixel art 2D game midground parallax layer, 240x370 pixels, transparent background PNG, seamless horizontal tiling, weathered sunken monoliths, giant dark slate rock spires and faint glowing deep-blue glyphs, palette #0D1424 #1F334D #5999CC #6699D9, crisp pixels, no anti-aliasing, no characters`
  * **`E9_FrontLayer.png` (480×370, Transparent PNG):**
    > `16-bit pixel art 2D game foreground ceiling layer, 480x370 pixels, transparent background PNG, seamless horizontal tiling, only top 30 percent filled with heavy dark abyssal rock overhangs and sharp wet stalactites, bottom 70 percent completely empty transparent space, palette #0D1424 #1F334D #6699D9, crisp pixel art, no anti-aliasing`
  * **`DungeonGround_Floor9.png` (256×480, Opaque):**
    > `16-bit pixel art 2D platformer ground tile, 256x480 pixels, seamless horizontal tiling, top 32 pixels flat walkable wet dark slate floor with cold steel-blue rim #5999CC, lower 448 pixels deep layered abyssal stone masonry and dark trench rock strata #1F334D to #0D1424, crisp pixel art, no anti-aliasing`

---

### 1.7. Tầng 10 — Ngai Vàng Vĩnh Cửu (*The Eternal Throne*)
* **4 file cần xuất:** `E10_BackgroundLayer.png`, `E10_MidLayer.png`, `E10_FrontLayer.png`, `DungeonGround_Floor10.png`
* **Bảng màu chuẩn:** `#1F170D` (đen nâu), `#473824` (obsidian ánh đồng), `#FFD14D` (vàng hoàng gia), `#FFE073` (hào quang vàng)
* **Prompt copy-paste:**
  * **`E10_BackgroundLayer.png` (480×370, Opaque):**
    > `16-bit pixel art 2D side-scrolling game background, 480x370 pixels, seamless horizontal tiling, grand final boss cathedral hall, dark obsidian gothic arches with radiant golden light shafts streaming from tall stained-glass windows, majestic mood, palette #1F170D #473824 #FFD14D #FFE073, crisp pixel art, no anti-aliasing, no characters`
  * **`E10_MidLayer.png` (240×370, Transparent PNG):**
    > `16-bit pixel art 2D game midground parallax layer, 240x370 pixels, transparent background PNG, seamless horizontal tiling, ornate black-obsidian and gold royal pillars, ancient banners and golden braziers, palette #1F170D #473824 #FFD14D #FFE073, crisp pixels, no anti-aliasing, no characters`
  * **`E10_FrontLayer.png` (480×370, Transparent PNG):**
    > `16-bit pixel art 2D game foreground ceiling layer, 480x370 pixels, transparent background PNG, seamless horizontal tiling, only top 30 percent filled with grand gilded obsidian arches, ornate chandeliers and hanging golden chains, bottom 70 percent completely empty transparent space, palette #1F170D #473824 #FFE073, crisp pixel art, no anti-aliasing`
  * **`DungeonGround_Floor10.png` (256×480, Opaque):**
    > `16-bit pixel art 2D platformer ground tile, 256x480 pixels, seamless horizontal tiling, top 32 pixels flat walkable polished black obsidian floor trimmed with radiant gold inlay #FFD14D, lower 448 pixels grand royal palace stone foundation and gilded dark strata #473824 to #1F170D, crisp pixel art, no anti-aliasing`

---

## PHẦN 2 — 1 SPRITE SỰ KIỆN HẦM NGỤC CÒN THIẾU

* **Đường dẫn cần lưu:** `Assets/Resources/DungeonEvents/TX Props Rune Pillar X3 Glow.png`
* **Kích thước:** **64 × 128 px** (hoặc **128 × 256 px**), PNG nền trong suốt.
* **Lý do thiếu:** `DungeonUIAssetHelper.cs` gọi `Resources.Load<Sprite>("DungeonEvents/TX Props Rune Pillar X3 Glow")` để hiển thị hình trụ cổ tự trong popup sự kiện, nhưng trong thư mục `Assets/Resources/DungeonEvents/` hiện mới có `TX Props Altar.png`.
* **Prompt copy-paste:**
  > `16-bit top-down pixel art RPG prop sprite, 64x128 pixels, transparent background PNG, ancient weathered stone obelisk rune pillar with glowing cyan-blue carved magical runes along its vertical face, subtle mossy base, soft pixel glow around runes, matching Cainos Pixel Art Top Down style, crisp pixel clusters, no anti-aliasing, centered single object`

---

## PHẦN 3 — CHECKLIST ĐƯA 29 ẢNH VÀO UNITY SAU KHI TẠO XONG

1. **Chép 28 ảnh nền Tầng 4–10** vào thư mục:
   `Assets/Fantasy Adventure Pack/Sprites/Environment Sprites/`
2. **Chép 1 ảnh trụ Rune** vào thư mục:
   `Assets/Resources/DungeonEvents/TX Props Rune Pillar X3 Glow.png`
3. **Cấu hình Inspector trong Unity** cho tất cả 29 ảnh vừa chép (khớp 100% với Tầng 1–3):
   * `Texture Type`: **Sprite (2D and UI)**
   * `Pixels Per Unit`: **100**
   * `Filter Mode`: **Point (no filter)**
   * `Wrap Mode`: **Repeat** *(bắt buộc cho 28 ảnh Background/Ground để cuộn Parallax không lộ mép)*
   * `Compression`: **None** (hoặc **Normal Quality**)
4. **Nối ảnh Tầng 4–10 trong `DungeonBackgroundController.cs`** (dòng `325–435`):
   * Đổi `E1`/`E2`/`E3` sang `E4`–`E10`, thêm `customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor{N}")` và đổi tint `backgroundColor`/`midgroundColor`/`foregroundColor` về `Color.white`.
5. **Chạy menu Unity:** **`Tools > Sync Standalone Asset Registry`** để đóng gói toàn bộ sprite mới vào `Assets/Resources/RuntimeAssetRegistry.asset` khi build game.
