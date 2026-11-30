using System;
using System.Collections;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using STOP_MODE = FMOD.Studio.STOP_MODE;

/// <summary>
/// Semantic SFX & Jingle triggers across gameplay, UI, farming, cooking, and combat.
/// </summary>
public enum TriggerSound
{
    ClickUI,
    HoverUI,
    ClickDialog,
    AttackSlash,
    AttackCrit,
    PlayerHurt,
    EnemyHurt,
    EnemyDeath,
    Defend,
    EatHeal,
    FarmPlant,
    FarmHarvest,
    ChestOpen,
    ChestClose,
    ChestReward,
    CookStart,
    CookComplete,
    CoinTrade,
    Pickup,
    ProjectileShoot,
    Buff,
    Debuff,
    CampRest,
    Footstep,
    Win,
    Fail,
    NewDay
}

/// <summary>
/// Background music tracks across all scenes and game states.
/// </summary>
public enum BackgroundTrack
{
    MainMenu,
    Farm,
    Cooking,
    Dungeon,
    Combat,
    Boss,
    Camp,
    Merchant
}

/// <summary>
/// Thin FMOD Studio controller: delegates mixing, VCAs, AHDSR fades, sidechain ducking,
/// and pitch randomization directly to FMOD Studio while preserving the full public audio API.
/// </summary>
public class AudioManager : MonoBehaviour
{
    private static AudioManager _instance;
    private static bool isQuitting = false;
    private static readonly HashSet<string> _loggedWarnings = new HashSet<string>();

    public static AudioManager Instance
    {
        get
        {
            if (isQuitting) return null;
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include);
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("AudioManager");
                    _instance = go.AddComponent<AudioManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
        private set => _instance = value;
    }

    public static AudioManager instance => Instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        isQuitting = false;
        _loggedWarnings.Clear();
    }

    [Header("FMOD VCA & Master Bus Paths")]
    [SerializeField] private string masterVcaPath = "vca:/Master";
    [SerializeField] private string bgmVcaPath = "vca:/BGM";
    [SerializeField] private string sfxVcaPath = "vca:/SFX";
    [SerializeField] private string masterBusPath = "bus:/";

    [Header("BGM Events (Optional: Auto-resolves from event:/BGM/* if empty)")]
    [SerializeField] private EventReference bgmMainMenu;
    [SerializeField] private EventReference bgmFarm;
    [SerializeField] private EventReference bgmCooking;
    [SerializeField] private EventReference bgmDungeon;
    [SerializeField] private EventReference bgmCombat;
    [SerializeField] private EventReference bgmBoss;
    [SerializeField] private EventReference bgmCamp;
    [SerializeField] private EventReference bgmMerchant;

    [Header("Background Playlists (Optional Multi-Track Rotation)")]
    [SerializeField] private EventReference[] backgroundMainMenu;
    [SerializeField] private EventReference[] backgroundFarm;
    [SerializeField] private EventReference[] backgroundCooking;
    [SerializeField] private EventReference[] backgroundDungeon;
    [SerializeField] private EventReference[] backgroundCombat;
    [SerializeField] private EventReference[] backgroundBoss;
    [SerializeField] private EventReference[] backgroundCamp;
    [SerializeField] private EventReference[] backgroundMerchant;
    [SerializeField] private bool enablePlaylistRotation = true;

    [Header("Short Jingles & ME Events (Optional: Auto-resolves from event:/ME/* if empty)")]
    [SerializeField] private EventReference meVictory;
    [SerializeField] private EventReference meDefeat;
    [SerializeField] private EventReference meNewDay;
    [SerializeField] private EventReference sfxChestReward;

    [Header("Gameplay & UI SFX Events (Optional: Auto-resolves from event:/SFX/* if empty)")]
    [SerializeField] private EventReference sfxUIClick;
    [SerializeField] private EventReference sfxUIHover;
    [SerializeField] private EventReference sfxAttackSlash;
    [SerializeField] private EventReference sfxAttackCrit;
    [SerializeField] private EventReference sfxPlayerHurt;
    [SerializeField] private EventReference sfxEnemyHurt;
    [SerializeField] private EventReference sfxEnemyDeath;
    [SerializeField] private EventReference sfxDefend;
    [SerializeField] private EventReference sfxEatHeal;
    [SerializeField] private EventReference sfxFarmPlant;
    [SerializeField] private EventReference sfxFarmHarvest;
    [SerializeField] private EventReference sfxChestOpen;
    [SerializeField] private EventReference sfxCookComplete;
    [SerializeField] private EventReference sfxCoinTrade;
    [SerializeField] private EventReference sfxPickup;
    [SerializeField] private EventReference sfxChestClose;
    [SerializeField] private EventReference sfxCookStart;
    [SerializeField] private EventReference sfxProjectileShoot;
    [SerializeField] private EventReference sfxBuff;
    [SerializeField] private EventReference sfxDebuff;
    [SerializeField] private EventReference sfxCampRest;
    [SerializeField] private EventReference sfxDialogueBlip;
    [SerializeField] private EventReference sfxFootstep;

    [Header("Volume Settings (0.0 to 1.0)")]
    [Range(0f, 1f)][SerializeField] private float masterVolume = 1f;
    [Range(0f, 1f)][SerializeField] private float bgmVolume = 0.8f;
    [Range(0f, 1f)][SerializeField] private float sfxVolume = 1f;

    private const string EventBgmMainMenu = "event:/BGM/MainMenu";
    private const string EventBgmFarm = "event:/BGM/Farm";
    private const string EventBgmCooking = "event:/BGM/Cooking";
    private const string EventBgmDungeon = "event:/BGM/Dungeon";
    private const string EventBgmCombat = "event:/BGM/Combat";
    private const string EventBgmBoss = "event:/BGM/Boss";
    private const string EventBgmCamp = "event:/BGM/Camp";
    private const string EventBgmMerchant = "event:/BGM/Merchant";

    private const string EventMeVictory = "event:/ME/Victory";
    private const string EventMeDefeat = "event:/ME/Defeat";
    private const string EventMeNewDay = "event:/ME/NewDay";

    private const string EventSfxUIClick = "event:/SFX/UI_Click";
    private const string EventSfxUIHover = "event:/SFX/UI_Hover";
    private const string EventSfxDialogueBlip = "event:/SFX/Dialogue_Blip";
    private const string EventSfxAttackSlash = "event:/SFX/Attack_Slash";
    private const string EventSfxAttackCrit = "event:/SFX/Attack_Crit";
    private const string EventSfxPlayerHurt = "event:/SFX/Player_Hurt";
    private const string EventSfxEnemyHurt = "event:/SFX/Enemy_Hurt";
    private const string EventSfxEnemyDeath = "event:/SFX/Enemy_Death";
    private const string EventSfxDefend = "event:/SFX/Defend";
    private const string EventSfxEatHeal = "event:/SFX/Eat_Heal";
    private const string EventSfxFarmPlant = "event:/SFX/Farm_Plant";
    private const string EventSfxFarmHarvest = "event:/SFX/Farm_Harvest";
    private const string EventSfxChestOpen = "event:/SFX/Chest_Open";
    private const string EventSfxChestClose = "event:/SFX/Chest_Close";
    private const string EventSfxChestReward = "event:/SFX/Chest_Reward";
    private const string EventSfxCookStart = "event:/SFX/Cook_Start";
    private const string EventSfxCookComplete = "event:/SFX/Cook_Complete";
    private const string EventSfxCoinTrade = "event:/SFX/Coin_Trade";
    private const string EventSfxPickup = "event:/SFX/Pickup";
    private const string EventSfxProjectileShoot = "event:/SFX/Projectile_Shoot";
    private const string EventSfxBuff = "event:/SFX/Buff";
    private const string EventSfxDebuff = "event:/SFX/Debuff";
    private const string EventSfxCampRest = "event:/SFX/Camp_Rest";
    private const string EventSfxFootstep = "event:/SFX/Footstep";

    private const string MasterVolKey = "Audio_MasterVolume";
    private const string BGMVolKey = "Audio_BGMVolume";
    private const string SFXVolKey = "Audio_SFXVolume";
    private const string MutedKey = "Audio_Muted";

    private VCA vcaMaster;
    private VCA vcaBgm;
    private VCA vcaSfx;
    private Bus masterBus;

    private EventInstance activeBgmInstance;
    private EventInstance activeJingleInstance;

    private FMOD.GUID currentBgmEventGuid;
    private FMOD.GUID currentJingleEventGuid;
    private BackgroundTrack currentTrack = BackgroundTrack.Farm;

    private Coroutine jingleCoroutine;
    private Coroutine waitForBanksCoroutine;
    private Action pendingJingleCallback;

    private bool isMuted = false;
    private float backgroundChangeTime = -1f;

    private float lastHoverSfxTime = -1f;
    private float lastClickSfxTime = -1f;
    private float lastDialogueBlipTime = -1f;
    private float lastFootstepTime = -1f;

    public bool IsMuted
    {
        get => isMuted;
        set
        {
            isMuted = value;
            PlayerPrefs.SetInt(MutedKey, isMuted ? 1 : 0);
            PlayerPrefs.Save();
            UpdateVolume(restartAmbient: false);
        }
    }

    public float MasterVolume
    {
        get => masterVolume;
        set
        {
            masterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterVolKey, masterVolume);
            PlayerPrefs.Save();
            UpdateVolume(restartAmbient: false);
        }
    }

    public float BGMVolume
    {
        get => bgmVolume;
        set
        {
            bgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(BGMVolKey, bgmVolume);
            PlayerPrefs.Save();
            UpdateVolume(restartAmbient: false);
        }
    }

    public float SFXVolume
    {
        get => sfxVolume;
        set
        {
            sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SFXVolKey, sfxVolume);
            PlayerPrefs.Save();
            UpdateVolume(restartAmbient: false);
        }
    }

    public void SetMasterVolume(float volume) => MasterVolume = volume;
    public void SetBGMVolume(float volume) => BGMVolume = volume;
    public void SetSFXVolume(float volume) => SFXVolume = volume;
    public void ToggleMute() => IsMuted = !IsMuted;

    /// <summary>
    /// Updates master volume immediately during continuous UI slider dragging without forcing a disk flush every frame.
    /// Call PlayerPrefs.Save() on pointer release or when leaving settings.
    /// </summary>
    public void SetMasterVolumeLive(float volume, bool saveToDisk = false)
    {
        float clamped = Mathf.Clamp01(volume);
        masterVolume = clamped;
        isMuted = clamped <= 0.001f;
        PlayerPrefs.SetFloat(MasterVolKey, masterVolume);
        PlayerPrefs.SetInt(MutedKey, isMuted ? 1 : 0);
        if (saveToDisk) PlayerPrefs.Save();
        UpdateVolume(restartAmbient: false);
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            _instance.CopyMissingEventsFrom(this);
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        CleanupLegacyAudioSources();

        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolKey, masterVolume));
        bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BGMVolKey, bgmVolume));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SFXVolKey, sfxVolume));
        isMuted = PlayerPrefs.GetInt(MutedKey, 0) == 1;

        EnsureStudioListener();
        TryInitializeControls();
        UpdateVolume(restartAmbient: false);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
        ReleaseAllInstances();
    }

    private void OnDestroy()
    {
        ReleaseAllInstances();
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void Start()
    {
        if (!currentBgmEventGuid.IsNull) return;

        if (AreBanksReady())
        {
            PlayBackgroundAmbient();
        }
        else if (waitForBanksCoroutine == null && isActiveAndEnabled)
        {
            waitForBanksCoroutine = StartCoroutine(WaitForBanksAndStartAmbient());
        }
    }

    private void Update()
    {
        // Multi-track playlist rotation when configured (> 1 event in playlist)
        if (enablePlaylistRotation && backgroundChangeTime > 0f && IsPlaying())
        {
            backgroundChangeTime -= Time.unscaledDeltaTime;
            if (backgroundChangeTime <= 0f)
            {
                backgroundChangeTime = -1f;
                PlayBackground(currentTrack);
            }
        }

        // Global UI click detection (covers Toggles & plain Buttons without UIButtonHoverGlow)
        if (Input.GetMouseButtonDown(0) && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy)
            {
                selected.TryGetComponent(out Button btn);
                selected.TryGetComponent(out Toggle toggle);
                bool isHoverGlowBtn = btn != null && selected.TryGetComponent(out UIButtonHoverGlow _);

                if (!isHoverGlowBtn && ((btn != null && btn.interactable) || (toggle != null && toggle.interactable)))
                {
                    selected.TryGetComponent(out RectTransform rt);
                    Canvas parentCanvas = selected.GetComponentInParent<Canvas>();
                    Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                        ? parentCanvas.worldCamera
                        : null;

                    if (rt == null || RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, uiCam))
                    {
                        switch (selected.tag)
                        {
                            case "DialogBtn":
                                PlayTriggerSound(TriggerSound.ClickDialog, isDuck: false);
                                break;
                            case "GameBtn":
                                PlayTriggerSound(TriggerSound.ClickUI, isDuck: false);
                                break;
                            default:
                                PlayUIClick();
                                break;
                        }
                    }
                }
            }
        }
    }

    public void UpdateVolume(bool restartAmbient = false)
    {
        if (!vcaMaster.isValid() || !vcaBgm.isValid() || !vcaSfx.isValid() || !masterBus.isValid())
        {
            TryInitializeControls();
        }

        if (masterBus.isValid())
        {
            masterBus.setMute(isMuted);
            if (!vcaMaster.isValid())
            {
                masterBus.setVolume(isMuted ? 0f : masterVolume);
            }
        }

        if (vcaMaster.isValid())
        {
            vcaMaster.setVolume(isMuted ? 0f : masterVolume);
        }

        if (vcaBgm.isValid())
        {
            vcaBgm.setVolume(bgmVolume);
        }

        if (vcaSfx.isValid())
        {
            vcaSfx.setVolume(sfxVolume);
        }

        if (restartAmbient)
        {
            PlayBackgroundAmbient();
        }
    }

    private static bool AreBanksReady()
    {
        try
        {
            return RuntimeManager.HaveAllBanksLoaded;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private IEnumerator WaitForBanksAndStartAmbient()
    {
        float elapsed = 0f;
        while (!AreBanksReady() && elapsed < 5f)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        waitForBanksCoroutine = null;
        TryInitializeControls();
        UpdateVolume(restartAmbient: false);

        if (currentBgmEventGuid.IsNull && AreBanksReady())
        {
            PlayBackgroundAmbient();
        }
        else if (!AreBanksReady())
        {
            LogWarningOnce("banks_timeout", "Timed out waiting for FMOD banks to load after 5s.");
        }
    }

    private static void LogWarningOnce(string key, string message)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (_loggedWarnings.Add(key))
        {
            Debug.LogWarning($"[AudioManager] {message}");
        }
#endif
    }

    private void TryInitializeControls()
    {
        bool banksReady = AreBanksReady();

        try
        {
            if (!string.IsNullOrEmpty(masterVcaPath))
                vcaMaster = RuntimeManager.GetVCA(masterVcaPath);
        }
        catch (Exception ex)
        {
            if (banksReady) LogWarningOnce($"vca_{masterVcaPath}", $"Failed to get VCA '{masterVcaPath}': {ex.Message}");
        }

        try
        {
            if (!string.IsNullOrEmpty(bgmVcaPath))
                vcaBgm = RuntimeManager.GetVCA(bgmVcaPath);
        }
        catch (Exception ex)
        {
            if (banksReady) LogWarningOnce($"vca_{bgmVcaPath}", $"Failed to get VCA '{bgmVcaPath}': {ex.Message}");
        }

        try
        {
            if (!string.IsNullOrEmpty(sfxVcaPath))
                vcaSfx = RuntimeManager.GetVCA(sfxVcaPath);
        }
        catch (Exception ex)
        {
            if (banksReady) LogWarningOnce($"vca_{sfxVcaPath}", $"Failed to get VCA '{sfxVcaPath}': {ex.Message}");
        }

        try
        {
            if (!string.IsNullOrEmpty(masterBusPath))
                masterBus = RuntimeManager.GetBus(masterBusPath);
        }
        catch (Exception ex)
        {
            if (banksReady) LogWarningOnce($"bus_{masterBusPath}", $"Failed to get Bus '{masterBusPath}': {ex.Message}");
        }
    }

    private void CleanupLegacyAudioSources()
    {
        AudioSource[] legacySources = GetComponents<AudioSource>();
        for (int i = 0; i < legacySources.Length; i++)
        {
            if (legacySources[i] != null)
            {
                Destroy(legacySources[i]);
            }
        }
    }

    private static void EnsureStudioListener()
    {
        AudioListener[] legacyListeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < legacyListeners.Length; i++)
        {
            if (legacyListeners[i] != null)
            {
                Destroy(legacyListeners[i]);
            }
        }

        if (FindFirstObjectByType<StudioListener>(FindObjectsInactive.Include) != null)
        {
            return;
        }

        Camera targetCam = Camera.main ?? FindFirstObjectByType<Camera>();
        GameObject targetGo = targetCam != null ? targetCam.gameObject : (_instance != null ? _instance.gameObject : null);
        if (targetGo != null)
        {
            targetGo.AddComponent<StudioListener>();
        }
    }

    private void CopyMissingEventsFrom(AudioManager other)
    {
        if (other == null) return;

        if (bgmMainMenu.IsNull) bgmMainMenu = other.bgmMainMenu;
        if (bgmFarm.IsNull) bgmFarm = other.bgmFarm;
        if (bgmCooking.IsNull) bgmCooking = other.bgmCooking;
        if (bgmDungeon.IsNull) bgmDungeon = other.bgmDungeon;
        if (bgmCombat.IsNull) bgmCombat = other.bgmCombat;
        if (bgmBoss.IsNull) bgmBoss = other.bgmBoss;
        if (bgmCamp.IsNull) bgmCamp = other.bgmCamp;
        if (bgmMerchant.IsNull) bgmMerchant = other.bgmMerchant;

        if (meVictory.IsNull) meVictory = other.meVictory;
        if (meDefeat.IsNull) meDefeat = other.meDefeat;
        if (meNewDay.IsNull) meNewDay = other.meNewDay;
        if (sfxChestReward.IsNull) sfxChestReward = other.sfxChestReward;

        if (sfxUIClick.IsNull) sfxUIClick = other.sfxUIClick;
        if (sfxUIHover.IsNull) sfxUIHover = other.sfxUIHover;
        if (sfxAttackSlash.IsNull) sfxAttackSlash = other.sfxAttackSlash;
        if (sfxAttackCrit.IsNull) sfxAttackCrit = other.sfxAttackCrit;
        if (sfxPlayerHurt.IsNull) sfxPlayerHurt = other.sfxPlayerHurt;
        if (sfxEnemyHurt.IsNull) sfxEnemyHurt = other.sfxEnemyHurt;
        if (sfxEnemyDeath.IsNull) sfxEnemyDeath = other.sfxEnemyDeath;
        if (sfxDefend.IsNull) sfxDefend = other.sfxDefend;
        if (sfxEatHeal.IsNull) sfxEatHeal = other.sfxEatHeal;
        if (sfxFarmPlant.IsNull) sfxFarmPlant = other.sfxFarmPlant;
        if (sfxFarmHarvest.IsNull) sfxFarmHarvest = other.sfxFarmHarvest;
        if (sfxChestOpen.IsNull) sfxChestOpen = other.sfxChestOpen;
        if (sfxCookComplete.IsNull) sfxCookComplete = other.sfxCookComplete;
        if (sfxCoinTrade.IsNull) sfxCoinTrade = other.sfxCoinTrade;
        if (sfxPickup.IsNull) sfxPickup = other.sfxPickup;
        if (sfxChestClose.IsNull) sfxChestClose = other.sfxChestClose;
        if (sfxCookStart.IsNull) sfxCookStart = other.sfxCookStart;
        if (sfxProjectileShoot.IsNull) sfxProjectileShoot = other.sfxProjectileShoot;
        if (sfxBuff.IsNull) sfxBuff = other.sfxBuff;
        if (sfxDebuff.IsNull) sfxDebuff = other.sfxDebuff;
        if (sfxCampRest.IsNull) sfxCampRest = other.sfxCampRest;
        if (sfxDialogueBlip.IsNull) sfxDialogueBlip = other.sfxDialogueBlip;
        if (sfxFootstep.IsNull) sfxFootstep = other.sfxFootstep;
    }

    private static EventReference ResolveEventReference(EventReference serialized, string fallbackPath)
    {
        if (!serialized.Guid.IsNull)
        {
            return serialized;
        }

        try
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(serialized.Path))
            {
                EventReference fromEditorPath = RuntimeManager.PathToEventReference(serialized.Path);
                if (!fromEditorPath.Guid.IsNull) return fromEditorPath;
            }
#endif
            if (!string.IsNullOrEmpty(fallbackPath))
            {
                EventReference resolved = RuntimeManager.PathToEventReference(fallbackPath);
                if (!resolved.Guid.IsNull) return resolved;

                if (AreBanksReady())
                {
                    LogWarningOnce($"missing_event_{fallbackPath}", $"FMOD event not found: '{fallbackPath}'.");
                }
            }
        }
        catch (Exception ex)
        {
            if (AreBanksReady() && !string.IsNullOrEmpty(fallbackPath))
            {
                LogWarningOnce($"resolve_err_{fallbackPath}", $"Error resolving FMOD event '{fallbackPath}': {ex.Message}");
            }
        }

        return default;
    }

    private static EventReference ResolveEventByPath(string eventPath)
    {
        if (string.IsNullOrEmpty(eventPath)) return default;
        try
        {
            EventReference resolved = RuntimeManager.PathToEventReference(eventPath);
            if (!resolved.Guid.IsNull) return resolved;

            if (AreBanksReady())
            {
                LogWarningOnce($"missing_event_{eventPath}", $"FMOD event not found: '{eventPath}'.");
            }
            return default;
        }
        catch (Exception ex)
        {
            if (AreBanksReady())
            {
                LogWarningOnce($"resolve_err_{eventPath}", $"Error resolving FMOD event '{eventPath}': {ex.Message}");
            }
            return default;
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureStudioListener();
        PlayBackgroundAmbient();
    }

    #region Music Player Methods
    public void PlayBackgroundAmbient(float fadeDuration = -1f)
    {
        if (!AreBanksReady())
        {
            if (waitForBanksCoroutine == null && isActiveAndEnabled)
            {
                waitForBanksCoroutine = StartCoroutine(WaitForBanksAndStartAmbient());
            }
            return;
        }

        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == "MainMenu" || sceneName.Contains("Menu") || sceneName.Contains("Title"))
        {
            PlayBackground(BackgroundTrack.MainMenu, fadeDuration);
        }
        else if (sceneName == "Base" || sceneName.Contains("Base"))
        {
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen)
            {
                PlayBackground(BackgroundTrack.MainMenu, fadeDuration);
            }
            else if (KitchenUI.Instance != null && KitchenUI.Instance.IsOpen)
            {
                PlayBackground(BackgroundTrack.Cooking, fadeDuration);
            }
            else
            {
                PlayBackground(BackgroundTrack.Farm, fadeDuration);
            }
        }
        else if (sceneName == "Dungeon" || sceneName.Contains("Dungeon"))
        {
            PlayBackground(BackgroundTrack.Dungeon, fadeDuration);
        }
    }

    public void PlayMainMenuMusic(float fadeDuration = -1f) => PlayBackground(BackgroundTrack.MainMenu, fadeDuration);
    public void PlayFarmMusic(float fadeDuration = -1f) => PlayBackground(BackgroundTrack.Farm, fadeDuration);
    public void PlayCookingMusic(float fadeDuration = -1f) => PlayBackground(BackgroundTrack.Cooking, fadeDuration);
    public void PlayDungeonMusic(float fadeDuration = -1f) => PlayBackground(BackgroundTrack.Dungeon, fadeDuration);
    public void PlayCombatMusic(float fadeDuration = -1f) => PlayBackground(BackgroundTrack.Combat, fadeDuration);
    public void PlayBossMusic(float fadeDuration = -1f) => PlayBackground(BackgroundTrack.Boss, fadeDuration);
    public void PlayCampMusic(float fadeDuration = -1f) => PlayBackground(BackgroundTrack.Camp, fadeDuration);
    public void PlayMerchantMusic(float fadeDuration = -1f) => PlayBackground(BackgroundTrack.Merchant, fadeDuration);

    public void PlayBackground(BackgroundTrack track, float fadeDuration = -1f)
    {
        currentTrack = track;
        EventReference[] playlist = GetPlaylistForTrack(track);
        EventReference fallback = ResolveSingleTrackEvent(track);

        EventReference chosen = (playlist != null && playlist.Length > 0)
            ? SelectRandomEvent(playlist, excludeGuid: playlist.Length > 1 ? currentBgmEventGuid : default)
            : fallback;

        if (chosen.Guid.IsNull) chosen = fallback;
        if (chosen.Guid.IsNull) return;

        bool hasPlaylistRotation = enablePlaylistRotation && playlist != null && playlist.Length > 1;
        if (hasPlaylistRotation)
        {
            float lengthSec = GetEventLengthSeconds(chosen);
            backgroundChangeTime = lengthSec > 1f
                ? UnityEngine.Random.Range(0.3f * lengthSec, 0.8f * lengthSec)
                : -1f;
        }
        else
        {
            backgroundChangeTime = -1f;
        }

        PlayBGM(chosen, fadeDuration);
    }

    private EventReference[] GetPlaylistForTrack(BackgroundTrack track)
    {
        return track switch
        {
            BackgroundTrack.MainMenu => backgroundMainMenu,
            BackgroundTrack.Farm => backgroundFarm,
            BackgroundTrack.Cooking => backgroundCooking,
            BackgroundTrack.Dungeon => backgroundDungeon,
            BackgroundTrack.Combat => backgroundCombat,
            BackgroundTrack.Boss => backgroundBoss,
            BackgroundTrack.Camp => backgroundCamp,
            BackgroundTrack.Merchant => backgroundMerchant,
            _ => backgroundFarm
        };
    }

    private EventReference ResolveSingleTrackEvent(BackgroundTrack track)
    {
        return track switch
        {
            BackgroundTrack.MainMenu => ResolveEventReference(bgmMainMenu, EventBgmMainMenu),
            BackgroundTrack.Farm => ResolveEventReference(bgmFarm, EventBgmFarm),
            BackgroundTrack.Cooking => ResolveEventReference(bgmCooking, EventBgmCooking),
            BackgroundTrack.Dungeon => ResolveEventReference(bgmDungeon, EventBgmDungeon),
            BackgroundTrack.Combat => ResolveEventReference(bgmCombat, EventBgmCombat),
            BackgroundTrack.Boss => ResolveEventReference(bgmBoss, EventBgmBoss),
            BackgroundTrack.Camp => ResolveEventReference(bgmCamp, EventBgmCamp),
            BackgroundTrack.Merchant => ResolveEventReference(bgmMerchant, EventBgmMerchant),
            _ => ResolveEventReference(bgmFarm, EventBgmFarm)
        };
    }

    private static EventReference SelectRandomEvent(EventReference[] events, FMOD.GUID excludeGuid)
    {
        if (events == null || events.Length == 0) return default;
        if (events.Length == 1) return ResolveEventReference(events[0], null);

        int rand = UnityEngine.Random.Range(0, events.Length);
        EventReference first = ResolveEventReference(events[rand], null);
        if (!first.Guid.IsNull && !first.Guid.Equals(excludeGuid)) return first;

        for (int i = 0; i < events.Length; i++)
        {
            EventReference candidate = ResolveEventReference(events[(rand + i) % events.Length], null);
            if (!candidate.Guid.IsNull && !candidate.Guid.Equals(excludeGuid)) return candidate;
        }

        return first;
    }

    private static float GetEventLengthSeconds(EventReference eventRef)
    {
        if (eventRef.Guid.IsNull) return 0f;
        try
        {
            EventDescription desc = RuntimeManager.GetEventDescription(eventRef.Guid);
            if (desc.isValid() && desc.getLength(out int lengthMs) == FMOD.RESULT.OK)
            {
                return lengthMs / 1000f;
            }
        }
        catch (Exception)
        {
        }
        return 0f;
    }

    public void PlayBGM(string eventPath, float fadeDuration = -1f)
    {
        EventReference evRef = ResolveEventByPath(eventPath);
        PlayBGM(evRef, fadeDuration);
    }

    public void PlayBGM(EventReference eventRef, float fadeDuration = -1f)
    {
        EventReference resolved = ResolveEventReference(eventRef, null);
        if (resolved.Guid.IsNull) return;

        if (currentBgmEventGuid.Equals(resolved.Guid) && IsPlaying()) return;

        if (!vcaMaster.isValid() || !vcaBgm.isValid() || !vcaSfx.isValid() || !masterBus.isValid())
        {
            TryInitializeControls();
            UpdateVolume(restartAmbient: false);
        }

        // FMOD Studio's AHDSR on each BGM event handles fade-out and fade-in natively
        STOP_MODE stopMode = Mathf.Approximately(fadeDuration, 0f) ? STOP_MODE.IMMEDIATE : STOP_MODE.ALLOWFADEOUT;
        ReleaseEventInstance(ref activeBgmInstance, stopMode);

        try
        {
            activeBgmInstance = RuntimeManager.CreateInstance(resolved);
            activeBgmInstance.start();
            currentBgmEventGuid = resolved.Guid;
        }
        catch (Exception ex)
        {
            activeBgmInstance = default;
            currentBgmEventGuid = default;
            LogWarningOnce($"play_bgm_{resolved.Guid}", $"Failed to play FMOD BGM '{resolved}': {ex.Message}");
        }
    }

    public void StopMusic(float fadeDuration = 0.8f)
    {
        currentBgmEventGuid = default;
        backgroundChangeTime = -1f;

        STOP_MODE stopMode = fadeDuration <= 0.01f ? STOP_MODE.IMMEDIATE : STOP_MODE.ALLOWFADEOUT;
        ReleaseEventInstance(ref activeBgmInstance, stopMode);
    }

    public void PauseMusic()
    {
        if (activeBgmInstance.isValid()) activeBgmInstance.setPaused(true);
    }

    public void ResumeMusic()
    {
        if (activeBgmInstance.isValid()) activeBgmInstance.setPaused(false);
    }

    public bool IsPlaying()
    {
        return IsInstancePlaying(activeBgmInstance);
    }

    private static bool IsInstancePlaying(EventInstance instance)
    {
        if (!instance.isValid()) return false;
        if (instance.getPlaybackState(out PLAYBACK_STATE state) != FMOD.RESULT.OK) return false;
        return state == PLAYBACK_STATE.PLAYING || state == PLAYBACK_STATE.STARTING;
    }
    #endregion

    #region SFX, Jingles & TriggerSound Router
    public void PlayVictoryJingle(float maxDuration = 5.5f, float fadeDuration = 0.5f, bool resumeDungeonAfter = true)
    {
        StopMusic(0.3f);
        EventReference evRef = ResolveEventReference(meVictory, EventMeVictory);
        PlayTimedJingle(evRef, maxDuration, fadeDuration, onComplete: () =>
        {
            if (resumeDungeonAfter && currentBgmEventGuid.IsNull)
            {
                PlayBackgroundAmbient(1.5f);
            }
        });
    }

    public void PlayDefeatJingle(float maxDuration = 4.5f, float fadeDuration = 0.5f)
    {
        StopMusic(0.3f);
        EventReference evRef = ResolveEventReference(meDefeat, EventMeDefeat);
        PlayTimedJingle(evRef, maxDuration, fadeDuration);
    }

    public void PlayNewDayJingle(float maxDuration = 3.5f, float fadeDuration = 0.4f)
    {
        EventReference evRef = ResolveEventReference(meNewDay, EventMeNewDay);
        PlayTimedJingle(evRef, maxDuration, fadeDuration);
    }

    public void PlayChestRewardSFX(float maxDuration = 2.5f, float fadeDuration = 0.3f)
    {
        EventReference evRef = ResolveEventReference(sfxChestReward, EventSfxChestReward);
        PlayTimedJingle(evRef, maxDuration, fadeDuration);
    }

    public void PlayTimedJingle(string eventPath, float duration, float fadeDuration = 0.4f, Action onComplete = null)
    {
        EventReference evRef = ResolveEventByPath(eventPath);
        PlayTimedJingle(evRef, duration, fadeDuration, onComplete);
    }

    public void PlayTimedJingle(EventReference eventRef, float duration, float fadeDuration = 0.4f, Action onComplete = null)
    {
        EventReference resolved = ResolveEventReference(eventRef, null);
        if (resolved.Guid.IsNull || !isActiveAndEnabled)
        {
            onComplete?.Invoke();
            return;
        }

        if (IsInstancePlaying(activeJingleInstance) && currentJingleEventGuid.Equals(resolved.Guid))
        {
            if (onComplete != null) pendingJingleCallback += onComplete;
            return;
        }

        if (jingleCoroutine != null)
        {
            StopCoroutine(jingleCoroutine);
            jingleCoroutine = null;
            ReleaseEventInstance(ref activeJingleInstance, STOP_MODE.ALLOWFADEOUT);
            currentJingleEventGuid = default;

            Action interruptedCallback = pendingJingleCallback;
            pendingJingleCallback = null;
            interruptedCallback?.Invoke();
        }

        EventInstance instance;
        try
        {
            instance = RuntimeManager.CreateInstance(resolved);
        }
        catch (Exception ex)
        {
            LogWarningOnce($"play_jingle_{resolved.Guid}", $"Failed to create jingle '{resolved}': {ex.Message}");
            onComplete?.Invoke();
            return;
        }

        activeJingleInstance = instance;
        currentJingleEventGuid = resolved.Guid;
        pendingJingleCallback = onComplete;
        jingleCoroutine = StartCoroutine(TimedJingleRoutine(duration, fadeDuration));
    }

    private IEnumerator TimedJingleRoutine(float duration, float fadeDuration)
    {
        if (activeJingleInstance.isValid())
        {
            activeJingleInstance.start();
        }

        float playBudget = Mathf.Max(0.1f, duration - Mathf.Max(0f, fadeDuration));
        float elapsed = 0f;
        while (elapsed < playBudget && activeJingleInstance.isValid())
        {
            if (activeJingleInstance.getPlaybackState(out PLAYBACK_STATE state) == FMOD.RESULT.OK
                && state == PLAYBACK_STATE.STOPPED)
            {
                break;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // FMOD Studio's AHDSR release handles the smooth jingle fade-out natively
        STOP_MODE stopMode = fadeDuration <= 0.01f ? STOP_MODE.IMMEDIATE : STOP_MODE.ALLOWFADEOUT;
        ReleaseEventInstance(ref activeJingleInstance, stopMode);
        currentJingleEventGuid = default;
        jingleCoroutine = null;

        Action completedCallback = pendingJingleCallback;
        pendingJingleCallback = null;
        completedCallback?.Invoke();
    }

    /// <summary>
    /// Triggers any semantic sound via FMOD Studio. Bus ducking, volume balance, and pitch variation
    /// are authored inside FMOD Studio; optional override parameters remain supported for callers.
    /// </summary>
    public void PlayTriggerSound(TriggerSound sound, bool isDuck = true, float volumeScale = 1f, float pitchMin = 1f, float pitchMax = 1f)
    {
        switch (sound)
        {
            case TriggerSound.Win:
                PlayVictoryJingle();
                return;
            case TriggerSound.Fail:
                PlayDefeatJingle();
                return;
            case TriggerSound.NewDay:
                PlayNewDayJingle();
                return;
            case TriggerSound.ChestReward:
                PlayChestRewardSFX();
                return;
        }

        EventReference eventRef = ResolveEventForTrigger(sound);
        if (isMuted || eventRef.Guid.IsNull) return;

        PlaySFX(eventRef, volumeScale, pitchMin, pitchMax);
    }

    private EventReference ResolveEventForTrigger(TriggerSound sound)
    {
        return sound switch
        {
            TriggerSound.ClickUI => ResolveEventReference(sfxUIClick, EventSfxUIClick),
            TriggerSound.HoverUI => ResolveEventReference(sfxUIHover, EventSfxUIHover),
            TriggerSound.ClickDialog => ResolveEventReference(sfxDialogueBlip, EventSfxDialogueBlip),
            TriggerSound.AttackSlash => ResolveEventReference(sfxAttackSlash, EventSfxAttackSlash),
            TriggerSound.AttackCrit => ResolveEventReference(sfxAttackCrit, EventSfxAttackCrit),
            TriggerSound.PlayerHurt => ResolveEventReference(sfxPlayerHurt, EventSfxPlayerHurt),
            TriggerSound.EnemyHurt => ResolveEventReference(sfxEnemyHurt, EventSfxEnemyHurt),
            TriggerSound.EnemyDeath => ResolveEventReference(sfxEnemyDeath, EventSfxEnemyDeath),
            TriggerSound.Defend => ResolveEventReference(sfxDefend, EventSfxDefend),
            TriggerSound.EatHeal => ResolveEventReference(sfxEatHeal, EventSfxEatHeal),
            TriggerSound.FarmPlant => ResolveEventReference(sfxFarmPlant, EventSfxFarmPlant),
            TriggerSound.FarmHarvest => ResolveEventReference(sfxFarmHarvest, EventSfxFarmHarvest),
            TriggerSound.ChestOpen => ResolveEventReference(sfxChestOpen, EventSfxChestOpen),
            TriggerSound.ChestClose => ResolveEventReference(sfxChestClose, EventSfxChestClose),
            TriggerSound.ChestReward => ResolveEventReference(sfxChestReward, EventSfxChestReward),
            TriggerSound.CookStart => ResolveEventReference(sfxCookStart, EventSfxCookStart),
            TriggerSound.CookComplete => ResolveEventReference(sfxCookComplete, EventSfxCookComplete),
            TriggerSound.CoinTrade => ResolveEventReference(sfxCoinTrade, EventSfxCoinTrade),
            TriggerSound.Pickup => ResolveEventReference(sfxPickup, EventSfxPickup),
            TriggerSound.ProjectileShoot => ResolveEventReference(sfxProjectileShoot, EventSfxProjectileShoot),
            TriggerSound.Buff => ResolveEventReference(sfxBuff, EventSfxBuff),
            TriggerSound.Debuff => ResolveEventReference(sfxDebuff, EventSfxDebuff),
            TriggerSound.CampRest => ResolveEventReference(sfxCampRest, EventSfxCampRest),
            TriggerSound.Footstep => ResolveEventReference(sfxFootstep, EventSfxFootstep),
            TriggerSound.Win => ResolveEventReference(meVictory, EventMeVictory),
            TriggerSound.Fail => ResolveEventReference(meDefeat, EventMeDefeat),
            TriggerSound.NewDay => ResolveEventReference(meNewDay, EventMeNewDay),
            _ => default
        };
    }

    public void PlaySFX(string eventPath, float volumeScale = 1f, float pitchMin = 1f, float pitchMax = 1f)
    {
        EventReference evRef = ResolveEventByPath(eventPath);
        PlaySFX(evRef, volumeScale, pitchMin, pitchMax);
    }

    public void PlaySFX(EventReference eventRef, float volumeScale = 1f, float pitchMin = 1f, float pitchMax = 1f)
    {
        EventReference resolved = ResolveEventReference(eventRef, null);
        if (isMuted || resolved.Guid.IsNull) return;

        bool hasCustomVolume = !Mathf.Approximately(volumeScale, 1f);
        bool hasCustomPitch = !Mathf.Approximately(pitchMin, 1f) || !Mathf.Approximately(pitchMax, 1f);

        try
        {
            if (!hasCustomVolume && !hasCustomPitch)
            {
                RuntimeManager.PlayOneShot(resolved);
                return;
            }

            EventInstance instance = RuntimeManager.CreateInstance(resolved);
            if (hasCustomVolume)
            {
                instance.setVolume(Mathf.Clamp01(volumeScale));
            }
            if (hasCustomPitch)
            {
                instance.setPitch(UnityEngine.Random.Range(pitchMin, pitchMax));
            }

            instance.start();
            instance.release();
        }
        catch (Exception ex)
        {
            LogWarningOnce($"play_sfx_{resolved.Guid}", $"Failed to play FMOD SFX '{resolved}': {ex.Message}");
        }
    }

    public void PlayUIClick()
    {
        if (Time.unscaledTime - lastClickSfxTime < 0.04f) return;
        lastClickSfxTime = Time.unscaledTime;
        PlayTriggerSound(TriggerSound.ClickUI, isDuck: false);
    }

    public void PlayUIHover()
    {
        if (Time.unscaledTime - lastHoverSfxTime < 0.045f) return;
        lastHoverSfxTime = Time.unscaledTime;
        PlayTriggerSound(TriggerSound.HoverUI, isDuck: false);
    }

    public void PlayAttackSFX(bool isCrit = false)
    {
        PlayTriggerSound(isCrit ? TriggerSound.AttackCrit : TriggerSound.AttackSlash, isDuck: true);
    }

    public void PlayPlayerHurtSFX() => PlayTriggerSound(TriggerSound.PlayerHurt, isDuck: true);
    public void PlayEnemyHurtSFX() => PlayTriggerSound(TriggerSound.EnemyHurt, isDuck: false);
    public void PlayEnemyDeathSFX() => PlayTriggerSound(TriggerSound.EnemyDeath, isDuck: true);
    public void PlayDefendSFX() => PlayTriggerSound(TriggerSound.Defend, isDuck: true);
    public void PlayEatHealSFX() => PlayTriggerSound(TriggerSound.EatHeal, isDuck: true);
    public void PlayPlantSFX() => PlayTriggerSound(TriggerSound.FarmPlant, isDuck: false);
    public void PlayHarvestSFX() => PlayTriggerSound(TriggerSound.FarmHarvest, isDuck: true);
    public void PlayChestOpenSFX() => PlayTriggerSound(TriggerSound.ChestOpen, isDuck: true);
    public void PlayChestCloseSFX() => PlayTriggerSound(TriggerSound.ChestClose, isDuck: false);
    public void PlayCookStartSFX() => PlayTriggerSound(TriggerSound.CookStart, isDuck: true);
    public void PlayCookCompleteSFX() => PlayTriggerSound(TriggerSound.CookComplete, isDuck: true);
    public void PlayTradeSFX() => PlayTriggerSound(TriggerSound.CoinTrade, isDuck: true);
    public void PlayPickupSFX() => PlayTriggerSound(TriggerSound.Pickup, isDuck: false);
    public void PlayProjectileShootSFX() => PlayTriggerSound(TriggerSound.ProjectileShoot, isDuck: false);
    public void PlayBuffSFX() => PlayTriggerSound(TriggerSound.Buff, isDuck: true);
    public void PlayDebuffSFX() => PlayTriggerSound(TriggerSound.Debuff, isDuck: true);
    public void PlayCampRestSFX() => PlayTriggerSound(TriggerSound.CampRest, isDuck: true);

    public void PlayDialogueBlipSFX()
    {
        if (Time.unscaledTime - lastDialogueBlipTime < 0.055f) return;
        lastDialogueBlipTime = Time.unscaledTime;
        PlayTriggerSound(TriggerSound.ClickDialog, isDuck: false);
    }

    public void PlayFootstepSFX(bool isSprinting = false)
    {
        float interval = isSprinting ? 0.24f : 0.35f;
        if (Time.time - lastFootstepTime < interval) return;
        lastFootstepTime = Time.time;
        PlayTriggerSound(TriggerSound.Footstep, isDuck: false, volumeScale: isSprinting ? 1f : 0.75f);
    }
    #endregion

    private void ReleaseAllInstances()
    {
        ReleaseEventInstance(ref activeBgmInstance, STOP_MODE.IMMEDIATE);
        ReleaseEventInstance(ref activeJingleInstance, STOP_MODE.IMMEDIATE);
        currentBgmEventGuid = default;
        currentJingleEventGuid = default;
    }

    private static void ReleaseEventInstance(ref EventInstance instance, STOP_MODE stopMode = STOP_MODE.IMMEDIATE)
    {
        if (!instance.isValid())
        {
            instance = default;
            return;
        }

        instance.stop(stopMode);
        instance.release();
        instance = default;
    }
}
