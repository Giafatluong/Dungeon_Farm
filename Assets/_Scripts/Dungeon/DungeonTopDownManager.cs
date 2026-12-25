using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Master coordinator for the Top-Down Dungeon scene.
/// Loads Map Prefab Layouts for Floors 1..100 (Exploration, Event, Ecosystem Farms, Mine Hub,
/// Merchant Hub, Boss), spawns interactables/ores/enemies, and bridges Top-Down <-> Turn-Based Combat.
/// </summary>
public class DungeonTopDownManager : MonoBehaviour
{
    public static DungeonTopDownManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrapOnDungeonLoad()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        TryBootstrapActiveScene();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryBootstrapActiveScene();
    }

    private static void TryBootstrapActiveScene()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || !active.name.Equals("Dungeon", System.StringComparison.OrdinalIgnoreCase))
            return;

        EnsureInstance();
    }

    public static DungeonTopDownManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        Instance = FindFirstObjectByType<DungeonTopDownManager>();
        if (Instance == null && Application.isPlaying)
        {
            GameObject go = new GameObject("DungeonTopDownManager");
            Instance = go.AddComponent<DungeonTopDownManager>();
        }
        return Instance;
    }

    [Header("State")]
    public int currentFloorNumber = 1;
    public int currentMineDepth = 1;
    public int currentRunSeed = 0;
    public bool IsCombatModeActive { get; private set; }
    public bool ActiveCombatIsBoss => activeCombatSourceEnemy != null && activeCombatSourceEnemy.isGatekeeperBoss;

    private DungeonFloorDescriptor currentDescriptor;
    private DungeonMapLayout activeLayout;
    private GameObject activeMapRoot;
    private DungeonPortalInteractable exitPortal;
    private DungeonMapEnemy activeCombatSourceEnemy;
    private Vector3 savedMapPlayerPos;
    private Vector3 mapOriginOffset = Vector3.zero;

    private WaveManager waveManager;
    private CombatManager combatManager;
    private CombatUI combatUI;
    private GameObject combatCanvasGO;
    private GameObject dungeonBgGO;
    private GameObject entranceArrowCanvasGO;
    private PlayerCombatVisual playerCombatVisual;
    private CameraController cameraController;

    private GameObject floorBannerGO;
    private TextMeshProUGUI floorBannerTitleText;
    private TextMeshProUGUI floorBannerSubText;

    private readonly List<ResourceNode> spawnedResourceNodes = new List<ResourceNode>();
    private readonly Dictionary<ResourceNode, string> resourceNodeIds = new Dictionary<ResourceNode, string>();
    private readonly HashSet<string> usedTodayIds = new HashSet<string>();
    private int usedTodayDay = -1;
    private readonly List<FarmPlot> spawnedEcoFarmPlots = new List<FarmPlot>();
    private readonly List<DungeonMapEnemy> spawnedEnemies = new List<DungeonMapEnemy>();

    private static readonly string[] LayoutPrefabPaths =
    {
        "Assets/_Assets/_Prefabs/DungeonMaps/MapLayout_Exploration_A.prefab",
        "Assets/_Assets/_Prefabs/DungeonMaps/MapLayout_Exploration_B.prefab",
        "Assets/_Assets/_Prefabs/DungeonMaps/MapLayout_EventSanctuary.prefab",
        "Assets/_Assets/_Prefabs/DungeonMaps/MapLayout_MineCavern.prefab",
        "Assets/_Assets/_Prefabs/DungeonMaps/MapLayout_EcosystemFarm.prefab",
        "Assets/_Assets/_Prefabs/DungeonMaps/MapLayout_BossArena.prefab"
    };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (combatManager != null)
        {
            combatManager.OnTopDownCombatResolved -= HandleTopDownCombatResolved;
            combatManager.OnTopDownCombatFled -= HandleTopDownCombatFled;
        }
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        CacheSceneReferences();
        ConfigurePlayerForTopDown();

        int targetFloor = ProgressionManager.Instance != null ? ProgressionManager.Instance.currentFloor : 1;
        if (targetFloor <= 0) targetFloor = 1;
        currentMineDepth = 1;
        if (ProgressionManager.Instance != null && !ProgressionManager.Instance.runActive)
        {
            ProgressionManager.Instance.StartRun(targetFloor);
        }

        LoadFloor(targetFloor, mineDepth: 1);
    }

    private void CacheSceneReferences()
    {
        waveManager = WaveManager.Instance != null ? WaveManager.Instance : FindFirstObjectByType<WaveManager>(FindObjectsInactive.Include);
        combatManager = CombatManager.Instance != null ? CombatManager.Instance : FindFirstObjectByType<CombatManager>(FindObjectsInactive.Include);
        combatUI = CombatUI.Instance != null ? CombatUI.Instance : FindFirstObjectByType<CombatUI>(FindObjectsInactive.Include);

        if (combatUI != null)
        {
            combatUI.EnsureInitialized();
            combatCanvasGO = combatUI.gameObject;
        }
        else
        {
            var cc = GameObject.Find("CombatCanvas");
            if (cc != null) combatCanvasGO = cc;
        }

        var dbg = DungeonBackgroundController.Instance != null
            ? DungeonBackgroundController.Instance
            : FindFirstObjectByType<DungeonBackgroundController>(FindObjectsInactive.Include);
        if (dbg != null) dungeonBgGO = dbg.gameObject;
        if (dungeonBgGO == null) dungeonBgGO = GameObject.Find("DungeonBackground");

        var arrow = DungeonEntranceArrowUI.EnsureInstance();
        if (arrow != null)
        {
            Canvas c = arrow.GetComponentInParent<Canvas>(true);
            entranceArrowCanvasGO = c != null ? c.gameObject : arrow.gameObject;
        }

        if (combatManager != null)
        {
            combatManager.isTopDownMapCombat = true;
            combatManager.OnTopDownCombatResolved -= HandleTopDownCombatResolved;
            combatManager.OnTopDownCombatResolved += HandleTopDownCombatResolved;
            combatManager.OnTopDownCombatFled -= HandleTopDownCombatFled;
            combatManager.OnTopDownCombatFled += HandleTopDownCombatFled;
        }

        SetCombatPresentationActive(false);
    }

    private void ConfigurePlayerForTopDown()
    {
        GameObject playerObj = null;
        if (PlayerStats.Instance != null) playerObj = PlayerStats.Instance.gameObject;
        else if (PlayerMovement.Instance != null) playerObj = PlayerMovement.Instance.gameObject;
        else playerObj = GameObject.FindGameObjectWithTag("Player");

        if (playerObj == null)
        {
            Debug.LogError("[DungeonTopDownManager] Player object not found in Dungeon scene!");
            return;
        }

        playerCombatVisual = playerObj.GetComponent<PlayerCombatVisual>();
        if (playerCombatVisual != null)
        {
            playerCombatVisual.enabled = false;
        }

        SpriteRenderer playerSR = playerObj.GetComponent<SpriteRenderer>() ?? playerObj.GetComponentInChildren<SpriteRenderer>();
        if (playerSR != null)
        {
            playerSR.sortingOrder = 10;
            playerSR.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        BoxCollider2D box = playerObj.GetComponent<BoxCollider2D>();
        if (box == null) box = playerObj.AddComponent<BoxCollider2D>();
        box.isTrigger = false;
        box.offset = new Vector2(0f, -0.34f);
        box.size = new Vector2(0.42f, 0.24f);

        Rigidbody2D rb = playerObj.GetComponent<Rigidbody2D>();
        if (rb == null) rb = playerObj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        PlayerMovement pm = playerObj.GetComponent<PlayerMovement>();
        if (pm == null) pm = playerObj.AddComponent<PlayerMovement>();
        pm.enabled = true;

        PlayerInteraction pi = playerObj.GetComponent<PlayerInteraction>();
        if (pi == null) pi = playerObj.AddComponent<PlayerInteraction>();
        pi.farmPlotLayer = 0; // Match FarmPlots regardless of layer in Dungeon
        pi.inventoryController = InventoryController.Instance;
        pi.enabled = true;

        if (playerObj.GetComponent<FarmCursorHighlight>() == null)
        {
            playerObj.AddComponent<FarmCursorHighlight>();
        }

        if (playerObj.GetComponentInChildren<ItemPickupRange>(true) == null)
        {
            GameObject pickupGO = new GameObject("PickupRange");
            pickupGO.transform.SetParent(playerObj.transform, false);
            pickupGO.layer = playerObj.layer;
            CircleCollider2D cc = pickupGO.AddComponent<CircleCollider2D>();
            cc.isTrigger = true;
            cc.radius = 1.15f;
            pickupGO.AddComponent<ItemPickupRange>();
        }

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            cameraController = mainCam.GetComponent<CameraController>();
            if (cameraController == null) cameraController = mainCam.gameObject.AddComponent<CameraController>();
            cameraController.player = playerObj;
            cameraController.offset = new Vector3(0f, 0.5f, -10f);
            cameraController.isCinematicOverride = false;
            cameraController.enabled = true;
        }
    }

    public void LoadFloor(int floorNumber, int mineDepth = 1)
    {
        // The first map after entering the scene is not a transition; every later floor or mine depth is
        bool isStageTransition = activeMapRoot != null;
        ClearCurrentMap();

        currentFloorNumber = Mathf.Clamp(floorNumber, 1, DungeonFloorCatalog.MaxFloor);
        currentMineDepth = Mathf.Max(1, mineDepth);
        currentDescriptor = DungeonFloorCatalog.GetFloorDescriptor(currentFloorNumber);

        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.currentFloor = currentFloorNumber;
            ProgressionManager.Instance.selectedFloor = currentFloorNumber;
        }
        waveManager?.InvalidateActiveFloorCache();

        BeginDailyFloorState();
        activeMapRoot = DungeonProceduralMapBuilder.BuildProceduralMap(currentFloorNumber, currentMineDepth, currentDescriptor, currentRunSeed);
        if (activeMapRoot == null)
        {
            GameObject layoutPrefab = LoadLayoutPrefab(currentDescriptor.layoutCategory);
            if (layoutPrefab == null)
            {
                Debug.LogError($"[DungeonTopDownManager] Missing MapLayout for {currentDescriptor.layoutCategory}!");
                return;
            }
            activeMapRoot = Instantiate(layoutPrefab, mapOriginOffset, Quaternion.identity);
        }
        activeMapRoot.name = $"Map_Floor_{currentFloorNumber}_D{currentMineDepth}";
        activeLayout = activeMapRoot.GetComponent<DungeonMapLayout>();
        if (activeLayout != null)
        {
            activeLayout.ApplyBiomeTheme(currentDescriptor.biome, currentFloorNumber);
            if (cameraController != null)
            {
                cameraController.useBounds = true;
                cameraController.boundsMin = activeLayout.boundsMin;
                cameraController.boundsMax = activeLayout.boundsMax;
            }
        }

        // Same day + same floor = same ores, trees and enemies, so used spots can be remembered by index
        Random.State previousRandomState = Random.state;
        Random.InitState(unchecked(currentRunSeed * 397 + currentFloorNumber * 7919 + currentMineDepth * 104729));
        try
        {
            SpawnMapEntities();
        }
        finally
        {
            Random.state = previousRandomState;
        }
        PositionPlayerAtSpawn();
        if (isStageTransition) PlayerStats.Instance?.OnStageTransition();
        BuildOrUpdateFloorBanner();
        AudioManager.Instance?.PlayDungeonMusic();
    }

    #region Daily Floor State
    private const string PrefWorldSeed = "Dungeon_WorldSeed";
    private string UsedTodayKey => $"Dungeon_Used_F{currentFloorNumber}_D{currentMineDepth}";

    /// <summary>
    /// Layout, ores, trees, chests and event altars stay the same (and stay used) until the next in-game day.
    /// A map that is open when midnight passes keeps its state until the floor is loaded again.
    /// </summary>
    private void BeginDailyFloorState()
    {
        int worldSeed = PlayerPrefs.GetInt(PrefWorldSeed, 0);
        if (worldSeed == 0)
        {
            worldSeed = Random.Range(1, 100000);
            PlayerPrefs.SetInt(PrefWorldSeed, worldSeed);
        }

        usedTodayDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : PlayerPrefs.GetInt("Farm_CurrentDay", 1);
        currentRunSeed = unchecked(worldSeed + usedTodayDay * 6151);

        usedTodayIds.Clear();
        string[] saved = PlayerPrefs.GetString(UsedTodayKey, "").Split('|');
        if (saved.Length == 2 && saved[0] == usedTodayDay.ToString())
        {
            usedTodayIds.UnionWith(saved[1].Split(','));
        }
    }

    private bool IsUsedToday(string id)
    {
        return id != null && usedTodayIds.Contains(id);
    }

    public void MarkUsedToday(string id)
    {
        if (string.IsNullOrEmpty(id) || !usedTodayIds.Add(id)) return;
        PlayerPrefs.SetString(UsedTodayKey, $"{usedTodayDay}|{string.Join(",", usedTodayIds)}");
        GameSaveManager.RequestDeferredPrefsFlush();
    }
    #endregion

    private static readonly RaycastHit2D[] _sightHits = new RaycastHit2D[16];

    /// <summary>
    /// True when no wall stands between two points. Only walls block sight; water, ores and props do not.
    /// </summary>
    public bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        if (activeLayout == null || activeLayout.wallTilemap == null) return true;

        GameObject wallObject = activeLayout.wallTilemap.gameObject;
        ContactFilter2D solidFilter = ContactFilter2D.noFilter;
        solidFilter.useTriggers = false;
        int hitCount = Physics2D.Linecast(from, to, solidFilter, _sightHits);
        for (int i = 0; i < hitCount; i++)
        {
            if (_sightHits[i].collider != null && _sightHits[i].collider.gameObject == wallObject) return false;
        }
        return true;
    }

    /// <summary>
    /// Makes a loose object (dropped item) part of the current map, so it hides during combat and is removed with the floor.
    /// </summary>
    public void AttachToCurrentMap(Transform looseObject)
    {
        if (looseObject != null && activeMapRoot != null) looseObject.SetParent(activeMapRoot.transform, true);
    }

    private void ClearCurrentMap()
    {
        SaveEcoFarmPlotsIfAny();
        if (currentDescriptor != null && currentDescriptor.floorType == DungeonFloorType.EcosystemFarm)
        {
            PlaceableChestManager.SaveAllPlacedChestsInActiveScene(false);
        }
        spawnedResourceNodes.Clear();
        resourceNodeIds.Clear();
        spawnedEcoFarmPlots.Clear();
        spawnedEnemies.Clear();
        exitPortal = null;

        if (activeMapRoot != null)
        {
            Destroy(activeMapRoot);
            activeMapRoot = null;
            activeLayout = null;
        }
    }

    private void SaveEcoFarmPlotsIfAny()
    {
        for (int i = 0; i < spawnedEcoFarmPlots.Count; i++)
        {
            if (spawnedEcoFarmPlots[i] != null)
            {
                spawnedEcoFarmPlots[i].SavePlotData(false);
            }
        }
        if (spawnedEcoFarmPlots.Count > 0)
        {
            PlayerPrefs.Save();
        }
    }

    private void SpawnMapEntities()
    {
        if (activeLayout == null) return;

        // Mine Hub is reachable early, so its exit stays closed until the previous floor has been passed
        bool mineExitBlocked = currentFloorNumber == DungeonFloorCatalog.MineHubFloor
            && ProgressionManager.Instance != null
            && !ProgressionManager.Instance.IsMineHubExitAvailable();

        // Other floors without an unlock condition always have an open exit
        bool exitAlreadyUnlocked = !mineExitBlocked
            && (ProgressionManager.Instance == null
                || currentDescriptor.unlockCondition == FloorUnlockConditionType.None
                || ProgressionManager.Instance.IsFloorExitUnlocked(currentFloorNumber));
        FloorUnlockConditionType condition = exitAlreadyUnlocked ? FloorUnlockConditionType.None : currentDescriptor.unlockCondition;

        // 1. Entrance Return Portal (1-way return pad back to Base)
        var entMarkers = activeLayout.GetMarkers(DungeonMarkerType.EntrancePortal);
        for (int i = 0; i < entMarkers.Count; i++)
        {
            GameObject pGO = new GameObject("EntranceReturnPortal");
            pGO.transform.SetParent(activeMapRoot.transform, false);
            pGO.transform.position = entMarkers[i].transform.position;
            var portal = pGO.AddComponent<DungeonPortalInteractable>();
            portal.Initialize(this, DungeonPortalInteractable.PortalRole.EntranceReturn, currentFloorNumber, FloorUnlockConditionType.None, true);
        }

        // 2. Exit Portal (Advance Next Floor or Return to Base)
        var exitMarkers = activeLayout.GetMarkers(DungeonMarkerType.ExitPortal);
        if (exitMarkers.Count > 0)
        {
            GameObject exGO = new GameObject("FloorExitPortal");
            exGO.transform.SetParent(activeMapRoot.transform, false);
            exGO.transform.position = exitMarkers[0].transform.position;
            exitPortal = exGO.AddComponent<DungeonPortalInteractable>();
            ItemRequirement[] offerings = condition == FloorUnlockConditionType.ResourceOffering
                ? DungeonOreTable.GetOfferingRequirementsForFloor(currentFloorNumber)
                : null;
            if (mineExitBlocked) exitPortal.lockedReason = $"Cần qua Tầng {DungeonFloorCatalog.MineHubFloor - 1} trước!";
            exitPortal.Initialize(this, DungeonPortalInteractable.PortalRole.FloorExit, currentFloorNumber, condition, exitAlreadyUnlocked, offerings);
        }

        // 2b. Discontinuous Shortcut Portals (e.g., Mine Depth 3+ -> Floor 12, Event 8/18 -> Floor 5)
        var shortcutMarkers = activeLayout.GetMarkers(DungeonMarkerType.ShortcutPortal);
        for (int i = 0; i < shortcutMarkers.Count; i++)
        {
            int dstFloor = shortcutMarkers[i].subIndex > 0 ? shortcutMarkers[i].subIndex : DungeonFloorCatalog.MerchantHubFloor;
            if (dstFloor > DungeonFloorCatalog.MaxFloor) continue; // Destination is not part of the current build
            GameObject scGO = new GameObject($"ShortcutPortal_F{dstFloor}");
            scGO.transform.SetParent(activeMapRoot.transform, false);
            scGO.transform.position = shortcutMarkers[i].transform.position;
            var scPortal = scGO.AddComponent<DungeonPortalInteractable>();
            // Shortcuts save walking but never skip floors: the destination must already be unlocked in order
            bool shortcutOpen = ProgressionManager.Instance == null || ProgressionManager.Instance.IsFloorUnlocked(dstFloor);
            if (!shortcutOpen) scPortal.lockedReason = $"Cần qua Tầng {dstFloor - 1} trước!";
            scPortal.Initialize(this, DungeonPortalInteractable.PortalRole.Shortcut, currentFloorNumber, FloorUnlockConditionType.None, shortcutOpen, null, dstFloor);
        }

        // 2c. Room Landmarks & Environmental Storytelling Props
        var landmarkMarkers = activeLayout.GetMarkers(DungeonMarkerType.LandmarkProp);
        for (int i = 0; i < landmarkMarkers.Count; i++)
        {
            DungeonProceduralMapBuilder.SpawnLandmarkProp(activeMapRoot.transform, landmarkMarkers[i].subIndex, landmarkMarkers[i].transform.position);
        }

        // 3. Floor-Type Specific Spawns
        switch (currentDescriptor.floorType)
        {
            case DungeonFloorType.EcosystemFarm:
                SpawnEcosystemFarmEntities();
                break;

            case DungeonFloorType.MineHub:
                SpawnMineHubEntities();
                break;

            case DungeonFloorType.MerchantHub:
                SpawnMerchantHubEntities();
                break;

            case DungeonFloorType.Event:
                SpawnEventFloorEntities();
                break;

            case DungeonFloorType.Boss:
            case DungeonFloorType.Exploration:
            default:
                SpawnExplorationAndBossEntities(condition, exitAlreadyUnlocked);
                break;
        }
    }

    private void SpawnEcosystemFarmEntities()
    {
        // Water & Fishing Pond
        var waterMarkers = activeLayout.GetMarkers(DungeonMarkerType.WaterSource);
        for (int i = 0; i < waterMarkers.Count; i++)
        {
            GameObject wGO = new GameObject($"EcoWaterPond_{i}");
            wGO.transform.SetParent(activeMapRoot.transform, false);
            wGO.transform.position = waterMarkers[i].transform.position;
            BoxCollider2D col = wGO.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(5.2f, 4.2f);
            wGO.AddComponent<WaterSource>();
            FishingSpot fs = wGO.AddComponent<FishingSpot>();
            fs.ConfigureForEcosystemFloor(currentFloorNumber);
        }

        // Persistent Ecosystem FarmPlots
        var plotMarkers = activeLayout.GetMarkers(DungeonMarkerType.FarmPlot);
        for (int i = 0; i < plotMarkers.Count; i++)
        {
            GameObject fpGO = new GameObject($"EcoFarmPlot_{i}");
            fpGO.transform.SetParent(activeMapRoot.transform, false);
            fpGO.transform.position = plotMarkers[i].transform.position;
            BoxCollider2D col = fpGO.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.95f, 0.95f);
            SpriteRenderer sr = fpGO.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 4;
            FarmPlot plot = fpGO.AddComponent<FarmPlot>();
            plot.cropRenderer = sr;
            plot.ConfigureForEcosystemFloor(currentFloorNumber);
            spawnedEcoFarmPlots.Add(plot);
        }

        // Biome Resources & Placed Chests
        SpawnTrees(1f);
        SpawnOresForDepth(currentDescriptor.effectiveOreDepth, 1f);
        PlaceableChestManager.RestorePlacedChestsForActiveScene();
    }

    private void SpawnMineHubEntities()
    {
        var descentMarkers = activeLayout.GetMarkers(DungeonMarkerType.MineDescent);
        for (int i = 0; i < descentMarkers.Count; i++)
        {
            GameObject mGO = new GameObject("MineDescentLadder");
            mGO.transform.SetParent(activeMapRoot.transform, false);
            mGO.transform.position = descentMarkers[i].transform.position;
            var descent = mGO.AddComponent<MineDescentInteractable>();
            descent.Initialize(this, currentMineDepth);
        }

        int oreTier = DungeonOreTable.GetEffectiveDepthForMineDepth(currentMineDepth);
        SpawnOresForDepth(oreTier, 1f);

        // Mine defenders scale strongly with Mine Depth!
        int enemyPower = 6 + (currentMineDepth - 1) * 6;
        SpawnPatrolEnemies(enemyPower, maxCount: Mathf.Min(4, 1 + currentMineDepth / 2));
    }

    private void SpawnMerchantHubEntities()
    {
        var merchMarkers = activeLayout.GetMarkers(DungeonMarkerType.MerchantNPC);
        for (int i = 0; i < merchMarkers.Count; i++)
        {
            SpawnNpc(DungeonMapNpcKind.MerchantHub, merchMarkers[i].transform.position);
        }
        SpawnTreasureChests(1);
    }

    private void SpawnEventFloorEntities()
    {
        var altarMarkers = activeLayout.GetMarkers(DungeonMarkerType.EventAltar);
        for (int i = 0; i < altarMarkers.Count; i++)
        {
            SpawnNpc(DungeonMapNpcKind.EventAltar, altarMarkers[i].transform.position, $"altar{i}");
        }

        var merchMarkers = activeLayout.GetMarkers(DungeonMarkerType.MerchantNPC);
        for (int i = 0; i < merchMarkers.Count; i++)
        {
            SpawnNpc(DungeonMapNpcKind.SpecialMerchant, merchMarkers[i].transform.position);
        }

        SpawnTreasureChests(1);
        SpawnOresForDepth(currentDescriptor.effectiveOreDepth, 0.7f);
    }

    private void SpawnExplorationAndBossEntities(FloorUnlockConditionType condition, bool exitAlreadyUnlocked)
    {
        SpawnOresForDepth(currentDescriptor.effectiveOreDepth, 0.90f);
        SpawnTrees(0.85f);
        SpawnTreasureChests(3);

        int power = currentDescriptor.enemyPowerLevel;
        if (currentDescriptor.floorType != DungeonFloorType.Boss)
        {
            SpawnPatrolEnemies(power, maxCount: 7);
        }

        // The gatekeeper guards a locked exit, and returns after its respawn time even if the exit stays open
        bool bossPresent = !exitAlreadyUnlocked
            || (ProgressionManager.Instance != null && ProgressionManager.Instance.IsBossAvailable(currentFloorNumber));
        if (currentDescriptor.unlockCondition == FloorUnlockConditionType.DefeatBoss && bossPresent)
        {
            SpawnGatekeeperBoss(power);
        }
    }

    private void SpawnNpc(DungeonMapNpcKind kind, Vector3 pos, string usageId = null)
    {
        GameObject go = new GameObject($"Npc_{kind}");
        go.transform.SetParent(activeMapRoot.transform, false);
        go.transform.position = pos;
        var npc = go.AddComponent<DungeonMapNpcInteractable>();
        npc.Initialize(this, kind, currentFloorNumber, usageId, IsUsedToday(usageId));
    }

    private void SpawnTreasureChests(int maxCount)
    {
        var markers = activeLayout.GetMarkers(DungeonMarkerType.TreasureChest);
        for (int i = 0; i < markers.Count && i < maxCount; i++)
        {
            SpawnNpc(DungeonMapNpcKind.TreasureChest, markers[i].transform.position, $"chest{i}");
        }
    }

    private void SpawnOresForDepth(int oreDepth, float spawnRatio)
    {
        var markers = activeLayout.GetMarkers(DungeonMarkerType.ResourceOre);
        for (int i = 0; i < markers.Count; i++)
        {
            if (Random.value > spawnRatio) continue;
            var rolled = DungeonOreTable.RollOreWeight(oreDepth);
            string nodeId = $"ore{i}";
            if (IsUsedToday(nodeId)) continue; // After the rolls, so the remaining ores stay the same
            GameObject prefab = LoadOrePrefab(rolled.prefabName);
            if (prefab != null)
            {
                GameObject nodeGO = Instantiate(prefab, markers[i].transform.position, Quaternion.identity, activeMapRoot.transform);
                var node = nodeGO.GetComponent<ResourceNode>();
                if (node != null)
                {
                    if (node.spriteRenderer != null)
                    {
                        node.spriteRenderer.sortingOrder = 10;
                        node.spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
                    }
                    node.manageLifecycleExternally = true;
                    node.isDepleted = false;
                    if (node.data != null) node.currentHealth = Mathf.Max(1, node.data.maxHealth);
                    node.RefreshVisual();
                    node.OnNodeDepleted += HandleDungeonNodeDepleted;
                    resourceNodeIds[node] = nodeId;
                    spawnedResourceNodes.Add(node);

                    // Subtle Bottom-up Saliency glow on rare ore veins (Gold, Emerald, Mythril, Ruby, Amethyst)
                    if (rolled.prefabName.Contains("Gold"))
                        DungeonProceduralMapBuilder.AttachPointLight2D(nodeGO, new Color(1f, 0.85f, 0.25f), 0.7f, 2.4f, 0.15f);
                    else if (rolled.prefabName.Contains("Emerald"))
                        DungeonProceduralMapBuilder.AttachPointLight2D(nodeGO, new Color(0.25f, 1f, 0.55f), 0.8f, 2.6f, 0.15f);
                    else if (rolled.prefabName.Contains("Mythril"))
                        DungeonProceduralMapBuilder.AttachPointLight2D(nodeGO, new Color(0.35f, 0.85f, 1f), 0.9f, 2.8f, 0.15f);
                    else if (rolled.prefabName.Contains("Ruby"))
                        DungeonProceduralMapBuilder.AttachPointLight2D(nodeGO, new Color(1f, 0.32f, 0.35f), 0.95f, 2.8f, 0.15f);
                    else if (rolled.prefabName.Contains("Amethyst"))
                        DungeonProceduralMapBuilder.AttachPointLight2D(nodeGO, new Color(0.82f, 0.42f, 1f), 1.0f, 3.0f, 0.15f);
                }
            }
        }
    }

    private void SpawnTrees(float spawnRatio)
    {
        var markers = activeLayout.GetMarkers(DungeonMarkerType.ResourceTree);
        ResourceNodeData treeData = null;
        var allNodes = GameAssetHelper.LoadAll<ResourceNodeData>();
        for (int i = 0; i < allNodes.Length; i++)
        {
            if (allNodes[i] != null && allNodes[i].name == "Node_Tree")
            {
                treeData = allNodes[i];
                break;
            }
        }

        Sprite treeSprite = RuntimeAssetRegistry.Instance != null
            ? (RuntimeAssetRegistry.Instance.FindSprite("Oak_Tree_Small_0") ?? RuntimeAssetRegistry.Instance.FindSprite("Oak_Tree_0"))
            : null;
        for (int i = 0; i < markers.Count; i++)
        {
            if (treeData == null || Random.value > spawnRatio) continue;
            string nodeId = $"tree{i}";
            if (IsUsedToday(nodeId)) continue;
            GameObject go = new GameObject($"DungeonTree_{i}");
            go.transform.SetParent(activeMapRoot.transform, false);
            go.transform.position = markers[i].transform.position;
            go.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = treeSprite;
            sr.sortingOrder = 10;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            DungeonProceduralMapBuilder.AttachContactShadow(go, -0.38f, 1.35f, 1.05f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.85f, 0.85f);
            ResourceNode node = go.AddComponent<ResourceNode>();
            node.data = treeData;
            node.manageLifecycleExternally = true;
            node.spriteRenderer = sr;
            node.nodeCollider = col;
            node.SetStageConfiguration(treeData, treeSprite, resetHealth: true);
            node.OnNodeDepleted += HandleDungeonNodeDepleted;
            resourceNodeIds[node] = nodeId;
            spawnedResourceNodes.Add(node);
        }
    }

    /// <summary>
    /// Dungeon nodes are lifecycle-managed here (manageLifecycleExternally), so ResourceNode does not
    /// refresh itself on depletion. Hide the node, free its tile and turn off its glow and shadow.
    /// </summary>
    private void HandleDungeonNodeDepleted(ResourceNode node)
    {
        if (node == null) return;

        if (resourceNodeIds.TryGetValue(node, out string nodeId)) MarkUsedToday(nodeId);

        node.RefreshVisual();
        if (node.nodeCollider != null) node.nodeCollider.enabled = false;

        var glow = node.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>(true);
        if (glow != null) glow.enabled = false;

        bool spriteHidden = node.spriteRenderer == null || !node.spriteRenderer.enabled;
        Transform shadow = node.transform.Find("ContactShadow");
        if (shadow != null && spriteHidden) shadow.gameObject.SetActive(false);
    }

    private void SpawnPatrolEnemies(int powerLevel, int maxCount)
    {
        var markers = activeLayout.GetMarkers(DungeonMarkerType.EnemyPatrol);
        string[] candidates = DungeonOreTable.GetEnemyPrefabCandidates(currentDescriptor.biome, powerLevel, isBoss: false);

        for (int i = 0; i < markers.Count && i < maxCount; i++)
        {
            string prefabName = candidates[Random.Range(0, candidates.Length)];
            GameObject prefab = LoadEnemyPrefab(prefabName);
            if (prefab == null) continue;

            GameObject go = new GameObject($"MapEnemy_{prefabName}_{i}");
            go.transform.SetParent(activeMapRoot.transform, false);
            go.transform.position = markers[i].transform.position;
            var enemy = go.AddComponent<DungeonMapEnemy>();
            enemy.Initialize(this, prefab, powerLevel, boss: false);
            spawnedEnemies.Add(enemy);
        }
    }

    private void SpawnGatekeeperBoss(int powerLevel)
    {
        var markers = activeLayout.GetMarkers(DungeonMarkerType.BossSpawn);
        if (markers.Count == 0) return;

        string[] candidates = DungeonOreTable.GetEnemyPrefabCandidates(currentDescriptor.biome, powerLevel, isBoss: true);
        string prefabName = candidates[0];
        GameObject prefab = LoadEnemyPrefab(prefabName);
        if (prefab == null) return;

        GameObject go = new GameObject($"GatekeeperBoss_{prefabName}");
        go.transform.SetParent(activeMapRoot.transform, false);
        go.transform.position = markers[0].transform.position;
        var boss = go.AddComponent<DungeonMapEnemy>();
        boss.Initialize(this, prefab, powerLevel, boss: true);
        spawnedEnemies.Add(boss);
    }

    private void PositionPlayerAtSpawn()
    {
        var spawns = activeLayout != null ? activeLayout.GetMarkers(DungeonMarkerType.PlayerSpawn) : null;
        Vector3 spawnPos = (spawns != null && spawns.Count > 0) ? spawns[0].transform.position : Vector3.zero;

        Transform pTransform = PlayerMovement.Instance != null ? PlayerMovement.Instance.transform : (PlayerStats.Instance != null ? PlayerStats.Instance.transform : null);
        if (pTransform != null)
        {
            pTransform.position = spawnPos;
            Rigidbody2D rb = pTransform.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = spawnPos;
                rb.linearVelocity = Vector2.zero;
            }
        }

        if (cameraController != null)
        {
            float z = !Mathf.Approximately(cameraController.offset.z, 0f) ? cameraController.offset.z : -10f;
            cameraController.transform.position = cameraController.ClampToBounds(new Vector3(spawnPos.x + cameraController.offset.x, spawnPos.y + cameraController.offset.y, z));
        }
    }

    public void DescendMineDepth()
    {
        int nextDepth = currentMineDepth + 1;
        DamagePopupManager.ShowText(
            PlayerMovement.Instance != null ? PlayerMovement.Instance.transform.position + Vector3.up : Vector3.zero,
            $"Xuống Mỏ Độ Sâu {nextDepth}!",
            new Color(1f, 0.82f, 0.35f),
            2.2f);
        LoadFloor(currentFloorNumber, nextDepth);
    }

    public void ReturnSafelyToBase()
    {
        SaveEcoFarmPlotsIfAny();
        PlaceableChestManager.SaveAllPlacedChestsInActiveScene(false);
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.SaveBackpack(false);
            PlayerStats.Instance.SaveStamina();
            PlayerStats.Instance.SaveWater();
        }
        PlayerPrefs.Save();

        // When teleporting back from Safe Hub / EcoFarm floors (Merchant, Event, EcoFarm),
        // return directly to Base without forcing an Expedition Summary modal.
        if (DungeonFloorCatalog.IsSafeHubFloor(currentFloorNumber))
        {
            DungeonSummaryUI.HasConfirmedReturn = true;
            DungeonSummaryUI.AdvanceDayOnReturnStatic(0);
            if (SceneTransitionManager.Instance != null)
                SceneTransitionManager.Instance.LoadBase();
            else
                SceneManager.LoadScene("Base");
            return;
        }

        ProgressionManager.Instance?.RetreatRun();
    }

    public void OpenExitPortalUI(int floorNumber)
    {
        SaveEcoFarmPlotsIfAny();

        // Using an open exit records this floor as passed (safe hubs and the Mine Hub have no other unlock step)
        ProgressionManager.Instance?.UnlockFloorExit(floorNumber, autoUnlockNextFloor: true);

        FloorData activeFloor = waveManager != null ? waveManager.GetActiveFloor() : null;
        PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
        ItemContainer backpack = ps != null ? ps.itemContainer : GameSaveManager.GetBackpackContainer();

        FloorVictoryUI victoryUI = FloorVictoryUI.EnsureInstance();
        if (victoryUI != null)
        {
            bool isFirst = ProgressionManager.Instance != null && !ProgressionManager.Instance.HasClaimedFirstClearStats(floorNumber);
            victoryUI.Open(activeFloor, floorNumber, backpack, isFirst,
                onReturnToBase: () =>
                {
                    ReturnSafelyToBase();
                },
                onNextFloor: () =>
                {
                    int next = Mathf.Min(DungeonFloorCatalog.MaxFloor, floorNumber + 1);
                    if (ProgressionManager.Instance != null)
                    {
                        ProgressionManager.Instance.UnlockFloorExit(floorNumber, autoUnlockNextFloor: true);
                        ps?.ReduceFloorBuffDuration();
                    }
                    LoadFloor(next, mineDepth: 1);
                },
                lootOncePerFloor: true);
        }
        else if (floorNumber < DungeonFloorCatalog.MaxFloor)
        {
            ProgressionManager.Instance?.UnlockFloorExit(floorNumber, autoUnlockNextFloor: true);
            LoadFloor(floorNumber + 1, mineDepth: 1);
        }
        else
        {
            ReturnSafelyToBase();
        }
    }

    public string GetCurrentLockHintText()
    {
        if (currentDescriptor == null) return "Cổng đang khóa!";
        if (currentDescriptor.unlockCondition == FloorUnlockConditionType.DefeatBoss)
            return "Hãy hạ gục Thủ Lĩnh gác cổng trước!";
        if (currentDescriptor.unlockCondition == FloorUnlockConditionType.ResourceOffering && exitPortal != null)
        {
            string summary = DungeonOreTable.FormatOfferingSummary(exitPortal.offeringRequirements);
            if (!string.IsNullOrEmpty(summary)) return $"Dâng lễ vật mở cổng: {summary}";
        }
        return DungeonFloorCatalog.GetConditionDisplayName(currentDescriptor.unlockCondition);
    }

    #region Top-Down <-> Turn-Based Combat Bridge
    public void StartMapCombat(DungeonMapEnemy sourceEnemy, bool isAmbush)
    {
        if (IsCombatModeActive || combatManager == null || waveManager == null) return;
        IsCombatModeActive = true;
        activeCombatSourceEnemy = sourceEnemy;

        Transform pTransform = PlayerMovement.Instance != null ? PlayerMovement.Instance.transform : PlayerStats.Instance.transform;
        savedMapPlayerPos = pTransform.position;

        if (PlayerMovement.Instance != null) PlayerMovement.Instance.enabled = false;
        if (PlayerInteraction.InstanceOrFind(pTransform) is PlayerInteraction pi) pi.enabled = false;
        Rigidbody2D rb = pTransform.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        if (cameraController != null) cameraController.enabled = false;
        if (activeMapRoot != null) activeMapRoot.SetActive(false);

        SetCombatPresentationActive(true);
        DungeonBackgroundController.Instance?.SetFloorTheme(currentFloorNumber);
        if (playerCombatVisual != null)
        {
            playerCombatVisual.enabled = true;
            playerCombatVisual.SetOriginalPosition(new Vector3(-3.8f, -0.06f, 0f), updateTransform: true);
            playerCombatVisual.SetIdle();
        }

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.transform.position = new Vector3(0f, 0f, -10f);
        }

        // Spawn combat enemies at WaveManager combatPositions
        Transform[] positions = GetCombatPositions();
        int count = sourceEnemy != null && sourceEnemy.isGatekeeperBoss ? 1 : Random.Range(1, Mathf.Min(3, positions.Length) + 1);
        var enemyList = new List<EnemyStats>(count);

        for (int i = 0; i < count; i++)
        {
            GameObject prefab = sourceEnemy != null ? sourceEnemy.encounterPrefab : null;
            if (prefab == null) continue;
            Vector3 pos = positions[i].position;
            GameObject eGO = Instantiate(prefab, pos, Quaternion.identity);
            EnemyStats stats = eGO.GetComponent<EnemyStats>();
            if (stats == null)
            {
                Destroy(eGO);
                continue;
            }
            DungeonOreTable.ApplyPowerScaling(stats, sourceEnemy.powerLevel, sourceEnemy.isGatekeeperBoss && i == 0);
            EnemyCombatVisual eVis = eGO.GetComponent<EnemyCombatVisual>();
            if (eVis == null) eVis = eGO.AddComponent<EnemyCombatVisual>();
            eVis.SetOriginalPosition(pos, updateTransform: true);
            stats.CombatVisual = eVis;
            stats.targetSelector = combatManager.targetSelector;
            enemyList.Add(stats);
        }

        EnemyStats[] arr = enemyList.ToArray();
        combatManager.SetEnemies(arr);
        var hbMgr = FindFirstObjectByType<HealthBarManager>(FindObjectsInactive.Include);
        if (hbMgr != null)
        {
            hbMgr.SetEnemies(arr);
            hbMgr.CreateHealthBars();
        }
        combatManager.targetSelector?.AutoSelectTarget(arr);
        combatManager.StartCombat(isAmbush);
    }

    private void CleanupCombatSceneObjects()
    {
        if (combatManager != null && combatManager.enemies != null)
        {
            for (int i = 0; i < combatManager.enemies.Length; i++)
            {
                if (combatManager.enemies[i] != null)
                {
                    Destroy(combatManager.enemies[i].gameObject);
                }
            }
            combatManager.SetEnemies(new EnemyStats[0]);
        }

        var hbMgr = FindFirstObjectByType<HealthBarManager>(FindObjectsInactive.Include);
        hbMgr?.ClearEnemyHealthBars();
    }

    private void RestoreTopDownAfterCombat()
    {
        SetCombatPresentationActive(false);
        if (playerCombatVisual != null) playerCombatVisual.enabled = false;
        if (activeMapRoot != null) activeMapRoot.SetActive(true);

        Transform pTransform = PlayerMovement.Instance != null ? PlayerMovement.Instance.transform : PlayerStats.Instance.transform;
        SpriteRenderer pSR = pTransform.GetComponent<SpriteRenderer>();
        if (pSR == null) pSR = pTransform.GetComponentInChildren<SpriteRenderer>();
        if (pSR != null)
        {
            pSR.sortingOrder = 10;
            pSR.spriteSortPoint = SpriteSortPoint.Pivot;
        }
        pTransform.position = savedMapPlayerPos;
        Rigidbody2D rb = pTransform.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = savedMapPlayerPos;
            rb.linearVelocity = Vector2.zero;
        }

        if (PlayerMovement.Instance != null) PlayerMovement.Instance.enabled = true;
        if (PlayerInteraction.InstanceOrFind(pTransform) is PlayerInteraction pi) pi.enabled = true;
        if (cameraController != null) cameraController.enabled = true;

        IsCombatModeActive = false;
        AudioManager.Instance?.PlayDungeonMusic();
    }

    private void HandleTopDownCombatFled()
    {
        if (!IsCombatModeActive) return;
        CleanupCombatSceneObjects();
        if (activeCombatSourceEnemy != null)
        {
            activeCombatSourceEnemy.ResetAfterFlee();
            activeCombatSourceEnemy = null;
        }
        RestoreTopDownAfterCombat();
        Transform pTransform = PlayerMovement.Instance != null ? PlayerMovement.Instance.transform : PlayerStats.Instance.transform;
        if (pTransform != null)
        {
            DamagePopupManager.ShowText(pTransform.position + Vector3.up * 1.1f, "Đã rút lui an toàn!", new Color(0.75f, 0.90f, 1f), 2.3f);
        }
    }

    private void HandleTopDownCombatResolved(bool victory)
    {
        if (!IsCombatModeActive) return;
        CleanupCombatSceneObjects();

        if (!victory)
        {
            IsCombatModeActive = false;
            return;
        }

        if (activeCombatSourceEnemy != null)
        {
            bool wasBoss = activeCombatSourceEnemy.isGatekeeperBoss;
            spawnedEnemies.Remove(activeCombatSourceEnemy);
            Destroy(activeCombatSourceEnemy.gameObject);
            activeCombatSourceEnemy = null;

            if (wasBoss)
            {
                ProgressionManager.Instance?.RecordBossDefeated(currentFloorNumber);
                ProgressionManager.Instance?.UnlockFloorExit(currentFloorNumber, autoUnlockNextFloor: true);
                exitPortal?.SetUnlocked(true, playEffects: !exitPortal.isUnlocked);
                RefreshFloorBanner();
            }
        }

        RestoreTopDownAfterCombat();
    }

    private static readonly string[] CombatHudChildNames =
    {
        "PlayerStatusHUD",
        "CombatCommandDock",
        "CombatTopLeftBar",
        "ActionBar",
        "WeaponSkillsBar",
        "TurnBanner",
        "StageProgress",
        "CombatLog",
        "CombatSpeedButton",
        "TargetInfoPanel",
        "targetinfor",
        "targetinfo",
        "TargetInfo",
        "TargetInfor",
        "FoodSelectionPanel"
    };

    private void SetCombatPresentationActive(bool active)
    {
        if (combatCanvasGO != null && !combatCanvasGO.activeSelf)
        {
            // Keep CombatCanvas active because RewardUI (Treasure Chest), MerchantUI,
            // DungeonEventUI, LootUI, and FloorVictoryUI are authored under CombatCanvas.
            combatCanvasGO.SetActive(true);
        }

        if (combatCanvasGO != null)
        {
            Transform ct = combatCanvasGO.transform;
            for (int i = 0; i < CombatHudChildNames.Length; i++)
            {
                Transform child = ct.Find(CombatHudChildNames[i]);
                if (child != null && child.gameObject.activeSelf != active)
                {
                    child.gameObject.SetActive(active);
                }
            }
        }

        if (combatUI != null)
        {
            combatUI.enabled = active;
            if (combatUI.targetInfoPanel != null) combatUI.targetInfoPanel.SetActive(active);
            if (combatUI.victoryPanel != null) combatUI.victoryPanel.SetActive(false);
            if (combatUI.defeatPanel != null) combatUI.defeatPanel.SetActive(false);
            if (combatUI.rewardPanel != null) combatUI.rewardPanel.SetActive(false);
            if (combatUI.foodPanel != null) combatUI.foodPanel.SetActive(false);
            if (active) combatUI.RefreshAll();
        }
        if (dungeonBgGO != null) dungeonBgGO.SetActive(active);
        if (entranceArrowCanvasGO != null) entranceArrowCanvasGO.SetActive(false);
        if (floorBannerGO != null) floorBannerGO.SetActive(!active);
    }

    private Transform[] GetCombatPositions()
    {
        GameObject cp = GameObject.Find("CombatPositions");
        if (cp != null && cp.transform.childCount > 0)
        {
            var list = new Transform[cp.transform.childCount];
            for (int i = 0; i < cp.transform.childCount; i++) list[i] = cp.transform.GetChild(i);
            return list;
        }
        return new[] { transform };
    }
    #endregion

    #region Top-Down Floor Banner UI
    private void BuildOrUpdateFloorBanner()
    {
        if (floorBannerGO == null)
        {
            GameObject canvasGO = new GameObject("TopDownFloorBannerCanvas");
            Canvas c = canvasGO.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 15;
            CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            floorBannerGO = new GameObject("FloorBanner");
            floorBannerGO.transform.SetParent(canvasGO.transform, false);
            RectTransform rt = floorBannerGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -14f);
            rt.sizeDelta = new Vector2(390f, 58f);

            Image bg = floorBannerGO.AddComponent<Image>();
            if (!DungeonUIAssetHelper.ApplyCompSprite(bg, "Panel_WoodDark_9Slice", sliced: true, tint: Color.white))
            {
                bg.color = new Color(0.14f, 0.10f, 0.08f, 0.94f);
            }
            bg.raycastTarget = false;

            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(floorBannerGO.transform, false);
            RectTransform tRT = titleGO.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 0.48f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.offsetMin = new Vector2(20f, 0f);
            tRT.offsetMax = new Vector2(-20f, -8f);
            floorBannerTitleText = titleGO.AddComponent<TextMeshProUGUI>();
            floorBannerTitleText.fontSize = 15.5f;
            floorBannerTitleText.enableAutoSizing = true;
            floorBannerTitleText.fontSizeMin = 12f;
            floorBannerTitleText.fontSizeMax = 15.5f;
            floorBannerTitleText.textWrappingMode = TextWrappingModes.NoWrap;
            floorBannerTitleText.overflowMode = TextOverflowModes.Ellipsis;
            floorBannerTitleText.fontStyle = FontStyles.Bold;
            floorBannerTitleText.alignment = TextAlignmentOptions.Center;
            floorBannerTitleText.color = new Color(1f, 0.90f, 0.50f);
            floorBannerTitleText.raycastTarget = false;

            GameObject subGO = new GameObject("Sub");
            subGO.transform.SetParent(floorBannerGO.transform, false);
            RectTransform sRT = subGO.AddComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 0f);
            sRT.anchorMax = new Vector2(1f, 0.50f);
            sRT.offsetMin = new Vector2(20f, 8f);
            sRT.offsetMax = new Vector2(-20f, 0f);
            floorBannerSubText = subGO.AddComponent<TextMeshProUGUI>();
            floorBannerSubText.fontSize = 12.5f;
            floorBannerSubText.enableAutoSizing = true;
            floorBannerSubText.fontSizeMin = 10f;
            floorBannerSubText.fontSizeMax = 12.5f;
            floorBannerSubText.textWrappingMode = TextWrappingModes.NoWrap;
            floorBannerSubText.overflowMode = TextOverflowModes.Ellipsis;
            floorBannerSubText.alignment = TextAlignmentOptions.Center;
            floorBannerSubText.color = new Color(0.84f, 0.90f, 0.96f);
            floorBannerSubText.raycastTarget = false;
        }

        RefreshFloorBanner();
    }

    public void RefreshFloorBanner()
    {
        if (currentDescriptor == null || floorBannerTitleText == null || floorBannerSubText == null) return;
        if (floorBannerGO != null)
        {
            floorBannerGO.SetActive(!IsCombatModeActive);
        }

        string title = currentDescriptor.floorType == DungeonFloorType.MineHub
            ? $"Hầm Mỏ — Độ sâu {currentMineDepth}"
            : currentDescriptor.floorName;
        floorBannerTitleText.text = title;

        bool exitOpen = exitPortal != null && exitPortal.isUnlocked;
        if (currentDescriptor.floorType == DungeonFloorType.MineHub)
        {
            int oreTier = DungeonOreTable.GetEffectiveDepthForMineDepth(currentMineDepth);
            floorBannerSubText.text = $"Quặng: {DungeonOreTable.GetOreSummaryLabel(oreTier)}";
        }
        else if (exitOpen)
        {
            floorBannerSubText.text = "<color=#68D391>Cổng qua tầng: Đã mở</color>";
        }
        else if (currentDescriptor.unlockCondition == FloorUnlockConditionType.ResourceOffering && exitPortal != null)
        {
            string summary = DungeonOreTable.FormatOfferingSummary(exitPortal.offeringRequirements);
            floorBannerSubText.text = !string.IsNullOrEmpty(summary)
                ? $"<color=#FDE047>Lễ vật: {summary}</color>"
                : $"<color=#FDE047>{DungeonFloorCatalog.GetConditionDisplayName(currentDescriptor.unlockCondition)}</color>";
        }
        else
        {
            floorBannerSubText.text = $"<color=#FCA5A5>Mục tiêu: {DungeonFloorCatalog.GetConditionDisplayName(currentDescriptor.unlockCondition)}</color>";
        }
    }
    #endregion

    #region Asset Lookups
    private GameObject LoadLayoutPrefab(MapLayoutCategory category)
    {
        string targetName = category switch
        {
            MapLayoutCategory.ExplorationA => "MapLayout_Exploration_A",
            MapLayoutCategory.ExplorationB => "MapLayout_Exploration_B",
            MapLayoutCategory.EventSanctuary => "MapLayout_EventSanctuary",
            MapLayoutCategory.MineCavern => "MapLayout_MineCavern",
            MapLayoutCategory.EcosystemFarm => "MapLayout_EcosystemFarm",
            MapLayoutCategory.BossArena => "MapLayout_BossArena",
            _ => "MapLayout_Exploration_A"
        };

        if (RuntimeAssetRegistry.Instance != null)
        {
            GameObject reg = RuntimeAssetRegistry.Instance.FindMapLayoutPrefab(targetName);
            if (reg != null) return reg;
        }

#if UNITY_EDITOR
        for (int i = 0; i < LayoutPrefabPaths.Length; i++)
        {
            if (LayoutPrefabPaths[i].Contains(targetName))
            {
                return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(LayoutPrefabPaths[i]);
            }
        }
#endif
        return null;
    }

    private GameObject LoadOrePrefab(string prefabName)
    {
        if (RuntimeAssetRegistry.Instance != null)
        {
            GameObject reg = RuntimeAssetRegistry.Instance.FindOrePrefab(prefabName);
            if (reg != null) return reg;
        }
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Assets/_Prefabs/Resources/{prefabName}.prefab");
#else
        return null;
#endif
    }

    private GameObject LoadEnemyPrefab(string prefabName)
    {
        if (RuntimeAssetRegistry.Instance != null)
        {
            GameObject reg = RuntimeAssetRegistry.Instance.FindEnemyPrefab(prefabName);
            if (reg != null) return reg;
        }
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Assets/_Prefabs/Enemy/{prefabName}.prefab");
#else
        return null;
#endif
    }
    #endregion
}
