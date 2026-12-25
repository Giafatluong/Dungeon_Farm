using UnityEngine;
using System.Collections;

public class DayManager : MonoBehaviour
{
    private static DayManager _instance;
    private static bool isQuitting = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        isQuitting = false;
    }

    public static DayManager Instance
    {
        get
        {
            if (isQuitting) return _instance;

            if (_instance == null)
            {
                _instance = FindFirstObjectByType<DayManager>();
                if (_instance == null && !isQuitting && Application.isPlaying)
                {
                    GameObject go = new GameObject("DayManager_Runtime");
                    _instance = go.AddComponent<DayManager>();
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

    public enum TimeOfDayPhase
    {
        Morning,    // 06:00 - 11:59
        Afternoon,  // 12:00 - 17:59
        Evening,    // 18:00 - 20:59
        Night       // 21:00 - 05:59
    }

    private const string PrefCurrentTimeMinutes = "Farm_CurrentTimeMinutes";
    private const string PrefIsSleepDeprived = "Farm_IsSleepDeprived";
    public const float MinutesPerDay = 1440f;

    [Header("Day Settings")]
    public int currentDay = 1;

    [Header("Real-Time Clock Settings")]
    [Tooltip("Real-world seconds for a full 24-hour in-game day (1440 = 1 real second per game minute).")]
    public float realSecondsPerGameDay = 1440f;
    [Range(0, 23)]
    public int startOfDayHour = 6;
    public bool pauseTimeInCombat = true;
    public bool isTimePaused = false;

    [SerializeField] private float currentTimeInMinutes = 360f;
    [SerializeField] private bool isSleepDeprived = false;
    private TimeOfDayPhase currentPhase = TimeOfDayPhase.Morning;

    [Header("References")]
    public PlayerStats playerStats;

    public event System.Action OnNewDay;
    public event System.Action<int> OnDayChanged;
    public event System.Action OnDaySleep;
    public event System.Action<float> OnTimeUpdated;
    public event System.Action<TimeOfDayPhase> OnPhaseChanged;
    public event System.Action<bool> OnSleepDeprivedChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        currentDay = PlayerPrefs.GetInt("Farm_CurrentDay", currentDay);
        currentTimeInMinutes = PlayerPrefs.GetFloat(PrefCurrentTimeMinutes, startOfDayHour * 60f);
        if (currentTimeInMinutes < 0f || currentTimeInMinutes >= MinutesPerDay)
        {
            currentTimeInMinutes = startOfDayHour * 60f;
        }
        isSleepDeprived = PlayerPrefs.GetInt(PrefIsSleepDeprived, 0) == 1;
        currentPhase = CalculatePhase(currentTimeInMinutes);
    }

    private void Start()
    {
        DayTransitionUI.EnsureInstance();
        OnTimeUpdated?.Invoke(currentTimeInMinutes);
        OnPhaseChanged?.Invoke(currentPhase);
        OnSleepDeprivedChanged?.Invoke(isSleepDeprived);
    }

    private void Update()
    {
        if (ShouldPauseTime()) return;

        float safeDaySeconds = Mathf.Max(10f, realSecondsPerGameDay);
        float gameMinutesPerRealSecond = MinutesPerDay / safeDaySeconds;
        currentTimeInMinutes += Time.deltaTime * gameMinutesPerRealSecond;

        if (currentTimeInMinutes >= MinutesPerDay)
        {
            currentTimeInMinutes -= MinutesPerDay;
            SetSleepDeprived(true);
            AdvanceDay(1, fromSleep: false);
        }

        TimeOfDayPhase newPhase = CalculatePhase(currentTimeInMinutes);
        if (newPhase != currentPhase)
        {
            currentPhase = newPhase;
            OnPhaseChanged?.Invoke(currentPhase);
        }

        OnTimeUpdated?.Invoke(currentTimeInMinutes);
    }

    private bool ShouldPauseTime()
    {
        if (isTimePaused) return true;
        if (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsActuallyVisible()) return true;
        if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen) return true;
        if (DayTransitionUI.Instance != null && DayTransitionUI.Instance.IsOpen) return true;
        if (pauseTimeInCombat && CombatManager.Instance != null && CombatManager.Instance.isCombatActive) return true;
        return false;
    }

    private static TimeOfDayPhase CalculatePhase(float timeMinutes)
    {
        int hour = Mathf.FloorToInt(timeMinutes / 60f) % 24;
        if (hour >= 6 && hour < 12) return TimeOfDayPhase.Morning;
        if (hour >= 12 && hour < 18) return TimeOfDayPhase.Afternoon;
        if (hour >= 18 && hour < 21) return TimeOfDayPhase.Evening;
        return TimeOfDayPhase.Night;
    }

    public void SetSleepDeprived(bool value)
    {
        if (isSleepDeprived == value) return;
        isSleepDeprived = value;
        PlayerPrefs.SetInt(PrefIsSleepDeprived, isSleepDeprived ? 1 : 0);
        OnSleepDeprivedChanged?.Invoke(isSleepDeprived);
    }

    public void ResetForNewGame()
    {
        currentDay = 1;
        currentTimeInMinutes = startOfDayHour * 60f;
        isSleepDeprived = false;
        currentPhase = CalculatePhase(currentTimeInMinutes);
        SaveTimeState(flush: false);
        OnTimeUpdated?.Invoke(currentTimeInMinutes);
        OnPhaseChanged?.Invoke(currentPhase);
        OnSleepDeprivedChanged?.Invoke(false);
    }

    public void SaveTimeState(bool flush = false)
    {
        PlayerPrefs.SetInt("Farm_CurrentDay", currentDay);
        PlayerPrefs.SetFloat(PrefCurrentTimeMinutes, currentTimeInMinutes);
        PlayerPrefs.SetInt(PrefIsSleepDeprived, isSleepDeprived ? 1 : 0);
        if (flush) PlayerPrefs.Save();
    }

    /// <summary>
    /// Called when the player interacts with the bed to sleep and advance the day.
    /// Triggers the Morning Report & Day Transition UI sequence.
    /// </summary>
    public void Sleep()
    {
        DayTransitionUI transitionUI = DayTransitionUI.EnsureInstance();
        if (transitionUI != null && transitionUI.IsOpen)
        {
            return;
        }

        // The calendar already moved to the new day at 00:00, so sleeping between midnight and
        // morning only wakes the player up on that same day instead of skipping another one.
        bool newDayAlreadyBegan = IsPastMidnightBeforeMorning();
        int dayBeforeWakeUp = newDayAlreadyBegan ? currentDay - 1 : currentDay;
        System.Action wakeUp = () =>
        {
            if (newDayAlreadyBegan) WakeUpSameDay();
            else AdvanceDay(1, fromSleep: true);
        };

        Debug.Log($"[DayManager] Player is sleeping... (Day {currentDay}, new day already began: {newDayAlreadyBegan}).");
        OnDaySleep?.Invoke();

        // When sleeping, player will wake up by their bed
        PlayerPrefs.SetFloat(GameSaveManager.PlayerSavedPosXKey, 12f);
        PlayerPrefs.SetFloat(GameSaveManager.PlayerSavedPosYKey, 0.5f);
        PlayerPrefs.SetInt(GameSaveManager.PlayerHasSavedPosKey, 1);

        GameObject player = PlayerMovement.Instance != null ? PlayerMovement.Instance.gameObject : GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            player.transform.position = new Vector3(12f, 0.5f, 0f);
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = new Vector2(12f, 0.5f);
                rb.linearVelocity = Vector2.zero;
            }
        }

        if (transitionUI != null)
        {
            transitionUI.PlayTransition(dayBeforeWakeUp, wakeUp);
        }
        else
        {
            wakeUp();
        }
    }

    private bool IsPastMidnightBeforeMorning()
    {
        return currentTimeInMinutes < startOfDayHour * 60f;
    }

    /// <summary>
    /// Morning wake-up when the player went to bed after midnight: restores the player and the clock
    /// without advancing the calendar, crops, merchants or boss timers a second time.
    /// </summary>
    private void WakeUpSameDay()
    {
        SetClockToMorning();
        AudioManager.Instance?.PlayNewDayJingle();
        ClearDailyBlessingAndBuffs();
        RestorePlayerAfterSleep();

        KitchenStation kitchen = KitchenStation.Instance;
        if (kitchen != null && kitchen.isCooking) kitchen.FinishCookingImmediate();

        GameSaveManager.SaveAll("SleptAfterMidnight");
    }

    private void SetClockToMorning()
    {
        currentTimeInMinutes = startOfDayHour * 60f;
        SetSleepDeprived(false);
        TimeOfDayPhase wakePhase = CalculatePhase(currentTimeInMinutes);
        if (wakePhase != currentPhase)
        {
            currentPhase = wakePhase;
            OnPhaseChanged?.Invoke(currentPhase);
        }
        OnTimeUpdated?.Invoke(currentTimeInMinutes);
    }

    private static void ClearDailyBlessingAndBuffs()
    {
        ProgressionManager.Instance?.ClearRunBlessing();
        PlayerStats.Instance?.ClearTemporaryBuffs();
    }

    private static void RestorePlayerAfterSleep()
    {
        PlayerStats ps = PlayerStats.Instance;
        if (ps == null) return;

        if (ps.currentHealth <= 0)
        {
            ps.currentHealth = ps.maxHealth;
            ps.healthBar?.SetHealthBar(ps.currentHealth, ps.maxHealth);
        }
        else
        {
            ps.Heal(ps.maxHealth);
        }
        ps.currentAP = ps.maxAP;
        ps.RestoreFullStamina();
    }

    public void AdvanceDay(int days = 1)
    {
        AdvanceDay(days, fromSleep: true);
    }

    public void AdvanceDay(int days, bool fromSleep)
    {
        if (days < 1) days = 1;
        currentDay += days;

        if (fromSleep)
        {
            SetClockToMorning();
        }

        SaveTimeState(flush: false);
        AudioManager.Instance?.PlayNewDayJingle();

        // 1. Reset blessings and food buffs when the day advances, except when midnight passes in the middle
        //    of a dungeon run: there they last until the run ends (retreat, defeat or completion clears them).
        bool midnightDuringRun = !fromSleep && ProgressionManager.Instance != null && ProgressionManager.Instance.runActive;
        if (!midnightDuringRun)
        {
            ClearDailyBlessingAndBuffs();
        }
        if (fromSleep)
        {
            RestorePlayerAfterSleep();
        }

        // 2. Direct notification to all active FarmPlots in the current scene to advance them by full day count
        FarmPlot[] plots = FindObjectsByType<FarmPlot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < plots.Length; i++)
        {
            if (plots[i] != null)
            {
                plots[i].AdvanceDays(days);
            }
        }

        // 3. Safe multicast invocation of OnNewDay for subscribed systems
        if (OnNewDay != null)
        {
            var invocationList = OnNewDay.GetInvocationList();
            for (int i = 0; i < invocationList.Length; i++)
            {
                var d = invocationList[i];
                try
                {
                    if (d.Target is UnityEngine.Object uObj && uObj == null)
                    {
                        OnNewDay -= (System.Action)d;
                        continue;
                    }
                    ((System.Action)d).Invoke();
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[DayManager] Handled exception in OnNewDay listener: {ex.Message}");
                }
            }
        }

        // Advance Merchant Calendar and Boss respawn cycles
        MerchantEvent.AdvanceCalendarStatus(currentDay);

        // 4. Complete game save across all systems (Plots, Day, Backpack, Chest, Progression, PlayerStats)
        GameSaveManager.SaveAll("NewDayAdvanced");

        Debug.Log($"[DayManager] Day {currentDay} has begun!");
        OnDayChanged?.Invoke(currentDay);
    }

    public int GetCurrentDay() => currentDay;
    public float GetCurrentTimeInMinutes() => currentTimeInMinutes;
    public int GetHour() => Mathf.FloorToInt(currentTimeInMinutes / 60f) % 24;
    public int GetMinute() => Mathf.FloorToInt(currentTimeInMinutes) % 60;
    public string GetFormattedTime() => $"{GetHour():00}:{GetMinute():00}";
    public TimeOfDayPhase GetCurrentPhase() => currentPhase;
    public string GetPhaseDisplayName() => currentPhase switch
    {
        TimeOfDayPhase.Morning => "Sáng",
        TimeOfDayPhase.Afternoon => "Chiều",
        TimeOfDayPhase.Evening => "Tối",
        TimeOfDayPhase.Night => "Đêm",
        _ => ""
    };
    public bool IsNight() => currentPhase == TimeOfDayPhase.Night;
    public bool IsSleepDeprived() => isSleepDeprived;
    public float GetDayProgress01() => Mathf.Clamp01(currentTimeInMinutes / MinutesPerDay);
}
