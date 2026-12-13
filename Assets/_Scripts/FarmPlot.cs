using System.Collections.Generic;
using UnityEngine;

public class FarmPlot : MonoBehaviour
{
    public enum State
    {
        Empty,
        Planted,
        Ready
    }

    public State currentState;
    public CropData currentCrop;

    public int currentGrowthDay;
    public int daysInCurrentStage;
    public int currentStage;

    public SpriteRenderer soilRenderer;
    public SpriteRenderer cropRenderer;
    [SerializeField] private Sprite defaultSoilSprite;
    public ItemDropSpawner itemDropSpawner;
    public ItemContainer itemContainer;

    public List<CropData> availableCrops;

    private void Awake()
    {
        if (cropRenderer == null)
        {
            cropRenderer = GetComponent<SpriteRenderer>();
            if (cropRenderer == null) cropRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (soilRenderer != null && defaultSoilSprite != null)
        {
            soilRenderer.sprite = defaultSoilSprite;
        }

        if (itemDropSpawner == null)
        {
            itemDropSpawner = GetComponent<ItemDropSpawner>();
            if (itemDropSpawner == null) itemDropSpawner = gameObject.AddComponent<ItemDropSpawner>();
        }
    }

    public bool Planted()
    {
        if (currentState != State.Empty)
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
        return true;
    }

    private static List<CropData> _cachedCrops;
    private static PlayerStats _cachedPlayerStats;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _cachedCrops = null;
        _cachedPlayerStats = null;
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

        SetDefault();
    }

    public void SetDefault()
    {
        currentState = State.Empty;
        currentCrop = null;

        currentGrowthDay = 0;
        currentStage = 0;
        daysInCurrentStage = 0;

        if (cropRenderer != null)
        {
            cropRenderer.sprite = null;
        }

        if (soilRenderer != null && defaultSoilSprite != null)
        {
            soilRenderer.sprite = defaultSoilSprite;
        }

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
        if (currentState == State.Empty || currentState == State.Ready || currentCrop == null)
        {
            return;
        }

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

        if (soilRenderer != null && defaultSoilSprite != null)
        {
            soilRenderer.sprite = defaultSoilSprite;
        }
    }

    public DayManager dayManager;

    private void OnEnable()
    {
        SubscribeToDayManager();
    }

    private void OnDisable()
    {
        UnsubscribeFromDayManager();
        if (!GameSaveManager.IsResettingGameData && !GameSaveManager.SuppressPositionSaveUntilSceneLoad && currentState != State.Empty && currentCrop != null)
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
    }

    public string GetPlotSaveKey()
    {
        EnsureCachedSaveKeys();
        return _cachedSaveKey;
    }

    public void SavePlotData(bool flush = true)
    {
        if (!_hasLoadedPlotData && (currentState == State.Empty || currentCrop == null))
        {
            return;
        }

        EnsureCachedSaveKeys();
        if (currentState == State.Empty || currentCrop == null)
        {
            PlayerPrefs.DeleteKey(_keyState);
            PlayerPrefs.DeleteKey(_keyCrop);
            PlayerPrefs.DeleteKey(_keyGrowthDay);
            PlayerPrefs.DeleteKey(_keyStage);
            PlayerPrefs.DeleteKey(_keyDaysInStage);
            PlayerPrefs.DeleteKey(_keySavedDay);
            if (flush) PlayerPrefs.Save();
            return;
        }

        int curDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : (dayManager != null ? dayManager.GetCurrentDay() : PlayerPrefs.GetInt("Farm_CurrentDay", 1));
        PlayerPrefs.SetInt(_keyState, (int)currentState);
        PlayerPrefs.SetString(_keyCrop, currentCrop.name);
        PlayerPrefs.SetInt(_keyGrowthDay, currentGrowthDay);
        PlayerPrefs.SetInt(_keyStage, currentStage);
        PlayerPrefs.SetInt(_keyDaysInStage, daysInCurrentStage);
        PlayerPrefs.SetInt(_keySavedDay, curDay);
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
            currentCrop = null;
            currentGrowthDay = 0;
            currentStage = 0;
            daysInCurrentStage = 0;
            if (cropRenderer != null) cropRenderer.sprite = null;
            if (soilRenderer != null && defaultSoilSprite != null) soilRenderer.sprite = defaultSoilSprite;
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