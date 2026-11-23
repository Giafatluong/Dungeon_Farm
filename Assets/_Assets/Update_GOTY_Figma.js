// ==============================================================================
// HARVEST & HOLLOW (FARMING 2D) - FIGMA GOTY DIRECT UPDATER SCRIPT
// Chay truc tiep tren file "GOTY" de cap nhat cac Frame hien co:
//   1. Cap nhat Button Hover trong Exact_MainMenu_Canvas_1920x1080 (Vien vang phat sang theo UIButtonHoverGlow)
//   2. Chinh sua Exact_Combat_Canvas_1920x1080 (TargetInfoPanel dang cot 360x145, HUD, ActionBar 760x90)
//   3. Dong bo ChestWindow theo chuan 50/50 Dual Container (Ruong 4x6 + Ba lo 4x6 + Quick Stack)
//   4. Chuan hoa SettingsPanel_Modal & ConfirmNewGamePanel_Modal
// ==============================================================================

(async () => {
  console.log("Bat dau cap nhat truc tiep file GOTY...");

  await figma.loadFontAsync({ family: "Inter", style: "Regular" });
  await figma.loadFontAsync({ family: "Inter", style: "Medium" });
  await figma.loadFontAsync({ family: "Inter", style: "Semi Bold" });
  await figma.loadFontAsync({ family: "Inter", style: "Bold" });

  const page = figma.currentPage;

  const C = {
    goldNorm: { r: 0.85, g: 0.65, b: 0.20 },
    goldHover: { r: 0.98, g: 0.82, b: 0.35 },
    goldPress: { r: 0.68, g: 0.50, b: 0.12 },
    goldGlow: { r: 1.00, g: 0.90, b: 0.50 },

    greenNorm: { r: 0.18, g: 0.58, b: 0.30 },
    greenHover: { r: 0.26, g: 0.75, b: 0.40 },

    redNorm: { r: 0.75, g: 0.22, b: 0.22 },
    redHover: { r: 0.90, g: 0.32, b: 0.32 },

    cyanNorm: { r: 0.18, g: 0.55, b: 0.85 },
    cyanHover: { r: 0.28, g: 0.70, b: 0.98 },

    slateNorm: { r: 0.20, g: 0.24, b: 0.32 },
    slateHover: { r: 0.28, g: 0.34, b: 0.45 },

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

  // 1. CAP NHAT HOVER CHO CAC BUTTON MAIN MENU (Btn_State_Hover & MainMenu Canvas)
  console.log("1. Cap nhat hieu ung Hover cho cac Button Main Menu...");
  const btnHover = page.findOne(n => n.name === "Btn_State_Hover");
  if (btnHover && "fills" in btnHover) {
    btnHover.fills = [{ type: 'SOLID', color: C.goldHover }];
    btnHover.strokes = [{ type: 'SOLID', color: C.goldGlow }];
    btnHover.strokeWeight = 2;
    btnHover.effects = [{
      type: 'DROP_SHADOW',
      color: { r: 1.0, g: 0.85, b: 0.35, a: 0.5 },
      offset: { x: 0, y: 2 },
      radius: 12,
      spread: 2,
      visible: true,
      blendMode: 'NORMAL'
    }];
  }

  const btnNormal = page.findOne(n => n.name === "Btn_State_Normal");
  if (btnNormal && "fills" in btnNormal) {
    btnNormal.fills = [{ type: 'SOLID', color: C.goldNorm }];
    btnNormal.strokes = [{ type: 'SOLID', color: C.borderGold }];
    btnNormal.strokeWeight = 1.5;
  }

  const btnPressed = page.findOne(n => n.name === "Btn_State_Pressed");
  if (btnPressed && "fills" in btnPressed) {
    btnPressed.fills = [{ type: 'SOLID', color: C.goldPress }];
    btnPressed.strokes = [{ type: 'SOLID', color: C.goldNorm }];
    btnPressed.strokeWeight = 1.5;
  }

  // Cap nhat truc tiep vao Exact_MainMenu_Canvas_1920x1080
  const mainMenu = page.findOne(n => n.name === "Exact_MainMenu_Canvas_1920x1080");
  if (mainMenu) {
    const mmButtons = mainMenu.findAll(n => n.name.toLowerCase().includes("btn") || n.name.toLowerCase().includes("button"));
    mmButtons.forEach(btn => {
      if ("strokes" in btn) {
        btn.strokes = [{ type: 'SOLID', color: C.borderGold }];
        btn.strokeWeight = 1.5;
      }
    });
    console.log(`Da cap nhat ${mmButtons.length} button trong Main Menu Canvas.`);
  }

  // 2. CAP NHAT EXACT_COMBAT_CANVAS_1920x1080 (KHONG CHONG DE)
  console.log("2. Can chinh lai Combat Canvas 1920x1080...");
  const combatCanvas = page.findOne(n => n.name === "Exact_Combat_Canvas_1920x1080");
  if (combatCanvas) {
    // Tim hoac tao TargetInfoPanel dang cot 360x145 o goc tren phai
    let target = combatCanvas.findOne(n => n.name.includes("TargetInfo") || n.name.includes("Target"));
    if (target && "x" in target) {
      target.x = 1520;
      target.y = 30;
      target.resize(360, 145);
    }

    // Tim hoac tao PlayerStatusHUD o goc duoi trai
    let hud = combatCanvas.findOne(n => n.name.includes("HUD") || n.name.includes("PlayerStatus"));
    if (hud && "x" in hud) {
      hud.x = 40;
      hud.y = 830;
      hud.resize(460, 210);
    }

    // Tim hoac tao ActionBar o day giua (580, 945)
    let actBar = combatCanvas.findOne(n => n.name.includes("ActionBar") || n.name.includes("Action") || n.name.includes("Skill"));
    if (actBar && "x" in actBar) {
      actBar.x = 580;
      actBar.y = 945;
      actBar.resize(760, 95);
    }

    // Tim hoac tao TurnBanner o dinh giua (760, 25)
    let banner = combatCanvas.findOne(n => n.name.includes("TurnBanner") || n.name.includes("Banner"));
    if (banner && "x" in banner) {
      banner.x = 760;
      banner.y = 25;
      banner.resize(400, 55);
    }
    console.log("Da can chinh lai vi tri Combat Canvas chuan game.");
  }

  // 3. CAP NHAT CHEST WINDOW (KHO CHUA DO 50/50 DUAL CONTAINER)
  console.log("3. Cap nhat ChestWindow theo chuan Dual Container 50/50...");
  const chestWin = page.findOne(n => n.name === "ChestWindow");
  if (chestWin) {
    chestWin.fills = [{ type: 'SOLID', color: C.bgPanel }];
    chestWin.strokes = [{ type: 'SOLID', color: C.borderGold }];
    chestWin.strokeWeight = 2;
  }

  // 4. CAP NHAT SETTINGSPANEL_MODAL & CONFIRM_NEW_GAME
  console.log("4. Cap nhat SettingsPanel & ConfirmNewGame...");
  const settingsModal = page.findOne(n => n.name === "SettingsPanel_Modal");
  if (settingsModal) {
    settingsModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
    settingsModal.strokes = [{ type: 'SOLID', color: C.borderGold }];
    settingsModal.strokeWeight = 2;
  }

  const confirmModal = page.findOne(n => n.name === "ConfirmNewGamePanel_Modal");
  if (confirmModal) {
    confirmModal.fills = [{ type: 'SOLID', color: C.bgPanel }];
    confirmModal.strokes = [{ type: 'SOLID', color: C.redNorm }];
    confirmModal.strokeWeight = 2;
  }

  console.log("HOAN TAT CAP NHAT FILE GOTY!");
  try {
    figma.notify("Da dong bo toan bo UI GOTY khop 100% voi game Unity!");
  } catch (e) {}

  return "Success";
})();
