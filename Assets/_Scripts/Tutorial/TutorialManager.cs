using UnityEngine;

/// <summary>
/// Master State Machine and Quest Manager for the Harvest & Hollow Tutorial.
/// Organically guides the player through 7 core action milestones:
/// Movement -> Farming -> Cooking -> Safe Chest -> Statue (Boss Gate) -> Dungeon Entrance -> Combat.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    public enum TutorialStep
    {
        None = 0,
        IntroCutscene = 1,
        Movement = 2,
        OpenInventory = 3,
        HarvestCrop = 4,
        PlantSeed = 5,
        Cooking = 6,
        HomeChest = 7,
        GoddessStatue = 8,
        DungeonGate = 9,
        Combat = 10,
        Completed = 11
    }

    public enum TutorialInteraction
    {
        Inventory,
        HarvestCrop,
        PlantSeed,
        Cooking,
        HomeChest,
        GoddessStatue,
        DungeonGate,
        BedSleep
    }

    [Header("Rebuild Toggle")]
    [Tooltip("When true, old tutorial flow is bypassed so new mechanics are never blocked.")]
    public bool disableTutorial = true;

    [Header("Current Progress")]
    [SerializeField] private TutorialStep currentStep = TutorialStep.None;
    private bool? _cachedTutorialDone;
    public TutorialStep CurrentStep => disableTutorial ? TutorialStep.Completed : currentStep;
    public bool IsTutorialCompleted => disableTutorial || currentStep == TutorialStep.Completed || (_cachedTutorialDone ??= PlayerPrefs.GetInt(TutorialDoneKey, 0) == 1);

    /// <summary>
    /// True when input/interaction must be completely suspended (e.g. during cinematic cutscenes).
    /// </summary>
    public bool IsInputBlocked
    {
        get
        {
            if (disableTutorial) return false;
            if (IntroCutsceneController.Instance != null && IntroCutsceneController.Instance.IsPlaying) return true;
            return false;
        }
    }

    public bool IsInteractionAllowed(TutorialInteraction interaction)
    {
        if (disableTutorial || IsTutorialCompleted || currentStep == TutorialStep.Completed)
            return true;

        if (IsInputBlocked)
            return false;

        // Bed sleep is strictly prohibited throughout the entire tutorial
        if (interaction == TutorialInteraction.BedSleep)
            return false;

        switch (currentStep)
        {
            case TutorialStep.None:
            case TutorialStep.IntroCutscene:
                return false;

            case TutorialStep.Movement:
                // Only movement is allowed. Do NOT allow inventory or any interactions.
                return false;

            case TutorialStep.OpenInventory:
                return interaction == TutorialInteraction.Inventory;

            case TutorialStep.HarvestCrop:
                return interaction == TutorialInteraction.HarvestCrop || interaction == TutorialInteraction.Inventory;

            case TutorialStep.PlantSeed:
                return interaction == TutorialInteraction.PlantSeed || interaction == TutorialInteraction.HarvestCrop || interaction == TutorialInteraction.Inventory;

            case TutorialStep.Cooking:
                return interaction == TutorialInteraction.Cooking || interaction == TutorialInteraction.HarvestCrop || interaction == TutorialInteraction.PlantSeed || interaction == TutorialInteraction.Inventory;

            case TutorialStep.HomeChest:
                return interaction == TutorialInteraction.HomeChest || interaction == TutorialInteraction.Cooking || interaction == TutorialInteraction.HarvestCrop || interaction == TutorialInteraction.PlantSeed || interaction == TutorialInteraction.Inventory;

            case TutorialStep.GoddessStatue:
                return interaction == TutorialInteraction.GoddessStatue || interaction == TutorialInteraction.HomeChest || interaction == TutorialInteraction.Cooking || interaction == TutorialInteraction.HarvestCrop || interaction == TutorialInteraction.PlantSeed || interaction == TutorialInteraction.Inventory;

            case TutorialStep.DungeonGate:
                return interaction == TutorialInteraction.DungeonGate || interaction == TutorialInteraction.GoddessStatue || interaction == TutorialInteraction.HomeChest || interaction == TutorialInteraction.Cooking || interaction == TutorialInteraction.HarvestCrop || interaction == TutorialInteraction.PlantSeed || interaction == TutorialInteraction.Inventory;

            case TutorialStep.Combat:
                return interaction != TutorialInteraction.BedSleep;

            default:
                return false;
        }
    }

    public const string TutorialDoneKey = "HarvestHollow_Tutorial_Completed";
    public const string TutorialStepKey = "HarvestHollow_Tutorial_CurrentStep";
    public const string DungeonTutorialDoneKey = "HarvestHollow_DungeonTutorial_Completed";
    public const string CombatTutorialDoneKey = "HarvestHollow_CombatTutorial_Completed";

    private Vector3 lastPlayerPos;
    private bool hasTrackedFirstPos = false;
    private float distanceTraveled = 0f;
    private float lastReportedProgress = -1f;
    private int cropsHarvestedInTutorial = 0;
    private const int RequiredHarvestCount = 3;
    private bool isAdvancingStep = false;
    private bool _hasStartedFlowThisScene = false;

    private static System.Collections.Generic.HashSet<ItemData> _cookedDishCache;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        _lastEnsureTutorialCropsTime = -1f;
        _cookedDishCache = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitialize()
    {
        if (Instance == null)
        {
            Instance = FindFirstObjectByType<TutorialManager>(FindObjectsInactive.Include);
        }

        if (Instance == null) return;

        string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(activeScene) || activeScene == "Base" || activeScene.Contains("Base"))
        {
            Instance.EnsureTutorialCropsReady(force: true);
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (Application.isPlaying) DontDestroyOnLoad(gameObject);

        // If tutorial is disabled or player already has progression, complete tutorial immediately
        bool isAlreadyCompleted = disableTutorial
                               || PlayerPrefs.GetInt(TutorialDoneKey, 0) == 1
                               || PlayerPrefs.GetInt("Farm_CurrentDay", 1) > 1
                               || PlayerPrefs.GetInt("Dungeon_HighestUnlockedFloor", 1) > 1;

        if (isAlreadyCompleted)
        {
            currentStep = TutorialStep.Completed;
            _cachedTutorialDone = true;
            PlayerPrefs.SetInt(TutorialDoneKey, 1);
            PlayerPrefs.SetInt(TutorialStepKey, (int)TutorialStep.Completed);
            PlayerPrefs.SetInt(DungeonTutorialDoneKey, 1);
            PlayerPrefs.SetInt(CombatTutorialDoneKey, 1);
            PlayerPrefs.SetInt("HarvestHollow_IntroCutscene_Played", 1);
            PlayerPrefs.Save();
        }
        else
        {
            int savedStep = PlayerPrefs.GetInt(TutorialStepKey, (int)TutorialStep.IntroCutscene);
            currentStep = (TutorialStep)savedStep;
        }

        if (currentStep != TutorialStep.Completed)
        {
            EnsureTutorialCropsReady(force: true);
        }
    }

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        _hasStartedFlowThisScene = false;
        if (scene.name == "Base" || scene.name.Contains("Base"))
        {
            EnsureTutorialCropsReady(force: true);

            if (IsTutorialCompleted || currentStep == TutorialStep.Completed)
            {
                TutorialDialogueUI.Instance?.HideDialogue();
                return;
            }

            // If Main Menu is currently open in Base, wait until it closes
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen)
            {
                return;
            }

            StartTutorialFlow();
        }
    }

    private void Start()
    {
        // Check if tutorial is already finished
        if (IsTutorialCompleted || currentStep == TutorialStep.Completed)
        {
            currentStep = TutorialStep.Completed;
            TutorialDialogueUI.Instance?.HideDialogue();
            return;
        }

        // If Main Menu is currently open, wait until player closes it or chooses New Game/Continue
        if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen)
        {
            return;
        }

        if (!_hasStartedFlowThisScene)
        {
            StartTutorialFlow();
        }
    }

    /// <summary>
    /// Called when MainMenuUI closes so the tutorial can resume or start.
    /// </summary>
    public void OnMainMenuClosed()
    {
        if (IsTutorialCompleted || currentStep == TutorialStep.Completed)
        {
            TutorialDialogueUI.Instance?.HideDialogue();
            return;
        }

        string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (!string.IsNullOrEmpty(activeScene) && activeScene != "Base")
        {
            return;
        }

        if (!_hasStartedFlowThisScene)
        {
            StartTutorialFlow();
        }
    }

    public void StartTutorialFlow()
    {
        if (_hasStartedFlowThisScene)
            return;

        if (IsTutorialCompleted || currentStep == TutorialStep.Completed)
        {
            TutorialDialogueUI.Instance?.HideDialogue();
            return;
        }

        _hasStartedFlowThisScene = true;

        EnsureTutorialCropsReady(force: true);

        int savedStep = PlayerPrefs.GetInt(TutorialStepKey, (int)TutorialStep.IntroCutscene);
        currentStep = (TutorialStep)savedStep;

        if (currentStep == TutorialStep.None || currentStep == TutorialStep.IntroCutscene)
        {
            bool cutscenePlayed = PlayerPrefs.GetInt("HarvestHollow_IntroCutscene_Played", 0) == 1;
            if (!cutscenePlayed && IntroCutsceneController.Instance != null)
            {
                currentStep = TutorialStep.IntroCutscene;
                IntroCutsceneController.Instance.PlayIntroCutscene();
            }
            else
            {
                OnIntroCutsceneFinished();
            }
        }
        else if (currentStep == TutorialStep.Combat)
        {
            if (PlayerPrefs.GetInt(TutorialDoneKey, 0) == 1)
            {
                currentStep = TutorialStep.Completed;
            }
            else
            {
                // Returned before completing combat (e.g. retreated) -> guide player back to Dungeon Gate
                SetStep(TutorialStep.DungeonGate);
            }
        }
        else
        {
            SetStep(currentStep);
        }
    }

    private static float _lastEnsureTutorialCropsTime = -1f;

    /// <summary>
    /// Ensures 6 closest farm plots to the player have ripe, mature carrots ready for harvesting,
    /// and grants 3 carrot seeds so the player has enough resources for cooking, planting, and statue offerings.
    /// </summary>
    public void EnsureTutorialCropsReady(bool force = false)
    {
        // If tutorial has already completed, do not tamper with user's farm
        if (PlayerPrefs.GetInt(TutorialDoneKey, 0) == 1) return;

        // Prevent duplicate scene-wide scans within the same fraction of a second unless forced
        if (!force && Time.realtimeSinceStartup - _lastEnsureTutorialCropsTime < 0.25f) return;
        _lastEnsureTutorialCropsTime = Time.realtimeSinceStartup;

        FarmPlot[] allPlots = Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        if (allPlots == null || allPlots.Length == 0) return;

        int readyCount = 0;
        for (int i = 0; i < allPlots.Length; i++)
        {
            if (allPlots[i] != null && allPlots[i].currentState == FarmPlot.State.Ready && allPlots[i].currentCrop != null)
            {
                readyCount++;
            }
        }

        // Prepare 6 plots closest to the house/bed with ripe Carrots if fewer than 4 ready crops exist
        if (readyCount < 4)
        {
            CropData carrot = GetCarrotCropData();

            // Fallback: search available crops directly on scene plots
            if (carrot == null)
            {
                for (int i = 0; i < allPlots.Length; i++)
                {
                    if (allPlots[i] != null && allPlots[i].availableCrops != null)
                    {
                        for (int j = 0; j < allPlots[i].availableCrops.Count; j++)
                        {
                            var avail = allPlots[i].availableCrops[j];
                            if (IsCarrotCrop(avail))
                            {
                                carrot = avail;
                                break;
                            }
                        }
                    }
                    if (carrot != null) break;
                }
            }

            // Final fallback: first non-null CropData
            if (carrot == null)
            {
                CropData[] allCrops = GameAssetHelper.LoadAll<CropData>();
                if (allCrops != null)
                {
                    for (int i = 0; i < allCrops.Length; i++)
                    {
                        if (allCrops[i] != null)
                        {
                            carrot = allCrops[i];
                            break;
                        }
                    }
                }
            }

            if (carrot != null)
            {
                // Fixed reference anchor: Eastern entrance of farm plots towards the house / bed
                Vector3 farmEntranceAnchor = new Vector3(12f, 0.5f, 0f);
                System.Array.Sort(allPlots, (a, b) =>
                    Vector3.Distance(a.transform.position, farmEntranceAnchor).CompareTo(Vector3.Distance(b.transform.position, farmEntranceAnchor)));

                int countToPlant = Mathf.Min(6, allPlots.Length);
                for (int i = 0; i < countToPlant; i++)
                {
                    FarmPlot p = allPlots[i];
                    if (p != null)
                    {
                        // Never overwrite a plot that is already planted by the player
                        if (p.currentState == FarmPlot.State.Planted) continue;

                        p.currentState = FarmPlot.State.Ready;
                        p.currentCrop = carrot;
                        int maxStage = (carrot.growthStages != null && carrot.growthStages.Length > 0) ? carrot.growthStages.Length - 1 : 0;
                        p.currentStage = maxStage;
                        p.currentGrowthDay = carrot.growthTime * maxStage;
                        p.daysInCurrentStage = carrot.growthTime;
                        p.UpdateCropVisual();
                        p.SavePlotData(true);
                    }
                }

                // Grant 3 Carrot Seeds to player's inventory so they can practice planting
                PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : Object.FindFirstObjectByType<PlayerStats>();
                if (ps != null && ps.itemContainer != null && carrot.seedItem != null)
                {
                    if (!ps.itemContainer.HasItem(carrot.seedItem))
                    {
                        ps.itemContainer.AddItem(carrot.seedItem, 3);
                        ps.SaveBackpack(false);
                    }
                }
            }
        }
    }

    private FarmPlot GetNearestPlot(FarmPlot.State state)
    {
        FarmPlot[] plots = Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        if (plots == null || plots.Length == 0) return null;

        Vector3 pPos = PlayerMovement.Instance != null ? PlayerMovement.Instance.transform.position : new Vector3(12f, 0.5f, 0f);
        System.Array.Sort(plots, (a, b) =>
            Vector3.Distance(a.transform.position, pPos).CompareTo(Vector3.Distance(b.transform.position, pPos)));

        for (int i = 0; i < plots.Length; i++)
        {
            if (plots[i] != null && plots[i].currentState == state)
            {
                return plots[i];
            }
        }
        return plots[0];
    }

    private static bool IsCarrotCrop(CropData crop)
    {
        if (crop == null) return false;
        if (!string.IsNullOrEmpty(crop.name) && crop.name.IndexOf("carrot", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return true;
        if (!string.IsNullOrEmpty(crop.cropName) &&
            (crop.cropName.IndexOf("carrot", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
             crop.cropName.IndexOf("cà rốt", System.StringComparison.OrdinalIgnoreCase) >= 0))
            return true;
        if (crop.producedItem != null && !string.IsNullOrEmpty(crop.producedItem.name) &&
            crop.producedItem.name.IndexOf("carrot", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return true;
        return false;
    }

    private static bool IsCookedDish(ItemData item)
    {
        if (item == null) return false;

        if (_cookedDishCache == null)
        {
            _cookedDishCache = new System.Collections.Generic.HashSet<ItemData>();
            RecipeData[] recipes = GameAssetHelper.LoadAll<RecipeData>();
            if (recipes != null)
            {
                for (int i = 0; i < recipes.Length; i++)
                {
                    if (recipes[i] != null && recipes[i].resultFood != null)
                    {
                        _cookedDishCache.Add(recipes[i].resultFood);
                    }
                }
            }
        }

        if (_cookedDishCache.Contains(item)) return true;

        string n = item.name ?? "";
        string iname = item.itemName ?? "";
        return n.IndexOf("soup", System.StringComparison.OrdinalIgnoreCase) >= 0
            || iname.IndexOf("súp", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("salad", System.StringComparison.OrdinalIgnoreCase) >= 0
            || iname.IndexOf("salad", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("stew", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("butter", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("spicy", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public CropData GetCarrotCropData()
    {
        CropData[] allCrops = GameAssetHelper.LoadAll<CropData>();
        if (allCrops != null)
        {
            for (int i = 0; i < allCrops.Length; i++)
            {
                if (IsCarrotCrop(allCrops[i]))
                {
                    return allCrops[i];
                }
            }
        }

        FarmPlot[] allPlots = Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        if (allPlots != null)
        {
            for (int i = 0; i < allPlots.Length; i++)
            {
                if (allPlots[i] != null && allPlots[i].availableCrops != null)
                {
                    for (int j = 0; j < allPlots[i].availableCrops.Count; j++)
                    {
                        if (IsCarrotCrop(allPlots[i].availableCrops[j]))
                        {
                            return allPlots[i].availableCrops[j];
                        }
                    }
                }
            }
        }
        return null;
    }

    public int GetItemCount(ItemContainer container, ItemData item)
    {
        if (container == null || item == null || container.itemSlots == null) return 0;
        int count = 0;
        for (int i = 0; i < container.itemSlots.Length; i++)
        {
            var slot = container.itemSlots[i];
            if (slot != null && ItemContainer.IsItemMatch(slot.itemData, item))
            {
                count += slot.amount;
            }
        }
        return count;
    }

    public void EnsureItemInInventory(ItemData item, int minCount)
    {
        if (item == null) return;
        PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : Object.FindFirstObjectByType<PlayerStats>();
        if (ps != null && ps.itemContainer != null)
        {
            int currentCount = 0;
            for (int i = 0; i < ps.itemContainer.itemSlots.Length; i++)
            {
                var slot = ps.itemContainer.itemSlots[i];
                if (slot != null && ItemContainer.IsItemMatch(slot.itemData, item))
                {
                    currentCount += slot.amount;
                }
            }
            if (currentCount < minCount)
            {
                ps.itemContainer.AddItem(item, minCount - currentCount);
                ps.SaveBackpack(false);
            }
        }
    }

    private float _nextCookingCheckTime = 0f;

    private void Update()
    {
        if (currentStep == TutorialStep.Completed || currentStep == TutorialStep.None || currentStep == TutorialStep.IntroCutscene) return;

        // Step 1: Track movement
        if (currentStep == TutorialStep.Movement)
        {
            PlayerMovement pm = PlayerMovement.Instance;
            if (pm != null)
            {
                if (!hasTrackedFirstPos)
                {
                    lastPlayerPos = pm.transform.position;
                    hasTrackedFirstPos = true;
                }
                else
                {
                    float delta = Vector3.Distance(pm.transform.position, lastPlayerPos);
                    if (delta > 0.001f)
                    {
                        distanceTraveled += delta;
                        lastPlayerPos = pm.transform.position;
                    }
                }

                const float requiredDistance = 2.0f;
                if (Mathf.Abs(distanceTraveled - lastReportedProgress) >= 0.1f || distanceTraveled >= requiredDistance)
                {
                    lastReportedProgress = distanceTraveled;
                    TutorialDialogueUI.Instance?.UpdateDynamicProgress(
                        $"Tiến độ di chuyển: <color=#9A3D00><b>{Mathf.Min(requiredDistance, distanceTraveled):F1}m / {requiredDistance:F1}m</b></color>"
                    );
                }
                if (distanceTraveled >= requiredDistance)
                {
                    AdvanceToNextStep();
                }
            }
        }
        // Step 2: Track opening inventory
        else if (currentStep == TutorialStep.OpenInventory)
        {
            if (InventoryController.Instance != null && InventoryController.Instance.IsInventoryOpen)
            {
                AdvanceToNextStep();
            }
        }
        // Step 3: Harvest crop fail-safe
        else if (currentStep == TutorialStep.HarvestCrop)
        {
            if (cropsHarvestedInTutorial >= RequiredHarvestCount)
            {
                AdvanceToNextStep();
            }
        }
        // Step 5: Cooking fail-safe (throttled to 4 checks/sec instead of per-frame string scanning)
        else if (currentStep == TutorialStep.Cooking)
        {
            if (Time.unscaledTime >= _nextCookingCheckTime)
            {
                _nextCookingCheckTime = Time.unscaledTime + 0.25f;
                PlayerStats ps = PlayerStats.Instance;
                if (ps != null && ps.itemContainer != null)
                {
                    for (int i = 0; i < ps.itemContainer.itemSlots.Length; i++)
                    {
                        var slot = ps.itemContainer.itemSlots[i];
                        if (slot != null && slot.itemData != null && slot.amount > 0 && IsCookedDish(slot.itemData))
                        {
                            AdvanceToNextStep();
                            break;
                        }
                    }
                }
            }
        }
        // Step 7: Goddess Statue fail-safe
        else if (currentStep == TutorialStep.GoddessStatue)
        {
            if (ProgressionManager.Instance != null && ProgressionManager.Instance.permanentATK > 0)
            {
                AdvanceToNextStep();
            }
        }
    }

    public void OnIntroCutsceneFinished()
    {
        EnsureTutorialCropsReady(force: true);
        SetStep(TutorialStep.Movement);
    }

    public void SetStep(TutorialStep newStep)
    {
        isAdvancingStep = false;
        currentStep = newStep;
        PlayerPrefs.SetInt(TutorialStepKey, (int)currentStep);

        // Always ensure tutorial crops are visible on all early steps
        if (currentStep <= TutorialStep.HarvestCrop)
        {
            EnsureTutorialCropsReady(force: true);
        }

        switch (currentStep)
        {
            case TutorialStep.None:
            case TutorialStep.IntroCutscene:
                TutorialDialogueUI.Instance?.HideDialogue();
                break;

            case TutorialStep.Movement:
                distanceTraveled = 0f;
                lastReportedProgress = -1f;
                hasTrackedFirstPos = false;
                lastPlayerPos = PlayerMovement.Instance != null ? PlayerMovement.Instance.transform.position : Vector3.zero;
                TutorialDialogueUI.Instance?.ShowStep(new TutorialStepInfo
                {
                    stepIndex = 1,
                    totalSteps = 8,
                    objectiveTitle = "Di Chuyển Quanh Nông Trại",
                    targetLabel = "",
                    actionKeyPrompt = "[WASD] / [Shift] Chạy Nhanh",
                    actionInstruction = "Dùng <color=#166534><b>[W][A][S][D]</b></color> để đi, giữ <color=#166534><b>[Shift]</b></color> để chạy nhanh.",
                    fullDialogue = "Chào bạn! Tôi là Tinh Linh Mầm Cây.\n" +
                                   "- Dùng <color=#166534><b>[W, A, S, D]</b></color> để di chuyển, giữ <color=#166534><b>[Shift]</b></color> để chạy nhanh.\n" +
                                   "Hãy bước vài bước (2m) quanh sân để làm quen nhé!",
                    targetPosition = null,
                    targetTransform = null
                });
                break;

            case TutorialStep.OpenInventory:
                TutorialDialogueUI.Instance?.ShowStep(new TutorialStepInfo
                {
                    stepIndex = 2,
                    totalSteps = 8,
                    objectiveTitle = "Mở Ba Lô",
                    targetLabel = "",
                    actionKeyPrompt = "[I] / [B] MỞ TÚI ĐỒ",
                    actionInstruction = "Nhấn <color=#9A3D00><b>[I]</b></color> hoặc <color=#9A3D00><b>[B]</b></color> để mở Ba lô.",
                    fullDialogue = "Nhấn <color=#9A3D00><b>[I]</b></color> hoặc <color=#9A3D00><b>[B]</b></color> mở Ba lô xem nông sản và hạt giống.\n" +
                                   "- Kéo thả để sắp xếp; hàng đầu tiên là thanh Hotbar ở đáy màn hình.\n" +
                                   "- Xem xong nhấn <color=#9A3D00><b>[I]</b></color> hoặc <color=#9A3D00><b>[ESC]</b></color> để đóng.",
                    targetPosition = null,
                    targetTransform = null
                });
                break;

            case TutorialStep.HarvestCrop:
                EnsureTutorialCropsReady();
                cropsHarvestedInTutorial = 0;

                FarmPlot targetPlot = GetNearestPlot(FarmPlot.State.Ready);
                Vector3 targetPos = targetPlot != null ? targetPlot.transform.position : new Vector3(-0.5f, -2.5f, 0f);

                TutorialDialogueUI.Instance?.ShowStep(new TutorialStepInfo
                {
                    stepIndex = 3,
                    totalSteps = 8,
                    objectiveTitle = "Thu Hoạch Cà Rốt",
                    targetLabel = "Ô Đất Cà Rốt Chín",
                    actionKeyPrompt = "[CLICK CHUỘT TRÁI] THU HOẠCH (0/3)",
                    actionInstruction = "Sang ruộng bên trái, <color=#9A3D00><b>Click Chuột Trái</b></color> vào 3 luống Cà Rốt chín.",
                    fullDialogue = "Ở đây không dùng tiền vàng — nông sản chính là sức mạnh!\n" +
                                   "- Theo mũi tên sang ruộng trái và <color=#9A3D00><b>Click Chuột Trái</b></color> vào 3 luống Cà Rốt chín để thu hoạch.",
                    targetPosition = targetPos,
                    targetTransform = targetPlot != null ? targetPlot.transform : null
                });
                break;

            case TutorialStep.PlantSeed:
                CropData cCrop = GetCarrotCropData();
                if (cCrop != null && cCrop.seedItem != null)
                {
                    EnsureItemInInventory(cCrop.seedItem, 3);
                }

                FarmPlot emptyPlot = GetNearestPlot(FarmPlot.State.Empty);
                Vector3 emptyPos = emptyPlot != null ? emptyPlot.transform.position : new Vector3(-0.5f, -2.5f, 0f);

                TutorialDialogueUI.Instance?.ShowStep(new TutorialStepInfo
                {
                    stepIndex = 4,
                    totalSteps = 8,
                    objectiveTitle = "Gieo Hạt Giống",
                    targetLabel = "Ô Đất Trống",
                    actionKeyPrompt = "Chọn Hạt -> Click Chuột Vào Đất",
                    actionInstruction = "Chọn <color=#166534><b>Hạt Cà Rốt</b></color> trên Hotbar rồi <color=#9A3D00><b>Click Trái</b></color> vào ô đất trống.",
                    fullDialogue = "Đừng để đất trống nhé!\n" +
                                   "- Chọn <color=#166534><b>[Hạt Giống Cà Rốt]</b></color> ở Hotbar, rồi <color=#9A3D00><b>Click Trái</b></color> vào ô đất trống.\n" +
                                   "- <color=#9A3D00><b>Mẹo:</b></color> Vượt mỗi 2 phòng hầm ngục = 1 ngày ở nông trại, cây sẽ tự lớn.",
                    targetPosition = emptyPos,
                    targetTransform = emptyPlot != null ? emptyPlot.transform : null
                });
                break;

            case TutorialStep.Cooking:
                CropData cCropCook = GetCarrotCropData();
                if (cCropCook != null && cCropCook.producedItem != null)
                {
                    EnsureItemInInventory(cCropCook.producedItem, 8);
                }

                CookingManager.Instance?.EnsureKitchenStationInBase();
                KitchenStation kitchen = KitchenStation.Instance != null ? KitchenStation.Instance : Object.FindFirstObjectByType<KitchenStation>();
                Vector3 kPos = kitchen != null ? kitchen.transform.position : new Vector3(15.365f, -3.413f, 0f);

                TutorialDialogueUI.Instance?.ShowStep(new TutorialStepInfo
                {
                    stepIndex = 5,
                    totalSteps = 8,
                    objectiveTitle = "Nấu Ăn & Độ No",
                    targetLabel = "Bếp Lửa Trại",
                    actionKeyPrompt = "[E] MỞ BẾP -> [Nấu Ăn]",
                    actionInstruction = "Đến Bếp Lửa, nhấn <color=#9A3D00><b>[E]</b></color>, chọn Súp Cà Rốt và bấm <color=#B34700><b>[Nấu Ăn]</b></color>.",
                    fullDialogue = "Đến Bếp Lửa nhấn <color=#9A3D00><b>[E]</b></color>, nấu <color=#B34700><b>[Súp Cà Rốt]</b></color> (tốn 4 Cà Rốt).\n" +
                                   "- <color=#166534><b>Tốc Độ:</b></color> Cao hơn sẽ đánh trước! Súp cộng +2 Tốc độ.\n" +
                                   "- <color=#9A3D00><b>Độ No:</b></color> Giữ mốc <color=#166534><b>No Nê (30-79%)</b></color> để nhận +2 Công, +1 Thủ, +2 Tốc (tránh <color=#A61C1C><b>Đói <30%</b></color> hoặc <color=#B34700><b>Bội thực >=80%</b></color>).",
                    targetPosition = kPos,
                    targetTransform = kitchen != null ? kitchen.transform : null
                });
                break;

            case TutorialStep.HomeChest:
                // Ensure player has the 4 carrots in backpack before opening chest, so they see them clearly
                CropData cCropChest = GetCarrotCropData();
                if (cCropChest != null && cCropChest.producedItem != null)
                {
                    EnsureItemInInventory(cCropChest.producedItem, 4);
                }

                HomeChest chest = HomeChest.Instance != null ? HomeChest.Instance : Object.FindFirstObjectByType<HomeChest>();
                Vector3 cPos = chest != null ? chest.transform.position : new Vector3(10.985f, -1.701f, 0f);

                TutorialDialogueUI.Instance?.ShowStep(new TutorialStepInfo
                {
                    stepIndex = 6,
                    totalSteps = 8,
                    objectiveTitle = "Cất Đồ Vào Rương Nhà",
                    targetLabel = "Rương Nhà An Toàn",
                    actionKeyPrompt = "[E] MỞ RƯƠNG -> Cất Hạt Giống",
                    actionInstruction = "Mở Rương Nhà (<color=#9A3D00><b>[E]</b></color>), cất Hạt Giống. Giữ lại 4 Cà Rốt & Súp!",
                    fullDialogue = "Ngã trong hầm ngục sẽ <color=#A61C1C><b>mất hết đồ trong Ba lô</b></color>!\n" +
                                   "- Nhấn <color=#9A3D00><b>[E]</b></color> mở Rương Nhà và <color=#166534><b>cất các túi Hạt Giống</b></color> cho an toàn.\n" +
                                   "- <color=#9A3D00><b>Giữ lại:</b></color> 4 củ Cà Rốt (dâng Tượng) và bát Súp (chiến đấu).",
                    targetPosition = cPos,
                    targetTransform = chest != null ? chest.transform : null
                });
                break;

            case TutorialStep.GoddessStatue:
                CropData cCropStatue = GetCarrotCropData();
                if (cCropStatue != null && cCropStatue.producedItem != null)
                {
                    EnsureItemInInventory(cCropStatue.producedItem, 4);
                }

                Statue statue = Statue.Instance != null ? Statue.Instance : Object.FindFirstObjectByType<Statue>();
                Vector3 sPos = statue != null ? statue.GetStatueCenter() : new Vector3(40.5f, 10.9f, 0f);

                TutorialDialogueUI.Instance?.ShowStep(new TutorialStepInfo
                {
                    stepIndex = 7,
                    totalSteps = 8,
                    objectiveTitle = "Dâng Lễ Tượng Nữ Thần",
                    targetLabel = "Tượng Nữ Thần",
                    actionKeyPrompt = "[E] DÂNG LỄ (4 Cà Rốt)",
                    actionInstruction = "Đến Tượng phía Đông, nhấn <color=#9A3D00><b>[E]</b></color>, dâng 4 Cà Rốt nhận <color=#A61C1C><b>+1 Công</b></color>.",
                    fullDialogue = "Tượng Nữ Thần giúp đổi nông sản lấy chỉ số vĩnh viễn:\n" +
                                   "- Nhấn <color=#9A3D00><b>[E]</b></color> tại Tượng, chọn Trụ Chiến Binh và bấm <color=#B34700><b>[Dâng Lễ Nhanh]</b></color> (4 Cà Rốt).\n" +
                                   "- Bạn sẽ nhận ngay <color=#A61C1C><b>+1 Công vĩnh viễn</b></color>!",
                    targetPosition = sPos,
                    targetTransform = statue != null ? statue.transform : null
                });
                break;

            case TutorialStep.DungeonGate:
                DungeonEntrance entrance = DungeonEntrance.Instance != null ? DungeonEntrance.Instance : Object.FindFirstObjectByType<DungeonEntrance>();
                Vector3 dPos = entrance != null ? entrance.transform.position : new Vector3(40.506f, -6.311f, 0f);

                TutorialDialogueUI.Instance?.ShowStep(new TutorialStepInfo
                {
                    stepIndex = 8,
                    totalSteps = 8,
                    objectiveTitle = "Vào Hầm Ngục Hướng Dẫn",
                    targetLabel = "Cổng Hầm Ngục",
                    actionKeyPrompt = "[E] VÀO HẦM NGỤC",
                    actionInstruction = "Đến Cổng Hầm Ngục cạnh Tượng, nhấn <color=#9A3D00><b>[E]</b></color> để vào Tầng 0.",
                    fullDialogue = "Mọi thứ đã sẵn sàng!\n" +
                                   "- Đến Cổng Hầm Ngục ngay cạnh Tượng và nhấn <color=#9A3D00><b>[E]</b></color> để vào Hầm Ngục Hướng Dẫn (Tầng 0).",
                    targetPosition = dPos,
                    targetTransform = entrance != null ? entrance.transform : null
                });
                break;

            case TutorialStep.Combat:
                TutorialDialogueUI.Instance?.HideDialogue();
                break;

            case TutorialStep.Completed:
                PlayerPrefs.SetInt(TutorialDoneKey, 1);
                PlayerPrefs.Save();
                TutorialDialogueUI.Instance?.HideDialogue();
                break;
        }
    }

    public void AdvanceToNextStep()
    {
        if (isAdvancingStep) return;
        isAdvancingStep = true;

        int next = (int)currentStep + 1;
        if (next <= (int)TutorialStep.Completed)
        {
            if (TutorialDialogueUI.Instance != null)
            {
                TutorialDialogueUI.Instance.ShowCompletionFeedback(() =>
                {
                    isAdvancingStep = false;
                    SetStep((TutorialStep)next);
                });
            }
            else
            {
                isAdvancingStep = false;
                SetStep((TutorialStep)next);
            }
        }
        else
        {
            isAdvancingStep = false;
        }
    }

    // Callbacks from other game systems:
    public void NotifyCropHarvested()
    {
        if (currentStep == TutorialStep.HarvestCrop)
        {
            cropsHarvestedInTutorial++;
            TutorialDialogueUI.Instance?.UpdateDynamicProgress(
                $"Tiến độ thu hoạch: <color=#9A3D00><b>{cropsHarvestedInTutorial} / {RequiredHarvestCount} luống</b></color>"
            );

            if (cropsHarvestedInTutorial >= RequiredHarvestCount)
            {
                AdvanceToNextStep();
                return;
            }

            // Fallback: If no more ready plots exist in the farm, advance to avoid stalling
            FarmPlot[] allPlots = Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            int readyPlots = 0;
            if (allPlots != null)
            {
                for (int i = 0; i < allPlots.Length; i++)
                {
                    if (allPlots[i] != null && allPlots[i].currentState == FarmPlot.State.Ready) readyPlots++;
                }
            }
            if (readyPlots == 0)
            {
                AdvanceToNextStep();
            }
        }
    }

    public void NotifyCropPlanted()
    {
        if (currentStep == TutorialStep.PlantSeed)
        {
            AdvanceToNextStep();
        }
    }

    public void NotifyCropHarvestedOrPlanted()
    {
        if (currentStep == TutorialStep.HarvestCrop)
        {
            NotifyCropHarvested();
        }
        else if (currentStep == TutorialStep.PlantSeed)
        {
            NotifyCropPlanted();
        }
    }

    public void NotifyDishCooked()
    {
        if (currentStep == TutorialStep.Cooking)
        {
            AdvanceToNextStep();
        }
    }

    public void NotifyChestUsed()
    {
        if (currentStep == TutorialStep.HomeChest)
        {
            // Fail-safe: If the player stored all carrots into the chest, ensure 4 carrots are in backpack for the statue!
            CropData cCrop = GetCarrotCropData();
            if (cCrop != null && cCrop.producedItem != null)
            {
                ItemData carrotItem = cCrop.producedItem;
                PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : Object.FindFirstObjectByType<PlayerStats>();
                if (ps != null && ps.itemContainer != null)
                {
                    int inBackpack = GetItemCount(ps.itemContainer, carrotItem);
                    if (inBackpack < 4)
                    {
                        int needed = 4 - inBackpack;
                        if (HomeChest.Instance != null && HomeChest.Instance.chestContainer != null)
                        {
                            int inChest = GetItemCount(HomeChest.Instance.chestContainer, carrotItem);
                            int toTake = Mathf.Min(needed, inChest);
                            if (toTake > 0)
                            {
                                HomeChest.Instance.chestContainer.RemoveItem(carrotItem, toTake);
                                HomeChest.Instance.chestContainer.NotifyChange();
                                HomeChest.Instance.SaveChestData();
                                ps.itemContainer.AddItem(carrotItem, toTake);
                                needed -= toTake;
                            }
                        }
                        if (needed > 0)
                        {
                            ps.itemContainer.AddItem(carrotItem, needed);
                        }
                    }
                }
            }

            AdvanceToNextStep();
        }
    }

    public void NotifyStatueOfferingDone()
    {
        if (currentStep == TutorialStep.GoddessStatue)
        {
            AdvanceToNextStep();
        }
    }

    public void NotifyDungeonEntered()
    {
        TutorialDialogueUI.Instance?.HideDialogue();
        if (currentStep == TutorialStep.DungeonGate)
        {
            AdvanceToNextStep();
        }
    }

    public void NotifyCombatFinished()
    {
        if (currentStep == TutorialStep.Combat)
        {
            AdvanceToNextStep();
        }
    }

    /// <summary>
    /// Skips or marks the tutorial as completed when the player chooses Continue or already has saved progress.
    /// </summary>
    public void SkipOrCompleteTutorial()
    {
        currentStep = TutorialStep.Completed;
        _cachedTutorialDone = true;
        PlayerPrefs.SetInt(TutorialDoneKey, 1);
        PlayerPrefs.SetInt(TutorialStepKey, (int)TutorialStep.Completed);
        PlayerPrefs.SetInt(DungeonTutorialDoneKey, 1);
        PlayerPrefs.SetInt(CombatTutorialDoneKey, 1);
        PlayerPrefs.SetInt("HarvestHollow_IntroCutscene_Played", 1);
        PlayerPrefs.SetInt("Tut_Reward_Intro_Seen", 1);
        PlayerPrefs.SetInt("Tut_Event_Intro_Seen", 1);
        PlayerPrefs.SetInt("Tut_Merchant_Intro_Seen", 1);
        PlayerPrefs.SetInt("Tut_Camp_Intro_Seen", 1);
        PlayerPrefs.Save();

        if (IntroCutsceneController.Instance != null && IntroCutsceneController.Instance.IsPlaying)
        {
            IntroCutsceneController.Instance.SkipCutscene();
        }

        if (TutorialDialogueUI.Instance != null)
        {
            TutorialDialogueUI.Instance.HideDialogue();
        }
    }

    /// <summary>
    /// Resets the tutorial progress so player can replay from start.
    /// </summary>
    public void ResetTutorial()
    {
        if (IntroCutsceneController.Instance != null)
        {
            IntroCutsceneController.Instance.ResetForNewGame();
        }
        if (TutorialDialogueUI.Instance != null)
        {
            TutorialDialogueUI.Instance.HideDialogue();
        }

        PlayerPrefs.DeleteKey(TutorialDoneKey);
        PlayerPrefs.DeleteKey(TutorialStepKey);
        PlayerPrefs.DeleteKey(DungeonTutorialDoneKey);
        PlayerPrefs.DeleteKey("HarvestHollow_CombatTutorial_Completed");
        PlayerPrefs.DeleteKey("HarvestHollow_IntroCutscene_Played");
        PlayerPrefs.DeleteKey("Tut_Reward_Intro_Seen");
        PlayerPrefs.DeleteKey("Tut_Event_Intro_Seen");
        PlayerPrefs.DeleteKey("Tut_Merchant_Intro_Seen");
        PlayerPrefs.DeleteKey("Tut_Camp_Intro_Seen");
        PlayerPrefs.DeleteKey("Tutorial_StarterCropsPrepared");
        PlayerPrefs.Save();

        isAdvancingStep = false;
        _hasStartedFlowThisScene = false;
        cropsHarvestedInTutorial = 0;
        distanceTraveled = 0f;
        lastReportedProgress = -1f;
        hasTrackedFirstPos = false;
        _cachedTutorialDone = false;
        currentStep = TutorialStep.IntroCutscene;
        EnsureTutorialCropsReady(force: true);
    }
}
