using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
        float speed = CombatManager.CycleBattleSpeed();
        UpdateSpeedButtonText();
        DamagePopupManager.ShowText(
            playerStats != null ? playerStats.transform.position + Vector3.up * 1.5f : Vector3.zero,
            $"Tốc độ: {speed:F1}x",
            new Color(0.35f, 1f, 0.65f),
            2.5f
        );
    }

    private void UpdateSpeedButtonText()
    {
        if (speedButtonText == null) return;
        float speed = CombatManager.BattleSpeed;
        if (speed >= 1.9f)
        {
            speedButtonText.text = "<color=#FF5555><b>>>> 2.0x [T]</b></color>";
        }
        else if (speed >= 1.4f)
        {
            speedButtonText.text = "<color=#FFD700><b>>> 1.5x [T]</b></color>";
        }
        else
        {
            speedButtonText.text = "<color=#FFFFFF><b>> 1.0x [T]</b></color>";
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

        bool isPlayerTurn = combatManager.isCombatActive && !combatManager.isPreparingCombat && combatManager.currentTurn == CombatManager.Turn.Player;
        bool hasAP = playerStats.currentAP > 0;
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
        int previewAtk = curSelected != null ? CalculatePredictedDamage(curSelected) : playerStats.GetCurrentATK();
        int targetDef = curSelected != null ? curSelected.GetCurrentDEF() : -1;

        if (isPlayerTurn == cachedIsPlayerTurn && hasAP == cachedHasAP && isAlive == cachedIsAlive && isActing == cachedIsActing && canFreeEat == cachedCanFreeEat && isAtEntrance == cachedIsAtEntrance && hasDefended == cachedHasDefended && hasEaten == cachedHasEaten && previewAtk == cachedPreviewAtk && targetDef == cachedTargetDef && tutPhase == cachedTutPhase && curSelected == cachedTarget)
            return;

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
                if (txt != null) txt.text = "TẤN CÔNG [1]\n<size=11><color=#888888>(Phòng an toàn)</color></size>";
            }
            if (defendButton != null)
            {
                defendButton.interactable = false;
                var txt = GetButtonLabel(defendButton, ref _cachedDefendOwner, ref _cachedDefendLabel);
                if (txt != null) txt.text = "PHÒNG THỦ [2]\n<size=11><color=#888888>(Phòng an toàn)</color></size>";
            }
            if (eatButton != null)
            {
                eatButton.interactable = isAlive && !isActing;
                var txt = GetButtonLabel(eatButton, ref _cachedEatOwner, ref _cachedEatLabel);
                if (txt != null) txt.text = "ĂN [3]\n<size=11><color=#50FA7B>Ăn trước trận (Miễn phí)</color></size>";
            }
            if (endTurnButton != null)
            {
                endTurnButton.interactable = isAlive && !isActing;
                var txt = GetButtonLabel(endTurnButton, ref _cachedEndTurnOwner, ref _cachedEndTurnLabel);
                if (txt != null) txt.text = "TIẾP TỤC [Space]";
            }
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
                    txt.text = $"TẤN CÔNG [1]\n<size=11><color=#FFDD88>Sát thương: {dmg}</color></size>";
                }
                else
                {
                    txt.text = "TẤN CÔNG [1]\n<size=11><color=#D0D0D0>(1 AP)</color></size>";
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
                string cost = isFree ? "<color=#50FA7B>0 Thể lực</color>" : "1 Thể lực";
                txt.text = $"PHÒNG THỦ [2]\n<size=11><color=#AADDFF>+{defVal} Giáp ({cost})</color></size>";
            }
        }
        if (eatButton != null)
        {
            eatButton.interactable = allowEat;
            var txt = GetButtonLabel(eatButton, ref _cachedEatOwner, ref _cachedEatLabel);
            if (txt != null)
            {
                bool isFreeEat = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.EndlessFeast) && combatManager != null && !combatManager.hasEatenThisTurn;
                string eatCost = isFreeEat ? "<color=#50FA7B>0 AP</color>" : "1 AP";
                txt.text = $"ĂN [3]\n<size=11><color=#FFD700>Ăn ({eatCost})</color></size>";
            }
        }
        if (endTurnButton != null)
        {
            endTurnButton.interactable = allowEndTurn;
            var txt = GetButtonLabel(endTurnButton, ref _cachedEndTurnOwner, ref _cachedEndTurnLabel);
            if (txt != null) txt.text = "KẾT THÚC LƯỢT [Space]";
        }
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
            string spdStr = $"    <color=#FFEE55><b>Tốc Độ: {enemySpd}</b></color>";
            if (enemy is Boss boss)
            {
                targetNameText.text = $"MỤC TIÊU: <color=#FF5533>[BOSS]</color> {boss.bossName} (Giai đoạn {boss.GetCurrentPhase()}){spdStr}";
            }
            else
            {
                targetNameText.text = $"MỤC TIÊU: {enemy.enemyData?.enemyName ?? "Quái vật"}{spdStr}";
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
                if (afterHp == 0)
                {
                    targetHpText.text = $"Máu: {enemy.currentHealth}/{maxHp}  ->  <color=#FF4444><b>0 [KẾT LIỄU!]</b></color>";
                }
                else
                {
                    targetHpText.text = $"Máu: {enemy.currentHealth}/{maxHp}  ->  <color=#FFA726><b>{afterHp}</b> (-{predictedDmg})</color>";
                }
            }
            else
            {
                targetHpText.text = $"Máu: {enemy.currentHealth}/{maxHp}  <color=#888888>(Giáp chặn đòn)</color>";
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
                EnemyData.EnemyIntent.Attack => $"<color=#FF7777>Tấn công ({enemy.GetCurrentATK()} Sát thương)</color>",
                EnemyData.EnemyIntent.Defend => $"<color=#77B5FE>Phòng thủ (+{defValue} Giáp)</color>",
                EnemyData.EnemyIntent.Buff => $"<color=#FFD700>Tăng lực{buffSkillInfo}</color>",
                EnemyData.EnemyIntent.Debuff => $"<color=#DA70D6>Gây hại{debuffSkillInfo}</color>",
                _ => "<color=#AAAAAA>Tấn công</color>"
            };

            string activeBuffsDesc = "";
            if (targetBuffBar == null && enemy.activeBuffs != null && enemy.activeBuffs.Count > 0)
            {
                System.Text.StringBuilder ebSb = new(" | <size=11><color=#B0BEC5>");
                for (int i = 0; i < enemy.activeBuffs.Count; i++)
                {
                    ActiveBuff eb = enemy.activeBuffs[i];
                    if (eb != null && eb.buff != null)
                    {
                        string sign = eb.buffValue > 0 ? "+" : "";
                        string ebColor = eb.buffValue >= 0 ? "#66CCFF" : "#FF7777";
                        ebSb.Append($"<color={ebColor}>[{sign}{eb.buffValue} {CombatUI.GetBuffStatLabel(eb.buff)} ({eb.remainingDuration} lượt)]</color> ");
                    }
                }
                ebSb.Append("</color></size>");
                activeBuffsDesc = ebSb.ToString();
            }

            targetIntentText.text = $"Ý định: {intentDesc}{activeBuffsDesc}";
        }
    }

    public void UpdateStageProgress()
    {
        if (stageProgressText != null && waveManager != null)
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
