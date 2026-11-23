// ==============================================================================
// HARVEST & HOLLOW (FARMING 2D) - FULL FIGMA UI GENERATOR (GOTY EDITION)
// Tu dong sinh 100% UI trong game vao Figma theo chuan 2 Frame:
//   - FRAME 1: [COMPONENTS] Master Components & Variant Sets (Normal, Hover, Pressed, Disabled)
//   - FRAME 2: [FULL_SCREENS] 18 Man hinh Game Canvases hoan chinh ty le 1920x1080
// Da sua triet de loi:
//   - KHONG BI LOI ComponentSet.createInstance (dung ComponentNode truc tiep)
//   - Day du ca 18 man hinh co noi dung chi tiet, khong de man hinh nao bi trong!
// ==============================================================================

(async () => {
  console.log("Bat dau sinh toan bo UI Game vao Figma...");

  // 1. LOAD CAC FONT CHU CAN THIET
  await figma.loadFontAsync({ family: "Inter", style: "Regular" });
  await figma.loadFontAsync({ family: "Inter", style: "Medium" });
  await figma.loadFontAsync({ family: "Inter", style: "Semi Bold" });
  await figma.loadFontAsync({ family: "Inter", style: "Bold" });

  const page = figma.currentPage;

  // BANG MAU CHUAN GOTY DUC KET TU GAME
  const C = {
    goldNorm: { r: 0.85, g: 0.65, b: 0.20 },
    goldHover: { r: 0.98, g: 0.82, b: 0.35 },
    goldPress: { r: 0.68, g: 0.50, b: 0.12 },
    goldGlow: { r: 1.00, g: 0.90, b: 0.50 },

    greenNorm: { r: 0.18, g: 0.58, b: 0.30 },
    greenHover: { r: 0.26, g: 0.75, b: 0.40 },
    greenPress: { r: 0.12, g: 0.42, b: 0.20 },

    redNorm: { r: 0.75, g: 0.22, b: 0.22 },
    redHover: { r: 0.90, g: 0.32, b: 0.32 },
    redPress: { r: 0.55, g: 0.14, b: 0.14 },

    cyanNorm: { r: 0.18, g: 0.55, b: 0.85 },
    cyanHover: { r: 0.28, g: 0.70, b: 0.98 },
    cyanPress: { r: 0.12, g: 0.40, b: 0.68 },

    slateNorm: { r: 0.20, g: 0.24, b: 0.32 },
    slateHover: { r: 0.28, g: 0.34, b: 0.45 },
    slatePress: { r: 0.14, g: 0.17, b: 0.23 },

    disBg: { r: 0.18, g: 0.20, b: 0.25 },
    disTxt: { r: 0.45, g: 0.48, b: 0.55 },

    bgDark: { r: 0.05, g: 0.06, b: 0.09 },
    bgPanel: { r: 0.09, g: 0.11, b: 0.16 },
    bgCard: { r: 0.13, g: 0.16, b: 0.22 },
    bgBar: { r: 0.10, g: 0.12, b: 0.16 },
    borderGold: { r: 0.78, g: 0.62, b: 0.32 },
    borderMuted: { r: 0.25, g: 0.30, b: 0.40 },

    txtWhite: { r: 0.98, g: 0.98, b: 1.00 },
    txtMuted: { r: 0.65, g: 0.70, b: 0.80 },
    txtGold: { r: 1.00, g: 0.85, b: 0.35 },
    txtRed: { r: 0.95, g: 0.40, b: 0.40 },
    txtGreen: { r: 0.45, g: 0.85, b: 0.55 },
    txtCyan: { r: 0.45, g: 0.80, b: 1.00 }
  };

  // ============================================================================
  // FRAME 1: [COMPONENTS] FARMSTEAD & HOLLOW GOTY UI KIT
  // ============================================================================
  let compFrame = page.findOne(n => n.name === "[COMPONENTS] Farmstead & Hollow GOTY UI Kit");
  if (compFrame) compFrame.remove();

  compFrame = figma.createFrame();
  compFrame.name = "[COMPONENTS] Farmstead & Hollow GOTY UI Kit";
  compFrame.resize(2400, 2400);
  compFrame.x = 0;
  compFrame.y = 0;
  compFrame.fills = [{ type: 'SOLID', color: C.bgDark }];
  page.appendChild(compFrame);

  // Helper tao Button Variant
  function createButtonVariant(label, state, bgCol, textCol, strokeCol = null, strokeW = 1.5) {
    const btn = figma.createComponent();
    btn.name = `State=${state}`;
    btn.layoutMode = "HORIZONTAL";
    btn.primaryAxisSizingMode = "AUTO";
    btn.counterAxisSizingMode = "FIXED";
    btn.resize(160, 42);
    btn.primaryAxisAlignItems = "CENTER";
    btn.counterAxisAlignItems = "CENTER";
    btn.cornerRadius = 6;
    btn.fills = [{ type: 'SOLID', color: bgCol }];
    if (strokeCol) {
      btn.strokes = [{ type: 'SOLID', color: strokeCol }];
      btn.strokeWeight = strokeW;
    }
    if (state === "Hover") {
      btn.effects = [{
        type: 'DROP_SHADOW',
        color: { r: bgCol.r, g: bgCol.g, b: bgCol.b, a: 0.4 },
        offset: { x: 0, y: 2 },
        radius: 8,
        spread: 0,
        visible: true,
        blendMode: 'NORMAL'
      }];
    }
    const t = figma.createText();
    t.characters = label;
    t.fontSize = 12.5;
    t.fontName = { family: "Inter", style: "Bold" };
    t.fills = [{ type: 'SOLID', color: textCol }];
    btn.appendChild(t);
    return btn;
  }

  // 1. Tao 5 Button Component Sets
  const btnTypes = [
    { name: "Gold", norm: C.goldNorm, hov: C.goldHover, pre: C.goldPress, txtN: { r: 0.08, g: 0.08, b: 0.1 }, txtH: { r: 0.05, g: 0.05, b: 0.08 }, strk: C.goldGlow },
    { name: "Green", norm: C.greenNorm, hov: C.greenHover, pre: C.greenPress, txtN: C.txtWhite, txtH: C.txtWhite, strk: null },
    { name: "Red", norm: C.redNorm, hov: C.redHover, pre: C.redPress, txtN: C.txtWhite, txtH: C.txtWhite, strk: null },
    { name: "Cyan", norm: C.cyanNorm, hov: C.cyanHover, pre: C.cyanPress, txtN: C.txtWhite, txtH: C.txtWhite, strk: null },
    { name: "Slate", norm: C.slateNorm, hov: C.slateHover, pre: C.slatePress, txtN: C.txtWhite, txtH: C.txtWhite, strk: C.borderMuted }
  ];

  btnTypes.forEach((b, idx) => {
    const vNorm = createButtonVariant(`BTN ${b.name.toUpperCase()}`, "Normal", b.norm, b.txtN, b.strk);
    const vHov  = createButtonVariant(`BTN ${b.name.toUpperCase()}`, "Hover", b.hov, b.txtH, b.strk);
    const vPre  = createButtonVariant(`BTN ${b.name.toUpperCase()}`, "Pressed", b.pre, b.txtN, b.strk);
    const vDis  = createButtonVariant(`BTN ${b.name.toUpperCase()}`, "Disabled", C.disBg, C.disTxt, null);

    const bSet = figma.combineAsVariants([vNorm, vHov, vPre, vDis], compFrame);
    bSet.name = `Button / ${b.name}`;
    bSet.x = 40 + idx * 230;
    bSet.y = 80;
  });

  // 2. Inventory Slot Component Set
  function createSlotVariant(state, borderCol, bgCol = C.bgCard) {
    const slot = figma.createComponent();
    slot.name = `State=${state}`;
    slot.resize(72, 72);
    slot.cornerRadius = 6;
    slot.fills = [{ type: 'SOLID', color: bgCol }];
    slot.strokes = [{ type: 'SOLID', color: borderCol }];
    slot.strokeWeight = (state === "Selected" || state === "Rare" || state === "Epic") ? 2 : 1.2;

    if (state !== "Empty") {
      const icon = figma.createFrame();
      icon.resize(38, 38);
      icon.cornerRadius = 4;
      icon.fills = [{ type: 'SOLID', color: { r: 0.35, g: 0.40, b: 0.50 } }];
      icon.x = 17; icon.y = 12;
      slot.appendChild(icon);

      const count = figma.createText();
      count.characters = "x16";
      count.fontSize = 10;
      count.fontName = { family: "Inter", style: "Bold" };
      count.fills = [{ type: 'SOLID', color: C.txtWhite }];
      count.x = 42; count.y = 52;
      slot.appendChild(count);
    }
    return slot;
  }

  const sEmpty = createSlotVariant("Empty", C.borderMuted, { r: 0.10, g: 0.12, b: 0.18 });
  const sNorm  = createSlotVariant("Normal", C.borderMuted);
  const sSel   = createSlotVariant("Selected", C.goldGlow, { r: 0.16, g: 0.20, b: 0.28 });
  const sRare  = createSlotVariant("Rare", C.cyanNorm);
  const sEpic  = createSlotVariant("Epic", { r: 0.70, g: 0.35, b: 0.90 });

  const slotSet = figma.combineAsVariants([sEmpty, sNorm, sSel, sRare, sEpic], compFrame);
  slotSet.name = "Slot / Item";
  slotSet.x = 40; slotSet.y = 380;

  // 3. Hotbar Slot Component Set
  function createHotbarSlot(numKey, isSelected) {
    const slot = figma.createComponent();
    slot.name = `Selected=${isSelected ? "True" : "False"}`;
    slot.resize(64, 64);
    slot.cornerRadius = 6;
    slot.fills = [{ type: 'SOLID', color: isSelected ? { r: 0.18, g: 0.22, b: 0.32 } : C.bgCard }];
    slot.strokes = [{ type: 'SOLID', color: isSelected ? C.goldGlow : C.borderMuted }];
    slot.strokeWeight = isSelected ? 2 : 1;

    const num = figma.createText();
    num.characters = `${numKey}`;
    num.fontSize = 9.5;
    num.fontName = { family: "Inter", style: "Bold" };
    num.fills = [{ type: 'SOLID', color: isSelected ? C.txtGold : C.txtMuted }];
    num.x = 6; num.y = 4;
    slot.appendChild(num);
    return slot;
  }
  const hbNorm = createHotbarSlot(1, false);
  const hbSel  = createHotbarSlot(1, true);
  const hotbarSet = figma.combineAsVariants([hbNorm, hbSel], compFrame);
  hotbarSet.name = "Slot / Hotbar";
  hotbarSet.x = 520; hotbarSet.y = 380;

  // 4. TargetInfoPanel Component (360x145, Dạng Cột)
  const targetPanel = figma.createComponent();
  targetPanel.name = "Combat / TargetInfoPanel";
  targetPanel.resize(360, 145);
  targetPanel.cornerRadius = 8;
  targetPanel.fills = [{ type: 'SOLID', color: C.bgPanel }];
  targetPanel.strokes = [{ type: 'SOLID', color: C.borderGold }];
  targetPanel.strokeWeight = 1.5;

  const tpName = figma.createText();
  tpName.characters = "QUAI DUNG MAU (LV.3)";
  tpName.fontSize = 13.5;
  tpName.fontName = { family: "Inter", style: "Bold" };
  tpName.fills = [{ type: 'SOLID', color: C.txtRed }];
  tpName.x = 18; tpName.y = 15;
  targetPanel.appendChild(tpName);

  const tpHpBg = figma.createFrame();
  tpHpBg.resize(324, 20);
  tpHpBg.cornerRadius = 4;
  tpHpBg.fills = [{ type: 'SOLID', color: C.bgBar }];
  tpHpBg.x = 18; tpHpBg.y = 42;
  const tpHpFill = figma.createFrame();
  tpHpFill.resize(210, 20);
  tpHpFill.cornerRadius = 4;
  tpHpFill.fills = [{ type: 'SOLID', color: C.redNorm }];
  tpHpBg.appendChild(tpHpFill);
  const tpHpTxt = figma.createText();
  tpHpTxt.characters = "140 / 220 HP";
  tpHpTxt.fontSize = 10;
  tpHpTxt.fontName = { family: "Inter", style: "Bold" };
  tpHpTxt.fills = [{ type: 'SOLID', color: C.txtWhite }];
  tpHpTxt.x = 130; tpHpTxt.y = 3;
  tpHpBg.appendChild(tpHpTxt);
  targetPanel.appendChild(tpHpBg);

  const tpIntent = figma.createText();
  tpIntent.characters = "Y DINH: Chem Manh (18 Sat Thuong)";
  tpIntent.fontSize = 11;
  tpIntent.fontName = { family: "Inter", style: "Semi Bold" };
  tpIntent.fills = [{ type: 'SOLID', color: C.txtGold }];
  tpIntent.x = 18; tpIntent.y = 74;
  targetPanel.appendChild(tpIntent);

  const tpBuffs = figma.createText();
  tpBuffs.characters = "[+] Tang Thuong x2  |  [-] Chay Mau (3 Luot)";
  tpBuffs.fontSize = 10.5;
  tpBuffs.fontName = { family: "Inter", style: "Regular" };
  tpBuffs.fills = [{ type: 'SOLID', color: C.txtMuted }];
  tpBuffs.x = 18; tpBuffs.y = 102;
  targetPanel.appendChild(tpBuffs);

  targetPanel.x = 1000; targetPanel.y = 380;
  compFrame.appendChild(targetPanel);

  // 5. PlayerStatusHUD Component (460x210)
  const hudComp = figma.createComponent();
  hudComp.name = "Combat / PlayerStatusHUD";
  hudComp.resize(460, 210);
  hudComp.cornerRadius = 10;
  hudComp.fills = [{ type: 'SOLID', color: C.bgPanel }];
  hudComp.strokes = [{ type: 'SOLID', color: C.borderGold }];
  hudComp.strokeWeight = 1.8;

  const hName = figma.createText();
  hName.characters = "HIEP SI NONG TRAI (LV.5)";
  hName.fontSize = 14;
  hName.fontName = { family: "Inter", style: "Bold" };
  hName.fills = [{ type: 'SOLID', color: C.txtGold }];
  hName.x = 22; hName.y = 18;
  hudComp.appendChild(hName);

  // Bar HP
  const hHpBg = figma.createFrame();
  hHpBg.resize(416, 22);
  hHpBg.cornerRadius = 4;
  hHpBg.fills = [{ type: 'SOLID', color: C.bgBar }];
  hHpBg.x = 22; hHpBg.y = 48;
  const hHpFill = figma.createFrame();
  hHpFill.resize(330, 22);
  hHpFill.cornerRadius = 4;
  hHpFill.fills = [{ type: 'SOLID', color: C.greenNorm }];
  hHpBg.appendChild(hHpFill);
  const hHpTxt = figma.createText();
  hHpTxt.characters = "85 / 100 HP";
  hHpTxt.fontSize = 11;
  hHpTxt.fontName = { family: "Inter", style: "Bold" };
  hHpTxt.fills = [{ type: 'SOLID', color: C.txtWhite }];
  hHpTxt.x = 180; hHpTxt.y = 4;
  hHpBg.appendChild(hHpTxt);
  hudComp.appendChild(hHpBg);

  // Bar Fullness
  const hFuBg = figma.createFrame();
  hFuBg.resize(416, 16);
  hFuBg.cornerRadius = 4;
  hFuBg.fills = [{ type: 'SOLID', color: C.bgBar }];
  hFuBg.x = 22; hFuBg.y = 78;
  const hFuFill = figma.createFrame();
  hFuFill.resize(260, 16);
  hFuFill.cornerRadius = 4;
  hFuFill.fills = [{ type: 'SOLID', color: { r: 0.9, g: 0.55, b: 0.1 } }];
  hFuBg.appendChild(hFuFill);
  const hFuTxt = figma.createText();
  hFuTxt.characters = "NO BUNG: 65 / 100";
  hFuTxt.fontSize = 9.5;
  hFuTxt.fontName = { family: "Inter", style: "Bold" };
  hFuTxt.fills = [{ type: 'SOLID', color: C.txtWhite }];
  hFuTxt.x = 175; hFuTxt.y = 2;
  hFuBg.appendChild(hFuTxt);
  hudComp.appendChild(hFuBg);

  // AP Badges
  const apTxt = figma.createText();
  apTxt.characters = "DIEM HANH DONG (AP):";
  apTxt.fontSize = 11;
  apTxt.fontName = { family: "Inter", style: "Bold" };
  apTxt.fills = [{ type: 'SOLID', color: C.txtCyan }];
  apTxt.x = 22; apTxt.y = 110;
  hudComp.appendChild(apTxt);

  for (let a = 0; a < 3; a++) {
    const apCircle = figma.createEllipse();
    apCircle.resize(18, 18);
    apCircle.fills = [{ type: 'SOLID', color: C.cyanNorm }];
    apCircle.strokes = [{ type: 'SOLID', color: C.txtWhite }];
    apCircle.strokeWeight = 1.5;
    apCircle.x = 180 + a * 26; apCircle.y = 108;
    hudComp.appendChild(apCircle);
  }

  // Stats Row
  const buffRow = figma.createText();
  buffRow.characters = "CONG: 18  |  THU: 8  |  KHIEN: 15";
  buffRow.fontSize = 11.5;
  buffRow.fontName = { family: "Inter", style: "Semi Bold" };
  buffRow.fills = [{ type: 'SOLID', color: C.txtMuted }];
  buffRow.x = 22; buffRow.y = 142;
  hudComp.appendChild(buffRow);

  const buffBadges = figma.createText();
  buffBadges.characters = "[ATK UP +3 (2L)]   [REGEN +5 (3L)]   [SHIELD 15]";
  buffBadges.fontSize = 10;
  buffBadges.fontName = { family: "Inter", style: "Bold" };
  buffBadges.fills = [{ type: 'SOLID', color: C.txtGold }];
  buffBadges.x = 22; buffBadges.y = 172;
  hudComp.appendChild(buffBadges);

  hudComp.x = 1440; hudComp.y = 380;
  compFrame.appendChild(hudComp);

  // 6. Overhead Health Bar Component
  const ohComp = figma.createComponent();
  ohComp.name = "Combat / OverheadHealthBar";
  ohComp.resize(110, 24);
  ohComp.cornerRadius = 4;
  ohComp.fills = [{ type: 'SOLID', color: { r: 0.1, g: 0.1, b: 0.12 } }];
  ohComp.strokes = [{ type: 'SOLID', color: C.borderMuted }];
  ohComp.strokeWeight = 1;

  const ohFill = figma.createFrame();
  ohFill.resize(75, 24);
  ohFill.cornerRadius = 4;
  ohFill.fills = [{ type: 'SOLID', color: C.redNorm }];
  ohComp.appendChild(ohFill);

  const ohTxt = figma.createText();
  ohTxt.characters = "75/100";
  ohTxt.fontSize = 9;
  ohTxt.fontName = { family: "Inter", style: "Bold" };
  ohTxt.fills = [{ type: 'SOLID', color: C.txtWhite }];
  ohTxt.x = 35; ohTxt.y = 6;
  ohComp.appendChild(ohTxt);

  ohComp.x = 1980; ohComp.y = 380;
  compFrame.appendChild(ohComp);

  // ============================================================================
  // FRAME 2: [FULL_SCREENS] 18 MÀN HÌNH GAME CANVASES HOÀN CHỈNH (1920x1080)
  // ============================================================================
  let fullFrame = page.findOne(n => n.name === "[FULL_SCREENS] 18 Game Canvases (1920x1080)");
  if (fullFrame) fullFrame.remove();

  fullFrame = figma.createFrame();
  fullFrame.name = "[FULL_SCREENS] 18 Game Canvases (1920x1080)";
  fullFrame.resize(8500, 6000);
  fullFrame.x = 2600;
  fullFrame.y = 0;
  fullFrame.fills = [{ type: 'SOLID', color: { r: 0.04, g: 0.05, b: 0.07 } }];
  page.appendChild(fullFrame);

  function createGameCanvas(title, category, colIndex, rowIndex) {
    const screen = figma.createFrame();
    screen.name = `Canvas_${title.replace(/\s+/g, '_')}`;
    screen.resize(1920, 1080);
    screen.x = 60 + colIndex * 2060;
    screen.y = 60 + rowIndex * 1180;
    screen.cornerRadius = 12;
    screen.fills = [{ type: 'SOLID', color: { r: 0.07, g: 0.08, b: 0.12 } }];
    screen.strokes = [{ type: 'SOLID', color: { r: 0.20, g: 0.24, b: 0.32 } }];
    screen.strokeWeight = 2;

    // Header Tag
    const tag = figma.createFrame();
    tag.layoutMode = "HORIZONTAL";
    tag.primaryAxisSizingMode = "AUTO";
    tag.counterAxisSizingMode = "AUTO";
    tag.paddingLeft = 14; tag.paddingRight = 14; tag.paddingTop = 6; tag.paddingBottom = 6;
    tag.cornerRadius = 4;
    tag.fills = [{ type: 'SOLID', color: category === "BASE" ? { r: 0.15, g: 0.45, b: 0.25 } : (category === "DUNGEON" ? { r: 0.50, g: 0.18, b: 0.18 } : { r: 0.25, g: 0.30, b: 0.45 }) }];
    tag.x = 40; tag.y = 30;
    const tt = figma.createText();
    tt.characters = category;
    tt.fontSize = 11;
    tt.fontName = { family: "Inter", style: "Bold" };
    tt.fills = [{ type: 'SOLID', color: C.txtWhite }];
    tag.appendChild(tt);
    screen.appendChild(tag);

    // Screen Title
    const st = figma.createText();
    st.characters = title;
    st.fontSize = 22;
    st.fontName = { family: "Inter", style: "Bold" };
    st.fills = [{ type: 'SOLID', color: C.txtGold }];
    st.x = 130; st.y = 32;
    screen.appendChild(st);

    fullFrame.appendChild(screen);
    return screen;
  }

  // --- HÀNG 1: 4 MÀN HÌNH BASE & NÔNG TRẠI ---
  const sBaseHUD = createGameCanvas("HUD va Nong Trai Chinh", "BASE", 0, 0);
  const sStatue  = createGameCanvas("Bang Dang Le va Phuoc Lanh", "BASE", 1, 0);
  const sKitchen = createGameCanvas("Bep Nau An (Kitchen)", "BASE", 2, 0);
  const sChest   = createGameCanvas("Ruong Tru Do (Chest)", "BASE", 3, 0);

  // --- HÀNG 2: 4 MÀN HÌNH CHUYỂN TIẾP, DIALOGUE & HẦM NGỤC ---
  const sDay    = createGameCanvas("Bao Cao Chuyen Ngay", "BASE", 0, 1);
  const sTut    = createGameCanvas("Hoi Thoai Tan Thu va Nhiem Vu", "BASE", 1, 1);
  const sEnter  = createGameCanvas("Xac Nhan Vao Ham Nguc", "BASE", 2, 1);
  const sCombat = createGameCanvas("Tran Chien Dau Ham Nguc (Combat)", "DUNGEON", 3, 1);

  // --- HÀNG 3: 4 MÀN HÌNH HẦM NGỤC & SỰ KIỆN ---
  const sLoot     = createGameCanvas("Chien Loi Pham (Loot Panel 50/50)", "DUNGEON", 0, 2);
  const sCamp     = createGameCanvas("Tram Nghi Hoi Suc (Camp)", "DUNGEON", 1, 2);
  const sMerchant = createGameCanvas("Thuong Nhan Than My (Merchant)", "DUNGEON", 2, 2);
  const sReward   = createGameCanvas("Bang Chon Thuong (Reward)", "DUNGEON", 3, 2);

  // --- HÀNG 4: MÀN HÌNH TỔNG KẾT, LOADING, MENU & SETTINGS ---
  const sSummary  = createGameCanvas("Tong Ket Chien Tich (Summary)", "DUNGEON", 0, 3);
  const sLoading  = createGameCanvas("Man Hinh Tai Canh (Loading Screen)", "SYSTEM", 1, 3);
  const sMainMenu = createGameCanvas("Menu Chinh (Main Menu)", "SYSTEM", 2, 3);
  const sSettings = createGameCanvas("Bang Cai Dat va Tam Dung (Settings)", "SYSTEM", 3, 3);

  // --- HÀNG 5: SỰ KIỆN HẦM NGỤC & FLOW OVERLAYS ---
  const sEvent   = createGameCanvas("Su Kien Ham Nguc (Dungeon Event)", "DUNGEON", 0, 4);
  const sVictory = createGameCanvas("Chien Thang va Tu Tran (Victory and Defeat)", "DUNGEON", 1, 4);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: COMBAT
  // ============================================================================
  const turnBanner = figma.createFrame();
  turnBanner.resize(400, 55);
  turnBanner.cornerRadius = 8;
  turnBanner.fills = [{ type: 'SOLID', color: { r: 0.12, g: 0.15, b: 0.22 } }];
  turnBanner.strokes = [{ type: 'SOLID', color: C.borderGold }];
  turnBanner.strokeWeight = 2;
  turnBanner.x = 760; turnBanner.y = 25;
  const tbText = figma.createText();
  tbText.characters = "LUOT CUA NGUOI CHOI";
  tbText.fontSize = 16;
  tbText.fontName = { family: "Inter", style: "Bold" };
  tbText.fills = [{ type: 'SOLID', color: C.txtGold }];
  tbText.x = 100; tbText.y = 17;
  turnBanner.appendChild(tbText);
  sCombat.appendChild(turnBanner);

  const combatTarget = targetPanel.createInstance();
  combatTarget.x = 1520; combatTarget.y = 30;
  sCombat.appendChild(combatTarget);

  const combatHud = hudComp.createInstance();
  combatHud.x = 40; combatHud.y = 830;
  sCombat.appendChild(combatHud);

  const actionBar = figma.createFrame();
  actionBar.resize(760, 95);
  actionBar.cornerRadius = 10;
  actionBar.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.10, b: 0.15 } }];
  actionBar.strokes = [{ type: 'SOLID', color: C.borderGold }];
  actionBar.strokeWeight = 1.5;
  actionBar.x = 580; actionBar.y = 945;

  const skills = [
    { name: "[1] Chem Thuong", ap: 0 },
    { name: "[2] Chem Manh", ap: 1 },
    { name: "[3] Thu The", ap: 1 },
    { name: "[4] Dung Thuc An", ap: 1 }
  ];
  skills.forEach((sk, i) => {
    const sc = figma.createFrame();
    sc.resize(120, 72);
    sc.cornerRadius = 6;
    sc.fills = [{ type: 'SOLID', color: { r: 0.14, g: 0.17, b: 0.24 } }];
    sc.strokes = [{ type: 'SOLID', color: C.borderMuted }];
    sc.strokeWeight = 1;
    sc.x = 16 + i * 135; sc.y = 11;

    const sTitle = figma.createText();
    sTitle.characters = sk.name;
    sTitle.fontSize = 11;
    sTitle.fontName = { family: "Inter", style: "Bold" };
    sTitle.fills = [{ type: 'SOLID', color: C.txtWhite }];
    sTitle.x = 10; sTitle.y = 12;
    sc.appendChild(sTitle);

    const sAp = figma.createText();
    sAp.characters = `${sk.ap} AP`;
    sAp.fontSize = 10;
    sAp.fontName = { family: "Inter", style: "Bold" };
    sAp.fills = [{ type: 'SOLID', color: C.txtCyan }];
    sAp.x = 10; sAp.y = 42;
    sc.appendChild(sAp);
    actionBar.appendChild(sc);
  });

  const endTurnBtn = figma.createFrame();
  endTurnBtn.resize(170, 72);
  endTurnBtn.cornerRadius = 6;
  endTurnBtn.fills = [{ type: 'SOLID', color: C.goldNorm }];
  endTurnBtn.x = 570; endTurnBtn.y = 11;
  const etText = figma.createText();
  etText.characters = "[Space] KET THUC";
  etText.fontSize = 12.5;
  etText.fontName = { family: "Inter", style: "Bold" };
  etText.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.08, b: 0.12 } }];
  etText.x = 22; etText.y = 26;
  endTurnBtn.appendChild(etText);
  actionBar.appendChild(endTurnBtn);
  sCombat.appendChild(actionBar);

  // Entities
  const playerAvatar = figma.createFrame();
  playerAvatar.resize(140, 200);
  playerAvatar.cornerRadius = 8;
  playerAvatar.fills = [{ type: 'SOLID', color: { r: 0.2, g: 0.45, b: 0.3 } }];
  playerAvatar.x = 350; playerAvatar.y = 450;
  const paLabel = figma.createText();
  paLabel.characters = "NGUOI CHOI";
  paLabel.fontSize = 12;
  paLabel.fontName = { family: "Inter", style: "Bold" };
  paLabel.fills = [{ type: 'SOLID', color: C.txtWhite }];
  paLabel.x = 26; paLabel.y = 90;
  playerAvatar.appendChild(paLabel);
  sCombat.appendChild(playerAvatar);

  const m1 = figma.createFrame();
  m1.resize(130, 180);
  m1.cornerRadius = 8;
  m1.fills = [{ type: 'SOLID', color: { r: 0.55, g: 0.25, b: 0.25 } }];
  m1.x = 1200; m1.y = 420;
  const m1Label = figma.createText();
  m1Label.characters = "QUAI VAT 1";
  m1Label.fontSize = 12;
  m1Label.fontName = { family: "Inter", style: "Bold" };
  m1Label.fills = [{ type: 'SOLID', color: C.txtWhite }];
  m1Label.x = 28; m1Label.y = 80;
  m1.appendChild(m1Label);
  sCombat.appendChild(m1);

  const m1Bar = ohComp.createInstance();
  m1Bar.x = 1205; m1Bar.y = 370;
  sCombat.appendChild(m1Bar);

  const m2 = figma.createFrame();
  m2.resize(120, 160);
  m2.cornerRadius = 8;
  m2.fills = [{ type: 'SOLID', color: { r: 0.50, g: 0.20, b: 0.35 } }];
  m2.x = 1420; m2.y = 460;
  const m2Label = figma.createText();
  m2Label.characters = "QUAI VAT 2";
  m2Label.fontSize = 12;
  m2Label.fontName = { family: "Inter", style: "Bold" };
  m2Label.fills = [{ type: 'SOLID', color: C.txtWhite }];
  m2Label.x = 24; m2Label.y = 70;
  m2.appendChild(m2Label);
  sCombat.appendChild(m2);

  const m2Bar = ohComp.createInstance();
  m2Bar.x = 1420; m2Bar.y = 410;
  sCombat.appendChild(m2Bar);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: LOOT PANEL 50/50 (SỬ DỤNG sNorm.createInstance)
  // ============================================================================
  const lootModal = figma.createFrame();
  lootModal.name = "Modal_LootPanel_50_50";
  lootModal.resize(940, 580);
  lootModal.cornerRadius = 10;
  lootModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  lootModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  lootModal.strokeWeight = 2;
  lootModal.x = 490; lootModal.y = 250;

  const lmHeader = figma.createText();
  lmHeader.characters = "CHIEN LOI PHAM HAM NGUC";
  lmHeader.fontSize = 18;
  lmHeader.fontName = { family: "Inter", style: "Bold" };
  lmHeader.fills = [{ type: 'SOLID', color: C.txtGold }];
  lmHeader.x = 30; lmHeader.y = 25;
  lootModal.appendChild(lmHeader);

  const leftCol = figma.createFrame();
  leftCol.name = "Left_Chest_Column";
  leftCol.resize(430, 420);
  leftCol.cornerRadius = 6;
  leftCol.fills = [{ type: 'SOLID', color: C.bgCard }];
  leftCol.x = 25; leftCol.y = 75;

  const lcTitle = figma.createText();
  lcTitle.characters = "RUONG PHAN THUONG (4x5)";
  lcTitle.fontSize = 12;
  lcTitle.fontName = { family: "Inter", style: "Bold" };
  lcTitle.fills = [{ type: 'SOLID', color: C.txtMuted }];
  lcTitle.x = 15; lcTitle.y = 15;
  leftCol.appendChild(lcTitle);

  for (let r = 0; r < 4; r++) {
    for (let c = 0; c < 5; c++) {
      const sl = sNorm.createInstance();
      sl.x = 15 + c * 80;
      sl.y = 45 + r * 80;
      leftCol.appendChild(sl);
    }
  }
  lootModal.appendChild(leftCol);

  const rightCol = figma.createFrame();
  rightCol.name = "Right_Backpack_Column";
  rightCol.resize(430, 420);
  rightCol.cornerRadius = 6;
  rightCol.fills = [{ type: 'SOLID', color: C.bgCard }];
  rightCol.x = 485; rightCol.y = 75;

  const rcTitle = figma.createText();
  rcTitle.characters = "BA LO CUA BAN (4x5)";
  rcTitle.fontSize = 12;
  rcTitle.fontName = { family: "Inter", style: "Bold" };
  rcTitle.fills = [{ type: 'SOLID', color: C.txtMuted }];
  rcTitle.x = 15; rcTitle.y = 15;
  rightCol.appendChild(rcTitle);

  for (let r = 0; r < 4; r++) {
    for (let c = 0; c < 5; c++) {
      const sl = sNorm.createInstance();
      sl.x = 15 + c * 80;
      sl.y = 45 + r * 80;
      rightCol.appendChild(sl);
    }
  }
  lootModal.appendChild(rightCol);

  const btnLootAll = figma.createFrame();
  btnLootAll.resize(150, 42);
  btnLootAll.cornerRadius = 6;
  btnLootAll.fills = [{ type: 'SOLID', color: C.goldNorm }];
  btnLootAll.x = 600; btnLootAll.y = 515;
  const btla = figma.createText();
  btla.characters = "NHAT HET";
  btla.fontSize = 12;
  btla.fontName = { family: "Inter", style: "Bold" };
  btla.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.08, b: 0.1 } }];
  btla.x = 45; btla.y = 14;
  btnLootAll.appendChild(btla);
  lootModal.appendChild(btnLootAll);

  const btnCont = figma.createFrame();
  btnCont.resize(150, 42);
  btnCont.cornerRadius = 6;
  btnCont.fills = [{ type: 'SOLID', color: C.greenNorm }];
  btnCont.x = 765; btnCont.y = 515;
  const btc = figma.createText();
  btc.characters = "TIEP TUC";
  btc.fontSize = 12;
  btc.fontName = { family: "Inter", style: "Bold" };
  btc.fills = [{ type: 'SOLID', color: C.txtWhite }];
  btc.x = 48; btc.y = 14;
  btnCont.appendChild(btc);
  lootModal.appendChild(btnCont);

  sLoot.appendChild(lootModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: BẾP NẤU ĂN (KITCHEN 3 CỘT)
  // ============================================================================
  const kCol1 = figma.createFrame();
  kCol1.resize(480, 850);
  kCol1.cornerRadius = 10;
  kCol1.fills = [{ type: 'SOLID', color: C.bgPanel }];
  kCol1.strokes = [{ type: 'SOLID', color: C.borderGold }];
  kCol1.strokeWeight = 1.5;
  kCol1.x = 80; kCol1.y = 120;
  const kc1T = figma.createText();
  kc1T.characters = "SO CONG THUC NAU AN";
  kc1T.fontSize = 16;
  kc1T.fontName = { family: "Inter", style: "Bold" };
  kc1T.fills = [{ type: 'SOLID', color: C.txtGold }];
  kc1T.x = 25; kc1T.y = 25;
  kCol1.appendChild(kc1T);

  const recipes = [
    "1. Sup Ca Chua Thit (Hoi 25 Mau, 30 No)",
    "2. Banh Mi Lua Mach (Hoi 15 Mau, 45 No)",
    "3. Thit Nuong Thao Moc (Tang 4 Cong)",
    "4. Nuoc Ep Duong Phen (Tang 3 Toc Do)"
  ];
  recipes.forEach((rc, idx) => {
    const rf = figma.createFrame();
    rf.resize(430, 60);
    rf.cornerRadius = 6;
    rf.fills = [{ type: 'SOLID', color: idx === 0 ? { r: 0.18, g: 0.22, b: 0.32 } : C.bgCard }];
    rf.strokes = [{ type: 'SOLID', color: idx === 0 ? C.goldGlow : C.borderMuted }];
    rf.x = 25; rf.y = 70 + idx * 75;
    const rt = figma.createText();
    rt.characters = rc;
    rt.fontSize = 12;
    rt.fontName = { family: "Inter", style: "Semi Bold" };
    rt.fills = [{ type: 'SOLID', color: idx === 0 ? C.txtGold : C.txtWhite }];
    rt.x = 15; rt.y = 22;
    rf.appendChild(rt);
    kCol1.appendChild(rf);
  });
  sKitchen.appendChild(kCol1);

  const kCol2 = figma.createFrame();
  kCol2.resize(600, 850);
  kCol2.cornerRadius = 10;
  kCol2.fills = [{ type: 'SOLID', color: C.bgPanel }];
  kCol2.strokes = [{ type: 'SOLID', color: C.borderGold }];
  kCol2.strokeWeight = 1.5;
  kCol2.x = 600; kCol2.y = 120;

  const kc2T = figma.createText();
  kc2T.characters = "KHU VUC CHE BIEN (4 NOI NAU)";
  kc2T.fontSize = 16;
  kc2T.fontName = { family: "Inter", style: "Bold" };
  kc2T.fills = [{ type: 'SOLID', color: C.txtGold }];
  kc2T.x = 30; kc2T.y = 25;
  kCol2.appendChild(kc2T);

  for (let p = 0; p < 4; p++) {
    const pot = figma.createFrame();
    pot.resize(110, 110);
    pot.cornerRadius = 10;
    pot.fills = [{ type: 'SOLID', color: { r: 0.15, g: 0.18, b: 0.25 } }];
    pot.strokes = [{ type: 'SOLID', color: C.borderMuted }];
    pot.x = 40 + (p % 2) * 280;
    pot.y = 120 + Math.floor(p / 2) * 200;

    const ptx = figma.createText();
    ptx.characters = `Noi ${p + 1}`;
    ptx.fontSize = 13;
    ptx.fontName = { family: "Inter", style: "Bold" };
    ptx.fills = [{ type: 'SOLID', color: C.txtMuted }];
    ptx.x = 38; ptx.y = 45;
    pot.appendChild(ptx);
    kCol2.appendChild(pot);
  }

  const cookBtn = figma.createFrame();
  cookBtn.resize(320, 50);
  cookBtn.cornerRadius = 8;
  cookBtn.fills = [{ type: 'SOLID', color: C.goldNorm }];
  cookBtn.x = 140; cookBtn.y = 740;
  const cbT = figma.createText();
  cbT.characters = "BAT DAU NAU MON";
  cbT.fontSize = 14;
  cbT.fontName = { family: "Inter", style: "Bold" };
  cbT.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.08, b: 0.12 } }];
  cbT.x = 88; cbT.y = 16;
  cookBtn.appendChild(cbT);
  kCol2.appendChild(cookBtn);
  sKitchen.appendChild(kCol2);

  const kCol3 = figma.createFrame();
  kCol3.resize(580, 850);
  kCol3.cornerRadius = 10;
  kCol3.fills = [{ type: 'SOLID', color: C.bgPanel }];
  kCol3.strokes = [{ type: 'SOLID', color: C.borderGold }];
  kCol3.strokeWeight = 1.5;
  kCol3.x = 1240; kCol3.y = 120;

  const kc3T = figma.createText();
  kc3T.characters = "NGUYEN LIEU TRONG BA LO";
  kc3T.fontSize = 16;
  kc3T.fontName = { family: "Inter", style: "Bold" };
  kc3T.fills = [{ type: 'SOLID', color: C.txtGold }];
  kc3T.x = 30; kc3T.y = 25;
  kCol3.appendChild(kc3T);

  for (let r = 0; r < 7; r++) {
    for (let c = 0; c < 6; c++) {
      const sl = sNorm.createInstance();
      sl.x = 30 + c * 85;
      sl.y = 80 + r * 95;
      kCol3.appendChild(sl);
    }
  }
  sKitchen.appendChild(kCol3);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: XÁC NHẬN VÀO HẦM NGỤC (DUNGEON ENTRANCE UI)
  // ============================================================================
  const enterModal = figma.createFrame();
  enterModal.resize(1000, 680);
  enterModal.cornerRadius = 12;
  enterModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  enterModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  enterModal.strokeWeight = 2;
  enterModal.x = 460; enterModal.y = 200;

  const emTitle = figma.createText();
  emTitle.characters = "CHON THAP VA TANG HAM NGUC";
  emTitle.fontSize = 20;
  emTitle.fontName = { family: "Inter", style: "Bold" };
  emTitle.fills = [{ type: 'SOLID', color: C.txtGold }];
  emTitle.x = 40; emTitle.y = 30;
  enterModal.appendChild(emTitle);

  const floors = [
    { title: "Tang 1: Thao Nguyen Ruc Lua", sub: "Quai: Ma Tri Thao, Bo Cap Lua", diff: "De", col: C.greenNorm },
    { title: "Tang 2: Hang Nam Doc", sub: "Quai: Nam Doc Bien Di, Nhen Hang", diff: "Trung Binh", col: { r: 0.6, g: 0.5, b: 0.1 } },
    { title: "Tang 3: Tan Tich Co", sub: "Quai: Tu Binh Xuong, Phu Thuy Bong Dem", diff: "Kho", col: { r: 0.8, g: 0.4, b: 0.1 } },
    { title: "Tang 4: Ngai Vang Quy Vuong", sub: "Quai: Chua Te Dia Nguc (Boss)", diff: "Cuc Kho", col: C.redNorm }
  ];
  floors.forEach((fl, idx) => {
    const fc = figma.createFrame();
    fc.resize(920, 105);
    fc.cornerRadius = 8;
    fc.fills = [{ type: 'SOLID', color: idx === 0 ? { r: 0.15, g: 0.18, b: 0.25 } : C.bgCard }];
    fc.strokes = [{ type: 'SOLID', color: idx === 0 ? C.goldGlow : C.borderMuted }];
    fc.strokeWeight = idx === 0 ? 2 : 1;
    fc.x = 40; fc.y = 80 + idx * 120;

    const fct = figma.createText();
    fct.characters = fl.title;
    fct.fontSize = 15;
    fct.fontName = { family: "Inter", style: "Bold" };
    fct.fills = [{ type: 'SOLID', color: idx === 0 ? C.txtGold : C.txtWhite }];
    fct.x = 24; fct.y = 24;
    fc.appendChild(fct);

    const fcs = figma.createText();
    fcs.characters = fl.sub;
    fcs.fontSize = 11.5;
    fcs.fontName = { family: "Inter", style: "Regular" };
    fcs.fills = [{ type: 'SOLID', color: C.txtMuted }];
    fcs.x = 24; fcs.y = 56;
    fc.appendChild(fcs);

    const bd = figma.createFrame();
    bd.resize(110, 32);
    bd.cornerRadius = 5;
    bd.fills = [{ type: 'SOLID', color: fl.col }];
    bd.x = 780; bd.y = 36;
    const bdt = figma.createText();
    bdt.characters = fl.diff;
    bdt.fontSize = 11;
    bdt.fontName = { family: "Inter", style: "Bold" };
    bdt.fills = [{ type: 'SOLID', color: C.txtWhite }];
    bdt.x = 24; bdt.y = 9;
    bd.appendChild(bdt);
    fc.appendChild(bd);

    enterModal.appendChild(fc);
  });

  const startBtn = figma.createFrame();
  startBtn.resize(240, 50);
  startBtn.cornerRadius = 8;
  startBtn.fills = [{ type: 'SOLID', color: C.goldNorm }];
  startBtn.x = 720; startBtn.y = 595;
  const sbt = figma.createText();
  sbt.characters = "BAT DAU CHINH PHAT";
  sbt.fontSize = 13.5;
  sbt.fontName = { family: "Inter", style: "Bold" };
  sbt.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.08, b: 0.12 } }];
  sbt.x = 36; sbt.y = 16;
  startBtn.appendChild(sbt);
  enterModal.appendChild(startBtn);
  sEnter.appendChild(enterModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: BASE HUD & NÔNG TRẠI CHÍNH
  // ============================================================================
  const clockBox = figma.createFrame();
  clockBox.resize(280, 80);
  clockBox.cornerRadius = 8;
  clockBox.fills = [{ type: 'SOLID', color: C.bgPanel }];
  clockBox.strokes = [{ type: 'SOLID', color: C.borderGold }];
  clockBox.x = 40; clockBox.y = 40;
  const cbDay = figma.createText();
  cbDay.characters = "Ngay 12 - Mua Xuan";
  cbDay.fontSize = 14;
  cbDay.fontName = { family: "Inter", style: "Bold" };
  cbDay.fills = [{ type: 'SOLID', color: C.txtGold }];
  cbDay.x = 20; cbDay.y = 16;
  clockBox.appendChild(cbDay);
  const cbTime = figma.createText();
  cbTime.characters = "08:30 AM  |  Thoi Tiet: Nang Dep";
  cbTime.fontSize = 11.5;
  cbTime.fontName = { family: "Inter", style: "Medium" };
  cbTime.fills = [{ type: 'SOLID', color: C.txtMuted }];
  cbTime.x = 20; cbTime.y = 46;
  clockBox.appendChild(cbTime);
  sBaseHUD.appendChild(clockBox);

  const goldBox = figma.createFrame();
  goldBox.resize(200, 50);
  goldBox.cornerRadius = 8;
  goldBox.fills = [{ type: 'SOLID', color: C.bgPanel }];
  goldBox.strokes = [{ type: 'SOLID', color: C.borderGold }];
  goldBox.x = 1680; goldBox.y = 40;
  const gbT = figma.createText();
  gbT.characters = "1,250 VANG";
  gbT.fontSize = 14;
  gbT.fontName = { family: "Inter", style: "Bold" };
  gbT.fills = [{ type: 'SOLID', color: C.txtGold }];
  gbT.x = 48; gbT.y = 16;
  goldBox.appendChild(gbT);
  sBaseHUD.appendChild(goldBox);

  const baseHotbar = figma.createFrame();
  baseHotbar.resize(760, 80);
  baseHotbar.cornerRadius = 10;
  baseHotbar.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.10, b: 0.15 } }];
  baseHotbar.strokes = [{ type: 'SOLID', color: C.borderGold }];
  baseHotbar.x = 580; baseHotbar.y = 960;
  for (let h = 0; h < 10; h++) {
    const hs = hbNorm.createInstance();
    hs.x = 18 + h * 73;
    hs.y = 8;
    baseHotbar.appendChild(hs);
  }
  sBaseHUD.appendChild(baseHotbar);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: STATUE (BẢNG DÂNG LỄ & PHƯỚC LÀNH)
  // ============================================================================
  const stModal = figma.createFrame();
  stModal.resize(1100, 720);
  stModal.cornerRadius = 12;
  stModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  stModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  stModal.strokeWeight = 2;
  stModal.x = 410; stModal.y = 180;

  const stHeader = figma.createText();
  stHeader.characters = "DEN THO CO - BANG DANG LE & PHUOC LANH";
  stHeader.fontSize = 20;
  stHeader.fontName = { family: "Inter", style: "Bold" };
  stHeader.fills = [{ type: 'SOLID', color: C.txtGold }];
  stHeader.x = 40; stHeader.y = 30;
  stModal.appendChild(stHeader);

  // 4 Branch Offerings
  const branches = [
    { name: "Nhanh Cong (ATK)", req: "Dang 20 Thao Moc & Thit", level: "Cap do 2/5 (+4 ATK)", col: C.redNorm },
    { name: "Nhanh Thu (DEF)", req: "Dang 30 Go & Da Khoang", level: "Cap do 1/5 (+2 DEF)", col: C.cyanNorm },
    { name: "Nhanh Sinh Menh (HP)", req: "Dang 15 Ca Chua & Dua Leo", level: "Cap do 3/5 (+30 HP)", col: C.greenNorm },
    { name: "Nhanh Toc Do (SPD)", req: "Dang 10 Nam Doc & Duong", level: "Cap do 1/5 (+1 SPD)", col: C.goldNorm }
  ];
  branches.forEach((br, idx) => {
    const bf = figma.createFrame();
    bf.resize(480, 110);
    bf.cornerRadius = 8;
    bf.fills = [{ type: 'SOLID', color: C.bgCard }];
    bf.strokes = [{ type: 'SOLID', color: C.borderMuted }];
    bf.strokeWeight = 1;
    bf.x = 40 + (idx % 2) * 520;
    bf.y = 80 + Math.floor(idx / 2) * 130;

    const bft = figma.createText();
    bft.characters = br.name;
    bft.fontSize = 14;
    bft.fontName = { family: "Inter", style: "Bold" };
    bft.fills = [{ type: 'SOLID', color: C.txtGold }];
    bft.x = 20; bft.y = 18;
    bf.appendChild(bft);

    const bfl = figma.createText();
    bfl.characters = br.level;
    bfl.fontSize = 11.5;
    bfl.fontName = { family: "Inter", style: "Bold" };
    bfl.fills = [{ type: 'SOLID', color: br.col }];
    bfl.x = 20; bfl.y = 45;
    bf.appendChild(bfl);

    const bfr = figma.createText();
    bfr.characters = br.req;
    bfr.fontSize = 11;
    bfr.fontName = { family: "Inter", style: "Regular" };
    bfr.fills = [{ type: 'SOLID', color: C.txtMuted }];
    bfr.x = 20; bfr.y = 75;
    bf.appendChild(bfr);

    stModal.appendChild(bf);
  });

  // 3 Tarot Blessing Cards
  const cardsTitle = figma.createText();
  cardsTitle.characters = "PHUOC LANH THIEN NHIEN (CHON 1)";
  cardsTitle.fontSize = 14;
  cardsTitle.fontName = { family: "Inter", style: "Bold" };
  cardsTitle.fills = [{ type: 'SOLID', color: C.txtGold }];
  cardsTitle.x = 40; cardsTitle.y = 380;
  stModal.appendChild(cardsTitle);

  const blessings = [
    { title: "Kiem Quang Thao", desc: "Moi don danh gay them 20% sat thuong len quai he Doc." },
    { title: "Giap Vo Cay", desc: "Nhan them 10 Giap vao dau moi luot danh." },
    { title: "Mua Thuan Gio Hoa", desc: "Cac lo dat nong trai duoc giu am lien tuc trong 3 ngay." }
  ];
  blessings.forEach((bl, idx) => {
    const c = figma.createFrame();
    c.resize(310, 200);
    c.cornerRadius = 8;
    c.fills = [{ type: 'SOLID', color: idx === 0 ? { r: 0.16, g: 0.20, b: 0.28 } : C.bgCard }];
    c.strokes = [{ type: 'SOLID', color: idx === 0 ? C.goldGlow : C.borderMuted }];
    c.strokeWeight = idx === 0 ? 2 : 1;
    c.x = 40 + idx * 340; c.y = 415;

    const ct = figma.createText();
    ct.characters = bl.title;
    ct.fontSize = 13.5;
    ct.fontName = { family: "Inter", style: "Bold" };
    ct.fills = [{ type: 'SOLID', color: C.txtGold }];
    ct.x = 18; ct.y = 20;
    c.appendChild(ct);

    const cd = figma.createText();
    cd.characters = bl.desc;
    cd.fontSize = 11;
    cd.fontName = { family: "Inter", style: "Regular" };
    cd.fills = [{ type: 'SOLID', color: C.txtWhite }];
    cd.resize(270, 70);
    cd.x = 18; cd.y = 60;
    c.appendChild(cd);

    const cBtn = figma.createFrame();
    cBtn.resize(120, 34);
    cBtn.cornerRadius = 6;
    cBtn.fills = [{ type: 'SOLID', color: idx === 0 ? C.goldNorm : C.slateNorm }];
    cBtn.x = 18; cBtn.y = 145;
    const cbt = figma.createText();
    cbt.characters = "CHON LA NAY";
    cbt.fontSize = 10.5;
    cbt.fontName = { family: "Inter", style: "Bold" };
    cbt.fills = [{ type: 'SOLID', color: idx === 0 ? { r: 0.08, g: 0.08, b: 0.12 } : C.txtWhite }];
    cbt.x = 22; cbt.y = 10;
    cBtn.appendChild(cbt);
    c.appendChild(cBtn);

    stModal.appendChild(c);
  });
  sStatue.appendChild(stModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: CHEST (RƯƠNG TRỮ ĐỒ 50/50 DUAL CONTAINER)
  // ============================================================================
  const chestModal = figma.createFrame();
  chestModal.resize(1000, 680);
  chestModal.cornerRadius = 12;
  chestModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  chestModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  chestModal.strokeWeight = 2;
  chestModal.x = 460; chestModal.y = 200;

  const chHeader = figma.createText();
  chHeader.characters = "KHO CHUA DO CAN CU (CHEST & BACKPACK)";
  chHeader.fontSize = 18;
  chHeader.fontName = { family: "Inter", style: "Bold" };
  chHeader.fills = [{ type: 'SOLID', color: C.txtGold }];
  chHeader.x = 35; chHeader.y = 25;
  chestModal.appendChild(chHeader);

  // Cột Trái: Rương nhà
  const chLeft = figma.createFrame();
  chLeft.resize(440, 500);
  chLeft.cornerRadius = 8;
  chLeft.fills = [{ type: 'SOLID', color: C.bgCard }];
  chLeft.x = 35; chLeft.y = 75;
  const chlT = figma.createText();
  chlT.characters = "RUONG GO GIA DINH (24 O)";
  chlT.fontSize = 12.5;
  chlT.fontName = { family: "Inter", style: "Bold" };
  chlT.fills = [{ type: 'SOLID', color: C.txtMuted }];
  chlT.x = 20; chlT.y = 15;
  chLeft.appendChild(chlT);
  for (let r = 0; r < 4; r++) {
    for (let c = 0; c < 5; c++) {
      const sl = sNorm.createInstance();
      sl.x = 20 + c * 80; sl.y = 45 + r * 80;
      chLeft.appendChild(sl);
    }
  }
  chestModal.appendChild(chLeft);

  // Cột Phải: Ba lô
  const chRight = figma.createFrame();
  chRight.resize(440, 500);
  chRight.cornerRadius = 8;
  chRight.fills = [{ type: 'SOLID', color: C.bgCard }];
  chRight.x = 525; chRight.y = 75;
  const chrT = figma.createText();
  chrT.characters = "BA LO DEO LUNG (24 O)";
  chrT.fontSize = 12.5;
  chrT.fontName = { family: "Inter", style: "Bold" };
  chrT.fills = [{ type: 'SOLID', color: C.txtMuted }];
  chrT.x = 20; chrT.y = 15;
  chRight.appendChild(chrT);
  for (let r = 0; r < 4; r++) {
    for (let c = 0; c < 5; c++) {
      const sl = sNorm.createInstance();
      sl.x = 20 + c * 80; sl.y = 45 + r * 80;
      chRight.appendChild(sl);
    }
  }
  chestModal.appendChild(chRight);

  // Nút Xếp Nhanh & Đóng
  const btnStack = figma.createFrame();
  btnStack.resize(170, 42);
  btnStack.cornerRadius = 6;
  btnStack.fills = [{ type: 'SOLID', color: C.goldNorm }];
  btnStack.x = 600; btnStack.y = 605;
  const bst = figma.createText();
  bst.characters = "XEP NHANH (STACK)";
  bst.fontSize = 11.5;
  bst.fontName = { family: "Inter", style: "Bold" };
  bst.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.08, b: 0.12 } }];
  bst.x = 22; bst.y = 14;
  btnStack.appendChild(bst);
  chestModal.appendChild(btnStack);

  const btnCloseCh = figma.createFrame();
  btnCloseCh.resize(150, 42);
  btnCloseCh.cornerRadius = 6;
  btnCloseCh.fills = [{ type: 'SOLID', color: C.slateNorm }];
  btnCloseCh.x = 795; btnCloseCh.y = 605;
  const bct = figma.createText();
  bct.characters = "DONG [ESC]";
  bct.fontSize = 11.5;
  bct.fontName = { family: "Inter", style: "Bold" };
  bct.fills = [{ type: 'SOLID', color: C.txtWhite }];
  bct.x = 42; bct.y = 14;
  btnCloseCh.appendChild(bct);
  chestModal.appendChild(btnCloseCh);

  sChest.appendChild(chestModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: DAY TRANSITION (BÁO CÁO CHUYỂN NGÀY)
  // ============================================================================
  const dayModal = figma.createFrame();
  dayModal.resize(720, 560);
  dayModal.cornerRadius = 12;
  dayModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  dayModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  dayModal.strokeWeight = 2;
  dayModal.x = 600; dayModal.y = 260;

  const dtTitle = figma.createText();
  dtTitle.characters = "TONG KET NGAY 12 - MUA XUAN";
  dtTitle.fontSize = 20;
  dtTitle.fontName = { family: "Inter", style: "Bold" };
  dtTitle.fills = [{ type: 'SOLID', color: C.txtGold }];
  dtTitle.x = 40; dtTitle.y = 35;
  dayModal.appendChild(dtTitle);

  const dayRows = [
    { label: "Nong san da thu hoach:", val: "+450 Vang" },
    { label: "Diem kinh nghiem nong trai:", val: "+180 EXP" },
    { label: "Nong san dang lon tren ruong:", val: "12 Cay (2 Ngay nua)" },
    { label: "Chi phi bao tri & hat giong:", val: "-50 Vang" }
  ];
  dayRows.forEach((row, idx) => {
    const rl = figma.createText();
    rl.characters = row.label;
    rl.fontSize = 13.5;
    rl.fontName = { family: "Inter", style: "Regular" };
    rl.fills = [{ type: 'SOLID', color: C.txtWhite }];
    rl.x = 40; rl.y = 100 + idx * 55;
    dayModal.appendChild(rl);

    const rv = figma.createText();
    rv.characters = row.val;
    rv.fontSize = 14;
    rv.fontName = { family: "Inter", style: "Bold" };
    rv.fills = [{ type: 'SOLID', color: row.val.startsWith("+") ? C.txtGreen : (row.val.startsWith("-") ? C.txtRed : C.txtGold) }];
    rv.x = 520; rv.y = 100 + idx * 55;
    dayModal.appendChild(rv);
  });

  const nextDayBtn = figma.createFrame();
  nextDayBtn.resize(320, 52);
  nextDayBtn.cornerRadius = 8;
  nextDayBtn.fills = [{ type: 'SOLID', color: C.goldNorm }];
  nextDayBtn.x = 200; nextDayBtn.y = 450;
  const ndTxt = figma.createText();
  ndTxt.characters = "BAT DAU NGAY MOI";
  ndTxt.fontSize = 14;
  ndTxt.fontName = { family: "Inter", style: "Bold" };
  ndTxt.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.08, b: 0.12 } }];
  ndTxt.x = 92; ndTxt.y = 17;
  nextDayBtn.appendChild(ndTxt);
  dayModal.appendChild(nextDayBtn);
  sDay.appendChild(dayModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: TUTORIAL & DIALOGUE (HỘI THOẠI TÂN THỦ)
  // ============================================================================
  const dialBox = figma.createFrame();
  dialBox.resize(1400, 240);
  dialBox.cornerRadius = 12;
  dialBox.fills = [{ type: 'SOLID', color: C.bgPanel }];
  dialBox.strokes = [{ type: 'SOLID', color: C.borderGold }];
  dialBox.strokeWeight = 2;
  dialBox.x = 260; dialBox.y = 780;

  const npcPort = figma.createFrame();
  npcPort.resize(160, 180);
  npcPort.cornerRadius = 8;
  npcPort.fills = [{ type: 'SOLID', color: { r: 0.25, g: 0.35, b: 0.50 } }];
  npcPort.x = 30; npcPort.y = 30;
  const npt = figma.createText();
  npt.characters = "TRUONG LANG";
  npt.fontSize = 12;
  npt.fontName = { family: "Inter", style: "Bold" };
  npt.fills = [{ type: 'SOLID', color: C.txtWhite }];
  npt.x = 35; npt.y = 80;
  npcPort.appendChild(npt);
  dialBox.appendChild(npcPort);

  const npcName = figma.createText();
  npcName.characters = "TRUONG LANG ELDON";
  npcName.fontSize = 16;
  npcName.fontName = { family: "Inter", style: "Bold" };
  npcName.fills = [{ type: 'SOLID', color: C.txtGold }];
  npcName.x = 220; npcName.y = 35;
  dialBox.appendChild(npcName);

  const npcSpeech = figma.createText();
  npcSpeech.characters = "\"Ham nguc phia dong vua thuc giac, lu quai vat dang lam o nhiem nguon nuoc nong trai cua chung ta. Nguoi hay gieo trong va nau nhung mon an giau nang luong nhat truoc khi buoc vao tran chien!\"";
  npcSpeech.fontSize = 13.5;
  npcSpeech.fontName = { family: "Inter", style: "Regular" };
  npcSpeech.fills = [{ type: 'SOLID', color: C.txtWhite }];
  npcSpeech.resize(1100, 80);
  npcSpeech.x = 220; npcSpeech.y = 75;
  dialBox.appendChild(npcSpeech);

  const contPrompt = figma.createText();
  contPrompt.characters = "[E] TIEP TUC HOI THOAI >>";
  contPrompt.fontSize = 12;
  contPrompt.fontName = { family: "Inter", style: "Bold" };
  contPrompt.fills = [{ type: 'SOLID', color: C.txtCyan }];
  contPrompt.x = 1180; contPrompt.y = 190;
  dialBox.appendChild(contPrompt);
  sTut.appendChild(dialBox);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: CAMP (TRẠM NGHỈ HỒI SỨC)
  // ============================================================================
  const campModal = figma.createFrame();
  campModal.resize(1000, 680);
  campModal.cornerRadius = 12;
  campModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  campModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  campModal.strokeWeight = 2;
  campModal.x = 460; campModal.y = 200;

  const campT = figma.createText();
  campT.characters = "TRAM NGHI LUA TRAI HAM NGUC";
  campT.fontSize = 20;
  campT.fontName = { family: "Inter", style: "Bold" };
  campT.fills = [{ type: 'SOLID', color: C.txtGold }];
  campT.x = 40; campT.y = 30;
  campModal.appendChild(campT);

  // Ambush Bar
  const ambTxt = figma.createText();
  ambTxt.characters = "NGUY CO PHUC KICH (AMBUSH RISK): 35%";
  ambTxt.fontSize = 13;
  ambTxt.fontName = { family: "Inter", style: "Bold" };
  ambTxt.fills = [{ type: 'SOLID', color: C.txtRed }];
  ambTxt.x = 40; ambTxt.y = 75;
  campModal.appendChild(ambTxt);

  const ambTrack = figma.createFrame();
  ambTrack.resize(920, 16);
  ambTrack.cornerRadius = 8;
  ambTrack.fills = [{ type: 'SOLID', color: C.bgBar }];
  ambTrack.x = 40; ambTrack.y = 105;
  const ambFill = figma.createFrame();
  ambFill.resize(322, 16);
  ambFill.cornerRadius = 8;
  ambFill.fills = [{ type: 'SOLID', color: C.redNorm }];
  ambTrack.appendChild(ambFill);
  campModal.appendChild(ambTrack);

  // 4 Action Buttons
  const campActs = [
    { title: "[1] Nau An Hoi Phuc", desc: "Su dung thuc an trong ba lo de hoi phuc 50% HP." },
    { title: "[2] Ngu Sau Qua Dem", desc: "Hoi phuc 100% Diem hanh dong AP, nhung tang 20% Nguy co phuc kich." },
    { title: "[3] Mai Sac Vu Khi", desc: "Don danh dau tien trong tang sau tang 30% Sat thuong." },
    { title: "[4] Roi Tram Nghi", desc: "Thu don hanh ly va tien vao tang ham nguc tiep theo." }
  ];
  campActs.forEach((act, idx) => {
    const af = figma.createFrame();
    af.resize(920, 95);
    af.cornerRadius = 8;
    af.fills = [{ type: 'SOLID', color: C.bgCard }];
    af.strokes = [{ type: 'SOLID', color: C.borderMuted }];
    af.strokeWeight = 1;
    af.x = 40; af.y = 150 + idx * 115;

    const aft = figma.createText();
    aft.characters = act.title;
    aft.fontSize = 14;
    aft.fontName = { family: "Inter", style: "Bold" };
    aft.fills = [{ type: 'SOLID', color: C.txtGold }];
    aft.x = 24; aft.y = 20;
    af.appendChild(aft);

    const afd = figma.createText();
    afd.characters = act.desc;
    afd.fontSize = 11.5;
    afd.fontName = { family: "Inter", style: "Regular" };
    afd.fills = [{ type: 'SOLID', color: C.txtWhite }];
    afd.x = 24; afd.y = 52;
    af.appendChild(afd);

    campModal.appendChild(af);
  });
  sCamp.appendChild(campModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: MERCHANT (THƯƠNG NHÂN THẦN MÝ)
  // ============================================================================
  const merchModal = figma.createFrame();
  merchModal.resize(1000, 680);
  merchModal.cornerRadius = 12;
  merchModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  merchModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  merchModal.strokeWeight = 2;
  merchModal.x = 460; merchModal.y = 200;

  const mt = figma.createText();
  mt.characters = "THUONG NHAN BONG TOI - BAN CAN MA THUAT";
  mt.fontSize = 18;
  mt.fontName = { family: "Inter", style: "Bold" };
  mt.fills = [{ type: 'SOLID', color: C.txtGold }];
  mt.x = 35; mt.y = 25;
  merchModal.appendChild(mt);

  // Left: Merchant items
  const mLeft = figma.createFrame();
  mLeft.resize(440, 500);
  mLeft.cornerRadius = 8;
  mLeft.fills = [{ type: 'SOLID', color: C.bgCard }];
  mLeft.x = 35; mLeft.y = 75;
  const mlt = figma.createText();
  mlt.characters = "DO CO & THUOC DOC CUA THUONG NHAN";
  mlt.fontSize = 12;
  mlt.fontName = { family: "Inter", style: "Bold" };
  mlt.fills = [{ type: 'SOLID', color: C.txtGold }];
  mlt.x = 20; mlt.y = 15;
  mLeft.appendChild(mlt);
  for (let r = 0; r < 4; r++) {
    for (let c = 0; c < 5; c++) {
      const sl = sNorm.createInstance();
      sl.x = 20 + c * 80; sl.y = 45 + r * 80;
      mLeft.appendChild(sl);
    }
  }
  merchModal.appendChild(mLeft);

  // Right: Player Items
  const mRight = figma.createFrame();
  mRight.resize(440, 500);
  mRight.cornerRadius = 8;
  mRight.fills = [{ type: 'SOLID', color: C.bgCard }];
  mRight.x = 525; mRight.y = 75;
  const mrt = figma.createText();
  mrt.characters = "NONG SAN & TIEN VANG CUA BAN";
  mrt.fontSize = 12;
  mrt.fontName = { family: "Inter", style: "Bold" };
  mrt.fills = [{ type: 'SOLID', color: C.txtCyan }];
  mrt.x = 20; mrt.y = 15;
  mRight.appendChild(mrt);
  for (let r = 0; r < 4; r++) {
    for (let c = 0; c < 5; c++) {
      const sl = sNorm.createInstance();
      sl.x = 20 + c * 80; sl.y = 45 + r * 80;
      mRight.appendChild(sl);
    }
  }
  merchModal.appendChild(mRight);

  const btnTrade = figma.createFrame();
  btnTrade.resize(200, 44);
  btnTrade.cornerRadius = 6;
  btnTrade.fills = [{ type: 'SOLID', color: C.goldNorm }];
  btnTrade.x = 765; btnTrade.y = 605;
  const btt = figma.createText();
  btt.characters = "GIAO DICH [ENTER]";
  btt.fontSize = 12;
  btt.fontName = { family: "Inter", style: "Bold" };
  btt.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.08, b: 0.12 } }];
  btt.x = 38; btt.y = 14;
  btnTrade.appendChild(btt);
  merchModal.appendChild(btnTrade);

  sMerchant.appendChild(merchModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: REWARD (BẢNG CHỌN THƯỞNG)
  // ============================================================================
  const rewModal = figma.createFrame();
  rewModal.resize(1080, 620);
  rewModal.cornerRadius = 12;
  rewModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  rewModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  rewModal.strokeWeight = 2;
  rewModal.x = 420; rewModal.y = 230;

  const rwt = figma.createText();
  rwt.characters = "PHAN THUONG KHAI HOAN - CHON 1 CO VAT";
  rwt.fontSize = 20;
  rwt.fontName = { family: "Inter", style: "Bold" };
  rwt.fills = [{ type: 'SOLID', color: C.txtGold }];
  rwt.x = 40; rwt.y = 35;
  rewModal.appendChild(rwt);

  const rewCards = [
    { title: "Nhan Cuoc Song", desc: "Moi khi tieu diet mot quai vat, lap tuc hoi 10 HP." },
    { title: "Tui Than Ky", desc: "Mo rong suc chua Ba lo them 4 o chua do vinh vien." },
    { title: "Bia Da Co Dai", desc: "Don chem manh tieu ton it hon 1 Diem Hanh Dong (AP)." }
  ];
  rewCards.forEach((rc, idx) => {
    const c = figma.createFrame();
    c.resize(310, 420);
    c.cornerRadius = 10;
    c.fills = [{ type: 'SOLID', color: idx === 0 ? { r: 0.16, g: 0.20, b: 0.28 } : C.bgCard }];
    c.strokes = [{ type: 'SOLID', color: idx === 0 ? C.goldGlow : C.borderMuted }];
    c.strokeWeight = idx === 0 ? 2 : 1;
    c.x = 40 + idx * 350; c.y = 90;

    const rct = figma.createText();
    rct.characters = rc.title;
    rct.fontSize = 16;
    rct.fontName = { family: "Inter", style: "Bold" };
    rct.fills = [{ type: 'SOLID', color: C.txtGold }];
    rct.x = 24; rct.y = 30;
    c.appendChild(rct);

    const rcd = figma.createText();
    rcd.characters = rc.desc;
    rcd.fontSize = 12.5;
    rcd.fontName = { family: "Inter", style: "Regular" };
    rcd.fills = [{ type: 'SOLID', color: C.txtWhite }];
    rcd.resize(260, 100);
    rcd.x = 24; rcd.y = 80;
    c.appendChild(rcd);

    const rb = figma.createFrame();
    rb.resize(260, 46);
    rb.cornerRadius = 6;
    rb.fills = [{ type: 'SOLID', color: idx === 0 ? C.goldNorm : C.slateNorm }];
    rb.x = 24; rb.y = 340;
    const rbt = figma.createText();
    rbt.characters = "CHON CO VAT NAY";
    rbt.fontSize = 12;
    rbt.fontName = { family: "Inter", style: "Bold" };
    rbt.fills = [{ type: 'SOLID', color: idx === 0 ? { r: 0.08, g: 0.08, b: 0.12 } : C.txtWhite }];
    rbt.x = 65; rbt.y = 15;
    rb.appendChild(rbt);
    c.appendChild(rb);

    rewModal.appendChild(c);
  });
  sReward.appendChild(rewModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: SUMMARY (TỔNG KẾT CHIẾN TÍCH)
  // ============================================================================
  const sumModal = figma.createFrame();
  sumModal.resize(860, 620);
  sumModal.cornerRadius = 12;
  sumModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  sumModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  sumModal.strokeWeight = 2;
  sumModal.x = 530; sumModal.y = 230;

  const stt = figma.createText();
  stt.characters = "TONG KET CHIEN DICH HAM NGUC";
  stt.fontSize = 20;
  stt.fontName = { family: "Inter", style: "Bold" };
  stt.fills = [{ type: 'SOLID', color: C.txtGold }];
  stt.x = 40; stt.y = 35;
  sumModal.appendChild(stt);

  const sumStats = [
    { label: "So tang da vuot qua:", val: "4 / 10 Tang" },
    { label: "So quai vat da tieu diet:", val: "22 Quai Vat" },
    { label: "Tong tien vang thu thap:", val: "+480 Vang" },
    { label: "Diem danh du can cu:", val: "+320 EXP" },
    { label: "Chi so vinh vien nhan duoc:", val: "+4 ATK, +2 DEF, +20 HP" }
  ];
  sumStats.forEach((s, idx) => {
    const sl = figma.createText();
    sl.characters = s.label;
    sl.fontSize = 13.5;
    sl.fontName = { family: "Inter", style: "Regular" };
    sl.fills = [{ type: 'SOLID', color: C.txtWhite }];
    sl.x = 40; sl.y = 100 + idx * 55;
    sumModal.appendChild(sl);

    const sv = figma.createText();
    sv.characters = s.val;
    sv.fontSize = 14;
    sv.fontName = { family: "Inter", style: "Bold" };
    sv.fills = [{ type: 'SOLID', color: C.txtGold }];
    sv.x = 520; sv.y = 100 + idx * 55;
    sumModal.appendChild(sv);
  });

  const sumBtn = figma.createFrame();
  sumBtn.resize(320, 52);
  sumBtn.cornerRadius = 8;
  sumBtn.fills = [{ type: 'SOLID', color: C.goldNorm }];
  sumBtn.x = 270; sumBtn.y = 520;
  const sbtx = figma.createText();
  sbtx.characters = "TRO VE NONG TRAI AN TOAN";
  sbtx.fontSize = 13.5;
  sbtx.fontName = { family: "Inter", style: "Bold" };
  sbtx.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.08, b: 0.12 } }];
  sbtx.x = 55; sbtx.y = 16;
  sumBtn.appendChild(sbtx);
  sumModal.appendChild(sumBtn);
  sSummary.appendChild(sumModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: LOADING SCREEN (MÀN HÌNH TẢI CẢNH)
  // ============================================================================
  const ldTitle = figma.createText();
  ldTitle.characters = "HARVEST & HOLLOW";
  ldTitle.fontSize = 36;
  ldTitle.fontName = { family: "Inter", style: "Bold" };
  ldTitle.fills = [{ type: 'SOLID', color: C.txtGold }];
  ldTitle.x = 800; ldTitle.y = 420;
  sLoading.appendChild(ldTitle);

  const ldBarBg = figma.createFrame();
  ldBarBg.resize(760, 16);
  ldBarBg.cornerRadius = 8;
  ldBarBg.fills = [{ type: 'SOLID', color: C.bgBar }];
  ldBarBg.strokes = [{ type: 'SOLID', color: C.borderMuted }];
  ldBarBg.x = 580; ldBarBg.y = 520;
  const ldBarFill = figma.createFrame();
  ldBarFill.resize(580, 16);
  ldBarFill.cornerRadius = 8;
  ldBarFill.fills = [{ type: 'SOLID', color: C.goldNorm }];
  ldBarBg.appendChild(ldBarFill);
  sLoading.appendChild(ldBarBg);

  const ldTip = figma.createText();
  ldTip.characters = "MEO: Nau thuc an truoc khi xuong ham nguc de nhan buff giap va suc manh vuot troi.";
  ldTip.fontSize = 12;
  ldTip.fontName = { family: "Inter", style: "Medium" };
  ldTip.fills = [{ type: 'SOLID', color: C.txtMuted }];
  ldTip.x = 670; ldTip.y = 570;
  sLoading.appendChild(ldTip);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: MAIN MENU (CANVAS_MENU_CHINH)
  // ============================================================================
  const mmLogo = figma.createText();
  mmLogo.characters = "HARVEST & HOLLOW";
  mmLogo.fontSize = 44;
  mmLogo.fontName = { family: "Inter", style: "Bold" };
  mmLogo.fills = [{ type: 'SOLID', color: C.txtGold }];
  mmLogo.x = 760; mmLogo.y = 220;
  sMainMenu.appendChild(mmLogo);

  const mmSub = figma.createText();
  mmSub.characters = "Giai Dieu Nong Trai & Huyen Thoai Ham Nguc";
  mmSub.fontSize = 16;
  mmSub.fontName = { family: "Inter", style: "Medium" };
  mmSub.fills = [{ type: 'SOLID', color: C.txtMuted }];
  mmSub.x = 790; mmSub.y = 285;
  sMainMenu.appendChild(mmSub);

  const menuBtns = ["TIEP TUC (CONTINUE)", "CHOI MOI (NEW GAME)", "CAI DAT (SETTINGS)", "THOAT (QUIT)"];
  menuBtns.forEach((m, idx) => {
    const btn = figma.createFrame();
    btn.resize(320, 56);
    btn.cornerRadius = 8;
    btn.fills = [{ type: 'SOLID', color: idx === 0 ? C.goldNorm : C.bgPanel }];
    btn.strokes = [{ type: 'SOLID', color: idx === 0 ? C.goldGlow : C.borderMuted }];
    btn.strokeWeight = 1.5;
    btn.x = 800; btn.y = 380 + idx * 75;

    const bt = figma.createText();
    bt.characters = m;
    bt.fontSize = 14;
    bt.fontName = { family: "Inter", style: "Bold" };
    bt.fills = [{ type: 'SOLID', color: idx === 0 ? { r: 0.08, g: 0.08, b: 0.12 } : C.txtWhite }];
    bt.x = 55; bt.y = 18;
    btn.appendChild(bt);
    sMainMenu.appendChild(btn);
  });

  // Modal Confirm New Game (Goc phai)
  const confModal = figma.createFrame();
  confModal.resize(460, 260);
  confModal.cornerRadius = 10;
  confModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  confModal.strokes = [{ type: 'SOLID', color: C.redNorm }];
  confModal.strokeWeight = 2;
  confModal.x = 1380; confModal.y = 420;

  const cmT = figma.createText();
  cmT.characters = "CANH BAO GHI DE FILE LUU";
  cmT.fontSize = 15;
  cmT.fontName = { family: "Inter", style: "Bold" };
  cmT.fills = [{ type: 'SOLID', color: C.txtRed }];
  cmT.x = 30; cmT.y = 25;
  confModal.appendChild(cmT);

  const cmD = figma.createText();
  cmD.characters = "Ban da co file luu truoc do (Ngay 12). Bat dau tro choi moi se xoa toan bo tien trinh hien tai. Ban co chac chan?";
  cmD.fontSize = 12;
  cmD.fontName = { family: "Inter", style: "Regular" };
  cmD.fills = [{ type: 'SOLID', color: C.txtMuted }];
  cmD.resize(400, 60);
  cmD.x = 30; cmD.y = 65;
  confModal.appendChild(cmD);

  const cmBtnYes = figma.createFrame();
  cmBtnYes.resize(180, 42);
  cmBtnYes.cornerRadius = 6;
  cmBtnYes.fills = [{ type: 'SOLID', color: C.redNorm }];
  cmBtnYes.x = 30; cmBtnYes.y = 180;
  const cmbY = figma.createText();
  cmbY.characters = "XAC NHAN XOA";
  cmbY.fontSize = 12;
  cmbY.fontName = { family: "Inter", style: "Bold" };
  cmbY.fills = [{ type: 'SOLID', color: C.txtWhite }];
  cmbY.x = 38; cmbY.y = 14;
  cmBtnYes.appendChild(cmbY);
  confModal.appendChild(cmBtnYes);

  const cmBtnNo = figma.createFrame();
  cmBtnNo.resize(180, 42);
  cmBtnNo.cornerRadius = 6;
  cmBtnNo.fills = [{ type: 'SOLID', color: C.slateNorm }];
  cmBtnNo.x = 240; cmBtnNo.y = 180;
  const cmbN = figma.createText();
  cmbN.characters = "HUY BO";
  cmbN.fontSize = 12;
  cmbN.fontName = { family: "Inter", style: "Bold" };
  cmbN.fills = [{ type: 'SOLID', color: C.txtWhite }];
  cmbN.x = 65; cmbN.y = 14;
  cmBtnNo.appendChild(cmbN);
  confModal.appendChild(cmBtnNo);
  sMainMenu.appendChild(confModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: SETTINGS & PAUSE MENU (CANVAS_SETTINGS)
  // ============================================================================
  const settModal = figma.createFrame();
  settModal.resize(760, 640);
  settModal.cornerRadius = 12;
  settModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  settModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  settModal.strokeWeight = 2;
  settModal.x = 580; settModal.y = 220;

  const smTitle = figma.createText();
  smTitle.characters = "CAI DAT TRO CHOI & AM THANH";
  smTitle.fontSize = 18;
  smTitle.fontName = { family: "Inter", style: "Bold" };
  smTitle.fills = [{ type: 'SOLID', color: C.txtGold }];
  smTitle.x = 40; smTitle.y = 35;
  settModal.appendChild(smTitle);

  const sliders = [
    { label: "Am Luong Tong (Master Volume)", val: "80%", w: 320 },
    { label: "Nhac Nen (Music / BGM Volume)", val: "70%", w: 280 },
    { label: "Hieu Ung Am Thanh (SFX Volume)", val: "90%", w: 360 }
  ];
  sliders.forEach((sl, idx) => {
    const sttx = figma.createText();
    sttx.characters = sl.label;
    sttx.fontSize = 12.5;
    sttx.fontName = { family: "Inter", style: "Semi Bold" };
    sttx.fills = [{ type: 'SOLID', color: C.txtWhite }];
    sttx.x = 40; sttx.y = 95 + idx * 80;
    settModal.appendChild(sttx);

    const sTrack = figma.createFrame();
    sTrack.resize(400, 14);
    sTrack.cornerRadius = 7;
    sTrack.fills = [{ type: 'SOLID', color: C.bgBar }];
    sTrack.x = 40; sTrack.y = 125 + idx * 80;

    const sFill = figma.createFrame();
    sFill.resize(sl.w, 14);
    sFill.cornerRadius = 7;
    sFill.fills = [{ type: 'SOLID', color: C.goldNorm }];
    sTrack.appendChild(sFill);
    settModal.appendChild(sTrack);

    const sv = figma.createText();
    sv.characters = sl.val;
    sv.fontSize = 12;
    sv.fontName = { family: "Inter", style: "Bold" };
    sv.fills = [{ type: 'SOLID', color: C.txtGold }];
    sv.x = 460; sv.y = 122 + idx * 80;
    settModal.appendChild(sv);
  });

  const resRow = figma.createText();
  resRow.characters = "Do Phan Giai: 1920x1080 (Full HD)  |  Che Do: Toan Man Hinh (Fullscreen)";
  resRow.fontSize = 12;
  resRow.fontName = { family: "Inter", style: "Regular" };
  resRow.fills = [{ type: 'SOLID', color: C.txtMuted }];
  resRow.x = 40; resRow.y = 370;
  settModal.appendChild(resRow);

  const smCloseBtn = figma.createFrame();
  smCloseBtn.resize(220, 48);
  smCloseBtn.cornerRadius = 8;
  smCloseBtn.fills = [{ type: 'SOLID', color: C.goldNorm }];
  smCloseBtn.x = 270; smCloseBtn.y = 540;
  const smcTxt = figma.createText();
  smcTxt.characters = "LUU & DONG";
  smcTxt.fontSize = 13;
  smcTxt.fontName = { family: "Inter", style: "Bold" };
  smcTxt.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.08, b: 0.12 } }];
  smcTxt.x = 65; smcTxt.y = 15;
  smCloseBtn.appendChild(smcTxt);
  settModal.appendChild(smCloseBtn);
  sSettings.appendChild(settModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: SỰ KIỆN HẦM NGỤC (DUNGEON EVENT UI)
  // ============================================================================
  const eventModal = figma.createFrame();
  eventModal.resize(880, 620);
  eventModal.cornerRadius = 12;
  eventModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
  eventModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
  eventModal.strokeWeight = 2;
  eventModal.x = 520; eventModal.y = 230;

  const evTitle = figma.createText();
  evTitle.characters = "SU KIEN: DAI PHUN NUOC HUYEN BI";
  evTitle.fontSize = 18;
  evTitle.fontName = { family: "Inter", style: "Bold" };
  evTitle.fills = [{ type: 'SOLID', color: C.txtGold }];
  evTitle.x = 35; evTitle.y = 30;
  eventModal.appendChild(evTitle);

  const evDesc = figma.createText();
  evDesc.characters = "Ban buoc vao mot can phong toi tam, o giua la mot dai phun nuoc toa ra lan hoi suong ma thuat lap lanh. Mot tieng thi tham co xua vang len trong tam tri ban, moi goi ban dua ra quyet dinh...";
  evDesc.fontSize = 12.5;
  evDesc.fontName = { family: "Inter", style: "Regular" };
  evDesc.fills = [{ type: 'SOLID', color: C.txtWhite }];
  evDesc.resize(800, 50);
  evDesc.x = 35; evDesc.y = 70;
  eventModal.appendChild(evDesc);

  const choices = [
    { opt: "[A] Uong Nuoc Thanh", desc: "Hoi phuc 100% Mau, nhung mat 20% Do No Bung.", rate: "Ty le thanh cong: 100%", col: C.greenNorm },
    { opt: "[B] Nem Dong Vang Xuong Day", desc: "Tieu ton 50 Vang. Co co hoi nhan duoc Phuoc Lanh Hiem (+4 ATK).", rate: "Ty le thanh cong: 60%", col: C.goldNorm },
    { opt: "[C] Bo Di Khong Can Thiep", desc: "Tiep tuc tien sau vao ham nguc ma khong chiu bat ky rui ro nao.", rate: "An Toan 100%", col: C.slateNorm }
  ];
  choices.forEach((ch, idx) => {
    const cf = figma.createFrame();
    cf.resize(810, 110);
    cf.cornerRadius = 8;
    cf.fills = [{ type: 'SOLID', color: C.bgCard }];
    cf.strokes = [{ type: 'SOLID', color: C.borderMuted }];
    cf.strokeWeight = 1;
    cf.x = 35; cf.y = 150 + idx * 130;

    const cft = figma.createText();
    cft.characters = ch.opt;
    cft.fontSize = 14;
    cft.fontName = { family: "Inter", style: "Bold" };
    cft.fills = [{ type: 'SOLID', color: ch.col === C.goldNorm ? C.txtGold : C.txtWhite }];
    cft.x = 20; cft.y = 18;
    cf.appendChild(cft);

    const cfd = figma.createText();
    cfd.characters = ch.desc;
    cfd.fontSize = 11.5;
    cfd.fontName = { family: "Inter", style: "Regular" };
    cfd.fills = [{ type: 'SOLID', color: C.txtMuted }];
    cfd.x = 20; cfd.y = 48;
    cf.appendChild(cfd);

    const cfr = figma.createText();
    cfr.characters = ch.rate;
    cfr.fontSize = 11;
    cfr.fontName = { family: "Inter", style: "Bold" };
    cfr.fills = [{ type: 'SOLID', color: C.txtCyan }];
    cfr.x = 20; cfr.y = 75;
    cf.appendChild(cfr);

    eventModal.appendChild(cf);
  });
  sEvent.appendChild(eventModal);

  // ============================================================================
  // CHI TIẾT MÀN HÌNH: VICTORY & DEFEAT OVERLAYS
  // ============================================================================
  const vicBox = figma.createFrame();
  vicBox.resize(800, 680);
  vicBox.cornerRadius = 12;
  vicBox.fills = [{ type: 'SOLID', color: C.bgPanel }];
  vicBox.strokes = [{ type: 'SOLID', color: C.goldGlow }];
  vicBox.strokeWeight = 2.5;
  vicBox.x = 120; vicBox.y = 200;

  const vbT = figma.createText();
  vbT.characters = "KHAI HOAN - CHIEN THANG!";
  vbT.fontSize = 24;
  vbT.fontName = { family: "Inter", style: "Bold" };
  vbT.fills = [{ type: 'SOLID', color: C.txtGold }];
  vbT.x = 230; vbT.y = 45;
  vicBox.appendChild(vbT);

  const vbRewards = [
    "Kinh Nghiem Chien Dau (EXP): +350",
    "Tien Vang Thu Thap: +120 Vang",
    "Nguyen Lieu Roi: 2x Thit Quai, 1x Hat Giong Hiem",
    "Phuoc Lanh Nang Cap: Luot chem tang 10% Chi Mang"
  ];
  vbRewards.forEach((r, idx) => {
    const rt = figma.createText();
    rt.characters = r;
    rt.fontSize = 13.5;
    rt.fontName = { family: "Inter", style: "Semi Bold" };
    rt.fills = [{ type: 'SOLID', color: C.txtWhite }];
    rt.x = 60; rt.y = 140 + idx * 60;
    vicBox.appendChild(rt);
  });

  const vbBtn = figma.createFrame();
  vbBtn.resize(300, 52);
  vbBtn.cornerRadius = 8;
  vbBtn.fills = [{ type: 'SOLID', color: C.goldNorm }];
  vbBtn.x = 250; vbBtn.y = 560;
  const vbtTxt = figma.createText();
  vbtTxt.characters = "TANG TIEP THEO";
  vbtTxt.fontSize = 14;
  vbtTxt.fontName = { family: "Inter", style: "Bold" };
  vbtTxt.fills = [{ type: 'SOLID', color: { r: 0.08, g: 0.08, b: 0.12 } }];
  vbtTxt.x = 88; vbtTxt.y = 16;
  vbBtn.appendChild(vbtTxt);
  vicBox.appendChild(vbBtn);
  sVictory.appendChild(vicBox);

  const defBox = figma.createFrame();
  defBox.resize(800, 680);
  defBox.cornerRadius = 12;
  defBox.fills = [{ type: 'SOLID', color: { r: 0.10, g: 0.07, b: 0.08 } }];
  defBox.strokes = [{ type: 'SOLID', color: C.redNorm }];
  defBox.strokeWeight = 2.5;
  defBox.x = 1000; defBox.y = 200;

  const dbT = figma.createText();
  dbT.characters = "TU TRAN - THAT BAI";
  dbT.fontSize = 24;
  dbT.fontName = { family: "Inter", style: "Bold" };
  dbT.fills = [{ type: 'SOLID', color: C.txtRed }];
  dbT.x = 270; dbT.y = 45;
  defBox.appendChild(dbT);

  const dbMsg = figma.createText();
  dbMsg.characters = "Suc luc can kiet truoc su tan bao cua ham nguc.\nBan da nga xuong va duoc dua tro ve giuong nong trai trong trang thai kiet suc.";
  dbMsg.fontSize = 13.5;
  dbMsg.fontName = { family: "Inter", style: "Regular" };
  dbMsg.fills = [{ type: 'SOLID', color: C.txtMuted }];
  dbMsg.resize(680, 60);
  dbMsg.x = 60; dbMsg.y = 140;
  defBox.appendChild(dbMsg);

  const dbLoss = figma.createText();
  dbLoss.characters = "Hau Qua Tu Tran:\n- Mat 30% So Tien Vang dang mang theo\n- Mat toan bo chien loi pham chua kip chuyen vao ruong\n- Do No Bung ve 0";
  dbLoss.fontSize = 13;
  dbLoss.fontName = { family: "Inter", style: "Semi Bold" };
  dbLoss.fills = [{ type: 'SOLID', color: { r: 0.9, g: 0.4, b: 0.4 } }];
  dbLoss.resize(680, 100);
  dbLoss.x = 60; dbLoss.y = 230;
  defBox.appendChild(dbLoss);

  const dbBtn = figma.createFrame();
  dbBtn.resize(300, 52);
  dbBtn.cornerRadius = 8;
  dbBtn.fills = [{ type: 'SOLID', color: C.slateNorm }];
  dbBtn.x = 250; dbBtn.y = 560;
  const dbtTxt = figma.createText();
  dbtTxt.characters = "TRO VE NONG TRAI";
  dbtTxt.fontSize = 14;
  dbtTxt.fontName = { family: "Inter", style: "Bold" };
  dbtTxt.fills = [{ type: 'SOLID', color: C.txtWhite }];
  dbtTxt.x = 75; dbtTxt.y = 16;
  dbBtn.appendChild(dbtTxt);
  defBox.appendChild(dbBtn);
  sVictory.appendChild(defBox);

  console.log("Da hoan tat sinh toan bo UI Game vao Figma!");
  try {
    figma.notify("Da sinh toan bo UI Game va he thong UI Canvases vao Figma!");
  } catch (e) {
    console.log("Notice: " + e);
  }
  return "Success";
})();
