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

    [Header("Day Settings")]
    public int currentDay = 1;

    [Header("References")]
    public PlayerStats playerStats;

    public event System.Action OnNewDay;
    public event System.Action<int> OnDayChanged;
    public event System.Action OnDaySleep;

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
    }

    private void Start()
    {
        DayTransitionUI.EnsureInstance();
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

        Debug.Log($"[DayManager] Player is sleeping... Advancing from Day {currentDay}.");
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
            transitionUI.PlayTransition(currentDay, () => AdvanceDay());
        }
        else
        {
            AdvanceDay();
        }
    }

    public void AdvanceDay(int days = 1)
    {
        if (days < 1) days = 1;
        currentDay += days;
        PlayerPrefs.SetInt("Farm_CurrentDay", currentDay);
        AudioManager.Instance?.PlayNewDayJingle();

        // 1. Reset temporary run blessings and food buffs when day advances
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.ClearRunBlessing();
        }
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.ClearTemporaryBuffs();
            if (PlayerStats.Instance.currentHealth <= 0)
            {
                PlayerStats.Instance.currentHealth = PlayerStats.Instance.maxHealth;
                PlayerStats.Instance.healthBar?.SetHealthBar(PlayerStats.Instance.currentHealth, PlayerStats.Instance.maxHealth);
            }
            else
            {
                PlayerStats.Instance.Heal(PlayerStats.Instance.maxHealth);
            }
            PlayerStats.Instance.currentAP = PlayerStats.Instance.maxAP;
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
}
