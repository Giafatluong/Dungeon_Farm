using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public partial class CombatUI
{
    #region Input & Targeting
    private void UpdateReticle()
    {
        if (targetReticle == null) return;

        bool hasValidTarget = targetSelector != null && targetSelector.selectedEnemy != null && targetSelector.selectedEnemy.currentHealth > 0;
        if (targetReticle.gameObject.activeSelf != hasValidTarget)
        {
            targetReticle.gameObject.SetActive(hasValidTarget);
        }

        if (hasValidTarget)
        {
            targetReticle.position = targetSelector.selectedEnemy.transform.position + new Vector3(0, 1.3f, 0);
        }
    }

    private void HandleKeyboardShortcuts()
    {
        // When wave victory / continue panel is active, Space or Enter triggers Continue
        if (rewardPanel != null && rewardPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                OnRewardClaimClicked();
                return;
            }
        }

        // When floor/dungeon victory panel is active, Space or Enter returns to base
        if (victoryPanel != null && victoryPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                OnReturnToBaseClicked();
                return;
            }
        }

        // When defeat panel is active, Space, Enter, or Escape returns to base
        if (defeatPanel != null && defeatPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    UIEscapeManager.ConsumeEscape();
                }
                OnReturnToBaseAfterDefeatClicked();
                return;
            }
        }

        // Ignore combat shortcuts when another blocking modal/UI (Camp, Loot, Merchant, Reward, Summary, Pause, Inventory) is active
        if ((RewardUI.Instance != null && RewardUI.Instance.IsOpen) ||
            (MerchantUI.Instance != null && MerchantUI.Instance.IsOpen) ||
            (LootUI.Instance != null && LootUI.Instance.IsOpen) ||
            (FloorVictoryUI.Instance != null && FloorVictoryUI.Instance.IsOpen) ||
            (DungeonEventUI.Instance != null && DungeonEventUI.Instance.IsOpen) ||
            (DungeonSummaryUI.Instance != null && DungeonSummaryUI.Instance.IsOpen) ||
            (CampUI.Instance != null && CampUI.Instance.IsOpen) ||
            (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsActuallyVisible()) ||
            (MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen) ||
            (InventoryController.Instance != null && InventoryController.Instance.IsInventoryOpen))
        {
            return;
        }

        // Target cycling is allowed whenever combat is active or preparing
        if (targetSelector != null && combatManager != null && combatManager.enemies != null && combatManager.enemies.Length > 1)
        {
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                bool reverse = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                targetSelector.CycleTarget(combatManager.enemies, !reverse);
            }
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            {
                targetSelector.CycleTarget(combatManager.enemies, forward: false);
            }
        }

        // Battle Speed Toggle (Shortcut T)
        if (Input.GetKeyDown(KeyCode.T))
        {
            CycleBattleSpeed();
        }

        bool isAtEntrance = waveManager != null && waveManager.isAtEntrance;
        bool isPlayerAlive = playerStats != null && playerStats.currentHealth > 0;
        bool isActing = combatManager != null && combatManager.isPlayerActing;

        // Allow toggling food panel at dungeon entrance or during player turn
        if ((isAtEntrance || (combatManager != null && combatManager.isCombatActive && !combatManager.isPreparingCombat && combatManager.currentTurn == CombatManager.Turn.Player))
            && isPlayerAlive && !isActing)
        {
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            {
                if (CombatTutorialGuide.Instance == null || !CombatTutorialGuide.Instance.IsTutorialActive || CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.Eat))
                {
                    OnEatClicked();
                    return;
                }
            }
        }

        // Close food panel on Escape
        if (foodPanel != null && foodPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                UIEscapeManager.ConsumeEscape();
                foodPanel.SetActive(false);
                return;
            }
            // Do not trigger attack/defend/end turn while browsing food
            return;
        }

        // Advance to next stage from entrance via Space / Return / D
        if (isAtEntrance && isPlayerAlive && !isActing)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                OnEndTurnClicked();
                return;
            }
        }

        bool canUseShortcuts = combatManager != null && combatManager.isCombatActive && !combatManager.isPreparingCombat && combatManager.currentTurn == CombatManager.Turn.Player && isPlayerAlive && !isActing;
        if (!canUseShortcuts) return;

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            if (CombatTutorialGuide.Instance == null || !CombatTutorialGuide.Instance.IsTutorialActive || CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.Attack))
            {
                OnAttackClicked();
            }
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            if (CombatTutorialGuide.Instance == null || !CombatTutorialGuide.Instance.IsTutorialActive || CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.Defend))
            {
                OnDefendClicked();
            }
        }
        else if (Input.GetKeyDown(KeyCode.Q))
        {
            OnWeaponSkillClicked(0);
        }
        else if (Input.GetKeyDown(KeyCode.R))
        {
            OnWeaponSkillClicked(1);
        }
        else if (Input.GetKeyDown(KeyCode.F))
        {
            OnFleeClicked();
        }
        else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            if (CombatTutorialGuide.Instance == null || !CombatTutorialGuide.Instance.IsTutorialActive || CombatTutorialGuide.Instance.IsActionAllowed(CombatTutorialGuide.CombatAction.EndTurn))
            {
                OnEndTurnClicked();
            }
        }
    }

    private void CheckMouseClickEnemy()
    {
        if (targetSelector == null) return;
        if (UIEscapeManager.IsAnyModalUIOpen()) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        Camera cam = MainCamera;
        if (cam == null) return;

        Vector3 mouseScreen = Input.mousePosition;
        Vector2 mouseWorldPos = cam.ScreenToWorldPoint(mouseScreen);

        // 1. Direct point collider check (zero alloc)
        int hitCount = Physics2D.OverlapPoint(mouseWorldPos, default, ClickHitBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            if (ClickHitBuffer[i] == null) continue;
            EnemyStats enemy = ClickHitBuffer[i].GetComponentInParent<EnemyStats>();
            if (enemy != null && enemy.currentHealth > 0)
            {
                targetSelector.SelectEnemy(enemy);
                return;
            }
        }

        // 2. Generous circle area check around mouse position (1.5 units, zero alloc)
        int circleCount = Physics2D.OverlapCircle(mouseWorldPos, 1.5f, default, ClickHitBuffer);
        EnemyStats nearestEnemy = null;
        float nearestDist = float.MaxValue;
        for (int i = 0; i < circleCount; i++)
        {
            if (ClickHitBuffer[i] == null) continue;
            EnemyStats enemy = ClickHitBuffer[i].GetComponentInParent<EnemyStats>();
            if (enemy != null && enemy.currentHealth > 0)
            {
                float dist = Vector2.Distance(mouseWorldPos, enemy.transform.position);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearestEnemy = enemy;
                }
            }
        }

        if (nearestEnemy != null)
        {
            targetSelector.SelectEnemy(nearestEnemy);
            return;
        }

        // 3. Direct distance fallback against all known combat enemies (within 1.8 units)
        if (combatManager != null && combatManager.enemies != null)
        {
            for (int i = 0; i < combatManager.enemies.Length; i++)
            {
                EnemyStats e = combatManager.enemies[i];
                if (e != null && e.currentHealth > 0)
                {
                    float dist = Vector2.Distance(mouseWorldPos, e.transform.position);
                    if (dist < 1.8f && dist < nearestDist)
                    {
                        nearestDist = dist;
                        nearestEnemy = e;
                    }
                }
            }
            if (nearestEnemy != null)
            {
                targetSelector.SelectEnemy(nearestEnemy);
            }
        }
    }
    #endregion
}
