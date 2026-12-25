using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CombatManager : MonoBehaviour
{
    public enum Turn { Player, Enemy }

    #region References
    [Header("References")]
    public PlayerStats playerStats;
    public TurnManager turnManager;
    public SpeedManager speedManager;
    public EnemyTargetSelector targetSelector;
    #endregion

    #region State
    [Header("State")]
    public bool isCombatActive = false;
    public bool isPreparingCombat = false;
    public bool isAmbushCurrent = false;
    public bool isTopDownMapCombat = false;
    public float preparationTimeRemaining = 0f;
    public Turn currentTurn = Turn.Player;
    public EnemyStats[] enemies = new EnemyStats[0];
    public readonly List<ItemSlot> currentWaveLoot = new();
    #endregion

    [Header("Config")]
    public float preparationTime = 3f;
    public float enemyTurnDelay = 0.35f;
    public float playerActionDelay = 0.35f;
    [Tooltip("Delay time after final enemy dies before showing victory UI")]
    public float victoryDelay = 0.35f;

    #region Events
    public event System.Action<string> OnCombatLog;
    public event System.Action<Turn> OnTurnChanged;
    public event System.Action<float> OnCombatPreparationCountdown;
    public event System.Action OnCombatStarted;
    public event System.Action OnCombatEnded;
    public event System.Action<bool> OnTopDownCombatResolved;
    public event System.Action OnTopDownCombatFled;
    public event System.Action<EnemyStats, int, bool> OnPlayerAttackAction; // target, damage dealt, was critical
    public event System.Action OnPlayerDefendAction;
    public event System.Action<ItemData> OnPlayerEatAction;
    public event System.Action OnPlayerEndTurnAction;
    public event System.Action<bool> OnPlayerActingChanged;
    #endregion

    public bool isPlayerActing { get; private set; } = false;
    public bool isVictoryPending => victoryCoroutine != null;
    private readonly Dictionary<string, int> skillCooldowns = new Dictionary<string, int>();

    private Coroutine preparationCoroutine;
    private Coroutine enemyTurnCoroutine;
    private Coroutine playerActionDelayCoroutine;
    private Coroutine victoryCoroutine;

    private static readonly WaitForSeconds waitFallbackVisual = new(0.48f);
    private static readonly Dictionary<float, WaitForSeconds> _waitCache = new();
    private static WaitForSeconds GetCachedWait(float seconds)
    {
        if (!_waitCache.TryGetValue(seconds, out var w))
        {
            w = new WaitForSeconds(seconds);
            _waitCache[seconds] = w;
        }
        return w;
    }

    public static CombatManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        BattleSpeed = 1.0f;
        OnBattleSpeedChanged = null;
        _waitCache.Clear();
    }

    #region Battle Speed
    public static float BattleSpeed { get; private set; } = 1.0f;
    public static event System.Action<float> OnBattleSpeedChanged;

    public static void SetBattleSpeed(float speed)
    {
        BattleSpeed = Mathf.Clamp(speed, 1.0f, 2.0f);
        PlayerPrefs.SetFloat("Combat_BattleSpeed", BattleSpeed);
        GameSaveManager.RequestDeferredPrefsFlush();
        if (Instance != null && Instance.isCombatActive && !Instance.isPreparingCombat && Time.timeScale > 0f)
        {
            Time.timeScale = BattleSpeed;
        }
        OnBattleSpeedChanged?.Invoke(BattleSpeed);
    }

    public static float CycleBattleSpeed()
    {
        float next = BattleSpeed >= 1.9f ? 1.0f : (BattleSpeed >= 1.4f ? 2.0f : 1.5f);
        SetBattleSpeed(next);
        return next;
    }
    #endregion

    private void Awake()
    {
        Instance = this;
        BattleSpeed = Mathf.Clamp(PlayerPrefs.GetFloat("Combat_BattleSpeed", 1.0f), 1.0f, 2.0f);
        if (turnManager == null) turnManager = GetComponent<TurnManager>();
        if (speedManager == null) speedManager = GetComponent<SpeedManager>();
        if (targetSelector == null) targetSelector = GetComponent<EnemyTargetSelector>();
        if (playerStats == null) playerStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
    }

    private void Start()
    {
        if (playerStats == null) playerStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
        if (playerStats != null)
        {
            playerStats.OnPlayerDeath += HandlePlayerDeath;
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1.0f;
        if (playerStats != null)
        {
            playerStats.OnPlayerDeath -= HandlePlayerDeath;
        }

        if (enemies != null)
        {
            foreach (var e in enemies)
            {
                if (e != null) e.OnEnemyDeath -= HandleEnemyDeath;
            }
        }

        if (victoryCoroutine != null)
        {
            StopCoroutine(victoryCoroutine);
            victoryCoroutine = null;
        }

        if (Instance == this) Instance = null;
    }

    private void HandlePlayerDeath()
    {
        EndCombat(victory: false);
    }

    #region Setup

    public void SetEnemies(EnemyStats[] newEnemies)
    {
        if (enemies != null)
        {
            foreach (var e in enemies)
            {
                if (e != null) e.OnEnemyDeath -= HandleEnemyDeath;
            }
        }

        enemies = newEnemies ?? new EnemyStats[0];

        foreach (var e in enemies)
        {
            if (e != null)
            {
                e.OnEnemyDeath -= HandleEnemyDeath;
                e.OnEnemyDeath += HandleEnemyDeath;
                e.defenseReduction = 0;
                e.stunTurns = 0;
                e.bleedTurns = 0;
                e.bleedDamage = 0;
                e.poisonTurns = 0;
                e.poisonDamage = 0;
                e.hasActedThisRound = false;
                e.SelectNextIntent();
            }
        }

        if (speedManager != null)
        {
            speedManager.SetEnemies(enemies);
        }

        if (targetSelector != null)
        {
            targetSelector.AutoSelectTarget(enemies);
        }
    }

    public void StartCombat(bool isAmbush = false)
    {
        if (preparationCoroutine != null)
        {
            StopCoroutine(preparationCoroutine);
            preparationCoroutine = null;
        }
        if (enemyTurnCoroutine != null)
        {
            StopCoroutine(enemyTurnCoroutine);
            enemyTurnCoroutine = null;
        }
        if (playerActionDelayCoroutine != null)
        {
            StopCoroutine(playerActionDelayCoroutine);
            playerActionDelayCoroutine = null;
        }
        if (victoryCoroutine != null)
        {
            StopCoroutine(victoryCoroutine);
            victoryCoroutine = null;
        }
        SetPlayerActing(false);
        isAmbushCurrent = isAmbush;
        isPreparingCombat = true;
        isCombatActive = false;
        preparationTimeRemaining = isAmbush ? Mathf.Min(preparationTime, 1.0f) : preparationTime;
        currentWaveLoot.Clear();
        skillCooldowns.Clear();

        if (playerStats != null)
        {
            playerStats.defendCount = 0;
            playerStats.currentShield = 0;
        }

        if (enemies != null)
        {
            foreach (var e in enemies)
            {
                if (e != null && e.currentHealth > 0)
                {
                    e.hasActedThisRound = false;
                    e.SelectNextIntent();
                }
            }
        }

        if (targetSelector != null)
        {
            targetSelector.AutoSelectTarget(enemies);
        }

        if (turnManager != null)
        {
            turnManager.ResetCombatRounds();
        }

        preparationCoroutine = StartCoroutine(PreparationCountdown(isAmbush));
    }

    private IEnumerator PreparationCountdown(bool isAmbush)
    {
        while (preparationTimeRemaining > 0f)
        {
            preparationTimeRemaining -= Time.deltaTime;
            OnCombatPreparationCountdown?.Invoke(preparationTimeRemaining);
            yield return null;
        }

        preparationTimeRemaining = 0f;
        isPreparingCombat = false;
        isCombatActive = true;
        if (MainMenuUI.Instance == null || !MainMenuUI.Instance.IsOpen)
        {
            Time.timeScale = BattleSpeed;
        }

        OnCombatStarted?.Invoke();
        LogMessage("Trận chiến bắt đầu!");

        if (turnManager != null)
        {
            turnManager.StartRound(isAmbush);
        }
    }

    public bool hasEatenThisTurn { get; private set; } = false;
    public bool hasDefendedThisTurn { get; private set; } = false;
    public EnemyStats currentActingEnemy { get; private set; }

    public bool CanPlayerEatFree()
    {
        return ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.EndlessFeast) && !hasEatenThisTurn;
    }

    #endregion

    #region Turn Management

    public void StartPlayerTurn()
    {
        if (playerActionDelayCoroutine != null)
        {
            StopCoroutine(playerActionDelayCoroutine);
            playerActionDelayCoroutine = null;
        }
        SetPlayerActing(false);

        currentTurn = Turn.Player;
        currentActingEnemy = null;
        hasEatenThisTurn = false;
        hasDefendedThisTurn = false;
        TickWeaponSkillCooldowns();

        if (playerStats != null)
        {
            playerStats.currentAP = playerStats.maxAP;
            playerStats.defendCount = 0;
            playerStats.currentShield = 0;

            // Fullness Tier 3 (Overstuffed) passive effect: digestion heals scaled HP per turn
            if (playerStats.GetCurrentFullnessTier() == PlayerStats.FullnessTier.Overstuffed && playerStats.currentHealth < playerStats.maxHealth)
            {
                int overHeal = playerStats.GetOverstuffedHealAmount();
                playerStats.Heal(overHeal);
                DamagePopupManager.ShowText(playerStats.transform.position + Vector3.up * 1.3f, $"+{overHeal} Máu", new Color(0.35f, 1f, 0.45f), 4.2f);
                LogMessage($"[Độ No: No Căng] Quá trình tiêu hóa hồi phục +{overHeal} Máu!");
            }
        }

        OnTurnChanged?.Invoke(currentTurn);
        LogMessage("Lượt của bạn! Hãy chọn hành động.");
    }

    public void StartEnemyTurn(EnemyStats enemy)
    {
        if (playerActionDelayCoroutine != null)
        {
            StopCoroutine(playerActionDelayCoroutine);
            playerActionDelayCoroutine = null;
        }
        SetPlayerActing(false);

        currentActingEnemy = enemy;

        if (enemy == null || enemy.currentHealth <= 0)
        {
            if (turnManager != null) turnManager.NextTurn();
            return;
        }

        // Defend buff persists until this enemy's next turn starts
        enemy.ResetDefend();
        currentTurn = Turn.Enemy;
        OnTurnChanged?.Invoke(currentTurn);
        LogMessage($"{enemy.enemyData?.enemyName ?? "Kẻ địch"} đang thực hiện lượt...");

        if (enemyTurnCoroutine != null) StopCoroutine(enemyTurnCoroutine);
        enemyTurnCoroutine = StartCoroutine(EnemyTurnRoutine(enemy));
    }

    private IEnumerator EnemyTurnRoutine(EnemyStats enemy)
    {
        yield return GetCachedWait(enemyTurnDelay);

        EnemyData.EnemyIntent actionTaken = EnemyData.EnemyIntent.Attack;
        bool stunnedOrDead = enemy != null && enemy.ProcessTurnStartStatuses();
        if (!stunnedOrDead && enemy != null && enemy.currentHealth > 0 && playerStats != null && playerStats.currentHealth > 0)
        {
            actionTaken = enemy.currentIntent;
            enemy.PerformIntentAction(playerStats);
            string intentName = actionTaken switch
            {
                EnemyData.EnemyIntent.Attack => "Tấn Công",
                EnemyData.EnemyIntent.Defend => "Phòng Thủ",
                EnemyData.EnemyIntent.Buff => "Tăng Lực",
                EnemyData.EnemyIntent.Debuff => "Gây Hại",
                _ => actionTaken.ToString()
            };
            LogMessage($"{enemy.enemyData?.enemyName ?? "Kẻ địch"} sử dụng {intentName}!");
        }
        else if (enemy != null && enemy.currentHealth <= 0)
        {
            CheckAllEnemiesDead();
        }

        // Allow enemy action animation to complete before advancing turn
        EnemyCombatVisual visual = enemy != null ? (enemy.CombatVisual ?? enemy.GetComponent<EnemyCombatVisual>()) : null;
        if (visual != null)
        {
            float maxWait = 1.8f;
            while (visual != null && visual.IsVisualActionActive && maxWait > 0f)
            {
                maxWait -= Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return waitFallbackVisual;
        }

        if (!isCombatActive || playerStats == null || playerStats.currentHealth <= 0 || isVictoryPending)
        {
            yield break;
        }

        // Reduce enemy turn buffs (skip newly applied positive self-buff on the turn it was cast, but always tick debuffs)
        if (enemy != null && enemy.currentHealth > 0)
        {
            enemy.ReduceTurnBuffDuration(skipPositiveBuffs: actionTaken == EnemyData.EnemyIntent.Buff);
        }

        if (turnManager != null)
        {
            turnManager.NextTurn();
        }
    }

    public void EndTurnPlayer()
    {
        if (!isCombatActive || currentTurn != Turn.Player || isPlayerActing || isVictoryPending) return;

        // Reduce player turn-based buff durations
        if (playerStats != null)
        {
            playerStats.ReduceTurnBuffDuration();
        }

        LogMessage("Kết thúc lượt.");
        OnPlayerEndTurnAction?.Invoke();

        if (turnManager != null)
        {
            turnManager.EndPlayerTurn();
        }
    }

    public void StartPlayerActionCooldown(float delay = -1f)
    {
        float actualDelay = delay > 0f ? delay : playerActionDelay;
        if (playerActionDelayCoroutine != null)
        {
            StopCoroutine(playerActionDelayCoroutine);
        }
        playerActionDelayCoroutine = StartCoroutine(PlayerActionDelayRoutine(actualDelay));
    }

    private IEnumerator PlayerActionDelayRoutine(float delay)
    {
        SetPlayerActing(true);
        yield return GetCachedWait(delay);
        SetPlayerActing(false);
        playerActionDelayCoroutine = null;
    }

    private void SetPlayerActing(bool acting)
    {
        if (isPlayerActing != acting)
        {
            isPlayerActing = acting;
            OnPlayerActingChanged?.Invoke(isPlayerActing);
        }
    }

    #endregion

    #region Player Actions

    private int ComputePlayerAttackDamage(EnemyStats target, float multiplier, out bool isCrit)
    {
        int baseAtk = playerStats != null ? playerStats.GetCurrentATK() : 1;
        int curFloor = ProgressionManager.Instance != null ? Mathf.Max(1, ProgressionManager.Instance.currentFloor) : 1;

        if (target != null && ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.SwiftMomentum))
        {
            int speedDiff = Mathf.Clamp(playerStats.GetCurrentSpeed() - target.GetCurrentSpeed(), 0, 6 + (curFloor / 2));
            if (speedDiff > 0) baseAtk += speedDiff;
        }

        int scaledAtk = Mathf.Max(1, Mathf.RoundToInt(baseAtk * Mathf.Max(0.1f, multiplier)));

        isCrit = false;
        int critPct = playerStats != null ? playerStats.GetCritChancePercent() : 0;
        bool hasStarvingCrit = playerStats != null && ProgressionManager.Instance != null
            && ProgressionManager.Instance.HasBlessing(BlessingType.StarvingFury)
            && playerStats.maxHunger > 0 && playerStats.currentHunger <= playerStats.maxHunger * 0.40f;
        int effectiveCrit = hasStarvingCrit ? Mathf.Clamp(critPct + 30, 35, 100) : critPct;
        if (effectiveCrit > 0 && Random.Range(0, 100) < effectiveCrit)
        {
            scaledAtk = Mathf.RoundToInt(scaledAtk * 1.5f);
            isCrit = true;
        }

        return scaledAtk;
    }

    public int GetWeaponSkillCooldown(string skillId)
    {
        if (string.IsNullOrEmpty(skillId)) return 0;
        return skillCooldowns.TryGetValue(skillId, out int cd) ? Mathf.Max(0, cd) : 0;
    }

    private void TickWeaponSkillCooldowns()
    {
        if (skillCooldowns.Count == 0) return;
        var keys = new List<string>(skillCooldowns.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            string k = keys[i];
            if (skillCooldowns[k] > 1) skillCooldowns[k]--;
            else skillCooldowns.Remove(k);
        }
    }

    public bool IsBossEncounter()
    {
        if (DungeonTopDownManager.Instance != null && DungeonTopDownManager.Instance.ActiveCombatIsBoss)
            return true;
        if (enemies != null)
        {
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && enemies[i].currentHealth > 0 && enemies[i] is Boss)
                    return true;
            }
        }
        return false;
    }

    public bool CanUseWeaponSkill(WeaponSkillDefinition skill)
    {
        if (skill == null || !isCombatActive || currentTurn != Turn.Player || isPlayerActing || isVictoryPending)
            return false;
        if (playerStats == null || playerStats.currentHealth <= 0) return false;
        if (playerStats.currentAP < Mathf.Max(1, skill.apCost)) return false;
        return GetWeaponSkillCooldown(skill.skillId) == 0;
    }

    public void PlayerUseWeaponSkill(int skillIndex)
    {
        if (!isCombatActive || currentTurn != Turn.Player || isPlayerActing || isVictoryPending) return;
        WeaponData weapon = PlayerEquipmentManager.GetEquippedWeapon();
        if (weapon == null || weapon.skills == null || skillIndex < 0 || skillIndex >= weapon.skills.Length) return;

        WeaponSkillDefinition skill = weapon.skills[skillIndex];
        if (!CanUseWeaponSkill(skill)) return;

        bool isAoE = skill.effectType == WeaponSkillEffect.AreaOfEffect;
        EnemyStats primaryTarget = null;
        if (!isAoE)
        {
            if (targetSelector == null || targetSelector.selectedEnemy == null || targetSelector.selectedEnemy.currentHealth <= 0)
            {
                targetSelector?.AutoSelectTarget(enemies);
            }
            primaryTarget = targetSelector != null ? targetSelector.selectedEnemy : null;
            if (primaryTarget == null || primaryTarget.currentHealth <= 0)
            {
                LogMessage("Chưa chọn mục tiêu!");
                return;
            }
        }

        StartPlayerActionCooldown(0.55f);
        playerStats.currentAP -= Mathf.Max(1, skill.apCost);
        if (!string.IsNullOrEmpty(skill.skillId) && skill.cooldownTurns > 0)
        {
            skillCooldowns[skill.skillId] = skill.cooldownTurns;
        }

        int totalDealt = 0;
        bool anyCrit = false;

        if (isAoE && enemies != null)
        {
            // The lunge animation shows the hit on the selected enemy; the others show theirs right away
            if (targetSelector != null)
            {
                if (targetSelector.selectedEnemy == null || targetSelector.selectedEnemy.currentHealth <= 0)
                {
                    targetSelector.AutoSelectTarget(enemies);
                }
                primaryTarget = targetSelector.selectedEnemy;
            }
            int primaryDealt = 0;
            bool primaryCrit = false;

            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyStats enemy = enemies[i];
                if (enemy == null || enemy.currentHealth <= 0) continue;
                int raw = ComputePlayerAttackDamage(enemy, skill.damageMultiplier, out bool crit);
                if (crit) anyCrit = true;
                int dealt = enemy.TakeDamage(raw, showFeedback: false);
                totalDealt += dealt;
                if (enemy == primaryTarget)
                {
                    primaryDealt = dealt;
                    primaryCrit = crit;
                }
                else
                {
                    enemy.TriggerDamageFeedback(dealt, crit);
                }
                if (enemy.currentHealth > 0 && skill.effectType != WeaponSkillEffect.AreaOfEffect)
                {
                    enemy.ApplySkillStatus(skill.effectType, skill.effectValue, skill.effectDuration);
                }
            }
            OnPlayerAttackAction?.Invoke(primaryTarget, primaryDealt, primaryCrit);
        }
        else if (primaryTarget != null)
        {
            int raw = ComputePlayerAttackDamage(primaryTarget, skill.damageMultiplier, out anyCrit);
            int dealt = primaryTarget.TakeDamage(raw, showFeedback: false);
            totalDealt = dealt;
            OnPlayerAttackAction?.Invoke(primaryTarget, dealt, anyCrit);

            if (primaryTarget.currentHealth > 0)
            {
                primaryTarget.ApplySkillStatus(skill.effectType, skill.effectValue, skill.effectDuration);
            }
            else
            {
                targetSelector?.SelectNextLivingEnemy(primaryTarget);
            }
        }

        if (skill.effectType == WeaponSkillEffect.Lifesteal && totalDealt > 0 && playerStats != null)
        {
            int healAmt = Mathf.Max(1, Mathf.RoundToInt(totalDealt * (Mathf.Max(1, skill.effectValue) / 100f)));
            playerStats.Heal(healAmt);
            LogMessage($"[{skill.skillName}] Hồi {healAmt} Máu!");
        }

        AudioManager.Instance?.PlayAttackSFX(anyCrit || totalDealt >= 20);
        LogMessage($"Dùng kỹ năng [{skill.skillName}], gây tổng {totalDealt} sát thương{(anyCrit ? " (CHÍ MẠNG!)" : "")}!");
        CheckAllEnemiesDead();
    }

    // Flee chance: base value, plus/minus a step per point of speed difference with the fastest living enemy
    private const float FleeBaseChance = 0.60f;
    private const float FleeChancePerSpeed = 0.05f;
    private const float FleeMinChance = 0.25f;
    private const float FleeMaxChance = 0.95f;

    public float GetFleeChance()
    {
        if (playerStats == null) return FleeBaseChance;

        int fastestEnemy = 0;
        for (int i = 0; enemies != null && i < enemies.Length; i++)
        {
            if (enemies[i] != null && enemies[i].currentHealth > 0)
            {
                fastestEnemy = Mathf.Max(fastestEnemy, enemies[i].GetCurrentSpeed());
            }
        }

        float chance = FleeBaseChance + (playerStats.GetCurrentSpeed() - fastestEnemy) * FleeChancePerSpeed;
        return Mathf.Clamp(chance, FleeMinChance, FleeMaxChance);
    }

    public void PlayerFlee()
    {
        if (!isCombatActive || currentTurn != Turn.Player || isPlayerActing || isVictoryPending) return;
        if (IsBossEncounter())
        {
            if (playerStats != null)
            {
                DamagePopupManager.ShowText(playerStats.transform.position + Vector3.up * 1.4f, "Không thể rút lui trước Thủ Lĩnh!", new Color(1f, 0.45f, 0.35f), 4.2f);
            }
            LogMessage("Không thể rút lui khỏi trận đánh Thủ Lĩnh!");
            return;
        }

        if (Random.value > GetFleeChance())
        {
            if (playerStats != null)
            {
                DamagePopupManager.ShowText(playerStats.transform.position + Vector3.up * 1.4f, "Rút lui thất bại!", new Color(1f, 0.45f, 0.35f), 4.2f);
            }
            LogMessage("Rút lui thất bại, bạn mất lượt!");
            EndTurnPlayer();
            return;
        }

        Time.timeScale = 1.0f;
        isCombatActive = false;
        isPreparingCombat = false;
        if (preparationCoroutine != null) { StopCoroutine(preparationCoroutine); preparationCoroutine = null; }
        if (enemyTurnCoroutine != null) { StopCoroutine(enemyTurnCoroutine); enemyTurnCoroutine = null; }
        if (playerActionDelayCoroutine != null) { StopCoroutine(playerActionDelayCoroutine); playerActionDelayCoroutine = null; }
        if (victoryCoroutine != null) { StopCoroutine(victoryCoroutine); victoryCoroutine = null; }
        SetPlayerActing(false);
        currentWaveLoot.Clear();
        skillCooldowns.Clear();

        playerStats?.OnCombatComplete();
        OnCombatEnded?.Invoke();

        if (isTopDownMapCombat)
        {
            OnTopDownCombatFled?.Invoke();
        }
        else
        {
            ProgressionManager.Instance?.RetreatRun();
        }
    }

    public void PlayerAttack()
    {
        if (!isCombatActive || currentTurn != Turn.Player || isPlayerActing || isVictoryPending) return;
        if (playerStats == null || playerStats.currentAP <= 0) return;

        if (targetSelector == null || targetSelector.selectedEnemy == null || targetSelector.selectedEnemy.currentHealth <= 0)
        {
            if (targetSelector != null) targetSelector.AutoSelectTarget(enemies);
            if (targetSelector == null || targetSelector.selectedEnemy == null || targetSelector.selectedEnemy.currentHealth <= 0)
            {
                LogMessage("Chưa chọn mục tiêu!");
                return;
            }
        }

        EnemyStats target = targetSelector.selectedEnemy;
        if (target.currentHealth <= 0)
        {
            if (targetSelector != null) targetSelector.SelectNextLivingEnemy(target);
            target = targetSelector != null ? targetSelector.selectedEnemy : null;
            if (target == null || target.currentHealth <= 0)
            {
                LogMessage("Mục tiêu đã bị tiêu diệt!");
                return;
            }
        }

        StartPlayerActionCooldown(0.48f);

        int curFloor = ProgressionManager.Instance != null ? Mathf.Max(1, ProgressionManager.Instance.currentFloor) : 1;
        int atk = ComputePlayerAttackDamage(target, 1f, out bool isCrit);

        int dealtDamage = target.TakeDamage(atk, showFeedback: false);
        playerStats.currentAP--;
        OnPlayerAttackAction?.Invoke(target, dealtDamage, isCrit);
        AudioManager.Instance?.PlayAttackSFX(isCrit || atk >= 20);

        string critLabel = isCrit ? " (CHÍ MẠNG!)" : "";
        LogMessage($"Bạn đã tấn công {target.enemyData?.enemyName ?? "kẻ địch"}, gây {dealtDamage} sát thương{critLabel}!");

        // Blessing: Bitter Decay - Reduces 1 DEF and inflicts floor-scaled direct poison damage
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.BitterDecay) && target.currentHealth > 0)
        {
            target.ReduceDEF(1);
            int basePoison = 3 + (curFloor / 3);
            int poisonDmg = target.TakeDamage(basePoison, showFeedback: true, ignoreDefense: true);
            LogMessage($"[Phước Lành: Rữa Mục] Giảm 1 Thủ và gây {poisonDmg} sát thương độc lên {target.enemyData?.enemyName ?? "quái vật"}!");
            if (VFXManager.Instance != null)
            {
                VFXManager.Instance.PlayAttackAnimationByDamage(target.transform.position, poisonDmg, false, isPoison: true);
            }
        }

        if (target.currentHealth <= 0)
        {
            if (targetSelector != null) targetSelector.SelectNextLivingEnemy(target);
        }

        CheckAllEnemiesDead();
    }

    public void PlayerDefend()
    {
        if (!isCombatActive || currentTurn != Turn.Player || isPlayerActing || isVictoryPending) return;
        if (playerStats == null || playerStats.currentAP <= 0) return;

        StartPlayerActionCooldown();

        bool hasBastion = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.BastionStrike);
        bool isFirstDefend = !hasDefendedThisTurn;
        hasDefendedThisTurn = true;

        playerStats.Defend();
        playerStats.currentAP--;

        // Blessing: Bastion Strike - First defend in a turn restores 1 AP
        if (hasBastion && isFirstDefend)
        {
            playerStats.currentAP = Mathf.Min(playerStats.maxAP, playerStats.currentAP + 1);
            LogMessage("[Phước Lành: Pháo Đài] Lần thủ đầu tiên hồi lại +1 AP!");
        }

        int shieldGain = playerStats.GetEffectiveDefendShield();
        LogMessage($"Bạn vào thế phòng thủ! (+{shieldGain} giáp mỗi cộng dồn, hiện có {playerStats.currentShield} giáp)");
        OnPlayerDefendAction?.Invoke();
        AudioManager.Instance?.PlayDefendSFX();
    }

    public void PlayerEat(ItemData food)
    {
        if (playerStats == null || food == null || isPlayerActing || isVictoryPending) return;

        bool isAtEntrance = WaveManager.Instance != null && WaveManager.Instance.isAtEntrance;

        if (!isAtEntrance && (!isCombatActive || currentTurn != Turn.Player)) return;

        bool isFreeEat = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.EndlessFeast) && !hasEatenThisTurn;

        if (!isAtEntrance && !isFreeEat && playerStats.currentAP <= 0)
        {
            LogMessage("Không đủ điểm AP để ăn!");
            return;
        }

        // Attempt to eat the food item
        if (!playerStats.Eat(food))
        {
            if (playerStats.itemContainer != null && !playerStats.itemContainer.HasItem(food))
            {
                LogMessage("Không tìm thấy vật phẩm trong túi!");
            }
            else if (playerStats.currentHunger >= playerStats.maxHunger && playerStats.currentHealth >= playerStats.maxHealth)
            {
                LogMessage("Máu và độ no đều đã đầy, không cần ăn!");
            }
            return;
        }

        StartPlayerActionCooldown();
        AudioManager.Instance?.PlayEatHealSFX();

        hasEatenThisTurn = true;

        if (isFreeEat)
        {
            LogMessage($"[Phước Lành: Tiệc Vô Tận] Ăn {food.itemName} mà không tốn AP!");
        }
        else if (!isAtEntrance)
        {
            playerStats.currentAP--;
        }

        if (food is FoodData foodData && foodData.foodBuff != null && foodData.foodBuff.Length > 0)
        {
            List<string> bLogs = new();
            bool hasFeast = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.EndlessFeast);
            for (int i = 0; i < foodData.foodBuff.Length; i++)
            {
                var fb = foodData.foodBuff[i];
                if (fb != null && fb.buffs != null)
                {
                    string stat = CombatUI.GetBuffStatLabel(fb.buffs);
                    int dur = hasFeast ? fb.buffDuration * 2 : fb.buffDuration;
                    string durUnit = fb.buffDurationType switch
                    {
                        FoodData.BuffDurationType.Turn => "lượt",
                        FoodData.BuffDurationType.Combat => "trận",
                        FoodData.BuffDurationType.Floor => "tầng",
                        _ => fb.buffDurationType.ToString()
                    };
                    string sign = fb.buffValue > 0 ? "+" : "";
                    bLogs.Add($"{sign}{fb.buffValue} {stat} ({dur} {durUnit})");
                }
            }
            if (bLogs.Count > 0)
            {
                LogMessage($"Bạn đã ăn {food.itemName}! (Hiệu ứng: {string.Join(", ", bLogs)})");
                OnPlayerEatAction?.Invoke(food);
                return;
            }
        }

        LogMessage($"Bạn đã ăn {food.itemName}!");
        OnPlayerEatAction?.Invoke(food);
    }

    /// <summary>
    /// Reflects damage back to monsters when player has Gluttonous Aegis blessing
    /// </summary>
    public void ReflectDamageToCurrentEnemy(int reflectedDamage)
    {
        if (reflectedDamage <= 0 || enemies == null || !isCombatActive) return;
        if (playerStats != null && playerStats.currentHealth <= 0) return;

        EnemyStats target = currentActingEnemy != null && currentActingEnemy.currentHealth > 0
            ? currentActingEnemy
            : null;

        if (target != null)
        {
            int reflectDmg = target.TakeDamage(reflectedDamage);
            LogMessage($"[Phước Lành: Khiên Phàm Ăn] Phản lại {reflectDmg} sát thương lên {target.enemyData?.enemyName ?? "kẻ địch"}!");
            CheckAllEnemiesDead();
        }
    }

    #endregion

    #region Enemy Death & Victory

    private void HandleEnemyDeath(EnemyStats deadEnemy)
    {
        if (deadEnemy == null) return;

        LogMessage($"{deadEnemy.enemyData?.enemyName ?? "Quái vật"} đã bị tiêu diệt!");

        // Drop loot - collect into currentWaveLoot for player to loot via UI upon victory
        List<ItemSlot> drops = deadEnemy.GetLootDrops();
        if ((drops == null || drops.Count == 0) && deadEnemy.enemyData != null && deadEnemy.enemyData.lootDrops != null && deadEnemy.enemyData.lootDrops.Length > 0)
        {
            int curFloor = ProgressionManager.Instance != null ? Mathf.Max(1, ProgressionManager.Instance.currentFloor) : 1;
            bool isBossUnit = deadEnemy is Boss;
            // For regular mobs, only trigger a modest 35% pity drop for non-seed materials to prevent loot inflation
            if (isBossUnit || Random.value <= 0.35f)
            {
                for (int i = 0; i < deadEnemy.enemyData.lootDrops.Length; i++)
                {
                    var fallback = deadEnemy.enemyData.lootDrops[i];
                    if (fallback == null || fallback.item == null) continue;
                    bool isSeed = fallback.item.itemType == ItemData.ItemType.Seed
                               || fallback.item.name.IndexOf("seed", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isSeed && curFloor < ProgressionManager.GetSeedMinFloor(fallback.item)) continue;
                    if (!isBossUnit && isSeed) continue;

                    drops = new List<ItemSlot> { new ItemSlot { itemData = fallback.item, amount = 1 } };
                    break;
                }
            }
        }

        if (drops != null)
        {
            for (int i = 0; i < drops.Count; i++)
            {
                if (drops[i] != null && drops[i].itemData != null && drops[i].amount > 0)
                {
                    bool stacked = false;
                    for (int s = 0; s < currentWaveLoot.Count; s++)
                    {
                        if (currentWaveLoot[s] != null && ItemContainer.IsItemMatch(currentWaveLoot[s].itemData, drops[i].itemData))
                        {
                            currentWaveLoot[s].amount += drops[i].amount;
                            stacked = true;
                            break;
                        }
                    }
                    if (!stacked)
                    {
                        currentWaveLoot.Add(new ItemSlot { itemData = drops[i].itemData, amount = drops[i].amount });
                    }

                    LogMessage($"Rơi vật phẩm: {drops[i].itemData.itemName} x{drops[i].amount}");
                }
            }
        }

        if (targetSelector != null && targetSelector.selectedEnemy == deadEnemy)
        {
            targetSelector.SelectNextLivingEnemy(deadEnemy);
        }

        CheckAllEnemiesDead();
    }

    private void CheckAllEnemiesDead()
    {
        if (!isCombatActive || victoryCoroutine != null || enemies == null) return;

        bool anyAlive = false;
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && enemies[i].currentHealth > 0)
            {
                anyAlive = true;
                break;
            }
        }

        if (!anyAlive)
        {
            if (CombatJuice.Instance != null)
            {
                CombatJuice.Instance.PlayFinisherSlowMo(0.5f, 0.18f);
            }
            victoryCoroutine = StartCoroutine(DelayedVictoryRoutine());
        }
    }

    private IEnumerator DelayedVictoryRoutine()
    {
        // Lock player actions while waiting for monsters to fade
        if (playerActionDelayCoroutine != null)
        {
            StopCoroutine(playerActionDelayCoroutine);
            playerActionDelayCoroutine = null;
        }
        SetPlayerActing(true);

        if (enemyTurnCoroutine != null)
        {
            StopCoroutine(enemyTurnCoroutine);
            enemyTurnCoroutine = null;
        }

        if (victoryDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(victoryDelay);
        }

        victoryCoroutine = null;
        EndCombat(victory: true);
    }

    private void EndCombat(bool victory)
    {
        if (!isCombatActive && !isPreparingCombat) return;

        Time.timeScale = 1.0f;
        isCombatActive = false;
        isPreparingCombat = false;

        if (preparationCoroutine != null)
        {
            StopCoroutine(preparationCoroutine);
            preparationCoroutine = null;
        }
        if (enemyTurnCoroutine != null)
        {
            StopCoroutine(enemyTurnCoroutine);
            enemyTurnCoroutine = null;
        }
        if (victoryCoroutine != null)
        {
            StopCoroutine(victoryCoroutine);
            victoryCoroutine = null;
        }
        if (playerActionDelayCoroutine != null)
        {
            StopCoroutine(playerActionDelayCoroutine);
            playerActionDelayCoroutine = null;
        }
        SetPlayerActing(false);

        if (playerStats != null)
        {
            playerStats.OnCombatComplete();
        }

        OnCombatEnded?.Invoke();
        if (victory)
        {
            AudioManager.Instance?.PlayVictoryJingle();
        }
        else if (playerStats != null && playerStats.currentHealth > 0)
        {
            AudioManager.Instance?.PlayDefeatJingle();
        }

        if (victory)
        {
            LogMessage("Chiến thắng! Tất cả quái vật đã bị tiêu diệt.");
            TutorialManager.Instance?.NotifyCombatFinished();

            WaveManager waveManager = WaveManager.Instance != null ? WaveManager.Instance : FindFirstObjectByType<WaveManager>();
            int waveIdx = waveManager != null ? waveManager.GetCurrentWaveIndex() : 0;

            // Player manually collects items into inventory rather than automatic collection
            ItemContainer backpack = playerStats != null ? playerStats.itemContainer : null;
            if (backpack == null && playerStats != null)
            {
                playerStats.ResolveItemContainer();
                backpack = playerStats.itemContainer;
            }
            if (backpack == null)
            {
                InventoryPanel invPanel = InventoryPanel.Instance != null ? InventoryPanel.Instance : FindFirstObjectByType<InventoryPanel>(FindObjectsInactive.Include);
                if (invPanel != null && invPanel.ItemContainer != null) backpack = invPanel.ItemContainer;
            }
            if (backpack == null)
            {
                ItemContainer[] containers = GameAssetHelper.LoadAll<ItemContainer>();
                for (int i = 0; i < containers.Length; i++)
                {
                    if (containers[i] != null && !containers[i].name.ToLower().Contains("chest") && !containers[i].name.ToLower().Contains("loot"))
                    {
                        backpack = containers[i];
                        break;
                    }
                }
            }

            bool wasAmbush = isAmbushCurrent;
            isAmbushCurrent = false;

            System.Action onLootFinished = () =>
            {
                if (currentWaveLoot != null) currentWaveLoot.Clear();

                if (isTopDownMapCombat)
                {
                    OnTopDownCombatResolved?.Invoke(true);
                    return;
                }

                if (waveManager != null && wasAmbush)
                {
                    waveManager.HandlePostAmbushCamp();
                }
                else if (waveManager != null)
                {
                    waveManager.Continue();
                }
            };

            LootUI lootUI = LootUI.EnsureInstance();
            if (lootUI != null && backpack != null)
            {
                if (CombatUI.Instance != null && CombatUI.Instance.rewardPanel != null)
                {
                    CombatUI.Instance.rewardPanel.SetActive(false);
                }

                List<ItemSlot> lootToPass = currentWaveLoot != null ? new(currentWaveLoot) : new();
                if (currentWaveLoot != null) currentWaveLoot.Clear();

                lootUI.Open(lootToPass, backpack, onLootFinished);
            }
            else
            {
                if (currentWaveLoot != null) currentWaveLoot.Clear();

                if (isTopDownMapCombat)
                {
                    OnTopDownCombatResolved?.Invoke(true);
                    return;
                }

                if (waveManager != null && wasAmbush)
                {
                    waveManager.HandlePostAmbushCamp();
                }
                else if (CombatUI.Instance != null && CombatUI.Instance.rewardPanel != null)
                {
                    CombatUI.Instance.ShowWaveVictoryScreen(waveIdx, null);
                }
                else if (waveManager != null)
                {
                    waveManager.Continue();
                }
            }
        }
        else
        {
            LogMessage("Thất bại...");
            if (isTopDownMapCombat)
            {
                OnTopDownCombatResolved?.Invoke(false);
            }
        }
    }

    #endregion

    #region Utility

    public void LogMessage(string message)
    {
        Debug.Log($"[CombatManager] {message}");
        OnCombatLog?.Invoke(message);
    }

    #endregion
}
