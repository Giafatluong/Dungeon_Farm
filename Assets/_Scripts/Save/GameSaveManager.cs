using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Master Save System for Harvest & Hollow.
/// Centralizes all auto-save and manual-save triggers:
/// - Sleeping in bed (New Day)
/// - Returning from Dungeon run
/// - Entering Dungeon
/// - Scene transitions
/// - Opening/Closing Main Menu
/// - Exiting the game (Quit button, Alt+F4, window close)
/// - Application pause (mobile / alt-tab)
/// </summary>
public class GameSaveManager : MonoBehaviour
{
    public const string SaveExistsKey = "Game_HasSaveData";
    public const string ActiveDungeonFloorKey = "Dungeon_ActiveRunFloor";
    public const string PlayerSavedPosXKey = "Player_SavedPosX";
    public const string PlayerSavedPosYKey = "Player_SavedPosY";
    public const string PlayerHasSavedPosKey = "Player_HasSavedPos";

    private static GameSaveManager _instance;
    private static bool _isQuitting = false;
    public static bool IsResettingGameData { get; private set; } = false;
    public static bool SuppressPositionSaveUntilSceneLoad { get; private set; } = false;
    public static GameSaveManager Instance
    {
        get
        {
            if (_isQuitting) return null;
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<GameSaveManager>();
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("GameSaveManager");
                    _instance = go.AddComponent<GameSaveManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    public static event System.Action<string> OnGameSaved;

    private static ItemContainer _cachedBackpackContainer;
    private static ItemContainer _cachedChestContainer;
    private static Transform _cachedPlayerTransform;
    private static bool _prefsFlushPending = false;
    private static float _prefsFlushAtUnscaledTime = 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _isQuitting = false;
        IsResettingGameData = false;
        SuppressPositionSaveUntilSceneLoad = false;
        OnGameSaved = null;
        _cachedBackpackContainer = null;
        _cachedChestContainer = null;
        _cachedPlayerTransform = null;
        _prefsFlushPending = false;
        _prefsFlushAtUnscaledTime = 0f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        if (Application.isPlaying && _instance == null)
        {
            _ = Instance;
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FlushPendingPrefsImmediate();
        SuppressPositionSaveUntilSceneLoad = false;
        _cachedPlayerTransform = null;
        _cachedBackpackContainer = null;
        _cachedChestContainer = null;
    }

    private void LateUpdate()
    {
        if (_prefsFlushPending && Time.unscaledTime >= _prefsFlushAtUnscaledTime)
        {
            FlushPendingPrefsImmediate();
        }
    }

    /// <summary>
    /// Schedules a coalesced PlayerPrefs.Save() after a short debounce window so rapid sequential actions
    /// (such as sweep-harvesting or sweep-planting 20 FarmPlots) flush disk/registry once instead of every tile.
    /// </summary>
    public static void RequestDeferredPrefsFlush(float delaySeconds = 0.35f)
    {
        _prefsFlushPending = true;
        _prefsFlushAtUnscaledTime = Time.unscaledTime + Mathf.Max(0f, delaySeconds);
        if (Application.isPlaying && _instance == null && !_isQuitting)
        {
            _ = Instance;
        }
    }

    public static void FlushPendingPrefsImmediate()
    {
        if (!_prefsFlushPending) return;
        _prefsFlushPending = false;
        PlayerPrefs.Save();
    }

    private void OnApplicationQuit()
    {
        Debug.Log("[GameSaveManager] Application quitting -> Auto-saving game state...");
        SaveAll("ApplicationQuit");
        _isQuitting = true;
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            Debug.Log("[GameSaveManager] Application paused -> Auto-saving game state...");
            SaveAll("ApplicationPause");
        }
    }

    /// <summary>
    /// Checks whether an existing saved game exists on this device.
    /// </summary>
    public static bool HasSaveData()
    {
        return PlayerPrefs.GetInt(SaveExistsKey, 0) == 1
            || PlayerPrefs.HasKey("Farm_CurrentDay")
            || PlayerPrefs.HasKey($"{ItemContainerPersistence.BackpackKeyPrefix}_SlotCount")
            || PlayerPrefs.HasKey($"{ItemContainerPersistence.ChestKeyPrefix}_SlotCount")
            || PlayerPrefs.HasKey("Dungeon_HighestUnlockedFloor");
    }

    /// <summary>
    /// Auto-saves the entire game state across all systems:
    /// Day counter, Farm plots, Player backpack, Home chest, Dungeon progression, Stats, Blessings, Recipes.
    /// </summary>
    public static void SaveAll(string reason = "AutoSave")
    {
        if (IsResettingGameData)
        {
            return;
        }

        if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsInitialStartupMenu &&
            (reason == "MainMenuOpened" || reason == "QuitButtonClicked" || reason == "ApplicationQuit" || reason == "ApplicationPause"))
        {
            return;
        }

        try
        {
            // 1. Mark that a save file exists
            PlayerPrefs.SetInt(SaveExistsKey, 1);

            // 2. Save Day counter & Time state
            if (DayManager.Instance != null)
            {
                DayManager.Instance.SaveTimeState(flush: false);
            }

            // 3. Save Farm Plots, Kitchen State & Player Position (only active in Base scene)
            string activeSceneName = SceneManager.GetActiveScene().name;
            if (activeSceneName == "Base" || activeSceneName.Contains("Base"))
            {
                if (reason == "ApplicationQuit" ||
                    reason == "ApplicationPause" ||
                    reason == "LoadDungeon" ||
                    reason == "LoadBase" ||
                    (reason != null && reason.StartsWith("LoadScene_")))
                {
                    KitchenUI.Instance?.ReturnAllPotItemsToBackpack(refreshUI: false);
                }

                KitchenStation.Instance?.SaveCookingState();
                FarmPlot.SaveAllPlots();
                WildTreeManager.Instance?.SaveState(flush: false);
                PlaceableChestManager.SaveAllPlacedChestsInActiveScene(flush: false);
                SavePlayerPosition();
            }

            // 4. Save Player Backpack, Home Chest & Placed Chests
            bool inDungeonScene = activeSceneName.Equals("Dungeon", System.StringComparison.OrdinalIgnoreCase);
            if (inDungeonScene)
            {
                FarmPlot.SaveAllPlots();
                PlaceableChestManager.SaveAllPlacedChestsInActiveScene(flush: false);
                if (ProgressionManager.Instance != null && ProgressionManager.Instance.runActive)
                {
                    PlayerPrefs.SetInt(ActiveDungeonFloorKey, ProgressionManager.Instance.currentFloor);
                }

                bool playerAlive = PlayerStats.Instance == null || PlayerStats.Instance.currentHealth > 0;
                if (playerAlive)
                {
                    ItemContainer backpack = GetBackpackContainer();
                    if (backpack != null)
                    {
                        ItemContainerPersistence.SaveContainer(backpack, ItemContainerPersistence.BackpackKeyPrefix, flush: false);
                    }
                    ItemContainer chest = GetChestContainer();
                    if (chest != null)
                    {
                        ItemContainerPersistence.SaveContainer(chest, ItemContainerPersistence.ChestKeyPrefix, flush: false);
                    }
                }
            }
            else
            {
                ItemContainer backpack = GetBackpackContainer();
                if (backpack != null)
                {
                    ItemContainerPersistence.SaveContainer(backpack, ItemContainerPersistence.BackpackKeyPrefix, flush: false);
                }

                ItemContainer chest = GetChestContainer();
                if (chest != null)
                {
                    ItemContainerPersistence.SaveContainer(chest, ItemContainerPersistence.ChestKeyPrefix, flush: false);
                }
            }

            // 5. Save Equipment, Stamina, Water, Floor Buffs & Crafting Unlocks
            PlayerEquipmentManager.SaveEquipment(flush: false);
            if (PlayerStats.Instance != null)
            {
                PlayerStats.Instance.SaveVitals();
                PlayerStats.Instance.SaveStamina();
                PlayerStats.Instance.SaveWater();
                PlayerStats.Instance.SavePersistedFloorBuffs();
            }

            // 6. Save Progression (Floors, Bosses, Blessings, Permanent stats, Discovered recipes)
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.SaveProgression();
            }

            // 7. Flush all PlayerPrefs to disk/registry
            _prefsFlushPending = false;
            PlayerPrefs.Save();

            Debug.Log($"[GameSaveManager] Successfully saved game state. Reason: '{reason}'. (Day: {PlayerPrefs.GetInt("Farm_CurrentDay", 1)}, Floor: {PlayerPrefs.GetInt("Dungeon_HighestUnlockedFloor", 1)})");
            OnGameSaved?.Invoke(reason);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[GameSaveManager] Exception while saving game: {ex.Message}\n{ex.StackTrace}");
        }
    }

    /// <summary>
    /// Saves the player's current coordinate position in Base.
    /// </summary>
    public static void SavePlayerPosition()
    {
        string activeSceneName = SceneManager.GetActiveScene().name;
        if (!activeSceneName.Equals("Base", System.StringComparison.OrdinalIgnoreCase)) return;

        if (_cachedPlayerTransform == null || _cachedPlayerTransform.gameObject == null)
        {
            if (PlayerMovement.Instance != null) _cachedPlayerTransform = PlayerMovement.Instance.transform;
            else if (PlayerStats.Instance != null) _cachedPlayerTransform = PlayerStats.Instance.transform;
            else
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) _cachedPlayerTransform = player.transform;
            }
        }

        if (_cachedPlayerTransform != null && _cachedPlayerTransform.gameObject != null)
        {
            Vector3 pos = _cachedPlayerTransform.position;
            if (!float.IsNaN(pos.x) && !float.IsNaN(pos.y))
            {
                PlayerPrefs.SetFloat(PlayerSavedPosXKey, pos.x);
                PlayerPrefs.SetFloat(PlayerSavedPosYKey, pos.y);
                PlayerPrefs.SetInt(PlayerHasSavedPosKey, 1);
                Debug.Log($"[GameSaveManager] Saved player position at ({pos.x:F2}, {pos.y:F2})");
            }
        }
    }

    /// <summary>
    /// Restores the player's saved coordinate position in Base.
    /// Returns true if a saved position was found and applied.
    /// </summary>
    public static bool RestorePlayerPosition()
    {
        if (SceneTransitionManager.SpawnAtDungeonEntranceOnBaseLoad || PlayerPrefs.GetInt(DungeonEntrance.SpawnAtEntranceKey, 0) == 1) return false;

        string activeSceneName = SceneManager.GetActiveScene().name;
        if (!activeSceneName.Equals("Base", System.StringComparison.OrdinalIgnoreCase)) return false;

        if (PlayerPrefs.GetInt(PlayerHasSavedPosKey, 0) == 1)
        {
            float posX = PlayerPrefs.GetFloat(PlayerSavedPosXKey, 12f);
            float posY = PlayerPrefs.GetFloat(PlayerSavedPosYKey, 0.5f);
            Vector3 savedPos = new Vector3(posX, posY, 0f);

            GameObject player = null;
            if (PlayerMovement.Instance != null) player = PlayerMovement.Instance.gameObject;
            if (player == null && PlayerStats.Instance != null) player = PlayerStats.Instance.gameObject;
            if (player == null) player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
            {
                player.transform.position = savedPos;
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.position = savedPos;
                    rb.linearVelocity = Vector2.zero;
                }

                // Snap camera over restored player position
                CameraController cam = Object.FindFirstObjectByType<CameraController>();
                if (cam != null)
                {
                    float targetZ = !Mathf.Approximately(cam.offset.z, 0f) ? cam.offset.z : -10f;
                    cam.transform.position = cam.ClampToBounds(new Vector3(savedPos.x + cam.offset.x, savedPos.y + cam.offset.y, targetZ));
                }

                Debug.Log($"[GameSaveManager] Restored player position to ({posX:F2}, {posY:F2})");
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Loads all persistent items into containers (Backpack & Chest).
    /// Called when the game boots or starts.
    /// </summary>
    public static void LoadContainers()
    {
        try
        {
            ItemContainer backpack = GetBackpackContainer();
            if (backpack != null && ItemContainerPersistence.HasSavedContainer(ItemContainerPersistence.BackpackKeyPrefix))
            {
                ItemContainerPersistence.LoadContainer(backpack, ItemContainerPersistence.BackpackKeyPrefix);
            }

            ItemContainer chest = GetChestContainer();
            if (chest != null && ItemContainerPersistence.HasSavedContainer(ItemContainerPersistence.ChestKeyPrefix))
            {
                ItemContainerPersistence.LoadContainer(chest, ItemContainerPersistence.ChestKeyPrefix);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[GameSaveManager] Exception while loading containers: {ex.Message}\n{ex.StackTrace}");
        }
    }

    /// <summary>
    /// Fully resets all game save data for a brand-new playthrough.
    /// Clears PlayerPrefs, wipes backpack & storage chest, resets progression, offerings, crops, and day.
    /// </summary>
    public static void ResetAllGameData()
    {
        Debug.Log("[GameSaveManager] Resetting ALL game data for a completely fresh New Game...");
        IsResettingGameData = true;
        SuppressPositionSaveUntilSceneLoad = true;
        _prefsFlushPending = false;
        _cachedPlayerTransform = null;
        _cachedBackpackContainer = null;
        _cachedChestContainer = null;
        try
        {

        // 1. Delete all PlayerPrefs save keys (preserving audio settings)
        bool hasMaster = PlayerPrefs.HasKey("Audio_MasterVolume");
        float masterVol = hasMaster ? PlayerPrefs.GetFloat("Audio_MasterVolume", 1f) : 1f;
        bool hasBgm = PlayerPrefs.HasKey("Audio_BGMVolume");
        float bgmVol = hasBgm ? PlayerPrefs.GetFloat("Audio_BGMVolume", 0.8f) : 0.8f;
        bool hasSfx = PlayerPrefs.HasKey("Audio_SFXVolume");
        float sfxVol = hasSfx ? PlayerPrefs.GetFloat("Audio_SFXVolume", 1f) : 1f;
        bool hasMuted = PlayerPrefs.HasKey("Audio_Muted");
        int mutedVal = hasMuted ? PlayerPrefs.GetInt("Audio_Muted", 0) : 0;

        PlayerPrefs.DeleteAll();
        if (hasMaster) PlayerPrefs.SetFloat("Audio_MasterVolume", masterVol);
        if (hasBgm) PlayerPrefs.SetFloat("Audio_BGMVolume", bgmVol);
        if (hasSfx) PlayerPrefs.SetFloat("Audio_SFXVolume", sfxVol);
        if (hasMuted) PlayerPrefs.SetInt("Audio_Muted", mutedVal);
        PlayerPrefs.SetInt("Farm_CurrentDay", 1);
        PlayerPrefs.SetInt("Dungeon_HighestUnlockedFloor", 1);
        PlayerPrefs.Save();

        // 2. Clear all ItemContainers in memory
        try
        {
            ItemContainer[] containers = GameAssetHelper.LoadAll<ItemContainer>();
            if (containers != null)
            {
                for (int i = 0; i < containers.Length; i++)
                {
                    if (containers[i] != null)
                    {
                        containers[i].Clear();
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[GameSaveManager] Error clearing ItemContainers: {ex.Message}");
        }

        InventoryButton.selectedItem = null;
        SceneTransitionManager.ResetForNewGame();
        DungeonSummaryUI.HasConfirmedReturn = false;
        ProgressionManager.LastLostItems.Clear();
        KitchenStation.Instance?.CancelCooking();
        KitchenStation.ClearSavedCookingState();

        // 3. Reset all ProgressionManager progression
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.ResetAllProgression();
        }

        // 4. Reset DayManager to Day 1
        if (DayManager.Instance != null)
        {
            DayManager.Instance.ResetForNewGame();
        }

        // 5. Reset all Statue Offerings
        try
        {
            Offering[] offerings = GameAssetHelper.LoadAll<Offering>();
            if (offerings != null)
            {
                for (int i = 0; i < offerings.Length; i++)
                {
                    if (offerings[i] != null)
                    {
                        offerings[i].completed = false;
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[GameSaveManager] Error resetting Offerings: {ex.Message}");
        }

        // 6. Reset all FarmPlots in current scene
        try
        {
            FarmPlot[] plots = Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (plots != null)
            {
                for (int i = 0; i < plots.Length; i++)
                {
                    if (plots[i] != null)
                    {
                        plots[i].SetDefault();
                    }
                }
            }
            ResourceNode.ClearAllSavedNodes();
            WildTreeManager.ClearAllSavedState();
            PlaceableChestManager.ClearAllPlacedChests();
            FarmPlot.ClearAllSavedEcosystemPlots();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[GameSaveManager] Error resetting FarmPlots: {ex.Message}");
        }

        // 7. Reset Tutorial progress
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.ResetTutorial();
        }

        // 8. Reset player combat stats, equipment, crafting unlocks and saved position
        PlayerEquipmentManager.ClearAllEquipment();
        CraftingManager.Instance?.ResetUnlockedRecipes();
        PlayerPrefs.DeleteKey(PlayerHasSavedPosKey);
        PlayerPrefs.DeleteKey(PlayerSavedPosXKey);
        PlayerPrefs.DeleteKey(PlayerSavedPosYKey);

        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.ClearTemporaryBuffs();
            PlayerStats.Instance.RefreshStatsFromProgression();
            PlayerStats.Instance.currentHealth = PlayerStats.Instance.maxHealth;
            PlayerStats.Instance.currentHunger = PlayerStats.Instance.maxHunger;
            PlayerStats.Instance.RestoreFullStamina();
            PlayerStats.Instance.currentWater = 0;
            PlayerStats.Instance.SaveWater();
            PlayerStats.Instance.currentAP = PlayerStats.Instance.maxAP;
            PlayerStats.Instance.currentShield = 0;
            PlayerStats.Instance.defendCount = 0;
            StarterToolsBootstrap.EnsureStarterToolsInBackpack();
        }

        PlayerPrefs.Save();
        }
        finally
        {
            IsResettingGameData = false;
        }
    }

    /// <summary>
    /// Finds the player's Backpack ItemContainer (cached).
    /// </summary>
    public static ItemContainer GetBackpackContainer()
    {
        if (_cachedBackpackContainer != null) return _cachedBackpackContainer;

        if (PlayerStats.Instance != null && PlayerStats.Instance.itemContainer != null)
        {
            _cachedBackpackContainer = PlayerStats.Instance.itemContainer;
            return _cachedBackpackContainer;
        }

        InventoryPanel invPanel = InventoryPanel.Instance != null ? InventoryPanel.Instance : Object.FindFirstObjectByType<InventoryPanel>(FindObjectsInactive.Include);
        if (invPanel != null && invPanel.ItemContainer != null)
        {
            _cachedBackpackContainer = invPanel.ItemContainer;
            return _cachedBackpackContainer;
        }

        ItemContainer[] containers = GameAssetHelper.LoadAll<ItemContainer>();
        if (containers != null)
        {
            for (int i = 0; i < containers.Length; i++)
            {
                if (containers[i] != null && containers[i].name.Equals("Inventory", System.StringComparison.OrdinalIgnoreCase))
                {
                    _cachedBackpackContainer = containers[i];
                    return _cachedBackpackContainer;
                }
            }
            for (int i = 0; i < containers.Length; i++)
            {
                if (containers[i] != null && !containers[i].name.ToLower().Contains("chest") && !containers[i].name.ToLower().Contains("loot"))
                {
                    _cachedBackpackContainer = containers[i];
                    return _cachedBackpackContainer;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the Home Chest ItemContainer (cached).
    /// </summary>
    public static ItemContainer GetChestContainer()
    {
        if (_cachedChestContainer != null) return _cachedChestContainer;

        if (HomeChest.Instance != null && HomeChest.Instance.chestContainer != null)
        {
            _cachedChestContainer = HomeChest.Instance.chestContainer;
            return _cachedChestContainer;
        }

        ItemContainer[] containers = GameAssetHelper.LoadAll<ItemContainer>();
        if (containers != null)
        {
            for (int i = 0; i < containers.Length; i++)
            {
                if (containers[i] != null && containers[i].name.ToLower().Contains("homechest"))
                {
                    _cachedChestContainer = containers[i];
                    return _cachedChestContainer;
                }
            }
        }

        return null;
    }
}

