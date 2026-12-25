using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class CombatUI
{
    #region Combat Speed & Damage Preview
    public int CalculatePredictedDamage(EnemyStats target)
    {
        if (playerStats == null || target == null) return 0;
        int atk = playerStats.GetCurrentATK();
        int curFloor = ProgressionManager.Instance != null ? Mathf.Max(1, ProgressionManager.Instance.currentFloor) : 1;

        // Blessing: Swift Momentum
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.SwiftMomentum))
        {
            int speedDiff = Mathf.Clamp(playerStats.GetCurrentSpeed() - target.GetCurrentSpeed(), 0, 6 + (curFloor / 2));
            atk += speedDiff;
        }

        int targetDef = target.GetCurrentDEF();
        int baseDmg = Mathf.Max(1, atk - targetDef);

        // Blessing: Bitter Decay (bonus floor-scaled direct poison damage)
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.BitterDecay))
        {
            baseDmg += 3 + (curFloor / 3);
        }

        return baseDmg;
    }

    public void CycleBattleSpeed()
    {
        CombatManager.CycleBattleSpeed();
        UpdateSpeedButtonText();
    }

    private void UpdateSpeedButtonText()
    {
        if (speedButtonText == null) return;
        float speed = CombatManager.BattleSpeed;
        if (speed >= 1.9f)
        {
            speedButtonText.text = "<color=#FCA5A5><b>2.0x [T]</b></color>";
        }
        else if (speed >= 1.4f)
        {
            speedButtonText.text = "<color=#FDE047><b>1.5x [T]</b></color>";
        }
        else
        {
            speedButtonText.text = "<color=#FFFFFF><b>1.0x [T]</b></color>";
        }
    }

    private void EnsureSpeedButtonConstructed()
    {
        if (speedButtonGO != null) return;

        Transform existing = transform.Find("CombatSpeedButton")
                          ?? transform.Find("SpeedButton")
                          ?? GameObject.Find("CombatSpeedButton")?.transform;

        if (existing != null)
        {
            speedButtonGO = existing.gameObject;
            speedButtonText = speedButtonGO.GetComponentInChildren<TextMeshProUGUI>(true);
            Button existingBtn = speedButtonGO.GetComponent<Button>();
            Image btnImg = speedButtonGO.GetComponent<Image>();
            if (btnImg != null)
            {
                if (!DungeonUIAssetHelper.ApplyCompButton(existingBtn, btnImg, "Comp_Combat_SpeedBtn"))
                {
                    DungeonUIAssetHelper.StyleButton(existingBtn, btnImg, new Color(0.18f, 0.13f, 0.11f, 0.96f));
                }
            }
            if (existingBtn != null)
            {
                existingBtn.onClick.RemoveListener(CycleBattleSpeed);
                existingBtn.onClick.AddListener(CycleBattleSpeed);
            }

            UpdateSpeedButtonText();
        }
    }
    #endregion

    public void UpdateActionButtons()
    {
        if (combatManager == null || playerStats == null) return;

        bool isCombatActive = combatManager.isCombatActive;
        bool isPreparing = combatManager.isPreparingCombat;
        bool isPlayerTurn = isCombatActive && !isPreparing && combatManager.currentTurn == CombatManager.Turn.Player;
        int curAP = playerStats.currentAP;
        bool hasAP = curAP > 0;
        bool isAlive = playerStats.currentHealth > 0;
        bool isActing = combatManager.isPlayerActing;
        bool canFreeEat = isPlayerTurn && combatManager.CanPlayerEatFree();
        bool isAtEntrance = waveManager != null && waveManager.isAtEntrance;
        bool hasDefended = combatManager.hasDefendedThisTurn;
        bool hasEaten = combatManager.hasEatenThisTurn;
        int tutPhase = CombatTutorialGuide.Instance != null && CombatTutorialGuide.Instance.IsTutorialActive
            ? (int)CombatTutorialGuide.Instance.CurrentPhase * 10 + (CombatTutorialGuide.Instance.HasPlayerDefended ? 1 : 0)
            : -1;

        EnemyStats curSelected = targetSelector != null ? targetSelector.selectedEnemy : null;
        WeaponData curWeapon = PlayerEquipmentManager.GetEquippedWeapon();
        int previewAtk = curSelected != null ? CalculatePredictedDamage(curSelected) : playerStats.GetCurrentATK();
        int targetDef = curSelected != null ? curSelected.GetCurrentDEF() : -1;

        if (isCombatActive == cachedIsCombatActive && isPreparing == cachedIsPreparing && curAP == cachedActionAP && isPlayerTurn == cachedIsPlayerTurn && hasAP == cachedHasAP && isAlive == cachedIsAlive && isActing == cachedIsActing && canFreeEat == cachedCanFreeEat && isAtEntrance == cachedIsAtEntrance && hasDefended == cachedHasDefended && hasEaten == cachedHasEaten && previewAtk == cachedPreviewAtk && targetDef == cachedTargetDef && tutPhase == cachedTutPhase && curSelected == cachedTarget && curWeapon == cachedEquippedWeapon)
            return;

        cachedEquippedWeapon = curWeapon;

        cachedIsCombatActive = isCombatActive;
        cachedIsPreparing = isPreparing;
        cachedActionAP = curAP;
        cachedIsPlayerTurn = isPlayerTurn;
        cachedHasAP = hasAP;
        cachedIsAlive = isAlive;
        cachedIsActing = isActing;
        cachedCanFreeEat = canFreeEat;
        cachedIsAtEntrance = isAtEntrance;
        cachedHasDefended = hasDefended;
        cachedHasEaten = hasEaten;
        cachedPreviewAtk = previewAtk;
        cachedTargetDef = targetDef;
        cachedTutPhase = tutPhase;
        cachedTarget = curSelected;

        if (isAtEntrance)
        {
            if (attackButton != null)
            {
                attackButton.interactable = false;
                var txt = GetButtonLabel(attackButton, ref _cachedAttackOwner, ref _cachedAttackLabel);
                if (txt != null) txt.text = "ĐÁNH [1]";
            }
            if (defendButton != null)
            {
                defendButton.interactable = false;
                var txt = GetButtonLabel(defendButton, ref _cachedDefendOwner, ref _cachedDefendLabel);
                if (txt != null) txt.text = "THỦ [2]";
            }
            if (eatButton != null)
            {
                eatButton.interactable = isAlive && !isActing;
                var txt = GetButtonLabel(eatButton, ref _cachedEatOwner, ref _cachedEatLabel);
                if (txt != null) txt.text = "ĂN [3]\n<size=11><color=#86EFAC>0 AP</color></size>";
            }
            if (endTurnButton != null)
            {
                endTurnButton.interactable = isAlive && !isActing;
                var txt = GetButtonLabel(endTurnButton, ref _cachedEndTurnOwner, ref _cachedEndTurnLabel);
                if (txt != null) txt.text = "TIẾP TỤC [Space]";
            }
            UpdateExtraCombatControls(false, isAlive, isActing, true);
            return;
        }

        bool canAct = isPlayerTurn && hasAP && isAlive && !isActing;
        bool canEat = isAlive && !isActing && (canAct || (isPlayerTurn && canFreeEat) || isAtEntrance);

        bool allowAttack = canAct;
        bool allowDefend = canAct;
        bool allowEat = canEat;
        bool allowEndTurn = isPlayerTurn && isAlive && !isActing;

        if (CombatTutorialGuide.Instance != null && CombatTutorialGuide.Instance.IsTutorialActive)
        {
            if (!CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.Attack)) allowAttack = false;
            if (!CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.Defend)) allowDefend = false;
            if (!CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.Eat)) allowEat = false;
            if (!CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.EndTurn)) allowEndTurn = false;
        }

        if (attackButton != null)
        {
            attackButton.interactable = allowAttack;
            var txt = GetButtonLabel(attackButton, ref _cachedAttackOwner, ref _cachedAttackLabel);
            if (txt != null)
            {
                EnemyStats curTarget = targetSelector != null ? targetSelector.selectedEnemy : null;
                if (curTarget != null && curTarget.currentHealth > 0)
                {
                    int dmg = CalculatePredictedDamage(curTarget);
                    txt.text = $"ĐÁNH [1]\n<size=11><color=#FDE68A>{dmg} ST</color></size>";
                }
                else
                {
                    txt.text = "ĐÁNH [1]\n<size=11><color=#CBD5E1>1 AP</color></size>";
                }
            }
        }
        if (defendButton != null)
        {
            defendButton.interactable = allowDefend;
            var txt = GetButtonLabel(defendButton, ref _cachedDefendOwner, ref _cachedDefendLabel);
            if (txt != null)
            {
                int defVal = playerStats != null ? playerStats.GetEffectiveDefendShield() : 8;
                bool isFree = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.BastionStrike) && combatManager != null && !combatManager.hasDefendedThisTurn;
                string sub = isFree ? $"<color=#86EFAC>+{defVal} Giáp (0 AP)</color>" : $"<color=#BAE6FD>+{defVal} Giáp</color>";
                txt.text = $"THỦ [2]\n<size=11>{sub}</size>";
            }
        }
        if (eatButton != null)
        {
            eatButton.interactable = allowEat;
            var txt = GetButtonLabel(eatButton, ref _cachedEatOwner, ref _cachedEatLabel);
            if (txt != null)
            {
                bool isFreeEat = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.EndlessFeast) && combatManager != null && !combatManager.hasEatenThisTurn;
                string eatCost = isFreeEat ? "<color=#86EFAC>0 AP</color>" : "<color=#FDE68A>1 AP</color>";
                txt.text = $"ĂN [3]\n<size=11>{eatCost}</size>";
            }
        }
        if (endTurnButton != null)
        {
            endTurnButton.interactable = allowEndTurn;
            var txt = GetButtonLabel(endTurnButton, ref _cachedEndTurnOwner, ref _cachedEndTurnLabel);
            if (txt != null) txt.text = "XONG [Space]\n<size=11><color=#D1FAE5>Qua lượt</color></size>";
        }

        UpdateExtraCombatControls(isPlayerTurn, isAlive, isActing, isAtEntrance);
    }

    private GameObject combatTopLeftBarGO;
    private GameObject combatCommandDockGO;
    private GameObject rowDividerGO;
    private GameObject weaponSkillsBarGO;
    private readonly System.Collections.Generic.List<Button> skillButtons = new System.Collections.Generic.List<Button>(2);
    private readonly System.Collections.Generic.List<TextMeshProUGUI> skillButtonLabels = new System.Collections.Generic.List<TextMeshProUGUI>(2);
    private Button fleeButton;
    private TextMeshProUGUI fleeButtonLabel;

    /// <summary>
    /// Border-safe, aspect-ratio-responsive Combat HUD layout (fits 16:9, 16:10, and 4:3 without clipping):
    /// - Top-Left: Compact Floor Plaque + Speed [T] pill
    /// - Top-Center: Compact Turn Banner (330x46)
    /// - Top-Right: Compact Target Info Card (336x134)
    /// - Bottom-Left: Compact Player Status Card (336x154) with clean inset HP/Hunger tracks
    /// - Bottom-Right: Auto-collapsing Command Dock (816x82 when 0 skills; 816x136 when weapon has skills)
    /// </summary>
    public void ApplyModernCombatLayout()
    {
        Transform canvasRoot = attackButton != null && attackButton.transform.parent != null && attackButton.transform.parent.parent != null
            ? attackButton.transform.parent.parent
            : transform;

        // 1. Top-Left Meta Bar (Floor Plaque + Battle Speed [T])
        if (combatTopLeftBarGO == null)
        {
            Transform existingTL = canvasRoot.Find("CombatTopLeftBar");
            if (existingTL != null) combatTopLeftBarGO = existingTL.gameObject;
            else
            {
                combatTopLeftBarGO = new GameObject("CombatTopLeftBar", typeof(RectTransform));
                combatTopLeftBarGO.transform.SetParent(canvasRoot, false);
                RectTransform tlRT = combatTopLeftBarGO.GetComponent<RectTransform>();
                tlRT.anchorMin = new Vector2(0f, 1f);
                tlRT.anchorMax = new Vector2(0f, 1f);
                tlRT.pivot = new Vector2(0f, 1f);
                tlRT.anchoredPosition = new Vector2(18f, -14f);
                tlRT.sizeDelta = new Vector2(304f, 42f);

                HorizontalLayoutGroup tlHlg = combatTopLeftBarGO.AddComponent<HorizontalLayoutGroup>();
                tlHlg.spacing = 8f;
                tlHlg.childAlignment = TextAnchor.MiddleLeft;
                tlHlg.childControlWidth = false;
                tlHlg.childControlHeight = false;
                tlHlg.childForceExpandWidth = false;
                tlHlg.childForceExpandHeight = false;

                if (stageProgressText != null)
                {
                    GameObject floorPlaque = new GameObject("FloorPlaque", typeof(RectTransform));
                    floorPlaque.transform.SetParent(combatTopLeftBarGO.transform, false);
                    floorPlaque.GetComponent<RectTransform>().sizeDelta = new Vector2(174f, 42f);
                    Image fpBg = floorPlaque.AddComponent<Image>();
                    if (!DungeonUIAssetHelper.ApplyCompSprite(fpBg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white))
                    {
                        fpBg.color = new Color(0.16f, 0.11f, 0.08f, 0.95f);
                    }
                    fpBg.raycastTarget = false;

                    stageProgressText.transform.SetParent(floorPlaque.transform, false);
                    RectTransform spRT = stageProgressText.GetComponent<RectTransform>();
                    spRT.anchorMin = Vector2.zero;
                    spRT.anchorMax = Vector2.one;
                    spRT.offsetMin = new Vector2(16f, 4f);
                    spRT.offsetMax = new Vector2(-16f, -4f);
                    stageProgressText.alignment = TextAlignmentOptions.Center;
                    stageProgressText.fontSize = 14f;
                    stageProgressText.enableAutoSizing = true;
                    stageProgressText.fontSizeMin = 10.5f;
                    stageProgressText.fontSizeMax = 14f;
                    stageProgressText.textWrappingMode = TextWrappingModes.NoWrap;
                    stageProgressText.overflowMode = TextOverflowModes.Ellipsis;
                    stageProgressText.fontStyle = FontStyles.Bold;
                    stageProgressText.color = new Color(1f, 0.92f, 0.65f);
                }

                if (speedButtonGO != null)
                {
                    speedButtonGO.transform.SetParent(combatTopLeftBarGO.transform, false);
                    LayoutElement le = speedButtonGO.GetComponent<LayoutElement>();
                    if (le != null) Destroy(le);
                    RectTransform spdRT = speedButtonGO.GetComponent<RectTransform>();
                    spdRT.anchorMin = new Vector2(0f, 0.5f);
                    spdRT.anchorMax = new Vector2(0f, 0.5f);
                    spdRT.pivot = new Vector2(0.5f, 0.5f);
                    spdRT.sizeDelta = new Vector2(118f, 42f);
                    if (speedButtonText != null)
                    {
                        RectTransform stRT = speedButtonText.GetComponent<RectTransform>();
                        stRT.anchorMin = Vector2.zero;
                        stRT.anchorMax = Vector2.one;
                        stRT.offsetMin = new Vector2(12f, 3f);
                        stRT.offsetMax = new Vector2(-12f, -3f);
                        speedButtonText.fontSize = 13.5f;
                        speedButtonText.enableAutoSizing = true;
                        speedButtonText.fontSizeMin = 10f;
                        speedButtonText.fontSizeMax = 13.5f;
                        speedButtonText.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                }
            }
        }

        // 2. Top-Center Turn Banner
        if (turnBannerBg != null)
        {
            RectTransform tbRT = turnBannerBg.GetComponent<RectTransform>();
            if (tbRT != null)
            {
                tbRT.anchorMin = new Vector2(0.5f, 1f);
                tbRT.anchorMax = new Vector2(0.5f, 1f);
                tbRT.pivot = new Vector2(0.5f, 1f);
                tbRT.anchoredPosition = new Vector2(0f, -14f);
                tbRT.sizeDelta = new Vector2(330f, 46f);
            }
            DungeonUIAssetHelper.ApplyCompSprite(turnBannerBg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white);
            turnBannerBg.raycastTarget = false;

            if (turnBannerText != null)
            {
                RectTransform tbtRT = turnBannerText.GetComponent<RectTransform>();
                if (tbtRT != null)
                {
                    tbtRT.anchorMin = Vector2.zero;
                    tbtRT.anchorMax = Vector2.one;
                    tbtRT.offsetMin = new Vector2(18f, 4f);
                    tbtRT.offsetMax = new Vector2(-18f, -4f);
                }
                turnBannerText.fontSize = 16.5f;
                turnBannerText.enableAutoSizing = true;
                turnBannerText.fontSizeMin = 12f;
                turnBannerText.fontSizeMax = 16.5f;
                turnBannerText.textWrappingMode = TextWrappingModes.NoWrap;
                turnBannerText.overflowMode = TextOverflowModes.Ellipsis;
                turnBannerText.alignment = TextAlignmentOptions.Center;
            }
        }

        // 3. Bottom-Left Player Status Card (Sanitized children + 18px frame padding)
        Transform playerHudTr = canvasRoot.Find("PlayerStatusHUD");
        if (playerHudTr == null && playerNameText != null) playerHudTr = playerNameText.transform.parent;
        if (playerHudTr is RectTransform pHudRT)
        {
            pHudRT.anchorMin = new Vector2(0f, 0f);
            pHudRT.anchorMax = new Vector2(0f, 0f);
            pHudRT.pivot = new Vector2(0f, 0f);
            pHudRT.anchoredPosition = new Vector2(18f, 14f);
            pHudRT.sizeDelta = new Vector2(336f, 154f);
            Image pHudImg = pHudRT.GetComponent<Image>();
            if (pHudImg != null)
            {
                DungeonUIAssetHelper.ApplyCompSprite(pHudImg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white);
            }
            SanitizePlayerStatusChildren(pHudRT);
        }

        // 4. Bottom-Right Core Action Row inside Auto-Collapsing Command Dock
        Transform actionBarTr = attackButton != null ? attackButton.transform.parent : canvasRoot.Find("ActionBar");
        if (actionBarTr is RectTransform abRT)
        {
            abRT.anchorMin = new Vector2(1f, 0f);
            abRT.anchorMax = new Vector2(1f, 0f);
            abRT.pivot = new Vector2(1f, 0f);
            abRT.anchoredPosition = new Vector2(-34f, 28f);
            abRT.sizeDelta = new Vector2(784f, 54f);

            Image abBg = abRT.GetComponent<Image>();
            if (abBg != null) abBg.enabled = false;

            HorizontalLayoutGroup abHlg = abRT.GetComponent<HorizontalLayoutGroup>();
            if (abHlg == null) abHlg = abRT.gameObject.AddComponent<HorizontalLayoutGroup>();
            abHlg.padding = new RectOffset(0, 0, 0, 0);
            abHlg.spacing = 8f;
            abHlg.childAlignment = TextAnchor.MiddleCenter;
            abHlg.childControlWidth = true;
            abHlg.childControlHeight = true;
            abHlg.childForceExpandWidth = true;
            abHlg.childForceExpandHeight = true;

            if (fleeButton != null && fleeButton.transform.parent != abRT)
            {
                fleeButton.transform.SetParent(abRT, false);
                fleeButton.transform.SetAsLastSibling();
            }

            Button[] coreBtns = { attackButton, defendButton, eatButton, endTurnButton };
            Color[] coreTints =
            {
                new Color(0.50f, 0.24f, 0.16f, 1f),
                new Color(0.20f, 0.34f, 0.48f, 1f),
                new Color(0.38f, 0.32f, 0.15f, 1f),
                new Color(0.24f, 0.38f, 0.25f, 1f)
            };
            for (int i = 0; i < coreBtns.Length; i++)
            {
                if (coreBtns[i] == null) continue;
                Image bImg = coreBtns[i].GetComponent<Image>();
                Sprite woodBtn = DungeonUIAssetHelper.FindSprite("Btn_Wood_Normal");
                if (bImg != null && woodBtn != null)
                {
                    bImg.sprite = woodBtn;
                    bImg.type = Image.Type.Sliced;
                    bImg.pixelsPerUnitMultiplier = 1.6f;
                    bImg.color = Color.Lerp(Color.white, coreTints[i], 0.28f);
                    coreBtns[i].targetGraphic = bImg;
                    UIButtonHoverGlow.Ensure(coreBtns[i])?.SetOriginalColor(bImg.color);
                }
                TextMeshProUGUI bTxt = coreBtns[i].GetComponentInChildren<TextMeshProUGUI>(true);
                if (bTxt != null)
                {
                    RectTransform btRT = bTxt.GetComponent<RectTransform>();
                    btRT.anchorMin = Vector2.zero;
                    btRT.anchorMax = Vector2.one;
                    btRT.offsetMin = new Vector2(12f, 3f);
                    btRT.offsetMax = new Vector2(-12f, -3f);
                    bTxt.enableAutoSizing = true;
                    bTxt.fontSizeMin = 10f;
                    bTxt.fontSizeMax = 13.5f;
                    bTxt.textWrappingMode = TextWrappingModes.Normal;
                    bTxt.overflowMode = TextOverflowModes.Ellipsis;
                }
            }
        }

        if (combatCommandDockGO != null && actionBarTr != null)
        {
            combatCommandDockGO.transform.SetSiblingIndex(actionBarTr.GetSiblingIndex());
        }

        // 5. Food Selection Drawer anchored safely inside Bottom-Right screen bounds above dock
        if (foodPanel != null)
        {
            RectTransform fpRT = foodPanel.GetComponent<RectTransform>();
            if (fpRT != null)
            {
                fpRT.anchorMin = new Vector2(1f, 0f);
                fpRT.anchorMax = new Vector2(1f, 0f);
                fpRT.pivot = new Vector2(1f, 0f);
                fpRT.anchoredPosition = new Vector2(-18f, 158f);
                fpRT.sizeDelta = new Vector2(460f, 360f);
            }
            Image fpImg = foodPanel.GetComponent<Image>();
            if (fpImg != null)
            {
                DungeonUIAssetHelper.ApplyCompSprite(fpImg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white);
            }
        }

        SanitizeTargetInfoPanelLayout();
        SanitizeSlicedChildrenPadding(canvasRoot);
    }

    /// <summary>
    /// Ensures all full-stretch text labels inside 9-slice wood/parchment buttons and panels under CombatCanvas
    /// (Food Drawer, Camp, Loot, Merchant, Reward, Victory/Defeat modals) keep safe inner border margins.
    /// </summary>
    public static void SanitizeSlicedChildrenPadding(Transform root)
    {
        if (root == null) return;
        var texts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI tmp = texts[i];
            if (tmp == null) continue;
            Transform parent = tmp.transform.parent;
            if (parent == null) continue;
            Image parentImg = parent.GetComponent<Image>();
            if (parentImg == null || parentImg.sprite == null || parentImg.type != Image.Type.Sliced) continue;

            string spName = parentImg.sprite.name;
            bool isWoodBtn = spName.Contains("Btn_Wood") || spName.Contains("Btn_Danger") || spName.Contains("Btn_Parchment");
            bool isFramePanel = spName.Contains("Panel_WoodDark") || spName.Contains("Panel_Parchment");
            if (!isWoodBtn && !isFramePanel) continue;

            if (isWoodBtn && parent is RectTransform pRT && pRT.rect.height > 0f && pRT.rect.height <= 58f && parentImg.pixelsPerUnitMultiplier < 1.4f)
            {
                parentImg.pixelsPerUnitMultiplier = 1.5f;
            }

            LayoutGroup lg = parent.GetComponent<LayoutGroup>();
            if (lg != null)
            {
                if (lg.padding.left < 12) lg.padding.left = 12;
                if (lg.padding.right < 12) lg.padding.right = 12;
                continue;
            }

            RectTransform tRT = tmp.GetComponent<RectTransform>();
            if (tRT != null && Mathf.Approximately(tRT.anchorMin.x, 0f) && Mathf.Approximately(tRT.anchorMax.x, 1f))
            {
                float minPadX = isFramePanel ? 16f : 12f;
                Vector2 oMin = tRT.offsetMin;
                Vector2 oMax = tRT.offsetMax;
                bool changed = false;
                if (oMin.x < minPadX) { oMin.x = minPadX; changed = true; }
                if (oMax.x > -minPadX) { oMax.x = -minPadX; changed = true; }
                if (Mathf.Approximately(tRT.anchorMin.y, 0f) && Mathf.Approximately(tRT.anchorMax.y, 1f))
                {
                    if (oMin.y < 3f) { oMin.y = 3f; changed = true; }
                    if (oMax.y > -3f) { oMax.y = -3f; changed = true; }
                }
                if (changed)
                {
                    tRT.offsetMin = oMin;
                    tRT.offsetMax = oMax;
                }
                tmp.overflowMode = TextOverflowModes.Ellipsis;
            }
        }
    }

    private void SanitizePlayerStatusChildren(RectTransform pHudRT)
    {
        if (pHudRT == null) return;

        // Row 1 Left: Player Title
        if (playerNameText != null)
        {
            RectTransform rt = playerNameText.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0.50f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.offsetMin = new Vector2(18f, -36f);
            rt.offsetMax = new Vector2(0f, -14f);
            playerNameText.fontSize = 14f;
            playerNameText.alignment = TextAlignmentOptions.MidlineLeft;
            playerNameText.textWrappingMode = TextWrappingModes.NoWrap;
            playerNameText.overflowMode = TextOverflowModes.Ellipsis;
        }

        // Row 1 Right: Action Points (AP)
        if (apText != null)
        {
            RectTransform rt = apText.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.50f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(0f, -36f);
            rt.offsetMax = new Vector2(-18f, -14f);
            apText.fontSize = 14f;
            apText.alignment = TextAlignmentOptions.MidlineRight;
            apText.textWrappingMode = TextWrappingModes.NoWrap;
            apText.overflowMode = TextOverflowModes.Ellipsis;
        }

        // Row 2: HP Bar
        Transform hpBarTr = hpFillImage != null && hpFillImage.transform.parent != pHudRT ? hpFillImage.transform.parent : null;
        if (hpBarTr is RectTransform hpBarRT)
        {
            hpBarRT.anchorMin = new Vector2(0f, 1f);
            hpBarRT.anchorMax = new Vector2(1f, 1f);
            hpBarRT.pivot = new Vector2(0.5f, 1f);
            hpBarRT.anchoredPosition = new Vector2(0f, -40f);
            hpBarRT.sizeDelta = new Vector2(-36f, 22f);
            SanitizeBarTrackAndFill(hpBarTr, hpFillImage);
        }
        if (hpText != null)
        {
            RectTransform rt = hpText.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8f, 0f);
            rt.offsetMax = new Vector2(-8f, 0f);
            hpText.fontSize = 12.5f;
            hpText.alignment = TextAlignmentOptions.Center;
            hpText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // Row 3: Hunger Bar
        Transform hungerBarTr = hungerFillImage != null && hungerFillImage.transform.parent != pHudRT ? hungerFillImage.transform.parent : null;
        if (hungerBarTr is RectTransform hBarRT)
        {
            hBarRT.anchorMin = new Vector2(0f, 1f);
            hBarRT.anchorMax = new Vector2(1f, 1f);
            hBarRT.pivot = new Vector2(0.5f, 1f);
            hBarRT.anchoredPosition = new Vector2(0f, -66f);
            hBarRT.sizeDelta = new Vector2(-36f, 20f);
            SanitizeBarTrackAndFill(hungerBarTr, hungerFillImage);
        }
        if (hungerText != null)
        {
            RectTransform rt = hungerText.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8f, 0f);
            rt.offsetMax = new Vector2(-8f, 0f);
            hungerText.fontSize = 11.5f;
            hungerText.alignment = TextAlignmentOptions.Center;
            hungerText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // Row 4: ATK / DEF / SPD
        if (statsText != null)
        {
            RectTransform rt = statsText.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -90f);
            rt.sizeDelta = new Vector2(-36f, 22f);
            statsText.fontSize = 13f;
            statsText.enableAutoSizing = true;
            statsText.fontSizeMin = 10.5f;
            statsText.fontSizeMax = 13f;
            statsText.alignment = TextAlignmentOptions.MidlineLeft;
            statsText.textWrappingMode = TextWrappingModes.NoWrap;
            statsText.overflowMode = TextOverflowModes.Ellipsis;
        }

        // Row 5: Buff Icons Bar (hide verbose fallback text)
        EnsurePlayerBuffBar();
        if (playerBuffBar != null)
        {
            RectTransform rt = playerBuffBar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -114f);
            rt.sizeDelta = new Vector2(-36f, 24f);
            if (buffsText != null) buffsText.gameObject.SetActive(false);
        }
        else if (buffsText != null)
        {
            RectTransform rt = buffsText.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -114f);
            rt.sizeDelta = new Vector2(-36f, 22f);
            buffsText.fontSize = 12f;
            buffsText.textWrappingMode = TextWrappingModes.NoWrap;
            buffsText.overflowMode = TextOverflowModes.Ellipsis;
        }
    }

    private void EnsureExtraCombatControlsConstructed()
    {
        if (weaponSkillsBarGO != null) return;

        Transform canvasParent = attackButton != null && attackButton.transform.parent != null && attackButton.transform.parent.parent != null
            ? attackButton.transform.parent.parent
            : transform;

        Transform existingDock = canvasParent.Find("CombatCommandDock");
        if (existingDock != null)
        {
            combatCommandDockGO = existingDock.gameObject;
            Transform existingDiv = combatCommandDockGO.transform.Find("RowDivider");
            if (existingDiv != null) rowDividerGO = existingDiv.gameObject;
            Transform existingBar = combatCommandDockGO.transform.Find("WeaponSkillsBar");
            if (existingBar != null) weaponSkillsBarGO = existingBar.gameObject;
            return;
        }

        // Responsive Bottom-Right Dock (auto-collapses from 136px to 82px when no weapon skills are equipped)
        combatCommandDockGO = new GameObject("CombatCommandDock", typeof(RectTransform));
        combatCommandDockGO.transform.SetParent(canvasParent, false);
        RectTransform dockRT = combatCommandDockGO.GetComponent<RectTransform>();
        dockRT.anchorMin = new Vector2(1f, 0f);
        dockRT.anchorMax = new Vector2(1f, 0f);
        dockRT.pivot = new Vector2(1f, 0f);
        dockRT.anchoredPosition = new Vector2(-18f, 14f);
        dockRT.sizeDelta = new Vector2(816f, 82f);

        Image dockBg = combatCommandDockGO.AddComponent<Image>();
        if (!DungeonUIAssetHelper.ApplyCompSprite(dockBg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white))
        {
            dockBg.color = new Color(0.15f, 0.10f, 0.08f, 0.96f);
        }

        rowDividerGO = new GameObject("RowDivider", typeof(RectTransform));
        rowDividerGO.transform.SetParent(combatCommandDockGO.transform, false);
        RectTransform divRT = rowDividerGO.GetComponent<RectTransform>();
        divRT.anchorMin = new Vector2(0f, 0f);
        divRT.anchorMax = new Vector2(1f, 0f);
        divRT.pivot = new Vector2(0.5f, 0.5f);
        divRT.anchoredPosition = new Vector2(0f, 76f);
        divRT.sizeDelta = new Vector2(-36f, 2f);
        Image divImg = rowDividerGO.AddComponent<Image>();
        divImg.color = new Color(1f, 0.88f, 0.65f, 0.18f);
        divImg.raycastTarget = false;
        rowDividerGO.SetActive(false);

        weaponSkillsBarGO = new GameObject("WeaponSkillsBar", typeof(RectTransform));
        weaponSkillsBarGO.transform.SetParent(combatCommandDockGO.transform, false);
        RectTransform barRT = weaponSkillsBarGO.GetComponent<RectTransform>();
        barRT.anchorMin = new Vector2(0f, 1f);
        barRT.anchorMax = new Vector2(1f, 1f);
        barRT.pivot = new Vector2(0.5f, 1f);
        barRT.anchoredPosition = new Vector2(0f, -12f);
        barRT.sizeDelta = new Vector2(-32f, 44f);

        HorizontalLayoutGroup hlg = weaponSkillsBarGO.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        skillButtons.Clear();
        skillButtonLabels.Clear();
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            Button btn = CreateExtraCombatButton(weaponSkillsBarGO.transform, $"WeaponSkillBtn_{i}", 260f, 42f, new Color(0.18f, 0.30f, 0.46f, 1f), out TextMeshProUGUI lbl);
            btn.onClick.AddListener(() => OnWeaponSkillClicked(idx));
            var tip = btn.gameObject.AddComponent<CombatActionHoverTooltip>();
            tip.Bind(() => BuildSkillTooltipInfo(idx));
            skillButtons.Add(btn);
            skillButtonLabels.Add(lbl);
        }
        weaponSkillsBarGO.SetActive(false);

        Transform actionBarParent = attackButton != null ? attackButton.transform.parent : combatCommandDockGO.transform;
        fleeButton = CreateExtraCombatButton(actionBarParent, "FleeButton", 148f, 54f, new Color(0.56f, 0.20f, 0.18f, 1f), out fleeButtonLabel);
        fleeButton.onClick.AddListener(OnFleeClicked);
        var fleeTip = fleeButton.gameObject.AddComponent<CombatActionHoverTooltip>();
        fleeTip.Bind(() => new BuffDisplayInfo
        {
            id = "combat_flee",
            title = "RÚT LUI [F]",
            category = "[CHIẾN THUẬT]",
            categoryColor = new Color(0.95f, 0.65f, 0.45f),
            icon = DungeonUIAssetHelper.FindSprite("Icon_Speed_Boot"),
            durationText = "Thoát trận",
            description = combatManager != null && combatManager.IsBossEncounter()
                ? "Không thể rút lui khi đang đối đầu Thủ Lĩnh!"
                : $"Tỉ lệ thành công {(combatManager != null ? Mathf.RoundToInt(combatManager.GetFleeChance() * 100f) : 0)}%, càng nhanh hơn kẻ địch càng dễ thoát. Thất bại sẽ mất lượt."
        });
    }

    private static Button CreateExtraCombatButton(Transform parent, string name, float w, float h, Color tint, out TextMeshProUGUI label)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
        Image img = go.AddComponent<Image>();
        Button btn = go.AddComponent<Button>();
        Sprite woodSp = DungeonUIAssetHelper.FindSprite(name == "FleeButton" ? "Btn_Danger_Normal" : "Btn_Wood_Normal")
                     ?? DungeonUIAssetHelper.FindSprite("Btn_Wood_Normal");
        if (woodSp != null)
        {
            img.sprite = woodSp;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.6f;
            img.color = name == "FleeButton" ? Color.white : Color.Lerp(Color.white, tint, 0.32f);
            btn.targetGraphic = img;
            UIButtonHoverGlow.Ensure(btn)?.SetOriginalColor(img.color);
        }
        else
        {
            DungeonUIAssetHelper.StyleButton(btn, img, tint);
        }

        GameObject txtGO = new GameObject("Label", typeof(RectTransform));
        txtGO.transform.SetParent(go.transform, false);
        RectTransform tRT = txtGO.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero;
        tRT.anchorMax = Vector2.one;
        tRT.offsetMin = new Vector2(12f, 3f);
        tRT.offsetMax = new Vector2(-12f, -3f);
        label = txtGO.AddComponent<TextMeshProUGUI>();
        label.fontSize = 13f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 9.5f;
        label.fontSizeMax = 13f;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        return btn;
    }

    private BuffDisplayInfo BuildSkillTooltipInfo(int skillIndex)
    {
        WeaponData weapon = PlayerEquipmentManager.GetEquippedWeapon();
        if (weapon == null || weapon.skills == null || skillIndex < 0 || skillIndex >= weapon.skills.Length)
            return null;

        WeaponSkillDefinition sk = weapon.skills[skillIndex];
        if (sk == null) return null;
        int cd = combatManager != null ? combatManager.GetWeaponSkillCooldown(sk.skillId) : 0;
        string key = skillIndex == 0 ? "Q" : "R";
        return new BuffDisplayInfo
        {
            id = sk.skillId,
            title = $"{sk.skillName} [{key}]",
            category = $"[{weapon.itemName}]",
            categoryColor = new Color(0.55f, 0.90f, 1f),
            icon = weapon.itemIcon ?? DungeonUIAssetHelper.FindSprite("Icon_Attack"),
            durationText = $"{sk.apCost} AP  •  Hồi: {sk.cooldownTurns} lượt" + (cd > 0 ? $" (Còn {cd})" : ""),
            description = sk.description
        };
    }

    private void UpdateExtraCombatControls(bool isPlayerTurn, bool isAlive, bool isActing, bool isAtEntrance)
    {
        EnsureExtraCombatControlsConstructed();
        bool inCombat = !isAtEntrance && combatManager != null && (combatManager.isCombatActive || combatManager.isPreparingCombat);

        if (combatCommandDockGO != null && combatCommandDockGO.activeSelf != (inCombat || isAtEntrance))
        {
            combatCommandDockGO.SetActive(inCombat || isAtEntrance);
        }

        WeaponData weapon = inCombat ? PlayerEquipmentManager.GetEquippedWeapon() : null;
        WeaponSkillDefinition[] skills = weapon != null ? weapon.skills : null;
        bool anyWeaponSkill = false;

        for (int i = 0; i < skillButtons.Count; i++)
        {
            Button btn = skillButtons[i];
            TextMeshProUGUI lbl = skillButtonLabels[i];
            if (btn == null || lbl == null) continue;

            bool hasSkill = inCombat && skills != null && i < skills.Length && skills[i] != null;
            if (hasSkill) anyWeaponSkill = true;
            if (btn.gameObject.activeSelf != hasSkill) btn.gameObject.SetActive(hasSkill);
            if (!hasSkill) continue;

            WeaponSkillDefinition sk = skills[i];
            int cd = combatManager != null ? combatManager.GetWeaponSkillCooldown(sk.skillId) : 0;
            bool canUse = combatManager != null && combatManager.CanUseWeaponSkill(sk);
            btn.interactable = canUse;

            string hotkey = i == 0 ? "Q" : "R";
            string statusLine = cd > 0
                ? $"<color=#FCA5A5>Hồi {cd}L</color>"
                : $"<color=#A7F3D0>{sk.apCost} AP • x{sk.damageMultiplier:0.0#}</color>";
            lbl.text = $"{sk.skillName} [{hotkey}]  <size=11>{statusLine}</size>";
        }

        // Auto-collapse dock height when no weapon skills are equipped so zero empty/cluttered space remains
        if (weaponSkillsBarGO != null && weaponSkillsBarGO.activeSelf != anyWeaponSkill)
            weaponSkillsBarGO.SetActive(anyWeaponSkill);
        if (rowDividerGO != null && rowDividerGO.activeSelf != anyWeaponSkill)
            rowDividerGO.SetActive(anyWeaponSkill);
        if (combatCommandDockGO != null)
        {
            RectTransform dockRT = combatCommandDockGO.GetComponent<RectTransform>();
            float targetH = anyWeaponSkill ? 136f : 82f;
            if (Mathf.Abs(dockRT.sizeDelta.y - targetH) > 0.5f)
            {
                dockRT.sizeDelta = new Vector2(816f, targetH);
            }
        }

        if (fleeButton != null && fleeButtonLabel != null)
        {
            if (fleeButton.gameObject.activeSelf != inCombat) fleeButton.gameObject.SetActive(inCombat);
            if (inCombat)
            {
                bool isBoss = combatManager != null && combatManager.IsBossEncounter();
                bool canFlee = isPlayerTurn && isAlive && !isActing && !isBoss;
                fleeButton.interactable = canFlee;
                fleeButtonLabel.text = isBoss
                    ? "RÚT [F]\n<size=11><color=#FCA5A5>Boss</color></size>"
                    : $"RÚT [F]\n<size=11><color=#FDE68A>{Mathf.RoundToInt(combatManager.GetFleeChance() * 100f)}%</color></size>";
            }
        }
    }

    public void OnWeaponSkillClicked(int skillIndex)
    {
        if (combatManager == null || combatManager.isPlayerActing) return;
        combatManager.PlayerUseWeaponSkill(skillIndex);
        RefreshAll();
    }

    public void OnFleeClicked()
    {
        if (combatManager == null || combatManager.isPlayerActing) return;
        if (foodPanel != null) foodPanel.SetActive(false);
        combatManager.PlayerFlee();
    }

    private Button _cachedAttackOwner, _cachedDefendOwner, _cachedEatOwner, _cachedEndTurnOwner;
    private TextMeshProUGUI _cachedAttackLabel, _cachedDefendLabel, _cachedEatLabel, _cachedEndTurnLabel;

    private static TextMeshProUGUI GetButtonLabel(Button btn, ref Button cachedOwner, ref TextMeshProUGUI cachedLabel)
    {
        if (btn == null) return null;
        if (cachedOwner != btn || cachedLabel == null)
        {
            cachedOwner = btn;
            cachedLabel = btn.GetComponentInChildren<TextMeshProUGUI>();
        }
        return cachedLabel;
    }

    public void UpdateTurnBanner()
    {
        if (combatManager == null) return;



        if (combatManager.isPreparingCombat)
        {
            int secs = Mathf.CeilToInt(combatManager.preparationTimeRemaining);
            if (turnBannerText != null)
            {
                turnBannerText.text = combatManager.isAmbushCurrent
                    ? $"KẺ ĐỊCH MAI PHỤC! ({secs}s)"
                    : $"CHUẨN BỊ CHIẾN ĐẤU ({secs}s)";
                turnBannerText.color = combatManager.isAmbushCurrent
                    ? new Color(1f, 0.45f, 0.25f)
                    : new Color(1f, 0.95f, 0.35f);
            }

            if (turnBannerBg != null)
            {
                turnBannerBg.gameObject.SetActive(true);
            }
            return;
        }

        if (!combatManager.isCombatActive)
        {
            if (turnBannerBg != null)
            {
                turnBannerBg.gameObject.SetActive(false);
            }
            return;
        }

        if (turnBannerBg != null && !turnBannerBg.gameObject.activeSelf)
        {
            turnBannerBg.gameObject.SetActive(true);
        }



        bool isPlayer = combatManager.currentTurn == CombatManager.Turn.Player;

        if (turnBannerText != null)
        {
            if (isPlayer)
            {
                turnBannerText.text = "LƯỢT CỦA BẠN";
                turnBannerText.color = new Color(1f, 0.95f, 0.30f); // Bright Sunlight Gold
            }
            else
            {
                turnBannerText.text = "LƯỢT KẺ ĐỊCH";
                turnBannerText.color = new Color(1f, 0.32f, 0.32f); // Danger Crimson
            }
        }


    }

    private void HandleTargetIntentChanged(EnemyStats enemy, EnemyData.EnemyIntent intent)
    {
        if (targetSelector != null && targetSelector.selectedEnemy == enemy)
        {
            UpdateTargetInfo(enemy);
        }
    }

    public void UpdateTargetInfo(EnemyStats enemy)
    {
        if (targetInfoPanel == null) return;

        if (currentlyBoundTarget != enemy)
        {
            if (currentlyBoundTarget != null)
            {
                currentlyBoundTarget.OnIntentChanged -= HandleTargetIntentChanged;
            }
            currentlyBoundTarget = enemy;
            if (currentlyBoundTarget != null)
            {
                currentlyBoundTarget.OnIntentChanged += HandleTargetIntentChanged;
            }
        }

        if (enemy == null || enemy.currentHealth <= 0)
        {
            targetInfoPanel.SetActive(false);
            return;
        }

        targetInfoPanel.SetActive(true);

        EnsureTargetBuffBar();
        if (targetBuffBar != null)
        {
            targetBuffBar.SetEnemyTarget(enemy);
        }

        if (targetNameText != null)
        {
            int enemySpd = enemy.GetCurrentSpeed();
            string spdStr = $"  <color=#FEF08A>• Tốc {enemySpd}</color>";
            if (enemy is Boss boss)
            {
                targetNameText.text = $"<color=#FF6B4A>[BOSS]</color> {boss.bossName}{spdStr}";
            }
            else
            {
                targetNameText.text = $"{enemy.enemyData?.enemyName ?? "Quái vật"}{spdStr}";
            }
        }

        int maxHp = enemy.MaxHealth;
        if (targetHpFill != null)
        {
            float targetHpRatio = maxHp > 0 ? (float)enemy.currentHealth / maxHp : 0f;
            targetHpFill.fillAmount = targetHpRatio;
            targetHpFill.gameObject.SetActive(targetHpRatio > 0.001f);
        }

        if (targetHpText != null)
        {
            int predictedDmg = CalculatePredictedDamage(enemy);
            int afterHp = Mathf.Max(0, enemy.currentHealth - predictedDmg);
            if (predictedDmg > 0)
            {
                targetHpText.text = afterHp == 0
                    ? $"HP: {enemy.currentHealth}/{maxHp}  <color=#FCA5A5><b>[HẠ]</b></color>"
                    : $"HP: {enemy.currentHealth}/{maxHp}  <color=#FDBA74>(-{predictedDmg})</color>";
            }
            else
            {
                targetHpText.text = $"HP: {enemy.currentHealth}/{maxHp}";
            }
        }

        if (targetIntentText != null)
        {
            int defValue = (enemy.enemyData != null) ? Mathf.Max(5, enemy.enemyData.DEF) : 5;
            string buffSkillInfo = "";
            string debuffSkillInfo = "";
            if (enemy.enemyData != null && enemy.enemyData.intentEffects != null)
            {
                foreach (var eff in enemy.enemyData.intentEffects)
                {
                    if (eff == null || eff.effect == null) continue;
                    string effName = !string.IsNullOrEmpty(eff.effect.buffName) ? eff.effect.buffName : eff.effect.buffType.ToString();
                    if (eff.target == EnemyData.EffectTarget.Player)
                    {
                        int v = (eff.effect.IsDebuff && eff.value > 0) ? -eff.value : eff.value;
                        string sign = v > 0 ? "+" : "";
                        debuffSkillInfo = $" ({sign}{v} {effName})";
                    }
                    else
                    {
                        string sign = eff.value > 0 ? "+" : "";
                        buffSkillInfo = $" ({sign}{eff.value} {effName})";
                    }
                }
            }

            string intentDesc = enemy.currentIntent switch
            {
                EnemyData.EnemyIntent.Attack => $"<color=#FCA5A5>Đánh {enemy.GetCurrentATK()} ST</color>",
                EnemyData.EnemyIntent.Defend => $"<color=#93C5FD>Thủ +{defValue} Giáp</color>",
                EnemyData.EnemyIntent.Buff => $"<color=#FDE047>Tăng lực{buffSkillInfo}</color>",
                EnemyData.EnemyIntent.Debuff => $"<color=#E879F9>Gây hại{debuffSkillInfo}</color>",
                _ => "<color=#CBD5E1>Đánh</color>"
            };

            targetIntentText.text = $"Ý định: {intentDesc}";
        }
    }

    public void UpdateStageProgress()
    {
        if (stageProgressText == null) return;

        if (DungeonTopDownManager.Instance != null)
        {
            int floor = DungeonTopDownManager.Instance.currentFloorNumber;
            if (floor == DungeonFloorCatalog.MineHubFloor)
                stageProgressText.text = $"Hầm Mỏ • Độ Sâu {DungeonTopDownManager.Instance.currentMineDepth}";
            else
                stageProgressText.text = $"Tầng {floor}";
            return;
        }

        if (waveManager != null)
        {
            if (waveManager.isAtEntrance)
            {
                int total = waveManager.GetTotalStages();
                stageProgressText.text = total > 0 ? $"Lối vào (0/{total})" : "Lối vào";
            }
            else
            {
                int current = waveManager.GetCurrentWaveIndex() + 1;
                int total = waveManager.GetTotalStages();
                stageProgressText.text = total > 0 ? $"Chặng: {current}/{total}" : $"Chặng: {current}";
            }
        }
    }

    public void LogMessage(string message)
    {
        Debug.Log($"[CombatUI] {message}");
    }

    private void HandleTurnChanged(CombatManager.Turn turn)
    {
        UpdateTurnBanner();
        UpdateActionButtons();
        UpdateStageProgress();

        if (targetSelector != null)
        {
            UpdateTargetInfo(targetSelector.selectedEnemy);
        }
    }

    private void HandleCombatPreparationCountdown(float remainingSeconds)
    {
        UpdateTurnBanner();
        UpdateActionButtons();
    }

    private void HandleCombatStarted()
    {
        UpdateTurnBanner();
        UpdateActionButtons();
    }

    private void HandlePlayerActingChanged(bool acting)
    {
        UpdateActionButtons();
    }

    #region Action Button Handlers
    public void OnAttackClicked()
    {
        if (combatManager == null || combatManager.isPlayerActing) return;
        if (CombatTutorialGuide.Instance != null && CombatTutorialGuide.Instance.IsTutorialActive && !CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.Attack)) return;

        if (targetSelector != null && (targetSelector.selectedEnemy == null || targetSelector.selectedEnemy.currentHealth <= 0))
        {
            targetSelector.AutoSelectTarget(combatManager.enemies);
        }

        if (targetSelector == null || targetSelector.selectedEnemy == null)
        {
            LogMessage("Chưa chọn mục tiêu quái vật!");
            return;
        }

        combatManager.PlayerAttack();
        RefreshAll();
    }

    public void OnDefendClicked()
    {
        if (combatManager == null || combatManager.isPlayerActing) return;
        if (CombatTutorialGuide.Instance != null && CombatTutorialGuide.Instance.IsTutorialActive && !CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.Defend)) return;
        combatManager.PlayerDefend();
        RefreshAll();
    }

    public void OnEatClicked()
    {
        if (foodPanel == null || (combatManager != null && combatManager.isPlayerActing)) return;
        if (CombatTutorialGuide.Instance != null && CombatTutorialGuide.Instance.IsTutorialActive && !CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.Eat)) return;

        bool isOpen = foodPanel.activeSelf;
        foodPanel.SetActive(!isOpen);

        if (!isOpen)
        {
            PopulateFoodPanel();
        }
    }

    public void OnEndTurnClicked()
    {
        if (waveManager != null && waveManager.isAtEntrance)
        {
            if (foodPanel != null) foodPanel.SetActive(false);
            if (DungeonEntranceArrowUI.Instance != null && DungeonEntranceArrowUI.Instance.container != null && DungeonEntranceArrowUI.Instance.container.activeSelf)
            {
                DungeonEntranceArrowUI.Instance.OnArrowClicked();
            }
            else
            {
                waveManager.ProceedFromEntrance();
            }
            return;
        }

        if (combatManager == null || combatManager.isPlayerActing) return;
        if (CombatTutorialGuide.Instance != null && CombatTutorialGuide.Instance.IsTutorialActive && !CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.EndTurn)) return;
        if (foodPanel != null) foodPanel.SetActive(false);
        combatManager.EndTurnPlayer();
        RefreshAll();
    }
    #endregion
}
