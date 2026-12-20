using System.Collections.Generic;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 50;
    public int currentHealth = 50;

    [Header("Combat Stats")]
    public int ATK = 9;
    public int DEF = 2;
    public int speed = 14;
    public int defendCount;
    public int currentShield;
    public int defendValue = 8;

    [Header("Action Point")]
    public int maxAP = 3;
    public int currentAP = 3;

    [Header("Hunger")]
    public int maxHunger = 100;
    public int currentHunger = 100;

    [Header("Stamina")]
    public int maxStamina = 100;
    public int currentStamina = 100;

    [Header("Watering Can")]
    public int maxWater = 20;
    public int currentWater = 0;

    public event System.Action<int, int> OnStaminaChanged;
    public event System.Action<int, int> OnWaterChanged;

    [Header("Buffs")]
    public List<ActiveBuff> activeBuffs = new List<ActiveBuff>();

    public enum FullnessTier
    {
        Hungry,      // Mốc 1 (< 30%): Debuff thuần (-2 ATK, -3 Speed)
        Satiated,    // Mốc 2 (30% - 79%): Buff thuần (+2 ATK, +1 DEF, +2 Speed)
        Overstuffed  // Mốc 3 (>= 80%): Vừa Buff (+3 DEF, +2 HP hồi phục) vừa Debuff (-2 Speed, -1 ATK)
    }

    public event System.Action<FullnessTier> OnFullnessTierChanged;
    private FullnessTier lastAnnouncedTier = FullnessTier.Satiated;

    public ItemContainer itemContainer;
    public HealthBar healthBar;

    public event System.Action OnPlayerDeath;
    public event System.Action<int> OnPlayerDamaged;
    public event System.Action<int> OnPlayerHealed;
    public event System.Action OnPlayerDefended;

    private int baseMaxHealth;
    private int baseATK;
    private int baseDEF;
    private int baseSpeed;

    public static PlayerStats Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        Instance = this;
        baseMaxHealth = maxHealth;
        baseATK = ATK;
        baseDEF = DEF;
        baseSpeed = speed;

        maxStamina = Mathf.Max(1, PlayerPrefs.GetInt("Player_MaxStamina", maxStamina));
        currentStamina = Mathf.Clamp(PlayerPrefs.GetInt("Player_CurrentStamina", maxStamina), 0, maxStamina);
        maxWater = Mathf.Max(1, PlayerPrefs.GetInt("Player_MaxWater", maxWater));
        currentWater = Mathf.Clamp(PlayerPrefs.GetInt("Player_CurrentWater", currentWater), 0, maxWater);

        ResolveItemContainer();
    }

    public void ResolveItemContainer()
    {
        if (itemContainer != null) return;

        ItemContainer[] containers = GameAssetHelper.LoadAll<ItemContainer>();
        for (int i = 0; i < containers.Length; i++)
        {
            if (containers[i] != null && !containers[i].name.ToLower().Contains("chest"))
            {
                itemContainer = containers[i];
                break;
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.OnProgressionChanged += RefreshStatsFromProgression;
        }
    }

    private void OnDisable()
    {
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.OnProgressionChanged -= RefreshStatsFromProgression;
        }
    }

    public void RefreshStatsFromProgression()
    {
        if (baseMaxHealth <= 0 && maxHealth > 0) baseMaxHealth = maxHealth;
        if (baseATK <= 0 && ATK > 0) baseATK = ATK;
        if (baseDEF <= 0 && DEF > 0) baseDEF = DEF;
        if (baseSpeed <= 0 && speed > 0) baseSpeed = speed;

        int permHP = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentMaxHP : 0;
        int permATK = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentATK : 0;
        int permDEF = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentDEF : 0;
        int permSpeed = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentSpeed : 0;

        maxHealth = baseMaxHealth + permHP;
        ATK = baseATK + permATK;
        DEF = baseDEF + permDEF;
        speed = baseSpeed + permSpeed;

        if (healthBar != null)
        {
            healthBar.SetHealthBar(currentHealth, maxHealth);
        }
    }

    private void Start()
    {
        RefreshStatsFromProgression();
        LoadBackpack();
        currentHealth = maxHealth;
        currentAP = maxAP;

        // When at Base or outside Dungeon, clear all temporary buffs and keep full hunger;
        // inside Dungeon, start at 78% Hunger (prime Satiated tier) to avoid accidental Overstuffed debuff on Stage 1
        UnityEngine.SceneManagement.Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        bool isBaseScene = activeScene.IsValid() && (activeScene.name == "Base" || activeScene.name.Contains("Base"));
        if (isBaseScene)
        {
            currentHunger = maxHunger;
            ClearTemporaryBuffs();
        }
        else
        {
            currentHunger = Mathf.Clamp(Mathf.RoundToInt(maxHunger * 0.78f), 1, maxHunger);
        }
        lastAnnouncedTier = GetCurrentFullnessTier();

        if (healthBar != null && !healthBar.gameObject.scene.IsValid())
        {
            healthBar = null;
        }

        if (healthBar != null)
        {
            healthBar.SetHealthBar(currentHealth, maxHealth);
        }
    }

    #region Backpack Persistence
    public void SaveBackpack(bool flush = true)
    {
        ResolveItemContainer();
        if (itemContainer != null)
        {
            ItemContainerPersistence.SaveContainer(itemContainer, ItemContainerPersistence.BackpackKeyPrefix, flush);
        }
    }

    public void LoadBackpack()
    {
        ResolveItemContainer();
        StarterToolsBootstrap.EnsureStarterToolsRegistered();
        if (itemContainer != null && ItemContainerPersistence.HasSavedContainer(ItemContainerPersistence.BackpackKeyPrefix))
        {
            ItemContainerPersistence.LoadContainer(itemContainer, ItemContainerPersistence.BackpackKeyPrefix);
        }
        StarterToolsBootstrap.EnsureStarterToolsInBackpack();
    }
    #endregion

    #region PlayerAction

    public bool Eat(ItemData item)
    {
        if (item == null) return false;
        ResolveItemContainer();

        bool hasRawVitality = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.RawVitality);
        bool hasEndlessFeast = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.EndlessFeast);
        bool isTutorialActive = CombatTutorialGuide.Instance != null && CombatTutorialGuide.Instance.IsTutorialActive;

        FoodData food = item as FoodData;

        // If raw produce or unprocessed food
        if (food == null)
        {
            if (item.itemType == ItemData.ItemType.Produce || item.itemType == ItemData.ItemType.Food)
            {
                if (itemContainer != null && !itemContainer.HasItem(item))
                {
                    Debug.Log("Crop not found in container");
                    return false;
                }

                if (!isTutorialActive && currentHunger >= maxHunger && currentHealth >= maxHealth && currentStamina >= maxStamina)
                {
                    Debug.Log("Hunger, health, and stamina are full, cannot eat more");
                    return false;
                }

                int hungerGain = hasRawVitality ? 22 : 15;
                int healGain = hasRawVitality ? (12 + Mathf.RoundToInt(maxHealth * 0.08f)) : 6;
                int staminaGain = Mathf.Max(5, hungerGain / 2);

                AddHunger(hungerGain);
                Heal(healGain);
                RestoreStamina(staminaGain);
                if (itemContainer != null)
                {
                    itemContainer.RemoveItem(item, 1);
                    SaveBackpack(false);
                }
                string bonusMsg = hasRawVitality ? $"Nông Sản Tươi! +{healGain} Máu, +{hungerGain} Độ No, +{staminaGain} Thể Lực" : $"+{healGain} Máu, +{hungerGain} Độ No, +{staminaGain} Thể Lực";
                DamagePopupManager.ShowText(transform.position + Vector3.up * 1.1f, bonusMsg, new Color(0.4f, 0.9f, 0.3f), 4.5f);
                Debug.Log($"Ate produce/item {item.itemName} (+{healGain} HP, +{hungerGain} Hunger)!");
                return true;
            }

            Debug.Log("Item is not food");
            return false;
        }

        if (itemContainer != null && !itemContainer.HasItem(food))
        {
            Debug.Log("Food not found in container");
            return false;
        }

        bool hasBuffs = (food.foodBuff != null && food.foodBuff.Length > 0);
        if (!isTutorialActive && currentHunger >= maxHunger && currentHealth >= maxHealth && currentStamina >= maxStamina && !hasBuffs)
        {
            Debug.Log("Hunger, health, and stamina are full, and food has no buffs");
            return false;
        }

        if (food.foodBuff != null && food.foodBuff.Length > 0)
        {
            for (int i = 0; i < food.foodBuff.Length; i++)
            {
                if (food.foodBuff[i] != null && food.foodBuff[i].buffs != null)
                {
                    int duration = food.foodBuff[i].buffDuration;
                    if (hasEndlessFeast)
                    {
                        duration *= 2;
                    }

                    AddBuff(
                        food.foodBuff[i].buffs,
                        food.foodBuff[i].buffValue,
                        duration,
                        food.foodBuff[i].buffDurationType
                    );
                }
            }
        }

        AddHunger(food.hungerValue);
        Heal(food.healthValue);
        int foodStaminaGain = Mathf.Max(10, (food.hungerValue + food.healthValue) / 2);
        RestoreStamina(foodStaminaGain);
        if (itemContainer != null)
        {
            itemContainer.RemoveItem(food, 1);
            SaveBackpack(false);
        }

        Debug.Log("Ate: " + food.itemName);
        return true;
    }

    public int GetEffectiveDefendShield()
    {
        return defendValue + Mathf.FloorToInt(GetCurrentDEF() * 0.5f);
    }

    public int GetOverstuffedHealAmount()
    {
        return Mathf.Max(2, Mathf.RoundToInt(maxHealth * 0.04f));
    }

    public int GetStarvationDamage()
    {
        return Mathf.Clamp(Mathf.RoundToInt(maxHealth * 0.10f), 5, 16);
    }

    public void Defend()
    {
        defendCount++;
        currentShield += GetEffectiveDefendShield();
        OnPlayerDefended?.Invoke();
    }

    #endregion

    #region Fullness Tiers & Mechanics

    public FullnessTier GetCurrentFullnessTier()
    {
        if (maxHunger <= 0) return FullnessTier.Satiated;
        float ratio = (float)currentHunger / maxHunger;
        if (ratio < 0.30f) return FullnessTier.Hungry;
        if (ratio >= 0.80f) return FullnessTier.Overstuffed;
        return FullnessTier.Satiated;
    }

    public string GetFullnessTierDisplayName()
    {
        return GetCurrentFullnessTier() switch
        {
            FullnessTier.Hungry => "Đói Bụng",
            FullnessTier.Satiated => "No Vừa Phải",
            FullnessTier.Overstuffed => "Bội Thực",
            _ => "Bình Thường"
        };
    }

    public void CheckFullnessTierTransition(bool notify = true)
    {
        FullnessTier currentTier = GetCurrentFullnessTier();
        if (currentTier != lastAnnouncedTier)
        {
            lastAnnouncedTier = currentTier;
            OnFullnessTierChanged?.Invoke(currentTier);

            if (notify)
            {
                string msg = currentTier switch
                {
                    FullnessTier.Hungry => "Đói Bụng! (-2 Công, -3 Tốc)",
                    FullnessTier.Satiated => "No Nê! (+2 Công, +1 Thủ, +2 Tốc)",
                    FullnessTier.Overstuffed => "Bội Thực! (+3 Thủ, -2 Tốc, -1 Công)",
                    _ => ""
                };

                Color col = currentTier switch
                {
                    FullnessTier.Hungry => new Color(1f, 0.45f, 0.25f),
                    FullnessTier.Satiated => new Color(0.35f, 1f, 0.45f),
                    FullnessTier.Overstuffed => new Color(1f, 0.82f, 0.2f),
                    _ => Color.white
                };

                DamagePopupManager.ShowText(transform.position + Vector3.up * 1.35f, msg, col, 4.2f);

                if (CombatUI.Instance != null)
                {
                    CombatUI.Instance.LogMessage($"[Độ No] Trạng thái: {GetFullnessTierDisplayName()} - {msg}");
                }
            }
        }
    }

    #endregion

    #region GetCurrentStats

    public int GetCurrentATK()
    {
        int value = ATK;

        // Ảnh hưởng mốc Độ No:
        // Mốc 1 (< 30%): Debuff -2 ATK (suy nhược vì đói)
        // Mốc 2 (30% - 79%): Buff +2 ATK (tràn đầy năng lượng)
        // Mốc 3 (>= 80%): Debuff -1 ATK (khó dồn toàn lực vung đòn khi bụng quá no)
        FullnessTier tier = GetCurrentFullnessTier();
        bool hasStarvingFury = ProgressionManager.Instance != null
            && ProgressionManager.Instance.HasBlessing(BlessingType.StarvingFury)
            && maxHunger > 0 && currentHunger <= maxHunger * 0.40f;

        if (tier == FullnessTier.Hungry)
        {
            if (!hasStarvingFury) value -= 2;
        }
        else if (tier == FullnessTier.Satiated)
        {
            value += 2;
        }
        else if (tier == FullnessTier.Overstuffed)
        {
            value -= 1;
        }

        if (ProgressionManager.Instance != null)
        {
            if (ProgressionManager.Instance.HasBlessing(BlessingType.BastionStrike))
            {
                value += Mathf.RoundToInt(GetCurrentDEF() * 0.5f);
            }

            // Blessing: Starving Fury (Hunger <= 40% negates Hungry ATK penalty and grants +5 + 20% base ATK)
            if (hasStarvingFury)
            {
                value += 5 + (ATK / 5);
            }
        }

        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].buff != null && activeBuffs[i].buff.buffType == StatEffectData.BuffType.Attack)
            {
                value += activeBuffs[i].buffValue;
            }
        }
        if (value <= 0) value = 0;

        return value;
    }

    public int GetCurrentDEF()
    {
        int value = DEF;

        // Ảnh hưởng mốc Độ No:
        // Mốc 1 (< 30%): Không cộng DEF
        // Mốc 2 (30% - 79%): Buff +1 DEF (thể lực dẻo dai)
        // Mốc 3 (>= 80%): Buff mạnh +3 DEF (pháo đài chống chịu)
        FullnessTier tier = GetCurrentFullnessTier();
        if (tier == FullnessTier.Satiated)
        {
            value += 1;
        }
        else if (tier == FullnessTier.Overstuffed)
        {
            value += 3;
        }

        if (ProgressionManager.Instance != null)
        {
            if (ProgressionManager.Instance.HasBlessing(BlessingType.GluttonousAegis) && maxHunger > 0 && currentHunger >= maxHunger * 0.70f)
            {
                value += 4 + (DEF / 5);
            }
        }

        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].buff != null && activeBuffs[i].buff.buffType == StatEffectData.BuffType.Defense)
            {
                value += activeBuffs[i].buffValue;
            }
        }
        if (value <= 0) value = 0;

        return value;
    }

    public int GetCurrentSpeed()
    {
        int value = speed;

        // Ảnh hưởng mốc Độ No:
        // Mốc 1 (< 30%): Debuff -3 Speed (bủn rủn, kiệt sức)
        // Mốc 2 (30% - 79%): Buff +2 Speed (nhanh nhẹn, linh hoạt)
        // Mốc 3 (>= 80%): Debuff -4 Speed (nặng nề, di chuyển ì ạch)
        FullnessTier tier = GetCurrentFullnessTier();
        if (tier == FullnessTier.Hungry)
        {
            value -= 3;
        }
        else if (tier == FullnessTier.Satiated)
        {
            value += 2;
        }
        else if (tier == FullnessTier.Overstuffed)
        {
            value -= 2;
        }

        if (ProgressionManager.Instance != null)
        {
            // Blessing: Swift Momentum (+4 Speed)
            if (ProgressionManager.Instance.HasBlessing(BlessingType.SwiftMomentum))
            {
                value += 4;
            }
        }

        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].buff != null && activeBuffs[i].buff.buffType == StatEffectData.BuffType.Speed)
            {
                value += activeBuffs[i].buffValue;
            }
        }
        if (value <= 0) value = 0;

        return value;
    }

    #endregion

    #region AddSomething

    public void AddBuff(
        StatEffectData buff,
        int value,
        int duration,
        FoodData.BuffDurationType durationType)
    {
        if (buff == null) return;

        int finalValue = (buff.IsDebuff && value > 0) ? -value : value;
        if (finalValue >= 0) AudioManager.Instance?.PlayBuffSFX(); else AudioManager.Instance?.PlayDebuffSFX();
        int safeDuration = Mathf.Max(1, duration);

        ActiveBuff newBuff = new()
        {
            buff = buff,
            buffValue = finalValue,
            remainingDuration = safeDuration,
            buffDurationType = durationType
        };

        bool merged = false;
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            if (activeBuffs[i] == null || activeBuffs[i].buff == null) continue;
            if (activeBuffs[i].buff != newBuff.buff) continue;
            if (activeBuffs[i].buffDurationType != newBuff.buffDurationType) continue;

            if (buff.stackable == StatEffectData.Stackable.Yes)
            {
                activeBuffs[i].buffValue += newBuff.buffValue;
                activeBuffs[i].remainingDuration = Mathf.Max(activeBuffs[i].remainingDuration, newBuff.remainingDuration);
            }
            else
            {
                if (newBuff.buffValue >= 0)
                    activeBuffs[i].buffValue = Mathf.Max(activeBuffs[i].buffValue, newBuff.buffValue);
                else
                    activeBuffs[i].buffValue = Mathf.Min(activeBuffs[i].buffValue, newBuff.buffValue);

                activeBuffs[i].remainingDuration = Mathf.Max(activeBuffs[i].remainingDuration, newBuff.remainingDuration);
            }
            merged = true;
            break;
        }

        if (!merged)
        {
            activeBuffs.Add(newBuff);
        }

        // Display visual floating notice above player head
        string sign = finalValue > 0 ? "+" : "";
        string durUnit = durationType switch
        {
            FoodData.BuffDurationType.Turn => "lượt",
            FoodData.BuffDurationType.Combat => "trận",
            FoodData.BuffDurationType.Floor => "tầng",
            _ => durationType.ToString()
        };
        Color popupColor = finalValue >= 0 ? new Color(0.3f, 0.95f, 1f) : new Color(1f, 0.4f, 0.4f);
        DamagePopupManager.ShowText(transform.position + Vector3.up * 1.3f, $"{sign}{finalValue} {CombatUI.GetBuffStatLabel(buff)} ({safeDuration} {durUnit})", popupColor, 4.5f);
    }

    public void TakeDamage(int damage, bool showFeedback = true)
    {
        if (currentHealth <= 0) return;

        if (damage <= 0)
        {
            if (showFeedback)
            {
                DamagePopupManager.ShowText(transform.position + Vector3.up * 1.1f, "CHẶN ĐÒN!", new Color(0.4f, 0.85f, 1f), 4.2f);
            }
            AudioManager.Instance?.PlayDefendSFX();
            return;
        }

        currentHealth -= damage;

        // Damage Popup above player
        DamagePopupManager.ShowDamage(transform.position + Vector3.up * 1.1f, damage, isPlayer: true);

        if (CombatJuice.Instance != null && damage > 0)
        {
            CombatJuice.Instance.OnPlayerDamaged(transform.position, damage);
        }

        if (currentHealth > 0)
        {
            AudioManager.Instance?.PlayPlayerHurtSFX();
        }

        // Blessing: Gluttonous Aegis - Reflect 35% damage when well-fed (>=70% Hunger)
        if (damage > 0 && ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.GluttonousAegis)
            && maxHunger > 0 && currentHunger >= maxHunger * 0.70f)
        {
            int reflected = Mathf.Max(2, Mathf.RoundToInt(damage * 0.35f));
            if (CombatManager.Instance != null && CombatManager.Instance.isCombatActive)
            {
                CombatManager.Instance.ReflectDamageToCurrentEnemy(reflected);
            }
        }

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            if (healthBar != null)
            {
                healthBar.SetHealthBar(currentHealth, maxHealth);
            }

            Debug.Log("Player has died!");
            AudioManager.Instance?.PlayDefeatJingle();
            OnPlayerDeath?.Invoke();

            if (ProgressionManager.Instance != null)
            {
                if (CombatUI.Instance != null)
                {
                    ProgressionManager.Instance.HandlePlayerDeathWithoutReload(itemContainer);
                }
                else
                {
                    ProgressionManager.Instance.HandlePlayerDeath(itemContainer);
                }
            }
            return;
        }

        if (healthBar != null)
        {
            healthBar.SetHealthBar(currentHealth, maxHealth);
        }

        OnPlayerDamaged?.Invoke(damage);
    }

    public void OnStageTransition()
    {
        ReduceHunger(9);

        // Starvation penalty: when out of hunger, player loses 10% MaxHP (5-16 HP) per room (leaves at least 1 HP)
        if (currentHunger <= 0 && currentHealth > 1)
        {
            int starveDamage = Mathf.Min(GetStarvationDamage(), currentHealth - 1);
            currentHealth -= starveDamage;
            DamagePopupManager.ShowText(transform.position + Vector3.up * 1.2f, $"-{starveDamage} Máu (Đói)!", new Color(1f, 0.25f, 0.2f), 4.5f);
            if (healthBar != null)
            {
                healthBar.SetHealthBar(currentHealth, maxHealth);
            }
            OnPlayerDamaged?.Invoke(starveDamage);
        }
        else if (GetCurrentFullnessTier() == FullnessTier.Overstuffed && currentHealth < maxHealth)
        {
            int overHeal = GetOverstuffedHealAmount();
            Heal(overHeal);
            DamagePopupManager.ShowText(transform.position + Vector3.up * 1.2f, $"+{overHeal} Máu", new Color(0.35f, 1f, 0.45f), 4.2f);
        }

        ReduceTurnBuffDuration(); // Decrement turn-based buffs when player advances through stages
    }

    public void OnCombatComplete()
    {
        defendCount = 0;
        currentShield = 0;
        ReduceCombatBuffDuration();
        ClearTurnDebuffs();
    }

    public void ClearTurnDebuffs()
    {
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            ActiveBuff ab = activeBuffs[i];
            if (ab == null || ab.buff == null)
            {
                activeBuffs.RemoveAt(i);
                continue;
            }
            if (ab.buffDurationType == FoodData.BuffDurationType.Turn && (ab.buffValue < 0 || ab.buff.IsDebuff))
            {
                activeBuffs.RemoveAt(i);
            }
        }
    }

    public void ClearTurnBuffs()
    {
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            if (activeBuffs[i] == null || activeBuffs[i].buffDurationType == FoodData.BuffDurationType.Turn)
            {
                activeBuffs.RemoveAt(i);
            }
        }
    }

    public void AddHunger(int amount)
    {
        if (currentHunger >= maxHunger)
        {
            Debug.Log("Cannot eat more");
            return;
        }

        currentHunger += amount;

        if (currentHunger > maxHunger)
        {
            currentHunger = maxHunger;
        }

        CheckFullnessTierTransition(notify: true);
    }

    public void ReduceHunger(int amount)
    {
        currentHunger -= amount;

        if (currentHunger <= 0)
        {
            currentHunger = 0;
        }

        CheckFullnessTierTransition(notify: true);
    }

    #region Stamina
    public int GetEffectiveStaminaCost(int baseCost)
    {
        if (baseCost <= 0) return 0;
        if (DayManager.Instance != null && DayManager.Instance.IsSleepDeprived())
        {
            return Mathf.CeilToInt(baseCost * 1.5f);
        }
        return baseCost;
    }

    public bool HasStamina(int baseCost)
    {
        return currentStamina >= GetEffectiveStaminaCost(baseCost);
    }

    public bool ConsumeStamina(int baseCost, bool showPopupIfEmpty = true)
    {
        int effectiveCost = GetEffectiveStaminaCost(baseCost);
        if (effectiveCost <= 0) return true;

        if (currentStamina < effectiveCost)
        {
            if (showPopupIfEmpty)
            {
                DamagePopupManager.ShowText(
                    transform.position + Vector3.up * 1.0f,
                    "Hết Thể Lực! Hãy ăn đồ ăn hoặc đi ngủ.",
                    new Color(1f, 0.55f, 0.25f),
                    2.5f
                );
            }
            return false;
        }

        currentStamina = Mathf.Max(0, currentStamina - effectiveCost);
        SaveStamina();
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        return true;
    }

    public void RestoreStamina(int amount, bool showPopup = false)
    {
        if (amount <= 0) return;
        int oldStamina = currentStamina;
        currentStamina = Mathf.Clamp(currentStamina + amount, 0, maxStamina);
        int gained = currentStamina - oldStamina;
        SaveStamina();
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);

        if (showPopup && gained > 0)
        {
            DamagePopupManager.ShowText(
                transform.position + Vector3.up * 1.2f,
                $"+{gained} Thể Lực",
                new Color(0.35f, 0.9f, 1f),
                2.0f
            );
        }
    }

    public void RestoreFullStamina()
    {
        currentStamina = maxStamina;
        SaveStamina();
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    public void SaveStamina()
    {
        PlayerPrefs.SetInt("Player_MaxStamina", maxStamina);
        PlayerPrefs.SetInt("Player_CurrentStamina", currentStamina);
    }

    public bool HasWater(int amount = 1) => currentWater >= amount;

    public bool UseWater(int amount = 1)
    {
        if (currentWater < amount) return false;
        currentWater = Mathf.Max(0, currentWater - amount);
        SaveWater();
        OnWaterChanged?.Invoke(currentWater, maxWater);
        return true;
    }

    public void RefillWater(int newMaxWater = -1)
    {
        if (newMaxWater > 0) maxWater = newMaxWater;
        currentWater = maxWater;
        SaveWater();
        OnWaterChanged?.Invoke(currentWater, maxWater);
    }

    public void SaveWater()
    {
        PlayerPrefs.SetInt("Player_MaxWater", maxWater);
        PlayerPrefs.SetInt("Player_CurrentWater", currentWater);
    }
    #endregion

    public void Heal(int amount)
    {
        if (currentHealth <= 0 || amount <= 0) return;
        int oldHealth = currentHealth;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        int actualHealed = currentHealth - oldHealth;

        if (actualHealed > 0)
        {
            // Heal Popup above player
            DamagePopupManager.ShowHeal(transform.position + Vector3.up * 1.1f, actualHealed);
        }

        if (healthBar != null)
        {
            healthBar.SetHealthBar(currentHealth, maxHealth);
        }

        if (actualHealed > 0)
        {
            OnPlayerHealed?.Invoke(actualHealed);
        }
    }

    #endregion

    #region ReduceBuff

    public void ReduceTurnBuffDuration()
    {
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            if (activeBuffs[i] == null)
            {
                activeBuffs.RemoveAt(i);
                continue;
            }

            if (activeBuffs[i].buffDurationType != FoodData.BuffDurationType.Turn)
                continue;

            activeBuffs[i].remainingDuration--;

            if (activeBuffs[i].remainingDuration <= 0)
            {
                ActiveBuff b = activeBuffs[i];
                if (b != null && b.buff != null)
                {
                    DamagePopupManager.ShowText(transform.position + Vector3.up * 1.3f, $"Hết {b.buff.buffName}", new Color(0.75f, 0.75f, 0.75f), 3.2f);
                }
                activeBuffs.RemoveAt(i);
            }
        }
    }

    public void ReduceCombatBuffDuration()
    {
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            if (activeBuffs[i] == null)
            {
                activeBuffs.RemoveAt(i);
                continue;
            }

            if (activeBuffs[i].buffDurationType != FoodData.BuffDurationType.Combat)
                continue;

            activeBuffs[i].remainingDuration--;

            if (activeBuffs[i].remainingDuration <= 0)
            {
                ActiveBuff b = activeBuffs[i];
                if (b != null && b.buff != null)
                {
                    DamagePopupManager.ShowText(transform.position + Vector3.up * 1.3f, $"Hết {b.buff.buffName}", new Color(0.75f, 0.75f, 0.75f), 3.2f);
                }
                activeBuffs.RemoveAt(i);
            }
        }
    }

    public void ReduceFloorBuffDuration()
    {
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            if (activeBuffs[i] == null)
            {
                activeBuffs.RemoveAt(i);
                continue;
            }

            if (activeBuffs[i].buffDurationType != FoodData.BuffDurationType.Floor)
                continue;

            activeBuffs[i].remainingDuration--;

            if (activeBuffs[i].remainingDuration <= 0)
            {
                ActiveBuff b = activeBuffs[i];
                if (b != null && b.buff != null)
                {
                    DamagePopupManager.ShowText(transform.position + Vector3.up * 1.3f, $"Hết {b.buff.buffName}", new Color(0.75f, 0.75f, 0.75f), 3.2f);
                }
                activeBuffs.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Clears all temporary buffs (food, potions) when expedition ends or advancing to a new day.
    /// </summary>
    public void ClearTemporaryBuffs()
    {
        activeBuffs.Clear();
    }
    #endregion
}