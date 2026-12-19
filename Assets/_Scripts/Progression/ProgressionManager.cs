using System.Collections.Generic;
using UnityEngine;

public class ProgressionManager : MonoBehaviour
{
    private static ProgressionManager _instance;
    private static bool isQuitting = false;
    public static bool HasInstance => _instance != null;
    public static bool LastDefeatKeepLootTriggered { get; private set; } = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        isQuitting = false;
        LastDefeatKeepLootTriggered = false;
    }

    public static ProgressionManager Instance
    {
        get
        {
            if (isQuitting) return _instance;

            if (_instance == null)
            {
                _instance = FindFirstObjectByType<ProgressionManager>();
                if (_instance == null && !isQuitting && Application.isPlaying)
                {
                    GameObject go = new GameObject("ProgressionManager_Runtime");
                    _instance = go.AddComponent<ProgressionManager>();
                }
            }
            return _instance;
        }
        private set => _instance = value;
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    [Header("Permanent Stats (From Statues)")]
    public int permanentATK = 0;
    public int permanentDEF = 0;
    public int permanentSpeed = 0;
    public int permanentMaxHP = 0;

    [Header("Meta Progression Unlocks")]
    public List<ItemData> unlockedSeeds = new List<ItemData>();
    public List<ItemData> unlockedItems = new List<ItemData>();
    public List<RecipeData> unlockedRecipes = new List<RecipeData>();
    public HashSet<string> completedOfferings = new HashSet<string>();
    public HashSet<string> discoveredRecipes = new HashSet<string>();

    [Header("Run State")]
    public bool runActive = false;
    public int currentFloor = 1;
    public int currentStage = 0;

    [Header("Blessing System (Blessings & Build Paths)")]
    public BlessingType activeBlessing = BlessingType.None;
    public HashSet<BlessingType> unlockedBlessings = new HashSet<BlessingType>();

    [Header("Floor Progression")]
    public int highestUnlockedFloor = 1;
    public List<int> defeatedBossFloors = new List<int>();
    public int selectedFloor = 1;
    [Tooltip("Days required for Boss to respawn after defeat")]
    public int defaultBossResetDays = 2;

    [Header("Debug / Testing")]
    [Tooltip("Unlock all 10 dungeon floors for checking/testing.")]
    public bool debugUnlockAllFloors = false;

    public event System.Action OnProgressionChanged;
    public event System.Action<bool> OnRunEnded; // true: victory, false: defeat
    public event System.Action<RecipeData> OnRecipeDiscovered;
    public event System.Action<BlessingType> OnBlessingChanged;
    public event System.Action<BlessingType> OnBlessingUnlocked;

    private void Awake()
    {
        isQuitting = false;
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        LoadFloorProgression();
        LoadDiscoveredRecipes();
        LoadUnlockedRecipes();
        LoadPermanentStats();
        LoadUnlockedBlessings();
        InitializeDefaultUnlocks();
        CheckAllBlessingUnlocks();
        if (activeBlessing != BlessingType.None && !IsBlessingUnlocked(activeBlessing))
        {
            activeBlessing = BlessingType.None;
        }
    }

    private void InitializeDefaultUnlocks()
    {
        if (unlockedSeeds == null) unlockedSeeds = new List<ItemData>();
        if (unlockedItems == null) unlockedItems = new List<ItemData>();
        if (unlockedRecipes == null) unlockedRecipes = new List<RecipeData>();

        // 1. Automatically unlock all seeds in the system
        ItemData[] allItems = GameAssetHelper.LoadAll<ItemData>();
        for (int i = 0; i < allItems.Length; i++)
        {
            ItemData it = allItems[i];
            if (it == null) continue;
            string nameLower = it.name.ToLower();
            if (nameLower.Contains("seed") || it.itemType == ItemData.ItemType.Seed)
            {
                if (!unlockedSeeds.Contains(it)) unlockedSeeds.Add(it);
            }
            else
            {
                if (!unlockedItems.Contains(it)) unlockedItems.Add(it);
            }
        }

        // 2. Only unlock the 2 starter recipes by default; all other recipes are only unlocked after being cooked
        unlockedRecipes.RemoveAll(r => r == null || (!r.isDefaultUnlocked && !IsRecipeDiscovered(r)));
        RecipeData[] allRecipes = GameAssetHelper.LoadAll<RecipeData>();
        for (int i = 0; i < allRecipes.Length; i++)
        {
            RecipeData r = allRecipes[i];
            if (r != null && (r.isDefaultUnlocked || IsRecipeDiscovered(r)) && !unlockedRecipes.Contains(r))
            {
                unlockedRecipes.Add(r);
            }
        }
        SaveUnlockedRecipes();
    }

    /// <summary>
    /// Reset all game progression (New Game): Reset permanent stats, dungeon floors, recipes, and blessings to defaults.
    /// </summary>
    public void ResetAllProgression()
    {
        permanentATK = 0;
        permanentDEF = 0;
        permanentSpeed = 0;
        permanentMaxHP = 0;

        highestUnlockedFloor = 1;
        selectedFloor = 1;
        currentFloor = 1;
        currentStage = 0;
        runActive = false;

        if (defeatedBossFloors != null) defeatedBossFloors.Clear();
        if (completedOfferings != null) completedOfferings.Clear();
        if (offeringContributions != null) offeringContributions.Clear();
        if (discoveredRecipes != null) discoveredRecipes.Clear();
        if (unlockedBlessings != null) unlockedBlessings.Clear();
        activeBlessing = BlessingType.None;

        if (unlockedSeeds != null) unlockedSeeds.Clear();
        if (unlockedItems != null) unlockedItems.Clear();
        if (unlockedRecipes != null) unlockedRecipes.Clear();

        PlayerPrefs.DeleteKey("Unlocked_Blessings");
        PlayerPrefs.SetInt("Blessings_UnlockFix_v1", 1);
        PlayerPrefs.DeleteKey("Unlocked_Recipes");
        PlayerPrefs.DeleteKey("Discovered_Recipes");
        PlayerPrefs.DeleteKey("Dungeon_HighestUnlockedFloor");
        PlayerPrefs.DeleteKey("Dungeon_DefeatedBossFloors");
        for (int f = 0; f <= 10; f++)
        {
            PlayerPrefs.DeleteKey($"Floor_{f}_FirstClearStatsClaimed");
            PlayerPrefs.DeleteKey($"Floor_{f}_LegitimateDefeat");
            PlayerPrefs.DeleteKey($"Boss_Floor_{f}_DefeatedDay");
            PlayerPrefs.DeleteKey($"Boss_Floor_{f}_NextAvailableDay");
        }

        InitializeDefaultUnlocks();
        CheckAllBlessingUnlocks();

        SavePermanentStats();
        SaveFloorProgression();
        SaveDiscoveredRecipes();
        SaveUnlockedRecipes();
        SaveUnlockedBlessings();

        OnProgressionChanged?.Invoke();
        OnBlessingChanged?.Invoke(BlessingType.None);
        Debug.Log("[ProgressionManager] All progression data has been completely reset to New Game defaults.");
    }

    /// <summary>
    /// Returns the minimum Dungeon floor required for a seed to drop randomly.
    /// Floor 1: Wheat, Carrot
    /// Floor 2: Cabbage, Cucumber, Tomato, Corn
    /// Floor 3+: Chilli and advanced seeds
    /// </summary>
    public static int GetSeedMinFloor(ItemData seed)
    {
        if (seed == null) return 1;
        string n = seed.name.ToLower();
        if (n.Contains("wheat") || n.Contains("carrot")) return 1;
        if (n.Contains("cabbage") || n.Contains("cucumber") || n.Contains("tomato") || n.Contains("corn")) return 2;
        if (n.Contains("chilli") || n.Contains("chili")) return 3;
        return 1;
    }

    #region Discovered Recipes
    public bool IsRecipeDiscovered(RecipeData recipe)
    {
        if (recipe == null || discoveredRecipes == null) return false;
        if (discoveredRecipes.Contains(recipe.DisplayName)) return true;
        if (!string.IsNullOrEmpty(recipe.recipeName) && discoveredRecipes.Contains(recipe.recipeName)) return true;
        return discoveredRecipes.Contains(recipe.name);
    }

    public bool DiscoverRecipe(RecipeData recipe)
    {
        if (recipe == null) return false;
        if (discoveredRecipes == null) discoveredRecipes = new HashSet<string>();

        string key = recipe.DisplayName;
        if (!IsRecipeDiscovered(recipe))
        {
            discoveredRecipes.Add(key);
            SaveDiscoveredRecipes();
            OnRecipeDiscovered?.Invoke(recipe);
            OnProgressionChanged?.Invoke();
            Debug.Log($"[ProgressionManager] Discovered new recipe: {key}!");
            return true; // First time discovered
        }
        return false;
    }

    public void SaveDiscoveredRecipes()
    {
        if (discoveredRecipes != null)
        {
            PlayerPrefs.SetString("Discovered_Recipes", string.Join(";", discoveredRecipes));
            PlayerPrefs.Save();
        }
    }

    public void LoadDiscoveredRecipes()
    {
        if (discoveredRecipes == null) discoveredRecipes = new HashSet<string>();
        discoveredRecipes.Clear();

        string saved = PlayerPrefs.GetString("Discovered_Recipes", "");
        if (!string.IsNullOrEmpty(saved))
        {
            string[] items = saved.Split(';');
            for (int i = 0; i < items.Length; i++)
            {
                string r = items[i].Trim();
                if (!string.IsNullOrEmpty(r))
                {
                    discoveredRecipes.Add(r);
                }
            }
        }
    }
    #endregion

    public bool IsItemUnlocked(ItemData item)
    {
        if (item == null) return false;
        if (unlockedSeeds != null && unlockedSeeds.Contains(item)) return true;
        if (unlockedItems != null && unlockedItems.Contains(item)) return true;
        return false;
    }

    public void UnlockItem(ItemData item)
    {
        if (item == null) return;
        if (unlockedItems == null) unlockedItems = new List<ItemData>();
        if (!unlockedItems.Contains(item))
        {
            unlockedItems.Add(item);
            Debug.Log("Unlocked new item: " + item.itemName);
            OnProgressionChanged?.Invoke();
        }
    }

    public void StartRun(int floor = 1)
    {
        runActive = true;
        LastDefeatKeepLootTriggered = false;
        DungeonSummaryUI.HasConfirmedReturn = false;
        currentFloor = floor >= 0 ? floor : 1;
        selectedFloor = currentFloor;
        currentStage = 0;
        Debug.Log("Starting Dungeon Run - Floor " + currentFloor);
    }

    public void AddPermanentStat(Offering.RewardStat stat, int amount)
    {
        switch (stat)
        {
            case Offering.RewardStat.ATK:
                permanentATK += amount;
                break;
            case Offering.RewardStat.DEF:
                permanentDEF += amount;
                break;
            case Offering.RewardStat.Speed:
                permanentSpeed += amount;
                break;
            case Offering.RewardStat.MaxHP:
                permanentMaxHP += amount;
                break;
        }

        Debug.Log($"Permanently increased {stat} by {amount}!");
        SavePermanentStats();
        CheckAllBlessingUnlocks();
        OnProgressionChanged?.Invoke();
    }

    public void SaveProgression()
    {
        SavePermanentStats();
        SaveFloorProgression();
        SaveDiscoveredRecipes();
        SaveUnlockedRecipes();
        SaveUnlockedBlessings();
        PlayerPrefs.Save();
    }

    public void SavePermanentStats()
    {
        PlayerPrefs.SetInt("Progression_PermanentATK", permanentATK);
        PlayerPrefs.SetInt("Progression_PermanentDEF", permanentDEF);
        PlayerPrefs.SetInt("Progression_PermanentSpeed", permanentSpeed);
        PlayerPrefs.SetInt("Progression_PermanentMaxHP", permanentMaxHP);

        if (completedOfferings != null)
        {
            PlayerPrefs.SetString("Progression_CompletedOfferings", string.Join(",", completedOfferings));
        }

        if (offeringContributions != null && offeringContributions.Count > 0)
        {
            List<string> entries = new List<string>();
            foreach (var kvp in offeringContributions)
            {
                entries.Add($"{kvp.Key}:{kvp.Value}");
            }
            PlayerPrefs.SetString("Progression_OfferingContributions", string.Join(";", entries));
        }
        else
        {
            PlayerPrefs.SetString("Progression_OfferingContributions", "");
        }

        PlayerPrefs.Save();
    }

    public void LoadPermanentStats()
    {
        permanentATK = PlayerPrefs.GetInt("Progression_PermanentATK", 0);
        permanentDEF = PlayerPrefs.GetInt("Progression_PermanentDEF", 0);
        permanentSpeed = PlayerPrefs.GetInt("Progression_PermanentSpeed", 0);
        permanentMaxHP = PlayerPrefs.GetInt("Progression_PermanentMaxHP", 0);

        if (completedOfferings == null) completedOfferings = new HashSet<string>();
        completedOfferings.Clear();

        string savedCompleted = PlayerPrefs.GetString("Progression_CompletedOfferings", "");
        if (!string.IsNullOrEmpty(savedCompleted))
        {
            string[] items = savedCompleted.Split(',');
            for (int i = 0; i < items.Length; i++)
            {
                string key = items[i].Trim();
                if (!string.IsNullOrEmpty(key)) completedOfferings.Add(key);
            }
        }

        if (offeringContributions != null) offeringContributions.Clear();
        string savedContribs = PlayerPrefs.GetString("Progression_OfferingContributions", "");
        if (!string.IsNullOrEmpty(savedContribs))
        {
            string[] pairs = savedContribs.Split(';');
            for (int i = 0; i < pairs.Length; i++)
            {
                string pair = pairs[i].Trim();
                if (string.IsNullOrEmpty(pair)) continue;
                string[] parts = pair.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1], out int val))
                {
                    offeringContributions[parts[0]] = val;
                }
            }
        }
    }

    public bool IsRecipeUnlocked(RecipeData recipe)
    {
        if (recipe == null) return false;
        if (recipe.isDefaultUnlocked) return true;

        // A non-default recipe is unlocked strictly when the player has cooked/discovered it
        return IsRecipeDiscovered(recipe);
    }

    public void UnlockRecipe(RecipeData recipe)
    {
        if (recipe == null) return;
        bool wasUnlocked = IsRecipeUnlocked(recipe);
        DiscoverRecipe(recipe);
        if (unlockedRecipes == null) unlockedRecipes = new List<RecipeData>();
        if (!unlockedRecipes.Contains(recipe))
        {
            unlockedRecipes.Add(recipe);
            SaveUnlockedRecipes();
        }
        if (!wasUnlocked)
        {
            Debug.Log("[ProgressionManager] Unlocked new recipe: " + recipe.DisplayName);
            OnProgressionChanged?.Invoke();
        }
    }

    public void SaveUnlockedRecipes()
    {
        if (unlockedRecipes == null) return;
        List<string> keys = new List<string>();
        for (int i = 0; i < unlockedRecipes.Count; i++)
        {
            RecipeData r = unlockedRecipes[i];
            if (r != null && (r.isDefaultUnlocked || IsRecipeDiscovered(r)))
            {
                if (!string.IsNullOrEmpty(r.name) && !keys.Contains(r.name)) keys.Add(r.name);
                if (!string.IsNullOrEmpty(r.DisplayName) && !keys.Contains(r.DisplayName)) keys.Add(r.DisplayName);
            }
        }
        PlayerPrefs.SetString("Unlocked_Recipes", string.Join(";", keys));
        PlayerPrefs.Save();
    }

    public void LoadUnlockedRecipes()
    {
        if (unlockedRecipes == null) unlockedRecipes = new List<RecipeData>();
        unlockedRecipes.Clear();

        RecipeData[] all = GameAssetHelper.LoadAll<RecipeData>();
        for (int i = 0; i < all.Length; i++)
        {
            RecipeData r = all[i];
            if (r == null) continue;
            if (r.isDefaultUnlocked || IsRecipeDiscovered(r))
            {
                if (!unlockedRecipes.Contains(r))
                {
                    unlockedRecipes.Add(r);
                }
            }
        }
    }

    public void UnlockSeed(ItemData seedItem)
    {
        if (seedItem == null) return;
        if (unlockedSeeds == null) unlockedSeeds = new List<ItemData>();
        if (!unlockedSeeds.Contains(seedItem))
        {
            unlockedSeeds.Add(seedItem);
            Debug.Log("Unlocked new seed: " + seedItem.itemName);
            OnProgressionChanged?.Invoke();
        }
    }

    public bool IsOfferingCompleted(string offeringID)
    {
        if (string.IsNullOrEmpty(offeringID) || completedOfferings == null) return false;
        return completedOfferings.Contains(offeringID);
    }

    public void CompleteOffering(string offeringID)
    {
        if (string.IsNullOrEmpty(offeringID)) return;
        if (completedOfferings == null) completedOfferings = new HashSet<string>();
        completedOfferings.Add(offeringID);
        SavePermanentStats();
        CheckAllBlessingUnlocks();
        OnProgressionChanged?.Invoke();
    }

    private readonly Dictionary<string, int> offeringContributions = new Dictionary<string, int>();

    public int GetOfferingProgress(string offeringKey, int requirementIndex)
    {
        if (string.IsNullOrEmpty(offeringKey)) return 0;
        string key = $"{offeringKey}_req_{requirementIndex}";
        return offeringContributions.TryGetValue(key, out int amount) ? amount : 0;
    }

    public void SetOfferingProgress(string offeringKey, int requirementIndex, int amount)
    {
        if (string.IsNullOrEmpty(offeringKey)) return;
        string key = $"{offeringKey}_req_{requirementIndex}";
        offeringContributions[key] = Mathf.Max(0, amount);
        SavePermanentStats();
        OnProgressionChanged?.Invoke();
    }

    public void AddOfferingProgress(string offeringKey, int requirementIndex, int amount)
    {
        if (string.IsNullOrEmpty(offeringKey) || amount <= 0) return;
        string key = $"{offeringKey}_req_{requirementIndex}";
        int current = offeringContributions.TryGetValue(key, out int val) ? val : 0;
        offeringContributions[key] = current + amount;
        SavePermanentStats();
        OnProgressionChanged?.Invoke();
    }

    #region Blessing System (Divine Blessings & Build Paths)
    /// <summary>
    /// Starter protection applies during tutorial and Floor 1 attempts.
    /// The moment Floor 1 Boss is defeated (phá đảo tầng 1), starter protection immediately ends.
    /// From Floor 2 onwards, players must choose a Blessing at the Divine Statue to protect loot or empower their run.
    /// </summary>
    public bool IsStarterProtectionActive()
    {
        if (runActive && currentFloor > 1) return false;
        return highestUnlockedFloor <= 1 && !IsBossDefeated(1);
    }

    /// <summary>
    /// Checks if player currently has this blessing.
    /// KeepLootOnDefeat is automatically active during starter protection.
    /// </summary>
    public bool HasBlessing(BlessingType blessing)
    {
        if (blessing == BlessingType.KeepLootOnDefeat)
        {
            return activeBlessing == BlessingType.KeepLootOnDefeat || IsStarterProtectionActive();
        }
        return activeBlessing == blessing;
    }

    public void SetBlessing(BlessingType blessing)
    {
        if (blessing != BlessingType.None && !IsBlessingUnlocked(blessing))
        {
            Debug.LogWarning($"[ProgressionManager] Blessing {blessing} is not unlocked yet!");
            return;
        }

        activeBlessing = blessing;
        Debug.Log($"[ProgressionManager] Received Divine Blessing: {blessing}");
        OnBlessingChanged?.Invoke(activeBlessing);
    }

    /// <summary>
    /// Clears the active run blessing (at day end, defeat, or dungeon completion).
    /// </summary>
    public void ClearRunBlessing()
    {
        if (activeBlessing != BlessingType.None)
        {
            Debug.Log($"[ProgressionManager] Blessing {activeBlessing} expired.");
            activeBlessing = BlessingType.None;
            OnBlessingChanged?.Invoke(activeBlessing);
        }
    }

    /// <summary>
    /// Checks if blessing is unlocked.
    /// Unlocks by: Dungeon Floor OR Statue Offering OR Dungeon Events.
    /// </summary>
    public bool IsBlessingUnlocked(BlessingType blessing)
    {
        if (blessing == BlessingType.None) return false;
        // Divine protection is always unlocked from the start
        if (blessing == BlessingType.KeepLootOnDefeat) return true;
        if (unlockedBlessings != null && unlockedBlessings.Contains(blessing)) return true;

        bool shouldUnlock = false;
        switch (blessing)
        {
            case BlessingType.RawVitality:
                // Complete any 1 crop offering at the Statue
                shouldUnlock = completedOfferings != null && completedOfferings.Count >= 1;
                break;
            case BlessingType.BastionStrike:
                // Clear Floor 1 (Floor 2+ unlocked) OR completed DEF offering
                shouldUnlock = highestUnlockedFloor >= 2 || permanentDEF > 0;
                break;
            case BlessingType.SwiftMomentum:
                // Clear Floor 1 (Floor 2+ unlocked) OR completed Speed offering
                shouldUnlock = highestUnlockedFloor >= 2 || permanentSpeed > 0;
                break;
            case BlessingType.StarvingFury:
                // Clear Floor 1 (Floor 2+ unlocked) OR completed ATK offering
                shouldUnlock = highestUnlockedFloor >= 2 || permanentATK > 0;
                break;
            case BlessingType.GluttonousAegis:
                // Defeat Floor 2 Boss and clear Floor 2 (Floor 3+ unlocked)
                shouldUnlock = highestUnlockedFloor >= 3;
                break;
            case BlessingType.BitterDecay:
                // Defeat Floor 2 Boss and clear Floor 2 (Floor 3+ unlocked)
                shouldUnlock = highestUnlockedFloor >= 3;
                break;
            case BlessingType.EndlessFeast:
                // Complete 2 or more offerings OR clear Floor 3 (Floor 4+ unlocked)
                shouldUnlock = (completedOfferings != null && completedOfferings.Count >= 2) || highestUnlockedFloor >= 4;
                break;
        }

        if (shouldUnlock)
        {
            UnlockBlessing(blessing);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Permanently unlocks a blessing.
    /// </summary>
    public bool UnlockBlessing(BlessingType blessing)
    {
        if (blessing == BlessingType.None) return false;
        if (unlockedBlessings == null) unlockedBlessings = new HashSet<BlessingType>();

        if (!unlockedBlessings.Contains(blessing))
        {
            unlockedBlessings.Add(blessing);
            SaveUnlockedBlessings();
            Debug.Log($"<color=#55FF88>[ProgressionManager] NEW BLESSING UNLOCKED: {blessing}!</color>");
            OnBlessingUnlocked?.Invoke(blessing);
            OnProgressionChanged?.Invoke();
            return true;
        }
        return false;
    }

    public void CheckAllBlessingUnlocks()
    {
        foreach (BlessingType type in System.Enum.GetValues(typeof(BlessingType)))
        {
            if (type != BlessingType.None)
            {
                IsBlessingUnlocked(type);
            }
        }
    }

    public void SaveUnlockedBlessings()
    {
        if (unlockedBlessings != null)
        {
            List<int> ids = new List<int>();
            foreach (var b in unlockedBlessings) ids.Add((int)b);
            PlayerPrefs.SetString("Unlocked_Blessings", string.Join(",", ids));
            PlayerPrefs.Save();
        }
    }

    public void LoadUnlockedBlessings()
    {
        if (unlockedBlessings == null) unlockedBlessings = new HashSet<BlessingType>();
        unlockedBlessings.Clear();
        unlockedBlessings.Add(BlessingType.KeepLootOnDefeat); // Always unlock basic protection by default

        // One-time cleanup of blessings previously auto-unlocked by debugUnlockAllFloors forcing highestUnlockedFloor = 10
        if (PlayerPrefs.GetInt("Blessings_UnlockFix_v1", 0) == 0)
        {
            PlayerPrefs.SetInt("Blessings_UnlockFix_v1", 1);
            SaveUnlockedBlessings();
            return;
        }

        string saved = PlayerPrefs.GetString("Unlocked_Blessings", "");
        if (!string.IsNullOrEmpty(saved))
        {
            string[] parts = saved.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i].Trim(), out int val))
                {
                    unlockedBlessings.Add((BlessingType)val);
                }
            }
        }
    }
    #endregion

    public void HandlePlayerDeath(ItemContainer inventory)
    {
        DungeonEntrance.SetReturnToEntranceFlag();
        HandlePlayerDeathWithoutReload(inventory);

        if (!DungeonSummaryUI.HasConfirmedReturn)
        {
            DungeonSummaryUI summary = DungeonSummaryUI.EnsureInstance();
            if (summary != null)
            {
                summary.Show(DungeonSummaryUI.ExpeditionResult.Defeat, () =>
                {
                    if (SceneTransitionManager.Instance != null)
                    {
                        SceneTransitionManager.Instance.LoadBase();
                    }
                    else
                    {
                        UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
                    }
                });
                return;
            }
        }

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadBase();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
        }
    }

    public void HandlePlayerDeathWithoutReload(ItemContainer inventory)
    {
        Debug.Log("Player died! Run ended.");
        runActive = false;

        if (inventory == null)
        {
            if (PlayerStats.Instance != null && PlayerStats.Instance.itemContainer != null)
            {
                inventory = PlayerStats.Instance.itemContainer;
            }
            else
            {
                inventory = GameSaveManager.GetBackpackContainer();
            }
        }

        bool keepLoot = HasBlessing(BlessingType.KeepLootOnDefeat);
        LastDefeatKeepLootTriggered = keepLoot;
        if (inventory != null)
        {
            if (keepLoot)
            {
                LastLostItems.Clear();
                Debug.Log("[ProgressionManager] 'Divine Protection' blessing triggered! Retaining all items in inventory upon defeat.");
            }
            else
            {
                ClearRunLoot(inventory);
            }
        }

        // On defeat, clear temporary buffs
        ClearRunBlessing();
        PlayerStats.Instance?.ClearTemporaryBuffs();

        OnRunEnded?.Invoke(false);
    }

    public void CompleteRun()
    {
        DungeonEntrance.SetReturnToEntranceFlag();
        Debug.Log("Dungeon Run completed successfully!");
        runActive = false;
        LastDefeatKeepLootTriggered = false;
        LastLostItems.Clear();

        if (currentFloor > 0)
        {
            RecordBossDefeated(currentFloor);
        }
        else
        {
            // Tutorial Floor (Floor 0) completed: only unlock Floor 1, do NOT unlock Floor 2
            if (highestUnlockedFloor < 1) highestUnlockedFloor = 1;
            currentFloor = 1;
            selectedFloor = 1;
            SaveFloorProgression();
            OnProgressionChanged?.Invoke();
        }

        // On dungeon completion, clear temporary buffs
        ClearRunBlessing();
        PlayerStats.Instance?.ClearTemporaryBuffs();

        OnRunEnded?.Invoke(true);

        if (!DungeonSummaryUI.HasConfirmedReturn)
        {
            DungeonSummaryUI summary = DungeonSummaryUI.EnsureInstance();
            if (summary != null)
            {
                summary.Show(DungeonSummaryUI.ExpeditionResult.Victory, () =>
                {
                    if (SceneTransitionManager.Instance != null)
                    {
                        SceneTransitionManager.Instance.LoadBase();
                    }
                    else
                    {
                        UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
                    }
                });
                return;
            }
        }

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadBase();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
        }
    }

    public void RetreatRun()
    {
        DungeonEntrance.SetReturnToEntranceFlag();
        Debug.Log("Player retreated safely from the dungeon! Keeping all loot.");
        runActive = false;
        LastDefeatKeepLootTriggered = false;

        if (currentFloor <= 0)
        {
            if (highestUnlockedFloor < 1) highestUnlockedFloor = 1;
            currentFloor = 1;
            selectedFloor = 1;
            SaveFloorProgression();
        }

        // On safe retreat: preserve 100% of loot in inventory
        // Clear temporary run blessings
        ClearRunBlessing();
        PlayerStats.Instance?.ClearTemporaryBuffs();

        if (!DungeonSummaryUI.HasConfirmedReturn)
        {
            DungeonSummaryUI summary = DungeonSummaryUI.EnsureInstance();
            if (summary != null)
            {
                summary.Show(DungeonSummaryUI.ExpeditionResult.Retreat, () =>
                {
                    if (SceneTransitionManager.Instance != null)
                    {
                        SceneTransitionManager.Instance.LoadBase();
                    }
                    else
                    {
                        UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
                    }
                });
                return;
            }
        }

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadBase();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
        }
    }

    #region Floor Progression Management
    public bool IsFloorUnlocked(int floor)
    {
        if (floor <= 1 || debugUnlockAllFloors) return true;
        // Floor N requires defeating the boss of floor N - 1
        return (defeatedBossFloors != null && defeatedBossFloors.Contains(floor - 1)) || highestUnlockedFloor >= floor;
    }

    public bool IsBossDefeated(int floor)
    {
        return defeatedBossFloors != null && defeatedBossFloors.Contains(floor);
    }

    /// <summary>
    /// Checks if the floor Boss has respawned.
    /// If boss was never defeated -> Always available (true).
    /// If defeated -> Must wait until cooldown expires (defaultBossResetDays).
    /// </summary>
    public bool IsBossAvailable(int floor)
    {
        if (!IsBossDefeated(floor)) return true;

        int currentDay = DayManager.Instance != null ? DayManager.Instance.currentDay : PlayerPrefs.GetInt("Farm_CurrentDay", 1);
        int nextAvailableDay = PlayerPrefs.GetInt($"Boss_Floor_{floor}_NextAvailableDay", 0);

        return currentDay >= nextAvailableDay;
    }

    /// <summary>
    /// Returns days remaining until the boss respawns. 0 if available or never defeated.
    /// </summary>
    public int GetDaysUntilBossReset(int floor)
    {
        if (IsBossAvailable(floor)) return 0;

        int currentDay = DayManager.Instance != null ? DayManager.Instance.currentDay : PlayerPrefs.GetInt("Farm_CurrentDay", 1);
        int nextAvailableDay = PlayerPrefs.GetInt($"Boss_Floor_{floor}_NextAvailableDay", 0);

        return Mathf.Max(0, nextAvailableDay - currentDay);
    }

    /// <summary>
    /// Forces boss to respawn immediately (for testing or special mechanics).
    /// </summary>
    public void ResetBossCooldown(int floor)
    {
        PlayerPrefs.SetInt($"Boss_Floor_{floor}_NextAvailableDay", 0);
        PlayerPrefs.Save();
        OnProgressionChanged?.Invoke();
    }

    public bool RecordBossDefeated(int floor)
    {
        if (floor <= 0)
        {
            // Tutorial Floor (Floor 0): only ensure Floor 1 is unlocked, never unlock Floor 2 or mark Floor 1 boss defeated!
            if (highestUnlockedFloor < 1) highestUnlockedFloor = 1;
            if (currentFloor <= 0) currentFloor = 1;
            selectedFloor = 1;
            SaveFloorProgression();
            OnProgressionChanged?.Invoke();
            return !HasClaimedFirstClearStats(0);
        }

        if (defeatedBossFloors == null) defeatedBossFloors = new List<int>();

        bool isFirstTime = !defeatedBossFloors.Contains(floor);
        if (isFirstTime)
        {
            defeatedBossFloors.Add(floor);
        }

        // Set next respawn day for the Boss
        int currentDay = DayManager.Instance != null ? DayManager.Instance.currentDay : PlayerPrefs.GetInt("Farm_CurrentDay", 1);
        int nextAvailableDay = currentDay + defaultBossResetDays;
        PlayerPrefs.SetInt($"Boss_Floor_{floor}_DefeatedDay", currentDay);
        PlayerPrefs.SetInt($"Boss_Floor_{floor}_NextAvailableDay", nextAvailableDay);
        PlayerPrefs.SetInt($"Floor_{floor}_LegitimateDefeat", 1);

        bool changed = isFirstTime;
        if (floor + 1 > highestUnlockedFloor)
        {
            highestUnlockedFloor = floor + 1;
            changed = true;
        }

        SaveFloorProgression();
        if (changed)
        {
            CheckAllBlessingUnlocks();
        }

        Debug.Log($"[ProgressionManager] Boss of Floor {floor} defeated on Day {currentDay}! (FirstTimeClear: {isFirstTime}) Floor {floor + 1} unlocked. Boss will reset on Day {nextAvailableDay} (Cooldown: {defaultBossResetDays} days).");
        OnProgressionChanged?.Invoke();

        return isFirstTime;
    }

    public bool HasClaimedFirstClearStats(int floor)
    {
        return PlayerPrefs.GetInt($"Floor_{floor}_FirstClearStatsClaimed", 0) == 1;
    }

    public void MarkFirstClearStatsClaimed(int floor)
    {
        PlayerPrefs.SetInt($"Floor_{floor}_FirstClearStatsClaimed", 1);
        PlayerPrefs.Save();
    }

    public void ApplyPermanentStatBonus(int atk, int def, int hp, int spd)
    {
        if (atk > 0) permanentATK += atk;
        if (def > 0) permanentDEF += def;
        if (hp > 0) permanentMaxHP += hp;
        if (spd > 0) permanentSpeed += spd;
        SavePermanentStats();
        OnProgressionChanged?.Invoke();
    }

    [ContextMenu("Unlock All 10 Floors")]
    public void UnlockAllFloors()
    {
        UnlockFloor(10);
        Debug.Log("[ProgressionManager] DEBUG: All 10 Floors unlocked!");
    }

    public void UnlockFloor(int floor)
    {
        if (floor > highestUnlockedFloor)
        {
            highestUnlockedFloor = floor;
            SaveFloorProgression();
            CheckAllBlessingUnlocks();
            OnProgressionChanged?.Invoke();
        }
    }

    public void SaveFloorProgression()
    {
        PlayerPrefs.SetInt("Dungeon_HighestUnlockedFloor", highestUnlockedFloor);
        if (defeatedBossFloors != null)
        {
            PlayerPrefs.SetString("Dungeon_DefeatedBossFloors", string.Join(",", defeatedBossFloors));
        }
        PlayerPrefs.Save();
    }

    public void LoadFloorProgression()
    {
        highestUnlockedFloor = PlayerPrefs.GetInt("Dungeon_HighestUnlockedFloor", 1);
        if (highestUnlockedFloor < 1) highestUnlockedFloor = 1;

        if (defeatedBossFloors == null) defeatedBossFloors = new List<int>();
        defeatedBossFloors.Clear();

        string savedBosses = PlayerPrefs.GetString("Dungeon_DefeatedBossFloors", "");
        if (!string.IsNullOrEmpty(savedBosses))
        {
            string[] parts = savedBosses.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i].Trim(), out int f) && f >= 1 && !defeatedBossFloors.Contains(f))
                {
                    defeatedBossFloors.Add(f);
                }
            }
        }

        // Repair any legacy/debug save state where Tutorial Floor (Floor 0) or debugUnlockAllFloors raised highestUnlockedFloor without legitimate boss defeats
        if (highestUnlockedFloor > 1
            && (defeatedBossFloors == null || !defeatedBossFloors.Contains(highestUnlockedFloor - 1) || PlayerPrefs.GetInt($"Floor_{highestUnlockedFloor - 1}_LegitimateDefeat", 0) == 0))
        {
            int maxLegitimateFloor = 1;
            if (defeatedBossFloors != null)
            {
                for (int i = 0; i < defeatedBossFloors.Count; i++)
                {
                    int bossFloor = defeatedBossFloors[i];
                    if (bossFloor >= 1 && PlayerPrefs.GetInt($"Floor_{bossFloor}_LegitimateDefeat", 0) == 1)
                    {
                        maxLegitimateFloor = Mathf.Max(maxLegitimateFloor, bossFloor + 1);
                    }
                }
            }

            bool repaired = false;
            if (!HasClaimedFirstClearStats(1) && PlayerPrefs.GetInt("Floor_1_LegitimateDefeat", 0) == 0 && defeatedBossFloors != null && defeatedBossFloors.Contains(1))
            {
                defeatedBossFloors.Remove(1);
                PlayerPrefs.DeleteKey("Boss_Floor_1_DefeatedDay");
                PlayerPrefs.DeleteKey("Boss_Floor_1_NextAvailableDay");
                repaired = true;
            }
            if (highestUnlockedFloor > maxLegitimateFloor)
            {
                highestUnlockedFloor = maxLegitimateFloor;
                repaired = true;
            }
            if (repaired)
            {
                SaveFloorProgression();
            }
        }
    }

    #endregion

    public static readonly List<ItemSlot> LastLostItems = new List<ItemSlot>();

    private void ClearRunLoot(ItemContainer inventory)
    {
        LastLostItems.Clear();
        if (inventory == null || inventory.itemSlots == null) return;
        for (int i = 0; i < inventory.itemSlots.Length; i++)
        {
            if (inventory.itemSlots[i] != null && inventory.itemSlots[i].itemData != null && inventory.itemSlots[i].amount > 0)
            {
                LastLostItems.Add(new ItemSlot
                {
                    itemData = inventory.itemSlots[i].itemData,
                    amount = inventory.itemSlots[i].amount
                });
                inventory.itemSlots[i].itemData = null;
                inventory.itemSlots[i].amount = 0;
            }
        }
        InventoryButton.selectedItem = null;
        inventory.NotifyChange();
        ItemContainerPersistence.SaveContainer(inventory, ItemContainerPersistence.BackpackKeyPrefix, flush: true);
    }
}

public enum BlessingType
{
    None = 0,
    KeepLootOnDefeat = 1,   // Divine Protection (Do not lose inventory loot upon defeat in Dungeon)
    BastionStrike = 2,      // Bastion Strike (+50% DEF added to ATK; Defend grants +1 AP)
    SwiftMomentum = 3,      // Swift Momentum (+4 Speed; higher speed than enemy deals bonus damage)
    StarvingFury = 4,       // Starving Fury (Fullness < 35% gives +6 ATK and 35% crit for 150% dmg)
    GluttonousAegis = 5,    // Gluttonous Aegis (Fullness > 70% gives +8 DEF and reflects 40% dmg)
    EndlessFeast = 6,       // Endless Feast (Food buffs 2x duration; first food each turn costs 0 AP)
    BitterDecay = 7,        // Bitter Decay (Attacks inflict Poison and erode enemy DEF by -2)
    RawVitality = 8         // Raw Vitality (Allows eating raw crops in Dungeon for +12 HP and +20 Fullness)
}

[System.Serializable]
public class BlessingInfo
{
    public BlessingType type;
    public string title;
    public string description;
    public string iconSymbol;
    public Color color;
    public string unlockRequirement;

    public BlessingInfo(BlessingType type, string title, string description, string iconSymbol, Color color, string unlockRequirement = "")
    {
        this.type = type;
        this.title = title;
        this.description = description;
        this.iconSymbol = iconSymbol;
        this.color = color;
        this.unlockRequirement = unlockRequirement;
    }
}

public static class BlessingDatabase
{
    private static readonly Dictionary<BlessingType, BlessingInfo> blessings = new Dictionary<BlessingType, BlessingInfo>
    {
        {
            BlessingType.KeepLootOnDefeat,
            new BlessingInfo(
                BlessingType.KeepLootOnDefeat,
                "Bảo Hộ Thần Thánh",
                "Khi ngã xuống trong Hầm Ngục, giữ lại toàn bộ vật phẩm trong ba lô mà không bị rơi mất.",
                "[BẢO HỘ]",
                new Color(0.3f, 0.8f, 1f),
                "Mở khóa mặc định ngay từ đầu."
            )
        },
        {
            BlessingType.BastionStrike,
            new BlessingInfo(
                BlessingType.BastionStrike,
                "Pháo Đài Vững Chắc",
                "Cộng thêm 50% chỉ số Phòng Thủ hiện tại vào Sức Đánh. Hành động Phòng Thủ hồi phục +1 Điểm Thể Lực.",
                "[PHÁO ĐÀI]",
                new Color(1f, 0.7f, 0.2f),
                "Vượt Tầng 1 Hầm Ngục HOẶC hoàn thành Lễ Vật Phòng Thủ tại Tượng Thần."
            )
        },
        {
            BlessingType.SwiftMomentum,
            new BlessingInfo(
                BlessingType.SwiftMomentum,
                "Xung Kích Thần Tốc",
                "Tăng +4 Tốc Độ trong suốt chuyến đi. Nếu nhanh hơn quái vật, đòn đánh gây thêm sát thương dựa trên chênh lệch tốc độ (tối đa theo tầng).",
                "[THẦN TỐC]",
                new Color(0.2f, 1f, 0.5f),
                "Vượt Tầng 1 Hầm Ngục HOẶC hoàn thành Lễ Vật Tốc Độ tại Tượng Thần."
            )
        },
        {
            BlessingType.StarvingFury,
            new BlessingInfo(
                BlessingType.StarvingFury,
                "Cơn Thịnh Nộ Kẻ Đói",
                "Khi Độ No từ 40% trở xuống, xóa phạt giảm Công do đói, nhận thêm +(5 + 20% Công gốc) Sức Đánh và 35% tỉ lệ chí mạng gây 150% sát thương.",
                "[THỊNH NỘ]",
                new Color(1f, 0.3f, 0.3f),
                "Vượt Tầng 1 Hầm Ngục HOẶC hoàn thành Lễ Vật Tấn Công tại Tượng Thần."
            )
        },
        {
            BlessingType.GluttonousAegis,
            new BlessingInfo(
                BlessingType.GluttonousAegis,
                "Khiên No Nê",
                "Khi Độ No từ 70% trở lên, nhận thêm +(4 + 20% Thủ gốc) Phòng Thủ và phản lại 35% sát thương nhận vào về phía kẻ địch.",
                "[PHẢN ĐÒN]",
                new Color(0.9f, 0.8f, 0.2f),
                "Hạ gục Boss và vượt Tầng 2 Hầm Ngục."
            )
        },
        {
            BlessingType.EndlessFeast,
            new BlessingInfo(
                BlessingType.EndlessFeast,
                "Đại Tiệc Bất Tận",
                "Thời gian kéo dài của mọi hiệu ứng thức ăn tăng gấp đôi. Món ăn đầu tiên mỗi lượt tiêu tốn 0 Điểm Thể Lực.",
                "[ĐẠI TIỆC]",
                new Color(1f, 0.5f, 0.8f),
                "Hoàn thành 2 Lễ Vật tại Tượng Thần HOẶC vượt Tầng 3 Hầm Ngục."
            )
        },
        {
            BlessingType.BitterDecay,
            new BlessingInfo(
                BlessingType.BitterDecay,
                "Hủ Bại Ăn Mòn",
                "Mọi đòn đánh thường đều kèm độc ăn mòn: giảm vĩnh viễn 1 Phòng Thủ của mục tiêu trong trận và gây 3-6 sát thương độc chuẩn theo tầng.",
                "[ĂN MÒN]",
                new Color(0.6f, 0.3f, 0.9f),
                "Hạ gục Boss và vượt Tầng 2 Hầm Ngục."
            )
        },
        {
            BlessingType.RawVitality,
            new BlessingInfo(
                BlessingType.RawVitality,
                "Sức Sống Tươi Nguyên",
                "Ăn trực tiếp nông sản tươi trong Hầm Ngục hồi phục +(12 + 8% Máu tối đa) Máu và +22 Độ No.",
                "[SINH LỰC]",
                new Color(0.4f, 0.9f, 0.3f),
                "Hoàn thành bất kỳ Lễ Vật nông sản nào tại Tượng Thần."
            )
        }
    };

    public static BlessingInfo GetBlessingInfo(BlessingType type)
    {
        if (blessings.TryGetValue(type, out var info))
        {
            return info;
        }
        return null;
    }

    /// <summary>
    /// Returns the full list of all 8 blessings (7 build paths + protection)
    /// so players can view and choose the build that best fits their run.
    /// </summary>
    public static List<BlessingInfo> GetAllBlessings()
    {
        return new List<BlessingInfo>(blessings.Values);
    }

    /// <summary>
    /// Returns a list of random blessings for the player to choose from.
    /// Guarantees that Divine Protection is always an eligible choice.
    /// </summary>
    public static List<BlessingInfo> GetRandomChoices(int count = 3)
    {
        List<BlessingInfo> all = new List<BlessingInfo>(blessings.Values);
        for (int i = 0; i < all.Count; i++)
        {
            int r = Random.Range(i, all.Count);
            var temp = all[i];
            all[i] = all[r];
            all[r] = temp;
        }

        int resultCount = Mathf.Clamp(count, 1, all.Count);
        return all.GetRange(0, resultCount);
    }
}
