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
    public static event System.Action<int, int> OnAnyWaterChanged;

    [Header("Buffs")]
    public List<ActiveBuff> activeBuffs = new List<ActiveBuff>();

    public enum FullnessTier
    {
        Hungry,      // Mốc 1 (< 30%): Debuff thuần (-2 ATK, -3 Speed)
        Satiated,    // Mốc 2 (30% - 79%): Buff cân bằng (+2 ATK, +1 DEF, +2 Speed)
        Overstuffed  // Mốc 3 (>= 80%): No Căng (-1 ATK, +3 DEF, -2 Speed, +Hồi máu mỗi lượt)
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
    private int baseMaxStamina = 100;

    public static PlayerStats Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        OnAnyWaterChanged = null;
    }

    private void Awake()
    {
        Instance = this;
        baseMaxHealth = maxHealth;
        baseATK = ATK;
        baseDEF = DEF;
        baseSpeed = speed;
        baseMaxStamina = Mathf.Max(1, maxStamina);

        maxStamina = Mathf.Max(1, PlayerPrefs.GetInt("Player_MaxStamina", maxStamina));
        currentStamina = Mathf.Clamp(PlayerPrefs.GetInt("Player_CurrentStamina", maxStamina), 0, maxStamina);
        maxWater = Mathf.Max(1, PlayerPrefs.GetInt("Player_MaxWater", maxWater));
        currentWater = Mathf.Clamp(PlayerPrefs.GetInt("Player_CurrentWater", currentWater), 0, maxWater);

        PlayerEquipmentManager.EnsureLoaded();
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
        if (baseMaxStamina <= 0) baseMaxStamina = 100;

        int permHP = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentMaxHP : 0;
        int permATK = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentATK : 0;
        int permDEF = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentDEF : 0;
        int permSpeed = ProgressionManager.Instance != null ? ProgressionManager.Instance.permanentSpeed : 0;

        int oldMaxHp = maxHealth;
        maxHealth = baseMaxHealth + permHP + PlayerEquipmentManager.GetTotalMaxHpBonus();
        bool inDungeonRun = ProgressionManager.Instance != null && ProgressionManager.Instance.runActive;
        if (!inDungeonRun && oldMaxHp > 0 && maxHealth > oldMaxHp && currentHealth >= oldMaxHp)
        {
            currentHealth = maxHealth;
        }
        else
        {
            currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        }

        ATK = baseATK + permATK + PlayerEquipmentManager.GetTotalAttackBonus();
        DEF = baseDEF + permDEF + PlayerEquipmentManager.GetTotalDefenseBonus();
        speed = baseSpeed + permSpeed + PlayerEquipmentManager.GetTotalSpeedBonus();

        maxStamina = Mathf.Max(1, baseMaxStamina + PlayerEquipmentManager.GetTotalMaxStaminaBonus());
        currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);

        if (healthBar != null)
        {
            healthBar.SetHealthBar(currentHealth, maxHealth);
        }
    }

    private void Start()
    {
        RefreshStatsFromProgression();
        LoadBackpack();
        LoadVitals();
        currentAP = maxAP;

        // Restore any persisted Floor-duration food buffs eaten before entering Dungeon or earlier today.
        LoadPersistedFloorBuffs();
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

    #region Health & Hunger Persistence
    private const string PrefCurrentHealth = "Player_CurrentHealth";
    private const string PrefCurrentHunger = "Player_CurrentHunger";
    private bool _vitalsLoaded;

    /// <summary>
    /// Saves current HP and hunger so they carry over between Base and Dungeon. Ignored until the saved values
    /// have been loaded in Start(), so early saves during scene load never store the prefab's defaults.
    /// </summary>
    public void SaveVitals()
    {
        if (!_vitalsLoaded) return;
        PlayerPrefs.SetInt(PrefCurrentHealth, currentHealth);
        PlayerPrefs.SetInt(PrefCurrentHunger, currentHunger);
    }

    private void LoadVitals()
    {
        int saved = PlayerPrefs.GetInt(PrefCurrentHealth, maxHealth);
        // Quitting while knocked out counts as a defeat: recover with 50% HP
        if (saved <= 0) saved = Mathf.RoundToInt(maxHealth * 0.5f);
        currentHealth = Mathf.Clamp(saved, 1, maxHealth);
        currentHunger = Mathf.Clamp(PlayerPrefs.GetInt(PrefCurrentHunger, maxHunger), 0, maxHunger);
        _vitalsLoaded = true;
    }
    #endregion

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
        int foodStaminaGain = food.staminaValue > 0 ? food.staminaValue : Mathf.Max(10, (food.hungerValue + food.healthValue) / 2);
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
            FullnessTier.Overstuffed => "No Căng",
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
                    FullnessTier.Overstuffed => "No Căng! (-1 Công, +3 Thủ, -2 Tốc, Hồi máu)",
                    _ => ""
                };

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

    public int GetCritChancePercent()
    {
        int value = 5 + PlayerEquipmentManager.GetTotalCritChanceBonus();
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].buff != null && activeBuffs[i].buff.buffType == StatEffectData.BuffType.CritChance)
            {
                value += activeBuffs[i].buffValue;
            }
        }
        return Mathf.Clamp(value, 0, 100);
    }

    public int GetOreDropBonusPercent()
    {
        int value = PlayerEquipmentManager.GetTotalOreDropBonusPercent();
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].buff != null && activeBuffs[i].buff.buffType == StatEffectData.BuffType.OreDropBonus)
            {
                value += activeBuffs[i].buffValue;
            }
        }
        return Mathf.Max(0, value);
    }

    public int GetStatusResistPercent()
    {
        int value = PlayerEquipmentManager.GetTotalStatusResistPercent();
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].buff != null && activeBuffs[i].buff.buffType == StatEffectData.BuffType.StatusResist)
            {
                value += activeBuffs[i].buffValue;
            }
        }
        return Mathf.Clamp(value, 0, 100);
    }

    public int GetStaminaEfficiencyPercent()
    {
        int value = 0;
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].buff != null && activeBuffs[i].buff.buffType == StatEffectData.BuffType.StaminaEfficiency)
            {
                value += activeBuffs[i].buffValue;
            }
        }
        return Mathf.Clamp(value, 0, 75);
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
        if (finalValue < 0 || buff.IsDebuff)
        {
            int resist = GetStatusResistPercent();
            if (resist > 0 && Random.Range(0, 100) < resist)
            {
                DamagePopupManager.ShowText(
                    transform.position + Vector3.up * 1.25f,
                    "Kháng Hiệu Ứng!",
                    new Color(0.45f, 0.95f, 0.75f),
                    2.2f
                );
                if (CombatUI.Instance != null)
                {
                    CombatUI.Instance.LogMessage($"[Kháng Hiệu Ứng] Đã kháng thành công hiệu ứng xấu: {buff.buffName}!");
                }
                return;
            }
        }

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

        if (durationType == FoodData.BuffDurationType.Floor)
        {
            SavePersistedFloorBuffs();
        }
    }

    public void TakeDamage(int damage, bool showFeedback = true)
    {
        if (currentHealth <= 0) return;

        if (damage <= 0)
        {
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
        float cost = baseCost;
        if (DayManager.Instance != null && DayManager.Instance.IsSleepDeprived())
        {
            cost *= 1.5f;
        }
        int effPct = GetStaminaEfficiencyPercent();
        if (effPct > 0)
        {
            cost *= (1f - effPct / 100f);
        }
        return Mathf.Max(1, Mathf.CeilToInt(cost));
    }

    public bool HasStamina(int baseCost)
    {
        return currentStamina >= GetEffectiveStaminaCost(baseCost);
    }

    public bool ConsumeToolStamina(ItemData tool, int fallbackCost = 4, bool showPopupIfEmpty = true)
    {
        int baseCost = (tool != null && tool.staminaCost > 0) ? tool.staminaCost : fallbackCost;
        float saveChance = 0f;
        if (tool != null && tool.itemType == ItemData.ItemType.Tool)
        {
            saveChance = PlayerEquipmentManager.GetToolMasteryStaminaSaveChance(tool.toolType);
            if (tool is ToolData td)
            {
                saveChance = Mathf.Max(saveChance, td.staminaSaveChance);
            }
        }
        if (saveChance > 0f && Random.value < saveChance)
        {
            return true;
        }
        return ConsumeStamina(baseCost, showPopupIfEmpty);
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
        OnAnyWaterChanged?.Invoke(currentWater, maxWater);
        return true;
    }

    public void RefillWater(int newMaxWater = -1)
    {
        if (newMaxWater > 0) maxWater = newMaxWater;
        currentWater = maxWater;
        SaveWater();
        OnWaterChanged?.Invoke(currentWater, maxWater);
        OnAnyWaterChanged?.Invoke(currentWater, maxWater);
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
        PlayerPrefs.DeleteKey("Player_PersistedFloorBuffs");
    }

    public void SavePersistedFloorBuffs()
    {
        var tokens = new List<string>();
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuff ab = activeBuffs[i];
            if (ab == null || ab.buff == null) continue;
            if (ab.buffDurationType != FoodData.BuffDurationType.Floor) continue;
            tokens.Add($"{ab.buff.name}|{ab.buffValue}|{ab.remainingDuration}");
        }
        if (tokens.Count > 0)
            PlayerPrefs.SetString("Player_PersistedFloorBuffs", string.Join(";", tokens));
        else
            PlayerPrefs.DeleteKey("Player_PersistedFloorBuffs");
    }

    public void LoadPersistedFloorBuffs()
    {
        string raw = PlayerPrefs.GetString("Player_PersistedFloorBuffs", "");
        if (string.IsNullOrEmpty(raw)) return;

        StatEffectData[] allEffects = GameAssetHelper.LoadAll<StatEffectData>();
        string[] entries = raw.Split(';');
        for (int i = 0; i < entries.Length; i++)
        {
            string[] parts = entries[i].Split('|');
            if (parts.Length < 3) continue;
            string effectName = parts[0];
            if (!int.TryParse(parts[1], out int val)) continue;
            if (!int.TryParse(parts[2], out int dur) || dur <= 0) continue;

            StatEffectData matched = null;
            for (int e = 0; e < allEffects.Length; e++)
            {
                if (allEffects[e] != null && string.Equals(allEffects[e].name, effectName, System.StringComparison.OrdinalIgnoreCase))
                {
                    matched = allEffects[e];
                    break;
                }
            }
            if (matched == null) continue;

            bool alreadyHas = false;
            for (int a = 0; a < activeBuffs.Count; a++)
            {
                if (activeBuffs[a] != null && activeBuffs[a].buff == matched && activeBuffs[a].buffDurationType == FoodData.BuffDurationType.Floor)
                {
                    alreadyHas = true;
                    break;
                }
            }
            if (!alreadyHas)
            {
                activeBuffs.Add(new ActiveBuff
                {
                    buff = matched,
                    buffValue = val,
                    remainingDuration = dur,
                    buffDurationType = FoodData.BuffDurationType.Floor
                });
            }
        }
    }
    #endregion
}