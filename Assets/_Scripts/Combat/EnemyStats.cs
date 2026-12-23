using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyStats : MonoBehaviour
{
    [Header("Enemy Configuration")]
    public EnemyData enemyData;

    [Header("Runtime State")]
    public int currentHealth;
    public int maxHealthScaled = 0;
    public int scaledATKBonus = 0;
    public int scaledDEFBonus = 0;
    public int scaledSpeedBonus = 0;
    public EnemyData.EnemyIntent currentIntent;
    public bool isIntentLocked = false;
    public bool hasActedThisRound = false;
    public bool isDefending = false;
    public int defendBonus = 5;
    public int defenseReduction = 0;
    public int stunTurns = 0;
    public int bleedTurns = 0;
    public int bleedDamage = 0;
    public int poisonTurns = 0;
    public int poisonDamage = 0;
    public List<ActiveBuff> activeBuffs = new List<ActiveBuff>();

    public int MaxHealth => maxHealthScaled > 0 ? maxHealthScaled : (enemyData != null ? enemyData.maxHealth : 1);

    [Header("Placement Configuration")]
    public bool isFlying = false;
    public float yOffset = 0f;
    [Header("Combat Style")]
    public bool isRanged = false;

    public float GetSpawnYOffset()
    {
        if (yOffset != 0f) return yOffset;
        if (isFlying) return 1.1f;
        return 0f;
    }

    public EnemyTargetSelector targetSelector;
    public Collider2D CachedCollider { get; private set; }
    public EnemyCombatVisual CombatVisual { get; set; }

    public event System.Action<EnemyStats> OnEnemyDeath;
    public event System.Action<EnemyStats, EnemyData.EnemyIntent> OnIntentChanged;

    protected virtual void Awake()
    {
        CachedCollider = GetComponent<Collider2D>();
        CombatVisual = GetComponent<EnemyCombatVisual>();
        defenseReduction = 0;
        if (enemyData != null)
        {
            currentHealth = enemyData.maxHealth;
            if (enemyData.isRanged) isRanged = true;

            // Apply balanced progressive floor scaling
            int currentFloorNum = ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor > 0
                ? ProgressionManager.Instance.currentFloor
                : 1;

            if (currentFloorNum > 1)
            {
                // Smooth progressive scaling across Floors 1-10 matching player offering + floor-clear growth:
                // f = currentFloorNum - 1 (0 at F1 .. 9 at F10)
                int f = currentFloorNum - 1;
                bool isBossUnit = this is Boss;
                float hpMultiplier = 1f + f * 0.16f + (f >= 4 ? (f - 3) * 0.06f : 0f);
                currentHealth = Mathf.RoundToInt(enemyData.maxHealth * hpMultiplier);
                scaledATKBonus = Mathf.RoundToInt(f * (isBossUnit ? 2.65f : 2.35f));
                scaledDEFBonus = Mathf.RoundToInt(f * 1.1f);
                scaledSpeedBonus = Mathf.FloorToInt(f * 1.1f);
            }
            maxHealthScaled = currentHealth;
        }

        SelectNextIntent();
    }

    protected virtual void Start()
    {
        if (enemyData != null && currentHealth <= 0)
        {
            currentHealth = maxHealthScaled > 0 ? maxHealthScaled : enemyData.maxHealth;
        }

        if (targetSelector == null)
        {
            targetSelector = FindFirstObjectByType<EnemyTargetSelector>();
        }
    }

    private void OnMouseDown()
    {
        if (currentHealth <= 0) return;

        if (targetSelector == null)
        {
            targetSelector = FindFirstObjectByType<EnemyTargetSelector>();
        }

        if (targetSelector != null)
        {
            targetSelector.SelectEnemy(this);
        }
    }

    #region Stats

    public int GetCurrentATK()
    {
        int value = (enemyData != null ? enemyData.ATK : 0) + scaledATKBonus;
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].buff != null &&
                activeBuffs[i].buff.buffType == StatEffectData.BuffType.Attack)
            {
                value += activeBuffs[i].buffValue;
            }
        }
        return Mathf.Max(0, value);
    }

    public int GetCurrentDEF()
    {
        int value = (enemyData != null ? enemyData.DEF : 0) + scaledDEFBonus;
        if (isDefending) value += defendBonus;
        value -= defenseReduction;
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].buff != null &&
                activeBuffs[i].buff.buffType == StatEffectData.BuffType.Defense)
            {
                value += activeBuffs[i].buffValue;
            }
        }
        return Mathf.Max(0, value);
    }

    public void ReduceDEF(int amount)
    {
        if (amount <= 0) return;
        defenseReduction += amount;
    }

    public void ApplySkillStatus(WeaponSkillEffect effectType, int value, int duration)
    {
        if (currentHealth <= 0) return;
        Vector3 popPos = transform.position + Vector3.up * 1.25f;
        int dur = Mathf.Max(1, duration);
        int val = Mathf.Max(1, value);

        switch (effectType)
        {
            case WeaponSkillEffect.ArmorBreak:
                ReduceDEF(val);
                DamagePopupManager.ShowText(popPos, $"PHÁ GIÁP -{val} DEF", new Color(1f, 0.65f, 0.25f), 4.0f);
                break;

            case WeaponSkillEffect.Stun:
                stunTurns = Mathf.Max(stunTurns, dur);
                DamagePopupManager.ShowText(popPos, "CHOÁNG!", new Color(1f, 0.92f, 0.30f), 4.5f);
                break;

            case WeaponSkillEffect.Bleed:
                bleedTurns = Mathf.Max(bleedTurns, dur);
                bleedDamage = Mathf.Max(bleedDamage, val);
                DamagePopupManager.ShowText(popPos, $"CHẢY MÁU ({bleedDamage}/lượt)", new Color(1f, 0.32f, 0.32f), 3.8f);
                break;

            case WeaponSkillEffect.Poison:
                poisonTurns = Mathf.Max(poisonTurns, dur);
                poisonDamage = Mathf.Max(poisonDamage, val);
                DamagePopupManager.ShowText(popPos, $"TRÚNG ĐỘC ({poisonDamage}/lượt)", new Color(0.55f, 1f, 0.45f), 3.8f);
                break;
        }
    }

    /// <summary>
    /// Processes start-of-turn DoTs (Bleed, Poison) and Stun.
    /// Returns true if enemy is stunned and must skip its action this turn.
    /// </summary>
    public bool ProcessTurnStartStatuses()
    {
        if (currentHealth <= 0) return true;

        if (bleedTurns > 0)
        {
            bleedTurns--;
            int dmg = TakeDamage(Mathf.Max(1, bleedDamage), showFeedback: true, ignoreDefense: true);
            DamagePopupManager.ShowText(transform.position + Vector3.up * 1.4f, $"Chảy Máu -{dmg}", new Color(0.95f, 0.28f, 0.28f), 3.8f);
            if (currentHealth <= 0) return true;
        }

        if (poisonTurns > 0)
        {
            poisonTurns--;
            int dmg = TakeDamage(Mathf.Max(1, poisonDamage), showFeedback: true, ignoreDefense: true);
            DamagePopupManager.ShowText(transform.position + Vector3.up * 1.4f, $"Độc -{dmg}", new Color(0.45f, 0.95f, 0.38f), 3.8f);
            if (currentHealth <= 0) return true;
        }

        if (stunTurns > 0)
        {
            stunTurns--;
            DamagePopupManager.ShowText(transform.position + Vector3.up * 1.35f, "BỊ CHOÁNG (MẤT LƯỢT)", new Color(1f, 0.92f, 0.30f), 4.2f);
            hasActedThisRound = true;
            SelectNextIntent();
            return true;
        }

        return false;
    }

    public int GetCurrentSpeed()
    {
        int value = (enemyData != null ? enemyData.speed : 0) + scaledSpeedBonus;
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].buff != null &&
                activeBuffs[i].buff.buffType == StatEffectData.BuffType.Speed)
            {
                value += activeBuffs[i].buffValue;
            }
        }
        return Mathf.Max(0, value);
    }

    #endregion

    #region Intent

    private static readonly List<EnemyData.EnemyIntent> _intentPool = new(8);

    public void SelectNextIntent()
    {
        if (isIntentLocked)
        {
            OnIntentChanged?.Invoke(this, currentIntent);
            return;
        }

        if (enemyData == null || enemyData.possibleIntents == null || enemyData.possibleIntents.Length == 0)
        {
            currentIntent = EnemyData.EnemyIntent.Attack;
            OnIntentChanged?.Invoke(this, currentIntent);
            return;
        }

        // Smart intent selection:
        // 1. Anti-spam Defend: Monsters cannot defend two turns consecutively.
        // 2. Weight Attack as primary intent (~60%) for punchy, dynamic combat pacing.
        _intentPool.Clear();
        bool canDefend = !isDefending;

        for (int i = 0; i < enemyData.possibleIntents.Length; i++)
        {
            EnemyData.EnemyIntent intent = enemyData.possibleIntents[i];
            if (intent == EnemyData.EnemyIntent.Defend && !canDefend)
                continue; // Skip Defend if the monster just defended this round

            if (intent == EnemyData.EnemyIntent.Attack)
            {
                _intentPool.Add(intent);
                _intentPool.Add(intent); // 2x weighting for Attack
            }
            else
            {
                _intentPool.Add(intent);
            }
        }

        if (_intentPool.Count == 0) _intentPool.Add(EnemyData.EnemyIntent.Attack);
        currentIntent = _intentPool[Random.Range(0, _intentPool.Count)];
        OnIntentChanged?.Invoke(this, currentIntent);
    }

    public void ForceIntent(EnemyData.EnemyIntent intent, bool lockIntent = false)
    {
        currentIntent = intent;
        isIntentLocked = lockIntent;
        OnIntentChanged?.Invoke(this, currentIntent);
    }

    #endregion

    #region Combat Actions

    public virtual int TakeDamage(int damage)
    {
        return TakeDamage(damage, true, false);
    }

    public virtual int TakeDamage(int damage, bool showFeedback)
    {
        return TakeDamage(damage, showFeedback, false);
    }

    public virtual int TakeDamage(int damage, bool showFeedback, bool ignoreDefense)
    {
        if (currentHealth <= 0) return 0;

        int def = ignoreDefense ? 0 : GetCurrentDEF();
        int reducedDamage = Mathf.Max(1, damage - def);
        currentHealth -= reducedDamage;

        if (showFeedback)
        {
            TriggerDamageFeedback(reducedDamage, damage);
        }

        Debug.Log($"[EnemyStats] {(enemyData != null ? enemyData.enemyName : "Enemy")} took {reducedDamage} damage (raw: {damage}, DEF: {def}). HP: {currentHealth}");

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Dead();
        }

        return reducedDamage;
    }

    /// <summary>
    /// Triggers damage feedback (damage popup, camera shake, recoil, and red flash).
    /// Called at the exact impact moment of Player's attack for authentic combat feel.
    /// </summary>
    public void TriggerDamageFeedback(int dealtDamage, int rawDamage = -1)
    {
        if (rawDamage < 0) rawDamage = dealtDamage;
        int def = GetCurrentDEF();
        bool isCrit = rawDamage >= 20 || (def > 0 && rawDamage >= def * 2 && rawDamage >= 12);
        int maxHp = Mathf.Max(1, MaxHealth);
        float damagePercent = (float)dealtDamage / maxHp;
        bool isLethal = currentHealth <= 0;

        Collider2D col = CachedCollider != null ? CachedCollider : (CachedCollider = GetComponent<Collider2D>());
        float popupY = col != null ? (col.bounds.max.y - transform.position.y + 0.35f) : 1.2f;
        Vector3 popupPos = transform.position + new Vector3(0, popupY, 0);

        DamagePopupManager.ShowDamage(popupPos, dealtDamage, isPlayer: false, isCrit: isCrit, damagePercent: damagePercent, isLethal: isLethal);

        if (CombatJuice.Instance != null)
        {
            CombatJuice.Instance.OnEnemyDamaged(transform.position, dealtDamage, damagePercent, isLethal);
        }

        AudioManager.Instance?.PlayEnemyHurtSFX();

        EnemyCombatVisual visual = CombatVisual != null ? CombatVisual : (CombatVisual = GetComponent<EnemyCombatVisual>());
        if (visual != null) visual.PlayHitAnimation();
    }

    public void Heal(int amount)
    {
        if (currentHealth <= 0 || amount <= 0) return;
        currentHealth = Mathf.Min(currentHealth + amount, MaxHealth);
        DamagePopupManager.ShowHeal(transform.position + Vector3.up * 1.2f, amount);
    }

    public void AddBuff(StatEffectData buff, int value, int duration, FoodData.BuffDurationType durationType)
    {
        if (buff == null) return;

        int finalValue = (buff.IsDebuff && value > 0) ? -value : value;
        if (finalValue >= 0) AudioManager.Instance?.PlayBuffSFX(); else AudioManager.Instance?.PlayDebuffSFX();
        int safeDuration = Mathf.Max(1, duration);

        ActiveBuff newBuff = new ActiveBuff
        {
            buff = buff,
            buffValue = finalValue,
            remainingDuration = safeDuration,
            buffDurationType = durationType
        };

        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            if (activeBuffs[i] == null || activeBuffs[i].buff != buff) continue;
            if (activeBuffs[i].buffDurationType != durationType) continue;

            if (buff.stackable == StatEffectData.Stackable.Yes)
            {
                activeBuffs[i].buffValue += newBuff.buffValue;
                activeBuffs[i].remainingDuration = Mathf.Max(activeBuffs[i].remainingDuration, safeDuration);
            }
            else
            {
                if (newBuff.buffValue >= 0)
                    activeBuffs[i].buffValue = Mathf.Max(activeBuffs[i].buffValue, newBuff.buffValue);
                else
                    activeBuffs[i].buffValue = Mathf.Min(activeBuffs[i].buffValue, newBuff.buffValue);

                activeBuffs[i].remainingDuration = Mathf.Max(activeBuffs[i].remainingDuration, safeDuration);
            }
            return;
        }

        activeBuffs.Add(newBuff);
    }

    public void ReduceTurnBuffDuration(bool skipPositiveBuffs = false)
    {
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            if (activeBuffs[i] == null)
            {
                activeBuffs.RemoveAt(i);
                continue;
            }

            if (activeBuffs[i].buffDurationType != FoodData.BuffDurationType.Turn) continue;
            if (skipPositiveBuffs && activeBuffs[i].buffValue > 0 && (activeBuffs[i].buff == null || !activeBuffs[i].buff.IsDebuff))
                continue;

            activeBuffs[i].remainingDuration--;
            if (activeBuffs[i].remainingDuration <= 0)
                activeBuffs.RemoveAt(i);
        }
    }

    public void ResetDefend()
    {
        isDefending = false;
    }

    public void PerformIntentAction(PlayerStats playerStats)
    {
        if (playerStats == null || currentHealth <= 0) return;

        EnemyCombatVisual visual = CombatVisual != null ? CombatVisual : (CombatVisual = GetComponent<EnemyCombatVisual>());

        switch (currentIntent)
        {
            case EnemyData.EnemyIntent.Attack:
                int netDmg = Mathf.Max(0, GetCurrentATK() - playerStats.GetCurrentDEF());
                int absorbed = Mathf.Min(playerStats.currentShield, netDmg);
                playerStats.currentShield -= absorbed;
                int dmg = netDmg - absorbed;

                Debug.Log($"[EnemyStats] {enemyData?.enemyName} attacks for {dmg} damage (Absorbed: {absorbed}, Shield Left: {playerStats.currentShield})!");

                if (visual != null)
                {
                    visual.PlayAttackAnimation(playerStats, () => playerStats.TakeDamage(dmg, showFeedback: absorbed == 0));
                }
                else
                {
                    playerStats.TakeDamage(dmg, showFeedback: absorbed == 0);
                }
                break;

            case EnemyData.EnemyIntent.Defend:
                int defVal = Mathf.Max(3, (GetCurrentDEF() / 2) + 3);
                defendBonus = defVal;
                isDefending = true;
                Debug.Log($"[EnemyStats] {enemyData?.enemyName} defends (+{defVal} DEF this turn).");

                if (visual != null) visual.PlayDefendAnimation();
                break;

            case EnemyData.EnemyIntent.Buff:
                ApplyIntentEffect(this, playerStats, EnemyData.EnemyIntent.Buff);
                if (visual != null) visual.PlayBuffAnimation();
                break;

            case EnemyData.EnemyIntent.Debuff:
                ApplyIntentEffect(this, playerStats, EnemyData.EnemyIntent.Debuff);
                if (visual != null) visual.PlayDebuffAnimation(playerStats.transform);
                break;
        }

        hasActedThisRound = true;
        isIntentLocked = false;
        SelectNextIntent();
    }

    private void ApplyIntentEffect(EnemyStats self, PlayerStats playerStats, EnemyData.EnemyIntent intent)
    {
        if (enemyData == null || enemyData.intentEffects == null) return;

        foreach (var effect in enemyData.intentEffects)
        {
            if (effect == null || effect.effect == null) continue;

            // When executing Buff intent, only execute buffs targeting Self or Ally
            if (intent == EnemyData.EnemyIntent.Buff && effect.target == EnemyData.EffectTarget.Player)
                continue;

            // When executing Debuff intent, only execute debuffs targeting Player
            if (intent == EnemyData.EnemyIntent.Debuff && effect.target != EnemyData.EffectTarget.Player)
                continue;

            int finalValue = (effect.effect.IsDebuff && effect.value > 0) ? -effect.value : effect.value;

            switch (effect.target)
            {
                case EnemyData.EffectTarget.Self:
                    self.AddBuff(effect.effect, finalValue, effect.duration, effect.durationType);
                    break;

                case EnemyData.EffectTarget.Ally:
                    CombatManager cm = CombatManager.Instance != null ? CombatManager.Instance : FindFirstObjectByType<CombatManager>();
                    if (cm != null && cm.enemies != null)
                    {
                        foreach (var ally in cm.enemies)
                        {
                            if (ally != null && ally.currentHealth > 0)
                            {
                                ally.AddBuff(effect.effect, finalValue, effect.duration, effect.durationType);
                            }
                        }
                    }
                    break;

                case EnemyData.EffectTarget.Player:
                    if (playerStats != null)
                    {
                        playerStats.AddBuff(effect.effect, finalValue, effect.duration, effect.durationType);
                    }
                    break;
            }
        }
    }

    public List<ItemSlot> GetLootDrops()
    {
        if (enemyData == null) return new List<ItemSlot>();
        return enemyData.RollDrops();
    }

    private void Dead()
    {
        Debug.Log($"[EnemyStats] {(enemyData != null ? enemyData.enemyName : "Enemy")} died!");

        AudioManager.Instance?.PlayEnemyDeathSFX();
        OnEnemyDeath?.Invoke(this);

        if (targetSelector != null)
        {
            targetSelector.SelectNextLivingEnemy(this);
        }

        EnemyCombatVisual visual = CombatVisual != null ? CombatVisual : (CombatVisual = GetComponent<EnemyCombatVisual>());
        if (visual != null)
        {
            visual.PlayDeathAnimation();
        }
        else
        {
            Destroy(gameObject, 0.5f);
        }
    }

    #endregion
}
