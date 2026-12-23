using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Manages spontaneous sapling sprouting on non-farmable empty grass areas in Base,
/// multi-day stage growth, and PlayerPrefs persistence across days and scene reloads.
/// </summary>
public class WildTreeManager : MonoBehaviour
{
    private const string PrefSavedTrees = "WildTree_SavedList";
    private const string PrefLastSimulatedDay = "WildTree_LastDay";

    private const int MaxWildTrees = 28;
    private const int DailySproutAttempts = 5;
    private const float DailySproutChancePerAttempt = 0.45f;
    private const float MinSpacingBetweenTrees = 1.95f;
    private const float FarmPlotExclusionRadius = 1.45f;

    private const string FruitStagesPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Crops/Fruit_Tree_Stages.png";
    private const string OakSmallPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Oak_Tree_Small.png";
    private const string OakBigPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Oak_Tree.png";
    private const string BirchSmallPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Birch_Tree_Small.png";
    private const string BirchBigPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Birch_Tree.png";
    private const string SpruceSmallPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Spruce_Tree_Small.png";
    private const string SpruceBigPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Spruce_tree.png";

    [Serializable]
    public struct WildTreeRecord
    {
        public string id;
        public float x;
        public float y;
        public int species;
        public int stage;
        public int daysInStage;
    }

    [Serializable]
    private class WildTreeSaveBlob
    {
        public List<WildTreeRecord> trees = new List<WildTreeRecord>();
    }

    private static WildTreeManager _instance;
    private static bool _isQuitting = false;
    private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
    private static ResourceNodeData _saplingData;
    private static ResourceNodeData _youngTreeData;
    private static ResourceNodeData _matureTreeData;

    private readonly List<WildTreeNode> activeNodes = new List<WildTreeNode>();
    private readonly List<WildTreeRecord> savedRecords = new List<WildTreeRecord>();
    private Transform treeContainer;
    private bool isLoadedFromPrefs = false;

    public static WildTreeManager Instance
    {
        get
        {
            if (_isQuitting) return null;
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<WildTreeManager>();
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("WildTreeManager");
                    _instance = go.AddComponent<WildTreeManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _isQuitting = false;
        _spriteCache.Clear();
        _saplingData = null;
        _youngTreeData = null;
        _matureTreeData = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitOnLoad()
    {
        if (Application.isPlaying && _instance == null)
        {
            _ = Instance;
        }
        if (_instance != null)
        {
            _instance.SyncWithCurrentScene();
        }
    }

    private void OnApplicationQuit() => _isQuitting = true;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        LoadRecordsFromPrefs();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnDayChanged -= HandleDayChanged;
            DayManager.Instance.OnDayChanged += HandleDayChanged;
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnDayChanged -= HandleDayChanged;
        }
    }

    private void Start()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnDayChanged -= HandleDayChanged;
            DayManager.Instance.OnDayChanged += HandleDayChanged;
        }
        SyncWithCurrentScene();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SyncWithCurrentScene();
    }

    private void HandleDayChanged(int newDay)
    {
        if (!IsBaseSceneActive()) return;
        EnsureSpawnedInBase();
        SimulateMissedDaysUpTo(newDay);
        GameSaveManager.RequestDeferredPrefsFlush(0.25f);
    }

    public void SyncWithCurrentScene()
    {
        if (!IsBaseSceneActive())
        {
            activeNodes.Clear();
            treeContainer = null;
            return;
        }

        if (!isLoadedFromPrefs)
        {
            LoadRecordsFromPrefs();
        }

        EnsureSpawnedInBase();

        int currentDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : PlayerPrefs.GetInt("Farm_CurrentDay", 1);
        SimulateMissedDaysUpTo(currentDay);
    }

    private static bool IsBaseSceneActive()
    {
        Scene active = SceneManager.GetActiveScene();
        return active.IsValid() && (active.name == "Base" || active.name.Contains("Base"));
    }

    private void EnsureSpawnedInBase()
    {
        if (treeContainer == null)
        {
            GameObject containerObj = GameObject.Find("WildTrees_Runtime");
            if (containerObj == null)
            {
                containerObj = new GameObject("WildTrees_Runtime");
            }
            treeContainer = containerObj.transform;
        }

        activeNodes.RemoveAll(n => n == null);
        if (activeNodes.Count == savedRecords.Count && activeNodes.Count > 0) return;

        // Clear partial scene objects before rebuilding from savedRecords
        for (int i = activeNodes.Count - 1; i >= 0; i--)
        {
            if (activeNodes[i] != null) Destroy(activeNodes[i].gameObject);
        }
        activeNodes.Clear();

        for (int i = 0; i < savedRecords.Count; i++)
        {
            SpawnNodeFromRecord(savedRecords[i]);
        }
    }

    private void SimulateMissedDaysUpTo(int targetDay)
    {
        int lastDay = PlayerPrefs.GetInt(PrefLastSimulatedDay, -1);
        if (lastDay < 0)
        {
            // First initialization on Day 1: establish baseline day so sprouts begin on Day 2+
            PlayerPrefs.SetInt(PrefLastSimulatedDay, targetDay);
            return;
        }

        int daysToSimulate = Mathf.Clamp(targetDay - lastDay, 0, 10);
        if (daysToSimulate <= 0)
        {
            if (targetDay > lastDay) PlayerPrefs.SetInt(PrefLastSimulatedDay, targetDay);
            return;
        }

        List<Vector3> validCandidates = null;
        for (int step = 0; step < daysToSimulate; step++)
        {
            // 1. Advance existing wild trees
            for (int i = 0; i < activeNodes.Count; i++)
            {
                if (activeNodes[i] != null)
                {
                    activeNodes[i].AdvanceOneDay();
                }
            }

            // 2. Roll new saplings on empty non-farmable grass areas
            if (activeNodes.Count < MaxWildTrees)
            {
                if (validCandidates == null)
                {
                    validCandidates = CollectValidGrassSpawnPositions();
                }

                for (int attempt = 0; attempt < DailySproutAttempts && activeNodes.Count < MaxWildTrees && validCandidates.Count > 0; attempt++)
                {
                    if (UnityEngine.Random.value > DailySproutChancePerAttempt) continue;

                    int pickIdx = UnityEngine.Random.Range(0, validCandidates.Count);
                    Vector3 candidatePos = validCandidates[pickIdx];
                    validCandidates.RemoveAt(pickIdx);

                    if (!IsFarFromAllTreesAndPlayers(candidatePos)) continue;

                    WildTreeNode.TreeSpecies species = (WildTreeNode.TreeSpecies)UnityEngine.Random.Range(0, 4);
                    WildTreeRecord rec = new WildTreeRecord
                    {
                        id = $"WT_{targetDay}_{Guid.NewGuid().ToString("N").Substring(0, 6)}",
                        x = candidatePos.x,
                        y = candidatePos.y,
                        species = (int)species,
                        stage = 0,
                        daysInStage = 0
                    };
                    savedRecords.Add(rec);
                    SpawnNodeFromRecord(rec);
                }
            }
        }

        PlayerPrefs.SetInt(PrefLastSimulatedDay, targetDay);
        SyncRecordsFromActiveNodes();
        SaveState(flush: false);
    }

    private WildTreeNode SpawnNodeFromRecord(WildTreeRecord rec)
    {
        if (treeContainer == null)
        {
            GameObject containerObj = GameObject.Find("WildTrees_Runtime") ?? new GameObject("WildTrees_Runtime");
            treeContainer = containerObj.transform;
        }

        GameObject go = new GameObject($"WildTree_{(WildTreeNode.TreeSpecies)rec.species}_{rec.id}");
        go.transform.SetParent(treeContainer, false);
        go.transform.position = new Vector3(rec.x, rec.y, 0f);

        WildTreeNode node = go.AddComponent<WildTreeNode>();
        node.Initialize(rec.id, (WildTreeNode.TreeSpecies)rec.species, rec.stage, rec.daysInStage, HandleWildTreeChopped);
        activeNodes.Add(node);
        return node;
    }

    private void HandleWildTreeChopped(WildTreeNode node)
    {
        if (node == null) return;
        activeNodes.Remove(node);
        savedRecords.RemoveAll(r => r.id == node.treeId);
        SaveState(flush: false);
        GameSaveManager.RequestDeferredPrefsFlush(0.25f);
    }

    private List<Vector3> CollectValidGrassSpawnPositions()
    {
        List<Vector3> results = new List<Vector3>();

        Tilemap[] allTilemaps = FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        List<Tilemap> grassMaps = new List<Tilemap>();
        List<Tilemap> blockingMaps = new List<Tilemap>();

        for (int i = 0; i < allTilemaps.Length; i++)
        {
            Tilemap tm = allTilemaps[i];
            if (tm == null) continue;
            if (tm.gameObject.name.Equals("Grass", StringComparison.OrdinalIgnoreCase))
            {
                grassMaps.Add(tm);
            }
            else if (!tm.gameObject.name.Equals("Ruong", StringComparison.OrdinalIgnoreCase))
            {
                blockingMaps.Add(tm);
            }
        }

        if (grassMaps.Count == 0) return results;

        FarmPlot[] farmPlots = FindObjectsByType<FarmPlot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        Vector2[] plotCenters = new Vector2[farmPlots.Length];
        for (int i = 0; i < farmPlots.Length; i++)
        {
            plotCenters[i] = farmPlots[i] != null ? (Vector2)farmPlots[i].transform.position : Vector2.zero;
        }

        SpriteRenderer[] allRenderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        List<Bounds> propBounds = new List<Bounds>();
        for (int i = 0; i < allRenderers.Length; i++)
        {
            SpriteRenderer sr = allRenderers[i];
            if (sr == null || !sr.enabled) continue;
            string n = sr.gameObject.name;
            if (n.StartsWith("ItemDrop_", StringComparison.OrdinalIgnoreCase) ||
                n.StartsWith("WildTree_", StringComparison.OrdinalIgnoreCase) ||
                n == "Visual" ||
                n.StartsWith("Player", StringComparison.OrdinalIgnoreCase) ||
                n.Contains("Highlight") ||
                n.Contains("Shadow"))
            {
                continue;
            }
            Bounds b = sr.bounds;
            if (b.size.x > 18f || b.size.y > 18f) continue;
            b.center = new Vector3(b.center.x, b.center.y, 0f);
            b.extents = new Vector3(b.extents.x, b.extents.y, 1f);
            propBounds.Add(b);
        }

        PlayableAreaBounds valleyBounds = ResolvePlayableBounds();

        HashSet<Vector2Int> visitedCells = new HashSet<Vector2Int>();
        float farmExclSq = FarmPlotExclusionRadius * FarmPlotExclusionRadius;
        float propPadSq = 0.65f * 0.65f;

        for (int g = 0; g < grassMaps.Count; g++)
        {
            Tilemap grass = grassMaps[g];
            BoundsInt bounds = grass.cellBounds;
            for (int x = bounds.xMin + 1; x < bounds.xMax - 1; x++)
            {
                for (int y = bounds.yMin + 1; y < bounds.yMax - 1; y++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    if (!grass.HasTile(cell)) continue;

                    Vector3 worldCenter = grass.GetCellCenterWorld(cell);
                    if (!valleyBounds.Contains(worldCenter)) continue;

                    // Require 4 cardinal neighbors to be Grass so sprouts don't appear right on shore/cliff edges
                    if (!HasGrassAtWorld(grassMaps, grass.GetCellCenterWorld(cell + Vector3Int.up)) ||
                        !HasGrassAtWorld(grassMaps, grass.GetCellCenterWorld(cell + Vector3Int.down)) ||
                        !HasGrassAtWorld(grassMaps, grass.GetCellCenterWorld(cell + Vector3Int.left)) ||
                        !HasGrassAtWorld(grassMaps, grass.GetCellCenterWorld(cell + Vector3Int.right)))
                    {
                        continue;
                    }

                    Vector2Int key = new Vector2Int(Mathf.RoundToInt(worldCenter.x * 2f), Mathf.RoundToInt(worldCenter.y * 2f));
                    if (!visitedCells.Add(key)) continue;

                    // Exclude any tile overlapping paved ground, water, fences, buildings, flowers, cliffs, bridges
                    if (IsOnBlockingTilemap(blockingMaps, worldCenter)) continue;

                    // Exclude farmable soil area + margin
                    bool nearFarm = false;
                    for (int p = 0; p < plotCenters.Length; p++)
                    {
                        if (((Vector2)worldCenter - plotCenters[p]).sqrMagnitude < farmExclSq)
                        {
                            nearFarm = true;
                            break;
                        }
                    }
                    if (nearFarm) continue;

                    // Exclude any existing solid Collider2D or interaction zone (water bounds, fences, trees, walls, sanctuary, buildings)
                    if (HasBlockingCollider(worldCenter, 1.15f)) continue;

                    // Exclude existing visual prop AABBs (house roofs, coops, existing tree canopies, stones, benches, signs)
                    bool nearProp = false;
                    for (int p = 0; p < propBounds.Count; p++)
                    {
                        if (propBounds[p].SqrDistance(worldCenter) < propPadSq)
                        {
                            nearProp = true;
                            break;
                        }
                    }
                    if (nearProp) continue;

                    if (!IsFarFromAllTreesAndPlayers(worldCenter)) continue;

                    results.Add(worldCenter);
                }
            }
        }

        return results;
    }

    private struct PlayableAreaBounds
    {
        public float minX;
        public float maxX;
        public float minY;
        public float maxYValley;
        public float maxYSanctuary;
        public float sanctuarySplitX;

        public bool Contains(Vector3 pos)
        {
            if (pos.x < minX || pos.x > maxX || pos.y < minY) return false;
            float topLimit = pos.x >= sanctuarySplitX ? maxYSanctuary : maxYValley;
            return pos.y <= topLimit;
        }
    }

    private static PlayableAreaBounds ResolvePlayableBounds()
    {
        PlayableAreaBounds b = new PlayableAreaBounds
        {
            minX = -10.5f,
            maxX = 48.5f,
            minY = -18.0f,
            maxYValley = 12.6f,
            maxYSanctuary = 16.5f,
            sanctuarySplitX = 32.5f
        };

        Collider2D west = GameObject.Find("Bound_West")?.GetComponent<Collider2D>();
        if (west != null) b.minX = west.bounds.max.x + 1.0f;

        Collider2D east = GameObject.Find("Bound_East")?.GetComponent<Collider2D>();
        if (east != null) b.maxX = east.bounds.min.x - 1.0f;

        Collider2D south = GameObject.Find("Bound_South")?.GetComponent<Collider2D>();
        if (south != null) b.minY = south.bounds.max.y + 1.0f;

        Collider2D northValley = GameObject.Find("Bound_North_Valley")?.GetComponent<Collider2D>();
        if (northValley != null)
        {
            b.maxYValley = northValley.bounds.min.y - 1.0f;
            b.sanctuarySplitX = northValley.bounds.max.x;
        }

        Collider2D northSanctuary = GameObject.Find("Bound_North_Sanctuary")?.GetComponent<Collider2D>();
        if (northSanctuary != null)
        {
            b.maxYSanctuary = northSanctuary.bounds.min.y - 1.0f;
        }
        else
        {
            b.maxYSanctuary = b.maxYValley;
        }

        return b;
    }

    private static bool HasGrassAtWorld(List<Tilemap> grassMaps, Vector3 worldPos)
    {
        for (int i = 0; i < grassMaps.Count; i++)
        {
            if (grassMaps[i].HasTile(grassMaps[i].WorldToCell(worldPos))) return true;
        }
        return false;
    }

    private static bool IsOnBlockingTilemap(List<Tilemap> blockingMaps, Vector3 worldPos)
    {
        for (int i = 0; i < blockingMaps.Count; i++)
        {
            Tilemap tm = blockingMaps[i];
            Vector3Int c = tm.WorldToCell(worldPos);
            if (tm.HasTile(c)) return true;
        }
        return false;
    }

    private static bool HasBlockingCollider(Vector3 worldPos, float radius)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(worldPos, radius);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i];
            if (col == null) continue;
            string n = col.gameObject.name;
            if (n == "Player" || n == "InteractionRange" || n == "PickupRange") continue;

            if (!col.isTrigger) return true;

            if (col.GetComponent<FarmPlot>() != null ||
                col.GetComponent<HomeChest>() != null ||
                col.GetComponent<KitchenStation>() != null ||
                col.GetComponent<Statue>() != null ||
                col.GetComponent<DungeonEntrance>() != null ||
                col.GetComponent<FishingSpot>() != null ||
                col.GetComponent<WaterSource>() != null)
            {
                return true;
            }
        }
        return false;
    }

    private bool IsFarFromAllTreesAndPlayers(Vector3 worldPos)
    {
        Vector2 pos2D = worldPos;
        // Keep bed wakeup spot & player clear
        if ((pos2D - new Vector2(12f, 0.5f)).sqrMagnitude < 2.2f * 2.2f) return false;

        if (PlayerMovement.Instance != null)
        {
            if ((pos2D - (Vector2)PlayerMovement.Instance.transform.position).sqrMagnitude < 2.0f * 2.0f) return false;
        }

        float minTreeSq = MinSpacingBetweenTrees * MinSpacingBetweenTrees;
        for (int i = 0; i < activeNodes.Count; i++)
        {
            if (activeNodes[i] == null) continue;
            if ((pos2D - (Vector2)activeNodes[i].transform.position).sqrMagnitude < minTreeSq) return false;
        }

        return true;
    }

    private void SyncRecordsFromActiveNodes()
    {
        savedRecords.Clear();
        for (int i = 0; i < activeNodes.Count; i++)
        {
            WildTreeNode n = activeNodes[i];
            if (n == null) continue;
            savedRecords.Add(new WildTreeRecord
            {
                id = n.treeId,
                x = n.transform.position.x,
                y = n.transform.position.y,
                species = (int)n.species,
                stage = n.stage,
                daysInStage = n.daysInStage
            });
        }
    }

    public void SaveState(bool flush = false)
    {
        if (IsBaseSceneActive() && activeNodes.Count > 0)
        {
            SyncRecordsFromActiveNodes();
        }
        WildTreeSaveBlob blob = new WildTreeSaveBlob();
        blob.trees.AddRange(savedRecords);
        PlayerPrefs.SetString(PrefSavedTrees, JsonUtility.ToJson(blob));
        if (flush) PlayerPrefs.Save();
    }

    private void LoadRecordsFromPrefs()
    {
        savedRecords.Clear();
        string raw = PlayerPrefs.GetString(PrefSavedTrees, "");
        if (!string.IsNullOrEmpty(raw))
        {
            try
            {
                WildTreeSaveBlob blob = JsonUtility.FromJson<WildTreeSaveBlob>(raw);
                if (blob != null && blob.trees != null)
                {
                    savedRecords.AddRange(blob.trees);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WildTreeManager] Failed parsing saved trees: {ex.Message}");
            }
        }
        isLoadedFromPrefs = true;
    }

    public static void ClearAllSavedState()
    {
        PlayerPrefs.DeleteKey(PrefSavedTrees);
        PlayerPrefs.DeleteKey(PrefLastSimulatedDay);

        if (_instance != null)
        {
            _instance.savedRecords.Clear();
            for (int i = _instance.activeNodes.Count - 1; i >= 0; i--)
            {
                if (_instance.activeNodes[i] != null) Destroy(_instance.activeNodes[i].gameObject);
            }
            _instance.activeNodes.Clear();
            int curDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : 1;
            PlayerPrefs.SetInt(PrefLastSimulatedDay, curDay);
        }
    }

    public static ResourceNodeData GetStageResourceData(int stage)
    {
        BaseWorldBootstrap.EnsureRuntimeItemsRegistered();
        ItemData wood = BaseWorldBootstrap.GetWoodItem();

        if (stage <= 0)
        {
            if (_saplingData == null)
            {
                _saplingData = ScriptableObject.CreateInstance<ResourceNodeData>();
                _saplingData.name = "Node_WildTree_Sapling";
                _saplingData.resourceName = "Mầm Cây Con";
                _saplingData.category = ResourceNodeData.ResourceCategory.Tree;
                _saplingData.requiredTool = ItemData.ToolType.Axe;
                _saplingData.requiredToolTier = 1;
                _saplingData.maxHealth = 1;
                _saplingData.staminaCostPerHit = 2;
                _saplingData.respawnDays = 0;
                _saplingData.drops = wood != null
                    ? new[] { new ResourceNodeData.DropEntry { item = wood, minAmount = 1, maxAmount = 1, dropChance = 0.45f } }
                    : Array.Empty<ResourceNodeData.DropEntry>();
            }
            return _saplingData;
        }

        if (stage == 1)
        {
            if (_youngTreeData == null)
            {
                _youngTreeData = ScriptableObject.CreateInstance<ResourceNodeData>();
                _youngTreeData.name = "Node_WildTree_Young";
                _youngTreeData.resourceName = "Cây Non";
                _youngTreeData.category = ResourceNodeData.ResourceCategory.Tree;
                _youngTreeData.requiredTool = ItemData.ToolType.Axe;
                _youngTreeData.requiredToolTier = 1;
                _youngTreeData.maxHealth = 2;
                _youngTreeData.staminaCostPerHit = 4;
                _youngTreeData.respawnDays = 0;
                _youngTreeData.drops = wood != null
                    ? new[] { new ResourceNodeData.DropEntry { item = wood, minAmount = 1, maxAmount = 1, dropChance = 1f } }
                    : Array.Empty<ResourceNodeData.DropEntry>();
            }
            return _youngTreeData;
        }

        if (_matureTreeData == null)
        {
            _matureTreeData = ScriptableObject.CreateInstance<ResourceNodeData>();
            _matureTreeData.name = "Node_WildTree_Mature";
            _matureTreeData.resourceName = "Cây Trưởng Thành";
            _matureTreeData.category = ResourceNodeData.ResourceCategory.Tree;
            _matureTreeData.requiredTool = ItemData.ToolType.Axe;
            _matureTreeData.requiredToolTier = 1;
            _matureTreeData.maxHealth = 3;
            _matureTreeData.staminaCostPerHit = 5;
            _matureTreeData.respawnDays = 0;
            _matureTreeData.drops = wood != null
                ? new[] { new ResourceNodeData.DropEntry { item = wood, minAmount = 2, maxAmount = 4, dropChance = 1f } }
                : Array.Empty<ResourceNodeData.DropEntry>();
        }
        return _matureTreeData;
    }

    public static Sprite GetStageSprite(WildTreeNode.TreeSpecies species, int stage)
    {
        if (stage <= 0)
        {
            return LoadTreeSprite("Fruit_Tree_Stages_0", FruitStagesPath);
        }

        if (stage == 1)
        {
            return species switch
            {
                WildTreeNode.TreeSpecies.Birch => LoadTreeSprite("Birch_Tree_Small_1", BirchSmallPath),
                WildTreeNode.TreeSpecies.Spruce => LoadTreeSprite("Spruce_Tree_Small_1", SpruceSmallPath),
                WildTreeNode.TreeSpecies.FruitWild => LoadTreeSprite("Fruit_Tree_Stages_1", FruitStagesPath),
                _ => LoadTreeSprite("Oak_Tree_Small_1", OakSmallPath)
            };
        }

        return species switch
        {
            WildTreeNode.TreeSpecies.Birch => LoadTreeSprite("Birch_Tree_1", BirchBigPath),
            WildTreeNode.TreeSpecies.Spruce => LoadTreeSprite("Spruce_tree_1", SpruceBigPath),
            WildTreeNode.TreeSpecies.FruitWild => LoadTreeSprite("Fruit_Tree_Stages_2", FruitStagesPath),
            _ => LoadTreeSprite("Oak_Tree_1", OakBigPath)
        };
    }

    private static Sprite LoadTreeSprite(string spriteName, string assetPath)
    {
        if (_spriteCache.TryGetValue(spriteName, out Sprite cached) && cached != null)
        {
            return cached;
        }

        if (RuntimeAssetRegistry.Instance != null && RuntimeAssetRegistry.Instance.kenmiTreeSprites != null)
        {
            Sprite[] arr = RuntimeAssetRegistry.Instance.kenmiTreeSprites;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null && string.Equals(arr[i].name, spriteName, StringComparison.OrdinalIgnoreCase))
                {
                    _spriteCache[spriteName] = arr[i];
                    return arr[i];
                }
            }
        }

#if UNITY_EDITOR
        UnityEngine.Object[] loaded = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(assetPath);
        if (loaded != null)
        {
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] is Sprite sp && sp != null)
                {
                    _spriteCache[sp.name] = sp;
                }
            }
            if (_spriteCache.TryGetValue(spriteName, out Sprite found))
            {
                return found;
            }
        }
#endif
        return null;
    }
}
