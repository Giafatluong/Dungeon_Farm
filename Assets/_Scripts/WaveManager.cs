using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class WaveManager : MonoBehaviour
{
    #region Inspector Fields & Config
    [Header("Level Design - Floor Configuration")]
    [Tooltip("FloorData being used (if set, game runs the exact sequence of stages you designed)")]
    [SerializeField] private FloorData floorData;
    [Tooltip("List of all custom designed floors (Floor 1, Floor 2, Floor 3...)")]
    [SerializeField] private FloorData[] allFloors;
    [Tooltip("Dedicated Floor 0 Tutorial Floor")]
    [SerializeField] private FloorData tutorialFloorData;

    [Header("Positions & Core Dependencies")]
    [SerializeField] private Transform enemySpawnPoint;
    [SerializeField] private Transform[] combatPositions;
    [SerializeField] private CombatManager combatManager;
    [SerializeField] private HealthBarManager healthBarManager;
    [SerializeField] private EnemyTargetSelector targetSelector;

    [Header("Encounter Managers")]
    public Camp camp;
    [SerializeField] private MerchantEvent merchantEvent;
    [SerializeField] private RewardChest rewardChest;
    [SerializeField] private DungeonEventInteractable eventInteractable;
    [SerializeField] private DungeonExitInteractable exitInteractable;
    [SerializeField] private FloorGenerator floorGenerator;
    [SerializeField] private DungeonBackgroundController backgroundController;
    #endregion

    #region Properties & State
    private WaveData[] runtimeWaves;
    private int currentWaveIndex = -1;
    private bool isTransitioning;
    public bool IsTransitioning => isTransitioning;
    private int currentFloorScore = 0;
    private WaveData.WaveType lastResolvedType = (WaveData.WaveType)(-1);
    private FloorData cachedActiveFloor;

    // Zero-allocation cached lists & runtime resource tracking
    private readonly List<WaveData> runtimeInstantiatedWaves = new List<WaveData>();
    private readonly List<int> _cachedMerchantCandidateIndices = new List<int>(8);
    private readonly List<EnemyStats> _cachedValidEnemies = new List<EnemyStats>(4);
    private PlayerCombatVisual _cachedPlayerVisual;
    private static readonly WaitForSeconds WaitEntranceMove = new(1.4f);
    private static readonly WaitForSeconds WaitStandardMove = new(1.8f);

    private PlayerCombatVisual GetPlayerVisual()
    {
        if (_cachedPlayerVisual == null) _cachedPlayerVisual = FindFirstObjectByType<PlayerCombatVisual>();
        return _cachedPlayerVisual;
    }

    /// <summary>
    /// Clears the cached FloorData. Must be called when the top-down dungeon moves to another floor
    /// without reloading the scene, otherwise names and rewards stay those of the previous floor.
    /// </summary>
    public void InvalidateActiveFloorCache()
    {
        cachedActiveFloor = null;
    }

    public FloorData GetActiveFloor()
    {
        if (cachedActiveFloor != null) return cachedActiveFloor;

        int currentFloorNum = ProgressionManager.Instance != null ? ProgressionManager.Instance.currentFloor : 1;

        // Priority 1: Floor 0 is always the hand-crafted Tutorial Floor
        if (currentFloorNum == 0)
        {
            if (tutorialFloorData != null)
            {
                cachedActiveFloor = tutorialFloorData;
                return cachedActiveFloor;
            }

#if UNITY_EDITOR
            tutorialFloorData = UnityEditor.AssetDatabase.LoadAssetAtPath<FloorData>("Assets/_Assets/ScriptableObjects/Floor/TutorialFloor/Floor_00_Tutorial.asset");
            if (tutorialFloorData != null)
            {
                cachedActiveFloor = tutorialFloorData;
                return cachedActiveFloor;
            }
#endif
            if (RuntimeAssetRegistry.Instance != null && RuntimeAssetRegistry.Instance.tutorialFloorData != null)
            {
                tutorialFloorData = RuntimeAssetRegistry.Instance.tutorialFloorData;
                cachedActiveFloor = tutorialFloorData;
                return cachedActiveFloor;
            }

            if (allFloors != null)
            {
                for (int i = 0; i < allFloors.Length; i++)
                {
                    if (allFloors[i] != null && allFloors[i].floorNumber == 0)
                    {
                        cachedActiveFloor = allFloors[i];
                        return cachedActiveFloor;
                    }
                }
            }

            FloorData[] allLoaded = GameAssetHelper.LoadAll<FloorData>();
            for (int i = 0; i < allLoaded.Length; i++)
            {
                if (allLoaded[i] != null && (allLoaded[i].floorNumber == 0 || allLoaded[i].name.Contains("Tutorial") || allLoaded[i].name.Contains("Floor_00")))
                {
                    cachedActiveFloor = allLoaded[i];
                    return cachedActiveFloor;
                }
            }
        }

        if (allFloors != null && allFloors.Length > 0)
        {
            for (int i = 0; i < allFloors.Length; i++)
            {
                if (allFloors[i] != null && allFloors[i].floorNumber == currentFloorNum)
                {
                    cachedActiveFloor = allFloors[i];
                    return cachedActiveFloor;
                }
            }
        }

        FloorData[] loadedFloors = GameAssetHelper.LoadAll<FloorData>();
        FloorData testFallback = null;
        for (int i = 0; i < loadedFloors.Length; i++)
        {
            FloorData candidate = loadedFloors[i];
            if (candidate != null && candidate.floorNumber == currentFloorNum)
            {
                if (candidate.name.IndexOf("Test", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (testFallback == null) testFallback = candidate;
                    continue;
                }
                cachedActiveFloor = candidate;
                return cachedActiveFloor;
            }
        }

        if (floorData != null && floorData.floorNumber == currentFloorNum)
        {
            cachedActiveFloor = floorData;
            return cachedActiveFloor;
        }

        if (testFallback != null)
        {
            cachedActiveFloor = testFallback;
            return cachedActiveFloor;
        }

        return null;
    }

    public WaveData CurrentWave
    {
        get
        {
            if (runtimeWaves == null || runtimeWaves.Length == 0)
            {
                FloorData activeFloor = GetActiveFloor();
                if (activeFloor == null || activeFloor.waves == null) return null;
                if (currentWaveIndex < 0 || currentWaveIndex >= activeFloor.waves.Length) return null;
                return activeFloor.waves[currentWaveIndex];
            }

            if (currentWaveIndex < 0 || currentWaveIndex >= runtimeWaves.Length)
                return null;

            return runtimeWaves[currentWaveIndex];
        }
    }
    #endregion

    #region Unity Lifecycle
    public static WaveManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [Header("Entrance Room")]
    [Tooltip("Whether the player is currently in the safe entrance antechamber before wave 1.")]
    [SerializeField] private bool _isAtEntrance = false;
    public bool isAtEntrance => _isAtEntrance;
    [Tooltip("When true, Dungeon.unity runs as free Top-Down Map exploration instead of linear waves.")]
    public bool useTopDownDungeonMode = true;

    private void Awake()
    {
        Instance = this;
        cachedActiveFloor = null;
        if (!useTopDownDungeonMode)
        {
            DungeonTutorialController.EnsureInstance();
        }
        if (combatManager == null) combatManager = GetComponent<CombatManager>();
        if (healthBarManager == null) healthBarManager = GetComponent<HealthBarManager>();
        if (targetSelector == null) targetSelector = GetComponent<EnemyTargetSelector>();
        if (floorGenerator == null) floorGenerator = GetComponent<FloorGenerator>();
        if (rewardChest == null)
        {
            rewardChest = GetComponentInChildren<RewardChest>(true);
            if (rewardChest == null) rewardChest = FindFirstObjectByType<RewardChest>(FindObjectsInactive.Include);
        }
        if (eventInteractable == null)
        {
            eventInteractable = GetComponentInChildren<DungeonEventInteractable>(true);
            if (eventInteractable == null) eventInteractable = FindFirstObjectByType<DungeonEventInteractable>(FindObjectsInactive.Include);
        }
        if (exitInteractable == null)
        {
            exitInteractable = GetComponentInChildren<DungeonExitInteractable>(true);
            if (exitInteractable == null) exitInteractable = FindFirstObjectByType<DungeonExitInteractable>(FindObjectsInactive.Include);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;

        for (int i = 0; i < runtimeInstantiatedWaves.Count; i++)
        {
            if (runtimeInstantiatedWaves[i] != null)
            {
                Destroy(runtimeInstantiatedWaves[i]);
            }
        }
        runtimeInstantiatedWaves.Clear();
    }

    private void Start()
    {
        if (useTopDownDungeonMode)
        {
            if (ProgressionManager.Instance != null && !ProgressionManager.Instance.runActive)
            {
                int floorToRun = ProgressionManager.Instance.currentFloor > 0 ? ProgressionManager.Instance.currentFloor : 1;
                ProgressionManager.Instance.StartRun(floorToRun);
            }
            DungeonTopDownManager.EnsureInstance();
            return;
        }

        DungeonTutorialController.EnsureInstance();

        if (ProgressionManager.Instance != null && !ProgressionManager.Instance.runActive)
        {
            int floorToRun = ProgressionManager.Instance.currentFloor >= 0 ? ProgressionManager.Instance.currentFloor : 1;
            ProgressionManager.Instance.StartRun(floorToRun);
        }

        SetupFloorAndEnterEntrance();
    }
    #endregion

    #region Floor & Stage Navigation
    public void SetupFloorAndEnterEntrance()
    {
        cachedActiveFloor = null;
        FloorData activeFloor = GetActiveFloor();

        if (floorGenerator == null)
        {
            floorGenerator = GetComponent<FloorGenerator>();
            if (floorGenerator == null) floorGenerator = FindFirstObjectByType<FloorGenerator>();
        }

        // 1. Hand-crafted FloorData
        if (activeFloor != null && activeFloor.waves != null && activeFloor.waves.Length > 0)
        {
            runtimeWaves = (WaveData[])activeFloor.waves.Clone();
            Debug.Log($"[WaveManager] Running custom designed floor: '{activeFloor.floorName ?? activeFloor.name}' with {runtimeWaves.Length} stages.");
        }
        else if (floorGenerator != null)
        {
            // 2. Fallback: Procedurally generated floor
            runtimeWaves = floorGenerator.GenerateFloor();
            Debug.Log($"[WaveManager] Procedurally generated random floor using FloorGenerator with {runtimeWaves?.Length ?? 0} stages.");
        }

        if (runtimeWaves == null || runtimeWaves.Length == 0)
        {
            Debug.LogWarning("[WaveManager] Floor has no stages/waves configured.");
            return;
        }

        if (combatManager == null || targetSelector == null)
        {
            Debug.LogWarning("[WaveManager] CombatManager or TargetSelector is missing.");
            return;
        }

        // Hand-crafted or procedural runtime waves established
        ApplyRoguelikeMerchantEncounter();

        int floorNum = ProgressionManager.Instance != null ? ProgressionManager.Instance.currentFloor : 1;
        if (backgroundController == null) backgroundController = DungeonBackgroundController.EnsureInstance();
        backgroundController?.SetFloorTheme(floorNum);

        // Safe entrance room buffer with right arrow UI
        EnterEntranceRoom();
    }

    public void EnterEntranceRoom()
    {
        isTransitioning = false;
        GetPlayerVisual()?.StopMoveTransition();
        _isAtEntrance = true;
        currentWaveIndex = -1;

        int floorNum = ProgressionManager.Instance != null ? ProgressionManager.Instance.currentFloor : 1;
        int totalStages = GetTotalStages();

        if (CombatUI.Instance != null)
        {
            CombatUI.Instance.RefreshAll();
            CombatUI.Instance.LogMessage($"Chào mừng đến Hầm Ngục Tầng {floorNum}! Nhấn mũi tên sang phải để vào chặng đầu tiên.");
        }

        DungeonEntranceArrowUI arrowUI = DungeonEntranceArrowUI.EnsureInstance();
        if (arrowUI != null)
        {
            arrowUI.Show(floorNum, totalStages, ProceedFromEntrance);
        }

        DungeonTutorialController tutController = DungeonTutorialController.Instance != null
            ? DungeonTutorialController.Instance
            : DungeonTutorialController.EnsureInstance();
        if (tutController != null)
        {
            tutController.ShowEntranceRoomGuide();
        }
    }

    public void ProceedFromEntrance()
    {
        if (!_isAtEntrance || isTransitioning)
            return;

        _isAtEntrance = false;

        DungeonEntranceArrowUI.Instance?.Hide();
        DungeonTutorialController.Instance?.HideBanner();
        DungeonTutorialController.Instance?.HidePointer();

        StartCoroutine(TransitionFromEntranceToFirstWave());
    }

    private IEnumerator TransitionFromEntranceToFirstWave()
    {
        isTransitioning = true;

        float moveDuration = 1.4f;
        PlayerCombatVisual playerVisual = GetPlayerVisual();

        try
        {
            // Player walking forward animation between entrance and stage 1
            if (playerVisual != null)
            {
                playerVisual.PlayMoveTransition(moveDuration);
            }

            if (CombatUI.Instance != null)
            {
                CombatUI.Instance.LogMessage("Đang tiến vào chặng đầu tiên...");
            }

            yield return WaitEntranceMove;
        }
        finally
        {
            (playerVisual ?? GetPlayerVisual())?.StopMoveTransition();
            isTransitioning = false;
        }

        currentWaveIndex = 0;
        UpdateProgressBar();
        StartWave();
    }

    public void StartFirstWave()
    {
        SetupFloorAndEnterEntrance();
    }

    #region Roguelike Merchant Encounter
    [Header("Roguelike Merchant Encounter")]
    [Tooltip("Probability (0.0 to 1.0) that a dedicated Wandering Merchant stage will spawn in this run if the floor doesn't already have one.")]
    [Range(0f, 1f)]
    [SerializeField] private float roguelikeMerchantSpawnChance = 0.65f;
    [Tooltip("If true, dynamically places a Merchant stage at a randomized mid-floor stage on each expedition run.")]
    [SerializeField] private bool enableDynamicRoguelikeMerchant = true;
    [Tooltip("Merchant appearance cooldown on floor. When counting to 0, merchant spawn chance resumes as normal.")]
    public int merchantCooldown = 0;

    public int GetMerchantCooldown()
    {
        int currentFloorNum = ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor > 0
            ? ProgressionManager.Instance.currentFloor
            : (GetActiveFloor() != null ? GetActiveFloor().floorNumber : 1);

        if (merchantEvent == null)
            merchantEvent = FindFirstObjectByType<MerchantEvent>(FindObjectsInactive.Include);

        return MerchantEvent.GetCooldownForFloor(currentFloorNum);
    }

    private void ApplyRoguelikeMerchantEncounter()
    {
        if (runtimeWaves == null || runtimeWaves.Length < 3)
            return;

        int currentFloorNum = ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor >= 0
            ? ProgressionManager.Instance.currentFloor
            : (GetActiveFloor() != null ? GetActiveFloor().floorNumber : 1);

        // Never modify hand-crafted tutorial floor stages
        if (currentFloorNum == 0)
            return;

        // Synchronize merchant calendar state with current Farm Day (never hardcode reset to 5)
        if (merchantEvent == null) merchantEvent = FindFirstObjectByType<MerchantEvent>(FindObjectsInactive.Include);
        if (merchantEvent != null)
        {
            merchantEvent.RefreshCalendarStatus();
            merchantCooldown = MerchantEvent.GetCooldownForFloor(currentFloorNum);
        }

        if (!enableDynamicRoguelikeMerchant)
            return;

        bool isMerchantActive = MerchantEvent.IsMerchantActiveForFloor(currentFloorNum);

        // Check if floor already explicitly contains a Merchant wave
        for (int i = 0; i < runtimeWaves.Length; i++)
        {
            if (runtimeWaves[i] != null && runtimeWaves[i].waveType == WaveData.WaveType.Merchant)
            {
                // When merchant event has expired or is on cooldown, this stage reverts to a random stage
                if (!isMerchantActive)
                {
                    Debug.Log($"[WaveManager] Pre-existing Merchant stage at Stage {i + 1} converted to Random because Merchant has expired/on cooldown (CD: {GetMerchantCooldown()}).");
                    WaveData randomCopy = Instantiate(runtimeWaves[i]);
                    runtimeInstantiatedWaves.Add(randomCopy);
                    randomCopy.waveType = WaveData.WaveType.Random;
                    runtimeWaves[i] = randomCopy;
                }
                else
                {
                    Debug.Log($"[WaveManager] Floor already has a designated Merchant stage at Stage {i + 1}.");
                    return;
                }
            }
        }

        // If merchant has departed on supply run, expired or on cooldown, do not roll dynamic merchant stage
        if (!isMerchantActive)
        {
            Debug.Log($"[WaveManager] Merchant is currently expired / on cooldown (CD: {GetMerchantCooldown()}). No dynamic merchant stage for this run.");
            return;
        }

        // Roll chance for Merchant to appear in this run
        if (Random.value <= roguelikeMerchantSpawnChance)
        {
            // Pick a random middle stage (exclude stage 0 and final boss stage)
            _cachedMerchantCandidateIndices.Clear();
            for (int i = 1; i < runtimeWaves.Length - 1; i++)
            {
                if (runtimeWaves[i] == null) continue;
                if (runtimeWaves[i].waveType == WaveData.WaveType.Combat || runtimeWaves[i].waveType == WaveData.WaveType.Random)
                {
                    _cachedMerchantCandidateIndices.Add(i);
                }
            }

            if (_cachedMerchantCandidateIndices.Count > 0)
            {
                int chosenIndex = _cachedMerchantCandidateIndices[Random.Range(0, _cachedMerchantCandidateIndices.Count)];
                WaveData merchantWave = ScriptableObject.CreateInstance<WaveData>();
                runtimeInstantiatedWaves.Add(merchantWave);
                merchantWave.name = $"Roguelike_Merchant_Stage_{chosenIndex + 1}";
                merchantWave.waveType = WaveData.WaveType.Merchant;
                merchantWave.enemyPrefabs = new GameObject[0];
                merchantWave.transitionDelay = 1.8f;
                runtimeWaves[chosenIndex] = merchantWave;
                Debug.Log($"[WaveManager] Roguelike Roll: Wandering Merchant successfully stationed at Stage {chosenIndex + 1}/{runtimeWaves.Length} for this run!");
            }
        }
        else
        {
            Debug.Log("[WaveManager] Roguelike Roll: Merchant is wandering elsewhere for this expedition.");
        }
    }
    #endregion

    public void Continue()
    {
        if (isTransitioning)
            return;

        PlayerStats ps = (combatManager != null && combatManager.playerStats != null)
            ? combatManager.playerStats
            : (PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>());
        if (ps != null && ps.currentHealth <= 0)
            return;

        FloorData activeFloor = GetActiveFloor();
        int totalStages = runtimeWaves != null ? runtimeWaves.Length : (activeFloor != null && activeFloor.waves != null ? activeFloor.waves.Length : 0);

        if (currentWaveIndex >= totalStages - 1)
        {
            Debug.Log("[WaveManager] Final wave cleared! Moving player forward to Dungeon Exit Portal.");
            StartCoroutine(TransitionToFloorExit(isEmptyBoss: false, emptyDaysLeft: 0));
            return;
        }

        StartCoroutine(NextWave());
    }

    private IEnumerator TransitionToFloorExit(bool isEmptyBoss = false, int emptyDaysLeft = 0)
    {
        isTransitioning = true;
        PlayerCombatVisual playerVisual = GetPlayerVisual();

        try
        {
            // 1. Clean up lingering combat bars and targets
            if (healthBarManager != null) healthBarManager.ClearEnemyHealthBars();
            if (targetSelector != null) targetSelector.ClearTarget();
            if (combatManager != null) combatManager.SetEnemies(new EnemyStats[0]);

            // 2. Hide active combat targeting UI
            if (CombatUI.Instance != null)
            {
                if (CombatUI.Instance.targetInfoPanel != null)
                    CombatUI.Instance.targetInfoPanel.SetActive(false);
                if (CombatUI.Instance.targetReticle != null)
                    CombatUI.Instance.targetReticle.gameObject.SetActive(false);

                if (!isEmptyBoss)
                {
                    if (CombatUI.Instance.turnBannerText != null)
                    {
                        CombatUI.Instance.turnBannerText.text = "HOÀN THÀNH ẢI CUỐI - TIẾN ĐẾN CỔNG RA";
                        CombatUI.Instance.turnBannerText.color = new Color(0.4f, 1f, 0.85f);
                    }
                    if (CombatUI.Instance.turnBannerBg != null)
                    {
                        CombatUI.Instance.turnBannerBg.color = new Color(0.08f, 0.22f, 0.18f, 0.9f);
                    }
                }
            }

            // 3. Player walking forward animation across the chamber
            float moveDuration = 1.8f;
            if (playerVisual != null)
            {
                playerVisual.PlayMoveTransition(moveDuration);
            }

            yield return WaitStandardMove;
        }
        finally
        {
            (playerVisual ?? GetPlayerVisual())?.StopMoveTransition();
            isTransitioning = false;
        }

        // 4. Update banner at destination
        if (CombatUI.Instance != null && CombatUI.Instance.turnBannerText != null)
        {
            CombatUI.Instance.turnBannerText.text = "CỔNG DỊCH CHUYỂN HẦM NGỤC";
            CombatUI.Instance.turnBannerText.color = new Color(1f, 0.85f, 0.3f);
            if (CombatUI.Instance.turnBannerBg != null)
            {
                CombatUI.Instance.turnBannerBg.color = new Color(0.24f, 0.18f, 0.08f, 0.92f);
            }
        }

        // 5. Ensure exit interactable exists and is set up
        if (exitInteractable == null)
        {
            exitInteractable = GetComponentInChildren<DungeonExitInteractable>(true);
            if (exitInteractable == null) exitInteractable = FindFirstObjectByType<DungeonExitInteractable>(FindObjectsInactive.Include);
            if (exitInteractable == null)
            {
                exitInteractable = DungeonExitInteractable.EnsureInstance();
                exitInteractable.transform.SetParent(transform, false);
            }
        }

        FloorData activeFloor = GetActiveFloor();
        int floorNum = (ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor >= 0)
            ? ProgressionManager.Instance.currentFloor
            : (activeFloor != null ? activeFloor.floorNumber : 1);

        PlayerStats pStats = (combatManager != null && combatManager.playerStats != null)
            ? combatManager.playerStats
            : (PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>());
        ItemContainer backpack = pStats != null ? pStats.itemContainer : null;

        if (exitInteractable != null)
        {
            exitInteractable.Setup(activeFloor, floorNum, backpack, onInteract: () =>
            {
                if (isEmptyBoss)
                {
                    FloorVictoryUI victoryUI = FloorVictoryUI.EnsureInstance();
                    if (victoryUI != null)
                    {
                        victoryUI.OpenEmptyBossRoom(activeFloor, floorNum, emptyDaysLeft,
                            onReturnToBase: () =>
                            {
                                exitInteractable?.Dismiss();
                                if (ProgressionManager.Instance != null)
                                {
                                    ProgressionManager.Instance.RetreatRun();
                                }
                                else if (SceneTransitionManager.Instance != null)
                                {
                                    SceneTransitionManager.Instance.LoadBase();
                                }
                                else
                                {
                                    UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
                                }
                            },
                            onNextFloor: () =>
                            {
                                exitInteractable?.Dismiss();
                                ProceedToNextFloor(floorNum + 1);
                            });
                    }
                    else
                    {
                        exitInteractable?.Dismiss();
                        ProceedToNextFloor(floorNum + 1);
                    }
                }
                else
                {
                    HandleFloorVictory();
                }
            });
        }
        else
        {
            if (isEmptyBoss)
            {
                ProceedToNextFloor(floorNum + 1);
            }
            else
            {
                HandleFloorVictory();
            }
        }
    }

    public void HandleFloorVictory()
    {
        FloorData activeFloor = GetActiveFloor();
        int floorNum = (ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor >= 0)
            ? ProgressionManager.Instance.currentFloor
            : (activeFloor != null ? activeFloor.floorNumber : 1);

        bool isFirstTime = false;
        if (floorNum == 0)
        {
            DungeonTutorialController.Instance?.OnTutorialFloorCompleted();
            isFirstTime = ProgressionManager.Instance != null && !ProgressionManager.Instance.HasClaimedFirstClearStats(0);
        }
        else if (ProgressionManager.Instance != null)
        {
            isFirstTime = ProgressionManager.Instance.RecordBossDefeated(floorNum);
        }

        PlayerStats pStats = (combatManager != null && combatManager.playerStats != null)
            ? combatManager.playerStats
            : (PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>());
        ItemContainer backpack = pStats != null ? pStats.itemContainer : null;

        FloorVictoryUI victoryUI = FloorVictoryUI.EnsureInstance();
        if (victoryUI != null)
        {
            victoryUI.Open(activeFloor, floorNum, backpack, isFirstTime,
                onReturnToBase: () =>
                {
                    exitInteractable?.Dismiss();
                    if (ProgressionManager.Instance != null)
                    {
                        ProgressionManager.Instance.CompleteRun();
                    }
                    else if (SceneTransitionManager.Instance != null)
                    {
                        SceneTransitionManager.Instance.LoadBase();
                    }
                    else
                    {
                        UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
                    }
                },
                onNextFloor: () =>
                {
                    exitInteractable?.Dismiss();
                    ProceedToNextFloor(floorNum + 1);
                });
        }
        else
        {
            if (CombatUI.Instance != null)
            {
                CombatUI.Instance.ShowVictoryScreen("CHIẾN THẮNG HẦM NGỤC!\n\nBạn đã vượt qua mọi chặng và đánh bại Thủ Lĩnh!\nToàn bộ chiến lợi phẩm và nông sản đã được bảo toàn.");
            }
            else if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.CompleteRun();
            }
        }
    }

    public void ProceedToNextFloor(int nextFloorNum)
    {
        StopAllCoroutines();
        isTransitioning = false;
        GetPlayerVisual()?.StopMoveTransition();
        Debug.Log($"[WaveManager] Transitioning directly to next floor: Floor {nextFloorNum}");
        PlayerStats.Instance?.SaveBackpack(false);
        if (exitInteractable != null)
        {
            exitInteractable.Dismiss();
        }
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.currentFloor = nextFloorNum;
            ProgressionManager.Instance.UnlockFloor(nextFloorNum);
        }

        // Decrement floor-duration buffs
        if (combatManager != null && combatManager.playerStats != null)
        {
            combatManager.playerStats.ReduceFloorBuffDuration();
        }

        if (healthBarManager != null)
        {
            healthBarManager.ClearEnemyHealthBars();
        }

        if (targetSelector != null)
        {
            targetSelector.ClearTarget();
        }

        if (combatManager != null)
        {
            combatManager.SetEnemies(new EnemyStats[0]);
        }

        for (int i = 0; i < runtimeInstantiatedWaves.Count; i++)
        {
            if (runtimeInstantiatedWaves[i] != null)
            {
                Destroy(runtimeInstantiatedWaves[i]);
            }
        }
        runtimeInstantiatedWaves.Clear();

        cachedActiveFloor = null;
        currentWaveIndex = -1;
        currentFloorScore = 0;
        lastResolvedType = (WaveData.WaveType)(-1);

        SetupFloorAndEnterEntrance();
    }

    private IEnumerator NextWave()
    {
        isTransitioning = true;

        float configuredDelay = CurrentWave != null ? CurrentWave.transitionDelay : 0f;
        float moveDuration = Mathf.Max(configuredDelay, 1.8f);
        PlayerCombatVisual playerVisual = GetPlayerVisual();

        try
        {
            // Player walking forward animation between stages
            if (playerVisual != null)
            {
                playerVisual.PlayMoveTransition(moveDuration);
            }

            yield return Mathf.Approximately(moveDuration, 1.8f) ? WaitStandardMove : new WaitForSeconds(moveDuration);
        }
        finally
        {
            (playerVisual ?? GetPlayerVisual())?.StopMoveTransition();
            isTransitioning = false;
        }

        currentWaveIndex++;

        // Reduce hunger and decrement turn buffs on stage transition
        PlayerStats pStatsTransition = (combatManager != null && combatManager.playerStats != null)
            ? combatManager.playerStats
            : (PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>());
        if (pStatsTransition != null)
        {
            pStatsTransition.OnStageTransition();
        }

        UpdateProgressBar();
        StartWave();
    }

    private void StartWave()
    {
        WaveData wave = CurrentWave;
        if (wave == null)
            return;

        WaveData.WaveType effectiveType = wave.waveType;

        int currentFloorNum = ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor >= 0
            ? ProgressionManager.Instance.currentFloor
            : (GetActiveFloor() != null ? GetActiveFloor().floorNumber : 1);

        // When merchant event has expired or is on cooldown, revert stage to a random encounter (Floor 0 tutorial stages are immune)
        if (currentFloorNum != 0 && effectiveType == WaveData.WaveType.Merchant && (!MerchantEvent.IsMerchantActiveForFloor(currentFloorNum) || GetMerchantCooldown() > 0))
        {
            Debug.Log($"[WaveManager] Merchant event time expired / on cooldown on Floor {currentFloorNum} (CD: {GetMerchantCooldown()}). Stage {currentWaveIndex + 1} reverts to Random tile.");
            effectiveType = WaveData.WaveType.Random;
        }

        // If this single wave is a Random Wave, dynamically calculate encounter type based on current score
        if (effectiveType == WaveData.WaveType.Random)
        {
            int minScore = wave.minTargetScore;
            int maxScore = wave.maxTargetScore;
            if (minScore == 0 && maxScore == 0 && floorGenerator != null)
            {
                minScore = floorGenerator.minTargetScore;
                maxScore = floorGenerator.maxTargetScore;
            }

            effectiveType = floorGenerator != null
                ? floorGenerator.DetermineRandomWaveType(currentFloorScore, lastResolvedType, minScore, maxScore)
                : WaveData.WaveType.Combat;

            Debug.Log($"[WaveManager] Wave {currentWaveIndex + 1} is Random. Dynamically calculated encounter type: {effectiveType} (Current Score: {currentFloorScore})");
        }

        // Update score balance tracking
        int scoreDelta = floorGenerator != null ? floorGenerator.GetScoreForWaveType(effectiveType) : 0;
        currentFloorScore += scoreDelta;
        lastResolvedType = effectiveType;

        Debug.Log($"[WaveManager] Starting Stage: {currentWaveIndex + 1}/{runtimeWaves.Length} | Type: {effectiveType} | Score Delta: {scoreDelta} | Floor Score: {currentFloorScore}");
        UpdateProgressBar();

        if (eventInteractable != null)
        {
            eventInteractable.Dismiss();
        }

        switch (effectiveType)
        {
            case WaveData.WaveType.Combat:
                AudioManager.Instance?.PlayCombatMusic();
                SpawnEnemies(wave, isAmbush: false);
                break;

            case WaveData.WaveType.Boss:
                bool bossAvailable = ProgressionManager.Instance == null || ProgressionManager.Instance.IsBossAvailable(currentFloorNum);

                if (bossAvailable)
                {
                    AudioManager.Instance?.PlayBossMusic();
                    SpawnEnemies(wave, isAmbush: false);
                }
                else
                {
                    AudioManager.Instance?.PlayDungeonMusic();
                    HandleEmptyBossStage(currentFloorNum);
                }
                break;

            case WaveData.WaveType.Camp:
                AudioManager.Instance?.PlayCampMusic();
                HandleCampStage();
                break;

            case WaveData.WaveType.Merchant:
                AudioManager.Instance?.PlayMerchantMusic();
                HandleMerchantStage();
                break;

            case WaveData.WaveType.Event:
                AudioManager.Instance?.PlayDungeonMusic();
                HandleEventStage();
                break;

            case WaveData.WaveType.Reward:
                AudioManager.Instance?.PlayDungeonMusic();
                HandleRewardStage();
                break;
        }
    }

    private void HandleEmptyBossStage(int floorNum)
    {
        int daysLeft = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetDaysUntilBossReset(floorNum) : 0;
        Debug.Log($"[WaveManager] Reached Boss Stage of Floor {floorNum}, but Boss has not reset yet (Days remaining: {daysLeft}). Boss room is peaceful and empty.");

        if (healthBarManager != null)
        {
            healthBarManager.ClearEnemyHealthBars();
        }

        if (CombatUI.Instance != null)
        {
            CombatUI.Instance.LogMessage($"[Phòng Trùm Trống] Thủ Lĩnh Tầng {floorNum} chưa hồi sinh (còn {daysLeft} ngày). Khu vực hoàn toàn an toàn!");
            if (CombatUI.Instance.turnBannerText != null)
            {
                CombatUI.Instance.turnBannerText.text = "PHÒNG TRỐNG (BOSS CHƯA HỒI SINH) - TIẾN ĐẾN CỔNG RA";
                CombatUI.Instance.turnBannerText.color = new Color(0.4f, 1f, 0.6f);
            }
            if (CombatUI.Instance.turnBannerBg != null)
            {
                CombatUI.Instance.turnBannerBg.color = new Color(0.12f, 0.28f, 0.18f, 0.9f);
            }
        }

        StartCoroutine(TransitionToFloorExit(isEmptyBoss: true, emptyDaysLeft: daysLeft));
    }
    #endregion

}
