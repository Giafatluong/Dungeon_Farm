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
    public event System.Action<EnemyStats, int> OnPlayerAttackAction;
    public event System.Action OnPlayerDefendAction;
    public event System.Action<ItemData> OnPlayerEatAction;
    public event System.Action OnPlayerEndTurnAction;
    public event System.Action<bool> OnPlayerActingChanged;
    #endregion

    public bool isPlayerActing { get; private set; } = false;
    public bool isVictoryPending => victoryCoroutine != null;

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
                LogMessage($"[Độ No: Bội Thực] Quá trình tiêu hóa hồi phục +{overHeal} Máu!");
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
        if (enemy != null && enemy.currentHealth > 0 && playerStats != null && playerStats.currentHealth > 0)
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

        int atk = playerStats.GetCurrentATK();
        int curFloor = ProgressionManager.Instance != null ? Mathf.Max(1, ProgressionManager.Instance.currentFloor) : 1;

        // Blessing: Swift Momentum - Deals extra damage when speed is higher than enemy (capped cleanly per floor)
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.SwiftMomentum))
        {
            int speedDiff = Mathf.Clamp(playerStats.GetCurrentSpeed() - target.GetCurrentSpeed(), 0, 6 + (curFloor / 2));
            if (speedDiff > 0)
            {
                atk += speedDiff;
                DamagePopupManager.ShowText(target.transform.position + Vector3.up * 1.5f, $"+{speedDiff} Xung Kích!", new Color(0.2f, 1f, 0.5f), 4.5f);
            }
        }

        // Blessing: Starving Fury - 1.5x crit damage when hunger <= 40%
        bool isHungerCrit = false;
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.StarvingFury)
            && playerStats.maxHunger > 0 && playerStats.currentHunger <= playerStats.maxHunger * 0.40f)
        {
            if (Random.value < 0.35f)
            {
                atk = Mathf.RoundToInt(atk * 1.5f);
                isHungerCrit = true;
                DamagePopupManager.ShowText(target.transform.position + Vector3.up * 1.6f, "CHÍ MẠNG ĐÓI KHÁT!", Color.red, 5f);
            }
        }

        int dealtDamage = target.TakeDamage(atk, showFeedback: false);
        playerStats.currentAP--;
        OnPlayerAttackAction?.Invoke(target, dealtDamage);
        AudioManager.Instance?.PlayAttackSFX(isHungerCrit || atk >= 20);

        LogMessage($"Bạn đã tấn công {target.enemyData?.enemyName ?? "kẻ địch"}, gây {dealtDamage} sát thương!");

        // Blessing: Bitter Decay - Reduces 1 DEF and inflicts floor-scaled direct poison damage
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.BitterDecay) && target.currentHealth > 0)
        {
            target.ReduceDEF(1);
            int basePoison = 3 + (curFloor / 3);
            int poisonDmg = target.TakeDamage(basePoison, showFeedback: true, ignoreDefense: true);
            DamagePopupManager.ShowText(target.transform.position + Vector3.up * 1.2f, $"Độc Ăn Mòn! -{poisonDmg} Máu", new Color(0.6f, 0.3f, 0.9f), 4.5f);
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
            DamagePopupManager.ShowText(playerStats.transform.position + Vector3.up * 1.5f, "+1 Thể Lực", new Color(1f, 0.8f, 0.2f), 4.5f);
            LogMessage("[Phước Lành: Pháo Đài] Lần thủ đầu tiên hồi lại +1 Thể lực!");
        }

        int shieldGain = playerStats.GetEffectiveDefendShield();
        DamagePopupManager.ShowText(playerStats.transform.position + Vector3.up * 1.1f, $"+{shieldGain} Giáp", new Color(0.4f, 0.75f, 1f), 4.6f);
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
                DamagePopupManager.ShowText(playerStats.transform.position + Vector3.up * 1.3f, "ĐẦY MÁU & ĐỘ NO!", Color.yellow, 4.5f);
            }
            return;
        }

        StartPlayerActionCooldown();
        AudioManager.Instance?.PlayEatHealSFX();

        hasEatenThisTurn = true;

        if (isFreeEat)
        {
            DamagePopupManager.ShowText(playerStats.transform.position + Vector3.up * 1.4f, "Đại Tiệc: 0 AP!", new Color(1f, 0.5f, 0.8f), 4.5f);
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
            DamagePopupManager.ShowText(target.transform.position + Vector3.up * 1.3f, $"Phản Đòn {reflectDmg} ST!", new Color(0.9f, 0.8f, 0.2f), 4.5f);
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
