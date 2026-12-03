# Bộ Prompt Tạo UI Bằng ChatGPT Cho **Harvest Hollow**

> **Phong cách khóa chuẩn:** Đính kèm ảnh mẫu **Cozy Culinary Adventure** (nền gỗ tối lì `#231914`, giấy sổ kem ấm `#E8D4B0`, viền gỗ mảnh `#5A3E2B`, điểm nhấn vàng lì `#D9A441`, **tuyệt đối không bóng loáng, không bevel sáng chói**).

---

## Quy Trình 3 Bước Cực Nhanh

1. **Mở 1 cuộc chat mới trên ChatGPT** → thả tấm ảnh mẫu *Cozy Culinary Adventure* vào tin nhắn đầu tiên để khóa đúng gu màu lì & tỷ lệ.
2. **Copy lần lượt 4 Prompt dưới đây** dán vào ChatGPT, tải ảnh kết quả về thư mục `Assets/_Assets/UI_New/00_Raw_GPT/` và đặt đúng tên:
   - `Sheet_01_Frames.png`
   - `Sheet_02_Buttons_Bars.png`
   - `Sheet_03_Icons.png`
   - `Sheet_04_Specials.png`
   - `Sheet_05_Controls_Camp.png`
   - `Sheet_06_Blessings.png` *(tùy chọn nếu muốn làm lại cả 8 icon Blessing của Tượng Thần)*
3. Nhắn lại cho mình **"xong rồi, cắt ảnh đi"** → mình chạy [SliceGptUiSheets.ps1](file:///c:/Users/dohuu/Documents/Unity/2D/Farming/Tools/SliceGptUiSheets.ps1) để tự động tách sạch thành từng file PNG 32-bit RGBA rời, đặt tên chuẩn và set thông số **9-Slice** cho Unity.

---

## Prompt 1 → Lưu thành `Sheet_01_Frames.png`
*(Khung cửa sổ chính: HUD/Combat, Base/Inventory, Sổ công thức Bếp 2 trang, Thẻ Blessing/Reward)*

```text
Using the exact matte flat-painted 2D pixel-cozy RPG UI style, color palette (#231914 dark espresso wood, #E8D4B0 warm cream parchment, #5A3E2B thin wood trim, #D9A441 muted gold highlight), and crisp thin dark outlines of the attached reference image, generate a 1536x1024 transparent-background modular UI sprite sheet.

STRICT RULES:
- Strictly flat, matte surfaces ONLY. NO glossy plastic highlights, NO shiny 3D bevels, NO heavy metal rivets, NO drop shadows.
- ZERO text, ZERO letters, ZERO numbers, ZERO icons inside any panel.
- Arrange the 4 separate UI elements in a clean 2x2 layout with generous empty transparent space between every element (NO grid lines, NO borders around cells, NO overlapping).

1. Top-Left: A square dark matte wood HUD/Combat panel (#231914 flat interior, thin #5A3E2B wooden border with a subtle 1px muted tan inner edge, completely blank center for 9-slicing).
2. Top-Right: A square warm cream parchment Base panel (#E8D4B0 flat cream paper interior, thin #4A301F dark wood border, completely blank center for 9-slicing).
3. Bottom-Left: An open 2-page Recipe Book for a cooking menu (dark #4A301F leather/wood outer cover framing two clean blank #E8D4B0 cream paper pages with a subtle center spine fold, no bookmark clutter).
4. Bottom-Right: A vertical rectangular dark matte wood Reward / Blessing card frame (#231914 dark interior, thin #8B6538 muted tan-gold inner hairline border, completely blank center).
```

---

## Prompt 2 → Lưu thành `Sheet_02_Buttons_Bars.png`
*(Nút bấm 4 trạng thái, ô Action/Inventory, ruy-băng Victory/Defeat, thanh HP/Risk)*

```text
Continuing the exact same matte cozy 2D pixel-RPG UI style from the reference image (flat matte colors, thin crisp borders, NO glossy shine, NO 3D bevels, NO drop shadows), generate a 1536x1024 transparent-background modular UI sprite sheet.

STRICT RULES:
- ZERO text, ZERO letters, ZERO icons inside any button, slot, ribbon, or bar.
- Arrange cleanly in 3 horizontal rows with generous empty transparent space between every piece (NO grid lines, NO touching edges).

Row 1 (4 matching horizontal rectangular matte wood buttons, identical size & shape):
1. Normal state (#3B281E warm dark wood interior, thin #6B4A35 border)
2. Hover state (same #3B281E interior with a crisp thin #D9A441 muted gold border, no outer glow)
3. Pressed state (slightly darker #261912 interior, thin #5A3E2B border)
4. Disabled state (muted desaturated #35302D grey-brown interior, thin #4F4844 border)

Row 2 (4 square UI elements):
5. Small square Close button (#3B281E dark wood with thin #6B4A35 border and a crisp centered #E8D4B0 cream "X" symbol)
6. Blank square Combat Action tile (#2E2119 dark wood with thin #6B4A35 border, empty interior)
7. Blank square Empty Item Slot (recessed #1C1410 dark wood well with thin #4F3626 rim)
8. Blank square Selected Item Slot (same #1C1410 dark wood well with crisp #D9A441 muted gold border)

Row 3 (5 horizontal elements):
9. Blank matte sage-green notched Victory ribbon banner (#3D5A3C interior, thin #6B8E5E trim, flat matte finish)
10. Blank matte burgundy-red notched Defeat ribbon banner (#6E2626 interior, thin #9E4242 trim, flat matte finish)
11. Slim horizontal Bar Track (recessed #16110E dark trough with thin #4A3425 rim)
12. Flat matte crimson HP Bar Fill strip (#B83333, matching bar track interior)
13. Flat matte warm amber Bar Fill strip (#D48A2A, matching bar track interior)
```

---

## Prompt 3 → Lưu thành `Sheet_03_Icons.png`
*(12 icon UI pixel-cozy đồng bộ cho Combat, Base HUD, Kitchen, Camp & Ambush)*

```text
Using the exact cozy pixel-art icon style of the attached reference image (crisp readable 2D pixel art with clean dark outlines, warm saturated colors, NO glossy gradients, NO boxes or frames behind icons), generate a 1024x1024 transparent-background UI icon sprite sheet.

STRICT RULES:
- ZERO text, ZERO numbers, ZERO square frames/slots around the icons.
- Arrange in a clean 4 columns x 3 rows grid (12 icons total) with generous empty transparent space around every icon so each icon can be sliced cleanly.

Row 1:
1. Simple iron-and-wood RPG Sword (Attack action)
2. Wooden & iron Buckler Shield (Defend action)
3. Steaming ceramic bowl of warm Veggie/Meat Soup (Eat action)
4. Small red-orange wooden-pole Flag (End Turn action)

Row 2:
5. Crisp red Pixel Heart (HP stat)
6. Brown leather Adventurer Boot (Speed stat)
7. Small silver-grey Armor/Guard Emblem (DEF stat)
8. Warm golden Pixel Star (Blessing / Reward)

Row 3:
9. Cozy stitched leather Adventurer Satchel/Backpack (Inventory)
10. Cast-iron Cooking Pot with gentle lid (Kitchen)
11. Warm crackling Campfire logs with orange flame (Camp)
12. Crimson skull-and-exclamation Ambush Warning emblem (Ambush Risk)
```

---

## Prompt 4 → Lưu thành `Sheet_04_Specials.png`
*(Minh họa đặc thù của Harvest Hollow: Camp trại đêm, Bảng Tượng Thần, Bảng Thương Nhân)*

```text
Using the exact same matte cozy pixel-art 2D RPG UI style as the attached reference image, generate a 1536x1024 transparent-background modular UI asset sheet containing 3 separate elements with generous transparent space between them.

STRICT RULES:
- ZERO text, ZERO letters, ZERO numbers anywhere.
- Matte finish, thin crisp outlines, NO glossy highlights or heavy drop shadows.

1. Left half: A vertical cozy pixel-art night campsite banner illustration inside a thin dark-wood frame (#5A3E2B) — glowing orange campfire in front of a small adventurer tent under starry dark-blue trees, matching the "Camp Alert" artwork style of the reference image (blank upper area where text will be placed in-engine).
2. Top-Right: A compact horizontal mossy carved stone altar header plaque (#3A3D45 dark slate with subtle green moss tufts on corners, clean blank dark interior for StatueUI title).
3. Bottom-Right: A compact horizontal cozy dark-wood merchant banner header (#3B281E wood with a tiny warm hanging lantern motif on the left cap, clean blank interior for MerchantUI title).
```

---

## Prompt 5 → Lưu thành `Sheet_05_Controls_Camp.png`
*(13 mảnh còn thiếu duy nhất cho toàn dự án: Nút đỏ, Tab, Thanh cuộn, Key/Intent pill, Mũi tên/Tua nhanh & 4 icon Camp/Star)*

```text
Using the exact same matte flat-painted 2D pixel-cozy RPG UI style and color palette (#231914 dark espresso wood, #E8D4B0 warm cream paper, #5A3E2B thin wood trim, #D9A441 muted gold, #6E2626 matte burgundy red) from the attached reference sheets, generate a 1536x1024 transparent-background modular UI sprite sheet.

STRICT RULES:
- Strictly flat, matte surfaces ONLY. NO glossy shine, NO 3D plastic bevels, NO drop shadows.
- ZERO text, ZERO letters, ZERO numbers anywhere.
- Arrange cleanly in 3 well-spaced horizontal rows with generous empty transparent space between every piece (NO grid lines, NO touching edges).

Row 1 (5 UI controls):
1. Horizontal matte burgundy-red Danger Button (#6E2626 flat interior, thin #9E4242 border, matching the exact size/shape of Sheet_02 buttons)
2. Horizontal Active Tab bookmark (#E8D4B0 warm cream paper interior, thin #5A3E2B wood border on top/left/right)
3. Horizontal Inactive Tab bookmark (#3B281E dark muted wood interior, thin #4F3626 border)
4. Compact square Keycap Badge for key hints (#E8D4B0 warm cream center, thin #5A3E2B wood rim, blank center)
5. Slim horizontal dark Intent/Badge Pill (#231914 dark interior, thin #6B4A35 border, blank center)

Row 2 (4 UI utility controls, no boxes around icons):
6. Slim vertical Scrollbar Track (#16110E recessed dark trough, thin #4A3425 rim)
7. Slim vertical Scrollbar Thumb (#5A3E2B warm wood grip, thin #8B6538 rim)
8. Cozy pixel-art golden-tan right-pointing Trade Arrow icon (no box)
9. Cozy pixel-art golden-cream Double-Chevron Fast-Forward ">>" icon (no box)

Row 3 (4 cozy pixel-art icons matching Sheet_03_Icons style, NO boxes or frames around icons):
10. Warm wooden Dining Table with a plate & bread (Camp Eat action)
11. Pair of crossed wooden training Swords or iron Dumbbell/Training post (Camp Exercise action)
12. Arched cozy wooden Doorway / Exit Portal glowing softly warm amber (Camp Return Home action)
13. Crisp warm golden Pixel Star (Blessing / Reward icon)
```

---

## Prompt 6 *(Tùy chọn)* → Lưu thành `Sheet_06_Blessings.png`
*(8 icon kỹ năng Chúc phúc cho `StatueUI` đồng bộ pixel-cozy thay thế bộ cũ)*

```text
Using the exact cozy pixel-art icon style of Sheet_03_Icons (crisp readable 2D pixel art with dark outlines, rich warm matte colors, NO square frames or boxes around icons, NO text), generate a 1024x1024 transparent-background sprite sheet with 8 icons arranged cleanly in 4 columns x 2 rows with generous empty transparent space between every icon.

Row 1:
1. Green bubbling Corrosive Acid vial/drop (Corrosion / Ăn mòn)
2. Glowing golden Divine Halo & Wings emblem (Divine Protection / Bảo hộ thần thánh)
3. Fierce crimson-orange Fanged Maw / Rage aura (Gluttonous Fury / Cơn đói cuồng nộ)
4. Winged golden-brown Leather Boot with wind trail (Swift Momentum / Đà nhanh nhẹn)

Row 2:
5. Overflowing golden Banquet Platter / Feast bowl (Endless Feast / Đại tiệc vô tận)
6. Heavy steel Shield adorned with a small golden Apple/Meat motif (Gluttonous Shield / Khiên phàm ăn)
7. Vibrant glowing crimson Heart with warm green leaf sprout (Primal Vitality / Sinh khí nguyên bản)
8. Thick iron Fortress Tower Shield with golden cross (Steadfast Stance / Thế thủ kiên cố)
```

---

## Mẹo Nhỏ Nếu ChatGPT Xuất Ảnh Bị Dính Nền
- **Nếu ChatGPT vẫn vẽ nền trắng/đen đặc** thay vì trong suốt: **cứ tải về bình thường**, script `SliceGptUiSheets.ps1` sẽ tự động phát hiện và tách nền ở 4 góc + cắt từng món riêng luôn.
- **Nếu ChatGPT gộp 2 món dính sát nhau**: chỉ cần gõ nhắc ngắn trong ChatGPT *"Re-generate with more empty transparent spacing between each piece, no overlapping"* rồi lưu đè lại file đó.
