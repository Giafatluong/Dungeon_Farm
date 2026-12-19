using UnityEngine;
using System.Collections.Generic;

public class Boss : EnemyStats
{
    [Header("Boss Configuration")]
    public string bossName = "Dungeon Boss";
    public int phaseCount = 2;

    [Header("Phase Thresholds (% of max HP)")]
    public float[] phaseThresholds = { 0.5f }; // e.g. 50% HP triggers phase 2

    [Header("Phase Buff Effects")]
    public StatEffectData phaseATKBuff;
    public int phaseATKBuffValue = 5;
    public StatEffectData phaseSPDBuff;
    public int phaseSPDBuffValue = 2;

    private int currentPhase = 1;
    private bool[] phaseTriggered;

    protected override void Awake()
    {
        base.Awake();
        phaseTriggered = new bool[phaseThresholds != null ? phaseThresholds.Length : 0];
        currentPhase = 1;

        if (string.IsNullOrEmpty(bossName) || bossName == "Dungeon Boss")
        {
            if (enemyData != null && !string.IsNullOrEmpty(enemyData.enemyName))
            {
                bossName = enemyData.enemyName;
            }
        }

        EnsurePhaseBuffs();
    }

    private void EnsurePhaseBuffs()
    {
        if (phaseATKBuff == null || phaseSPDBuff == null)
        {
            StatEffectData[] effects = GameAssetHelper.LoadAll<StatEffectData>();
            for (int i = 0; i < effects.Length; i++)
            {
                if (effects[i] == null) continue;
                if (phaseATKBuff == null && effects[i].buffType == StatEffectData.BuffType.Attack && !effects[i].IsDebuff)
                {
                    phaseATKBuff = effects[i];
                }
                else if (phaseSPDBuff == null && effects[i].buffType == StatEffectData.BuffType.Speed && !effects[i].IsDebuff)
                {
                    phaseSPDBuff = effects[i];
                }
            }
        }
    }

    public override int TakeDamage(int damage)
    {
        return TakeDamage(damage, true, false);
    }

    public override int TakeDamage(int damage, bool showFeedback)
    {
        return TakeDamage(damage, showFeedback, false);
    }

    public override int TakeDamage(int damage, bool showFeedback, bool ignoreDefense)
    {
        int actualDamage = base.TakeDamage(damage, showFeedback, ignoreDefense);
        CheckPhaseTransition();
        return actualDamage;
    }

    private void CheckPhaseTransition()
    {
        if (currentHealth <= 0) return;
        int maxHP = MaxHealth;
        if (maxHP <= 0) return;
        if (phaseThresholds == null) return;

        float hpRatio = (float)currentHealth / maxHP;

        for (int i = 0; i < phaseThresholds.Length; i++)
        {
            if (!phaseTriggered[i] && hpRatio <= phaseThresholds[i])
            {
                phaseTriggered[i] = true;
                TriggerPhase(i + 2);
            }
        }
    }

    private void TriggerPhase(int phase)
    {
        currentPhase = phase;
        Debug.Log($"[Boss] {bossName} entered Phase {phase}!");

        int currentFloorNum = ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor > 0
            ? ProgressionManager.Instance.currentFloor
            : 1;
        int effectiveATKBuff = phaseATKBuffValue == 5
            ? Mathf.Clamp(2 + (currentFloorNum / 2), 3, 7)
            : phaseATKBuffValue;

        if (phaseATKBuff != null)
        {
            AddBuff(phaseATKBuff, effectiveATKBuff, 999, FoodData.BuffDurationType.Combat);
        }

        if (phaseSPDBuff != null)
        {
            AddBuff(phaseSPDBuff, phaseSPDBuffValue, 999, FoodData.BuffDurationType.Combat);
        }

        if (CombatUI.Instance != null)
        {
            CombatUI.Instance.LogMessage($"{bossName} bước vào Giai đoạn {phase}! Nó đang nổi giận!");
        }
    }

    public int GetCurrentPhase() => currentPhase;
}
