using System.Collections.Generic;
using UnityEngine;

public class FarmPlot : MonoBehaviour
{
    public enum State
    {
        Empty,
        Tilled,
        Planted,
        Ready
    }

    public State currentState;
    public bool isWatered = false;
    public CropData currentCrop;

    public int currentGrowthDay;
    public int daysInCurrentStage;
    public int currentStage;

    public SpriteRenderer soilRenderer;
    public SpriteRenderer cropRenderer;
    [SerializeField] private Sprite defaultSoilSprite;
    [SerializeField] private Sprite tilledSoilSprite;
    [SerializeField] private Sprite wateredSoilSprite;
    public ItemDropSpawner itemDropSpawner;
    public ItemContainer itemContainer;

    public List<CropData> availableCrops;

    private const string FarmLandTilePath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/FarmLand/FarmLand_Tile.png";
    private const string PathMiddlePath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Grass/Path_Middle.png";
    private static Sprite _cachedUntilledSprite;
    private static Sprite[] _cachedFarmLandMaskSprites; // 16-entry bitmask (N=1, E=2, S=4, W=8)
    private static readonly Dictionary<Vector2Int, FarmPlot> _plotGrid = new Dictionary<Vector2Int, FarmPlot>();

    private static readonly int[] MaskToFarmLandIndex = new int[16]
    {
        0,  // 0: isolated
        21, // 1: N
        22, // 2: E
        15, // 3: N+E
        7,  // 4: S
        14, // 5: N+S
        1,  // 6: E+S
        8,  // 7: N+E+S
        24, // 8: W
        17, // 9: N+W
        23, // 10: E+W
        16, // 11: N+E+W
        3,  // 12: S+W
        10, // 13: N+S+W
        2,  // 14: E+S+W
        9   // 15: N+E+S+W
    };

    private Vector2Int GetGridCoords()
    {
        Vector3 p = transform.position;
        return new Vector2Int(Mathf.RoundToInt(p.x - 0.5f), Mathf.RoundToInt(p.y - 0.5f));
    }

    private void RegisterInGrid()
    {
        _plotGrid[GetGridCoords()] = this;
    }

    private void UnregisterFromGrid()
    {
        Vector2Int key = GetGridCoords();
        if (_plotGrid.TryGetValue(key, out FarmPlot existing) && existing == this)
        {
            _plotGrid.Remove(key);
        }
    }

    private int GetConnectedTilledMask()
    {
        Vector2Int key = GetGridCoords();
        int mask = 0;
        if (IsNeighborTilled(key + Vector2Int.up)) mask |= 1;
        if (IsNeighborTilled(key + Vector2Int.right)) mask |= 2;
        if (IsNeighborTilled(key + Vector2Int.down)) mask |= 4;
        if (IsNeighborTilled(key + Vector2Int.left)) mask |= 8;
        return mask;
    }

    private static bool IsNeighborTilled(Vector2Int coords)
    {
        return _plotGrid.TryGetValue(coords, out FarmPlot neighbor) &&
               neighbor != null &&
               neighbor.currentState != State.Empty;
    }

    private void RefreshSelfAndNeighborsSoil()
    {
        UpdateSoilVisual();
        Vector2Int key = GetGridCoords();
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        for (int i = 0; i < dirs.Length; i++)
        {
            if (_plotGrid.TryGetValue(key + dirs[i], out FarmPlot neighbor) && neighbor != null)
            {
                neighbor.UpdateSoilVisual();
            }
        }
    }

    private void Awake()
    {
        if (cropRenderer == null)
        {
            cropRenderer = GetComponent<SpriteRenderer>();
            if (cropRenderer == null) cropRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        RegisterInGrid();
        EnsureSoilRendererAndSprites();
        UpdateSoilVisual();

        if (itemDropSpawner == null)
        {
            itemDropSpawner = GetComponent<ItemDropSpawner>();
            if (itemDropSpawner == null) itemDropSpawner = gameObject.AddComponent<ItemDropSpawner>();
        }
    }

    private void EnsureSoilRendererAndSprites()
    {
        if (cropRenderer != null && cropRenderer.sortingOrder < 4)
        {
            cropRenderer.sortingOrder = 4;
        }

        if (soilRenderer == null)
        {
            Transform existingChild = transform.Find("SoilVisual");
            if (existingChild != null)
            {
                soilRenderer = existingChild.GetComponent<SpriteRenderer>();
            }

            if (soilRenderer == null)
            {
                GameObject soilGO = new GameObject("SoilVisual");
                soilGO.transform.SetParent(transform, false);
                soilGO.transform.localPosition = Vector3.zero;
                soilRenderer = soilGO.AddComponent<SpriteRenderer>();
            }

            if (cropRenderer != null)
            {
                soilRenderer.sortingLayerID = cropRenderer.sortingLayerID;
                soilRenderer.sortingOrder = Mathf.Min(3, cropRenderer.sortingOrder - 1);
            }
            else
            {
                soilRenderer.sortingOrder = 3;
            }
        }

        if (defaultSoilSprite == null || tilledSoilSprite == null || wateredSoilSprite == null)
        {
            EnsureKenmiSoilSpritesLoaded();
            if (defaultSoilSprite == null) defaultSoilSprite = _cachedUntilledSprite;
            if (tilledSoilSprite == null && _cachedFarmLandMaskSprites != null) tilledSoilSprite = _cachedFarmLandMaskSprites[0];
            if (wateredSoilSprite == null && _cachedFarmLandMaskSprites != null) wateredSoilSprite = _cachedFarmLandMaskSprites[0];
        }
    }

    private static void EnsureKenmiSoilSpritesLoaded()
    {
        if (_cachedUntilledSprite != null && _cachedFarmLandMaskSprites != null) return;

        Sprite[] allFarmLand = null;
        if (RuntimeAssetRegistry.Instance != null)
        {
            if (_cachedUntilledSprite == null) _cachedUntilledSprite = RuntimeAssetRegistry.Instance.pathMiddleSprite;
            if (RuntimeAssetRegistry.Instance.farmLandSprites != null && RuntimeAssetRegistry.Instance.farmLandSprites.Length > 0)
            {
                allFarmLand = RuntimeAssetRegistry.Instance.farmLandSprites;
            }
        }
#if UNITY_EDITOR
        if (_cachedUntilledSprite == null)
        {
            _cachedUntilledSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(PathMiddlePath);
        }
        if (allFarmLand == null || allFarmLand.Length == 0)
        {
            UnityEngine.Object[] objs = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(FarmLandTilePath);
            if (objs != null && objs.Length > 0)
            {
                List<Sprite> list = new List<Sprite>(objs.Length);
                for (int i = 0; i < objs.Length; i++)
                {
                    if (objs[i] is Sprite sp) list.Add(sp);
                }
                allFarmLand = list.ToArray();
            }
        }
#endif
        if (allFarmLand == null || allFarmLand.Length == 0) return;

        Dictionary<string, Sprite> byName = new Dictionary<string, Sprite>(allFarmLand.Length);
        for (int i = 0; i < allFarmLand.Length; i++)
        {
            if (allFarmLand[i] != null && !byName.ContainsKey(allFarmLand[i].name))
            {
                byName[allFarmLand[i].name] = allFarmLand[i];
            }
        }

        _cachedFarmLandMaskSprites = new Sprite[16];
        for (int mask = 0; mask < 16; mask++)
        {
            string targetName = $"FarmLand_Tile_{MaskToFarmLandIndex[mask]}";
            if (byName.TryGetValue(targetName, out Sprite sp))
            {
                _cachedFarmLandMaskSprites[mask] = sp;
            }
        }
    }

    public bool Till()
    {
        if (currentState != State.Empty)
            return false;

        ItemData selectedItem = InventoryButton.selectedItem;
        if (selectedItem == null || selectedItem.itemType != ItemData.ItemType.Tool || selectedItem.toolType != ItemData.ToolType.Hoe)
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, "Hãy chọn Cuốc để xới đất!", Color.yellow, 2.5f);
            return false;
        }

        PlayerStats ps = GetCachedPlayerStats();
        int staminaCost = Mathf.Max(1, selectedItem.staminaCost);
        if (ps != null && !ps.ConsumeStamina(staminaCost))
        {
            return false;
        }

        currentState = State.Tilled;
        isWatered = false;
        _hasLoadedPlotData = true;
        RefreshSelfAndNeighborsSoil();
        SavePlotData(flush: false);
        GameSaveManager.RequestDeferredPrefsFlush();

        if (VFXManager.Instance != null)
        {
            VFXManager.Instance.PlayPlantingDust(transform.position);
        }
        AudioManager.Instance?.PlayPlantSFX();
        PlayerActionAnimator.PlayToolAction(ItemData.ToolType.Hoe, transform.position);
        return true;
    }

    public bool Water()
    {
        if (currentState != State.Tilled && currentState != State.Planted)
            return false;

        if (isWatered)
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, "Đất đã được tưới nước rồi!", new Color(0.5f, 0.85f, 1f), 2.0f);
            return false;
        }

        ItemData selectedItem = InventoryButton.selectedItem;
        if (selectedItem == null || selectedItem.itemType != ItemData.ItemType.Tool || selectedItem.toolType != ItemData.ToolType.WateringCan)
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, "Hãy chọn Bình tưới!", Color.yellow, 2.5f);
            return false;
        }

        PlayerStats ps = GetCachedPlayerStats();
        if (ps != null && !ps.HasWater(1))
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, "Bình tưới hết nước! Hãy ra nguồn nước để múc.", new Color(0.4f, 0.8f, 1f), 2.5f);
            return false;
        }

        int staminaCost = Mathf.Max(1, selectedItem.staminaCost);
        if (ps != null && !ps.ConsumeStamina(staminaCost))
        {
            return false;
        }

        if (ps != null)
        {
            ps.UseWater(1);
        }

        isWatered = true;
        _hasLoadedPlotData = true;
        RefreshSelfAndNeighborsSoil();
        SavePlotData(flush: false);
        GameSaveManager.RequestDeferredPrefsFlush();
        PlayerActionAnimator.PlayToolAction(ItemData.ToolType.WateringCan, transform.position);
        return true;
    }

    public bool Planted()
    {
        if (currentState == State.Empty)
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, "Hãy dùng Cuốc xới đất trước!", Color.yellow, 2.5f);
            return false;
        }

        if (currentState != State.Tilled)
            return false;

        ItemData selectedItem = InventoryButton.selectedItem;
        if (selectedItem == null)
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, "Hãy chọn hạt giống trước!", Color.yellow, 3.5f);
            return false;
        }

        if (itemContainer == null)
        {
            PlayerStats ps = GetCachedPlayerStats();
            if (ps != null) itemContainer = ps.itemContainer;
        }

        if (itemContainer == null || !itemContainer.HasItem(selectedItem))
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, "Đã hết hạt giống trong túi!", new Color(1f, 0.4f, 0.4f), 3.5f);
            return false;
        }

        EnsureAvailableCrops();

        CropData selectedCrop = null;
        if (availableCrops != null)
        {
            for (int i = 0; i < availableCrops.Count; i++)
            {
                if (availableCrops[i] != null && ItemContainer.IsItemMatch(availableCrops[i].seedItem, selectedItem))
                {
                    selectedCrop = availableCrops[i];
                    break;
                }
            }
        }

        if (selectedCrop == null)
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, "Vật phẩm này không phải hạt giống!", new Color(1f, 0.4f, 0.4f), 3.5f);
            return false;
        }

        itemContainer.RemoveItem(selectedItem, 1);

        currentState = State.Planted;
        currentGrowthDay = 0;
        currentStage = 0;
        daysInCurrentStage = 0;

        currentCrop = selectedCrop;
        TutorialManager.Instance?.NotifyCropPlanted();

        if (cropRenderer == null)
        {
            cropRenderer = GetComponent<SpriteRenderer>();
            if (cropRenderer == null)
            {
                cropRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        if (cropRenderer != null && currentCrop.growthStages != null && currentCrop.growthStages.Length > 0)
        {
            cropRenderer.sprite = currentCrop.growthStages[currentStage];
        }

        int curDay = (DayManager.Instance != null) ? DayManager.Instance.GetCurrentDay() : PlayerPrefs.GetInt("Farm_CurrentDay", 1);
        _lastAdvancedDay = curDay;
        _hasLoadedPlotData = true;

        SavePlotData(flush: false);
        PlayerStats.Instance?.SaveBackpack(false);
        GameSaveManager.RequestDeferredPrefsFlush();

        if (VFXManager.Instance != null)
        {
            VFXManager.Instance.PlayPlantingDust(transform.position);
        }

        AudioManager.Instance?.PlayPlantSFX();
        PlayerActionAnimator.PlayInteractPulse(transform.position);
        return true;
    }

    private static List<CropData> _cachedCrops;
    private static PlayerStats _cachedPlayerStats;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _cachedCrops = null;
        _cachedPlayerStats = null;
        _cachedUntilledSprite = null;
        _cachedFarmLandMaskSprites = null;
        _plotGrid.Clear();
    }

    private static PlayerStats GetCachedPlayerStats()
    {
        if (_cachedPlayerStats != null) return _cachedPlayerStats;
        _cachedPlayerStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
        return _cachedPlayerStats;
    }

    public void EnsureAvailableCrops()
    {
        if (availableCrops != null && availableCrops.Count > 0) return;

        if (_cachedCrops == null || _cachedCrops.Count == 0)
        {
            _cachedCrops = new List<CropData>();
            CropData[] found = GameAssetHelper.LoadAll<CropData>();
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && !_cachedCrops.Contains(found[i]))
                {
                    _cachedCrops.Add(found[i]);
                }
            }
        }
        availableCrops = _cachedCrops;
    }

    public void Harvest()
    {
        if (currentState != State.Ready || currentCrop == null)
            return;

        if (itemDropSpawner == null)
        {
            itemDropSpawner = GetComponent<ItemDropSpawner>();
            if (itemDropSpawner == null) itemDropSpawner = gameObject.AddComponent<ItemDropSpawner>();
        }

        int harvestCount = Mathf.Max(1, currentCrop.harvestAmount);
        if (currentCrop.producedItem != null)
        {
            if (itemDropSpawner != null)
            {
                itemDropSpawner.SpawnItem(
                    currentCrop.producedItem,
                    harvestCount
                );
            }
            else
            {
                if (itemContainer == null)
                {
                    PlayerStats ps = GetCachedPlayerStats();
                    if (ps != null) itemContainer = ps.itemContainer;
                }
                if (itemContainer != null && itemContainer.CanAddItem(currentCrop.producedItem, harvestCount))
                {
                    itemContainer.AddItem(currentCrop.producedItem, harvestCount);
                }
                else
                {
                    for (int i = 0; i < harvestCount; i++)
                    {
                        Vector3 offset = (Vector3)(Random.insideUnitCircle * 0.35f);
                        ItemDrop.SpawnRuntimeDrop(currentCrop.producedItem, 1, transform.position + offset, itemContainer);
                    }
                }
            }
        }

        if (VFXManager.Instance != null)
        {
            VFXManager.Instance.PlayHarvestSparkles(transform.position);
        }

        AudioManager.Instance?.PlayHarvestSFX();
        TutorialManager.Instance?.NotifyCropHarvested();
        PlayerActionAnimator.PlayInteractPulse(transform.position);

        SetDefault();
    }

    public void SetDefault()
    {
        currentState = State.Empty;
        isWatered = false;
        currentCrop = null;

        currentGrowthDay = 0;
        currentStage = 0;
        daysInCurrentStage = 0;

        if (cropRenderer != null)
        {
            cropRenderer.sprite = null;
        }

        RefreshSelfAndNeighborsSoil();

        _hasLoadedPlotData = true;
        SavePlotData(flush: false);
        GameSaveManager.RequestDeferredPrefsFlush();
    }

    private int _lastAdvancedDay = -1;
    private bool _hasLoadedPlotData = false;

    public void NextDay()
    {
        AdvanceDays(1);
    }

    public void AdvanceDays(int days)
    {
        if (days <= 0) return;
        int curDay = (DayManager.Instance != null) ? DayManager.Instance.GetCurrentDay() : PlayerPrefs.GetInt("Farm_CurrentDay", 1);
        if (_lastAdvancedDay == curDay) return; // Prevent duplicate advancement on the same day
        _lastAdvancedDay = curDay;

        for (int i = 0; i < days; i++)
        {
            NextDayInternal();
        }
        UpdateCropVisual();
        _hasLoadedPlotData = true;
        SavePlotData(false);
    }

    private void NextDayInternal()
    {
        if (currentState == State.Empty || currentState == State.Ready)
        {
            isWatered = false;
            return;
        }

        if (currentState == State.Tilled)
        {
            isWatered = false;
            return;
        }

        if (currentCrop == null)
        {
            isWatered = false;
            return;
        }

        // 5-step rule: crop only grows if watered before day advances
        if (!isWatered)
        {
            return;
        }

        isWatered = false;
        currentGrowthDay++;
        daysInCurrentStage++;

        // growthTime is days required for EACH growth stage
        int effectiveGrowthTime = Mathf.Max(1, currentCrop.growthTime);

        // Once days in current stage reaches effectiveGrowthTime, advance to next stage
        if (daysInCurrentStage >= effectiveGrowthTime)
        {
            daysInCurrentStage = 0; // Reset accumulated days for new stage

            int maxStage = (currentCrop.growthStages != null && currentCrop.growthStages.Length > 0)
                ? currentCrop.growthStages.Length - 1
                : 0;

            if (currentStage < maxStage)
            {
                currentStage++;
            }

            // When reaching max stage (fully mature), switch to Ready state
            if (currentStage >= maxStage)
            {
                currentStage = maxStage;
                currentState = State.Ready;
            }
        }
    }

    public void UpdateCropVisual()
    {
        if (cropRenderer == null)
        {
            cropRenderer = GetComponent<SpriteRenderer>();
            if (cropRenderer == null)
            {
                cropRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        if (cropRenderer != null)
        {
            if (currentState == State.Empty || currentCrop == null)
            {
                cropRenderer.sprite = null;
            }
            else if (currentCrop.growthStages != null && currentCrop.growthStages.Length > 0)
            {
                cropRenderer.enabled = true;
                int stageIdx = Mathf.Clamp(currentStage, 0, currentCrop.growthStages.Length - 1);
                cropRenderer.sprite = currentCrop.growthStages[stageIdx];
            }
        }

        UpdateSoilVisual();
    }

    public void UpdateSoilVisual()
    {
        EnsureSoilRendererAndSprites();
        if (soilRenderer == null) return;

        int mask = currentState != State.Empty ? GetConnectedTilledMask() : 0;
        Sprite connectedSprite = (_cachedFarmLandMaskSprites != null && _cachedFarmLandMaskSprites[mask] != null)
            ? _cachedFarmLandMaskSprites[mask]
            : null;

        if (isWatered)
        {
            soilRenderer.enabled = true;
            Sprite wet = (wateredSoilSprite != null && wateredSoilSprite != _cachedFarmLandMaskSprites?[0])
                ? wateredSoilSprite
                : (connectedSprite != null ? connectedSprite : tilledSoilSprite);
            if (wet != null) soilRenderer.sprite = wet;
            else if (defaultSoilSprite != null) soilRenderer.sprite = defaultSoilSprite;
            soilRenderer.color = new Color(0.56f, 0.44f, 0.38f, 1f);
        }
        else if (currentState == State.Tilled || currentState == State.Planted || currentState == State.Ready)
        {
            soilRenderer.enabled = true;
            Sprite dry = connectedSprite != null ? connectedSprite : (tilledSoilSprite != null ? tilledSoilSprite : defaultSoilSprite);
            if (dry != null) soilRenderer.sprite = dry;
            soilRenderer.color = Color.white;
        }
        else
        {
            if (defaultSoilSprite != null)
            {
                soilRenderer.enabled = true;
                soilRenderer.sprite = defaultSoilSprite;
                soilRenderer.color = Color.white;
            }
            else
            {
                soilRenderer.sprite = null;
                soilRenderer.enabled = false;
            }
        }
    }

    public DayManager dayManager;

    private void OnEnable()
    {
        RegisterInGrid();
        SubscribeToDayManager();
    }

    private void OnDisable()
    {
        UnregisterFromGrid();
        UnsubscribeFromDayManager();
        if (!GameSaveManager.IsResettingGameData && !GameSaveManager.SuppressPositionSaveUntilSceneLoad && currentState != State.Empty)
        {
            SavePlotData(false);
        }
    }

    private void SubscribeToDayManager()
    {
        DayManager targetDM = (DayManager.Instance != null) ? DayManager.Instance : dayManager;
        if (targetDM == null)
        {
            targetDM = FindFirstObjectByType<DayManager>();
        }

        if (targetDM != null)
        {
            dayManager = targetDM;
            targetDM.OnNewDay -= NextDay;
            targetDM.OnNewDay += NextDay;
        }
    }

    private void UnsubscribeFromDayManager()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnNewDay -= NextDay;
        }
        if (dayManager != null)
        {
            dayManager.OnNewDay -= NextDay;
        }
    }

    private void Start()
    {
        SubscribeToDayManager();

        if (itemDropSpawner == null)
        {
            itemDropSpawner = GetComponent<ItemDropSpawner>();
        }

        if (itemContainer == null)
        {
            PlayerStats ps = GetCachedPlayerStats();
            if (ps != null) itemContainer = ps.itemContainer;
        }

        LoadPlotData();
        RefreshSelfAndNeighborsSoil();

        // If tutorial is active and this plot has no saved data, ensure tutorial crops are ready right on spawn
        if (currentState == State.Empty && PlayerPrefs.GetInt(TutorialManager.TutorialDoneKey, 0) == 0)
        {
            TutorialManager.Instance?.EnsureTutorialCropsReady();
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromDayManager();
    }

    #region Persistence
    private string _cachedSaveKey;
    private string _keyState;
    private string _keyCrop;
    private string _keyGrowthDay;
    private string _keyStage;
    private string _keyDaysInStage;
    private string _keySavedDay;
    private string _keyIsWatered;

    private void EnsureCachedSaveKeys()
    {
        if (!string.IsNullOrEmpty(_cachedSaveKey)) return;
        Vector3 pos = transform.position;
        _cachedSaveKey = $"FarmPlot_{Mathf.RoundToInt(pos.x * 100f)}_{Mathf.RoundToInt(pos.y * 100f)}";
        _keyState = _cachedSaveKey + "_State";
        _keyCrop = _cachedSaveKey + "_Crop";
        _keyGrowthDay = _cachedSaveKey + "_GrowthDay";
        _keyStage = _cachedSaveKey + "_Stage";
        _keyDaysInStage = _cachedSaveKey + "_DaysInStage";
        _keySavedDay = _cachedSaveKey + "_SavedDay";
        _keyIsWatered = _cachedSaveKey + "_IsWatered";
    }

    public string GetPlotSaveKey()
    {
        EnsureCachedSaveKeys();
        return _cachedSaveKey;
    }

    public void SavePlotData(bool flush = true)
    {
        if (!_hasLoadedPlotData && currentState == State.Empty)
        {
            return;
        }

        EnsureCachedSaveKeys();
        if (currentState == State.Empty)
        {
            PlayerPrefs.DeleteKey(_keyState);
            PlayerPrefs.DeleteKey(_keyCrop);
            PlayerPrefs.DeleteKey(_keyGrowthDay);
            PlayerPrefs.DeleteKey(_keyStage);
            PlayerPrefs.DeleteKey(_keyDaysInStage);
            PlayerPrefs.DeleteKey(_keySavedDay);
            PlayerPrefs.DeleteKey(_keyIsWatered);
            if (flush) PlayerPrefs.Save();
            return;
        }

        int curDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : (dayManager != null ? dayManager.GetCurrentDay() : PlayerPrefs.GetInt("Farm_CurrentDay", 1));
        PlayerPrefs.SetInt(_keyState, (int)currentState);
        PlayerPrefs.SetString(_keyCrop, currentCrop != null ? currentCrop.name : "");
        PlayerPrefs.SetInt(_keyGrowthDay, currentGrowthDay);
        PlayerPrefs.SetInt(_keyStage, currentStage);
        PlayerPrefs.SetInt(_keyDaysInStage, daysInCurrentStage);
        PlayerPrefs.SetInt(_keySavedDay, curDay);
        PlayerPrefs.SetInt(_keyIsWatered, isWatered ? 1 : 0);
        if (flush) PlayerPrefs.Save();
    }

    public void LoadPlotData()
    {
        _hasLoadedPlotData = true;
        EnsureCachedSaveKeys();
        if (!PlayerPrefs.HasKey(_keyState))
        {
            UpdateCropVisual();
            return;
        }

        int stateInt = PlayerPrefs.GetInt(_keyState, (int)State.Empty);
        if (stateInt == (int)State.Empty)
        {
            currentState = State.Empty;
            isWatered = false;
            currentCrop = null;
            currentGrowthDay = 0;
            currentStage = 0;
            daysInCurrentStage = 0;
            if (cropRenderer != null) cropRenderer.sprite = null;
            UpdateSoilVisual();
            return;
        }

        isWatered = PlayerPrefs.GetInt(_keyIsWatered, 0) == 1;

        if (stateInt == (int)State.Tilled)
        {
            currentState = State.Tilled;
            currentCrop = null;
            currentGrowthDay = 0;
            currentStage = 0;
            daysInCurrentStage = 0;
            if (cropRenderer != null) cropRenderer.sprite = null;
            UpdateCropVisual();
            return;
        }

        string cropName = PlayerPrefs.GetString(_keyCrop, "");
        if (string.IsNullOrEmpty(cropName)) return;

        EnsureAvailableCrops();
        CropData foundCrop = null;
        if (availableCrops != null)
        {
            for (int i = 0; i < availableCrops.Count; i++)
            {
                if (availableCrops[i] != null && 
                    (string.Equals(availableCrops[i].name, cropName, System.StringComparison.OrdinalIgnoreCase) || 
                     string.Equals(availableCrops[i].cropName, cropName, System.StringComparison.OrdinalIgnoreCase)))
                {
                    foundCrop = availableCrops[i];
                    break;
                }
            }
        }

        if (foundCrop == null)
        {
            CropData[] allCrops = GameAssetHelper.LoadAll<CropData>();
            for (int i = 0; i < allCrops.Length; i++)
            {
                if (allCrops[i] != null && 
                    (string.Equals(allCrops[i].name, cropName, System.StringComparison.OrdinalIgnoreCase) || 
                     string.Equals(allCrops[i].cropName, cropName, System.StringComparison.OrdinalIgnoreCase)))
                {
                    foundCrop = allCrops[i];
                    break;
                }
            }
        }

        if (foundCrop == null) return;

        currentState = (State)stateInt;
        currentCrop = foundCrop;
        currentGrowthDay = PlayerPrefs.GetInt(_keyGrowthDay, 0);
        currentStage = PlayerPrefs.GetInt(_keyStage, 0);
        daysInCurrentStage = PlayerPrefs.GetInt(_keyDaysInStage, 0);

        int curDay = (DayManager.Instance != null) ? DayManager.Instance.GetCurrentDay() : (dayManager != null ? dayManager.GetCurrentDay() : PlayerPrefs.GetInt("Farm_CurrentDay", 1));
        int savedDay = PlayerPrefs.GetInt(_keySavedDay, curDay);
        int daysPassed = Mathf.Max(0, curDay - savedDay);

        _lastAdvancedDay = curDay;

        if (daysPassed > 0)
        {
            for (int i = 0; i < daysPassed; i++)
            {
                NextDayInternal();
            }
            UpdateCropVisual();
            SavePlotData(false);
        }
        else
        {
            UpdateCropVisual();
        }
    }

    /// <summary>
    /// Flushes all active plots in the current scene to PlayerPrefs.
    /// Call before leaving Base scene to guarantee zero data loss.
    /// </summary>
    public static void SaveAllPlots()
    {
        FarmPlot[] plots = Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < plots.Length; i++)
        {
            if (plots[i] != null)
            {
                plots[i].SavePlotData(false);
            }
        }
        PlayerPrefs.Save();
    }
    #endregion
}