using System;
using System.Collections;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using STOP_MODE = FMOD.Studio.STOP_MODE;

/// <summary>
/// Lightweight FMOD Studio audio controller placed directly in the scene.
/// All FMOD EventReferences and VCA/Bus paths are serialized in the Inspector.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    public static AudioManager instance => Instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [Header("FMOD VCA & Master Bus Paths")]
    [SerializeField] private string masterVcaPath = "vca:/Master";
    [SerializeField] private string bgmVcaPath = "vca:/BGM";
    [SerializeField] private string sfxVcaPath = "vca:/SFX";
    [SerializeField] private string masterBusPath = "bus:/";

    [Header("BGM Events")]
    [SerializeField] private EventReference bgmMainMenu;
    [SerializeField] private EventReference bgmFarm;
    [SerializeField] private EventReference bgmCooking;
    [SerializeField] private EventReference bgmDungeon;
    [SerializeField] private EventReference bgmCombat;
    [SerializeField] private EventReference bgmBoss;
    [SerializeField] private EventReference bgmCamp;
    [SerializeField] private EventReference bgmMerchant;

    [Header("Short Jingles & ME Events")]
    [SerializeField] private EventReference meVictory;
    [SerializeField] private EventReference meDefeat;
    [SerializeField] private EventReference meNewDay;
    [SerializeField] private EventReference sfxChestReward;

    [Header("Gameplay & UI SFX Events")]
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
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.8f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;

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

    private Coroutine jingleCoroutine;
    private Coroutine waitForBanksCoroutine;
    private Action pendingJingleCallback;

    private bool isMuted;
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
            GameSaveManager.RequestDeferredPrefsFlush();
            UpdateVolume();
        }
    }

    public float MasterVolume
    {
        get => masterVolume;
        set
        {
            masterVolume = Mathf.Clamp01(value);
            if (masterVolume > 0.001f && isMuted)
            {
                isMuted = false;
                PlayerPrefs.SetInt(MutedKey, 0);
            }
            PlayerPrefs.SetFloat(MasterVolKey, masterVolume);
            GameSaveManager.RequestDeferredPrefsFlush();
            UpdateVolume();
        }
    }

    public float BGMVolume
    {
        get => bgmVolume;
        set
        {
            bgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(BGMVolKey, bgmVolume);
            GameSaveManager.RequestDeferredPrefsFlush();
            UpdateVolume();
        }
    }

    public float SFXVolume
    {
        get => sfxVolume;
        set
        {
            sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SFXVolKey, sfxVolume);
            GameSaveManager.RequestDeferredPrefsFlush();
            UpdateVolume();
        }
    }

    public void SetMasterVolume(float volume) => MasterVolume = volume;
    public void SetBGMVolume(float volume) => BGMVolume = volume;
    public void SetSFXVolume(float volume) => SFXVolume = volume;
    public void ToggleMute() => IsMuted = !IsMuted;

    public void SetMasterVolumeLive(float volume, bool saveToDisk = false)
    {
        float clamped = Mathf.Clamp01(volume);
        masterVolume = clamped;
        isMuted = clamped <= 0.001f;
        PlayerPrefs.SetFloat(MasterVolKey, masterVolume);
        PlayerPrefs.SetInt(MutedKey, isMuted ? 1 : 0);
        if (saveToDisk) PlayerPrefs.Save();
        UpdateVolume();
    }

    public void SetSFXVolumeLive(float volume, bool saveToDisk = false)
    {
        float clamped = Mathf.Clamp01(volume);
        sfxVolume = clamped;
        PlayerPrefs.SetFloat(SFXVolKey, sfxVolume);
        if (saveToDisk) PlayerPrefs.Save();
        UpdateVolume();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolKey, masterVolume));
        bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BGMVolKey, bgmVolume));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SFXVolKey, sfxVolume));
        isMuted = PlayerPrefs.GetInt(MutedKey, 0) == 1;

        InitializeControls();
        UpdateVolume();
    }

    private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;
    private void OnApplicationQuit() => ReleaseAllInstances();

    private void OnDestroy()
    {
        ReleaseAllInstances();
        if (Instance == this) Instance = null;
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
        // Play click SFX for plain UI Buttons/Toggles without UIButtonHoverGlow
        if (!Input.GetMouseButtonDown(0) || EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            return;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy) return;

        selected.TryGetComponent(out Button btn);
        selected.TryGetComponent(out Toggle toggle);
        bool isHoverGlowBtn = btn != null && selected.TryGetComponent(out UIButtonHoverGlow _);
        if (isHoverGlowBtn || !((btn != null && btn.interactable) || (toggle != null && toggle.interactable)))
            return;

        selected.TryGetComponent(out RectTransform rt);
        Canvas parentCanvas = selected.GetComponentInParent<Canvas>();
        Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? parentCanvas.worldCamera
            : null;

        if (rt == null || RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, uiCam))
        {
            if (string.Equals(selected.tag, "DialogBtn", StringComparison.Ordinal)) PlaySFX(sfxDialogueBlip);
            else PlayUIClick();
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => PlayBackgroundAmbient();

    public void UpdateVolume(bool restartAmbient = false)
    {
        if (!vcaMaster.isValid() || !vcaBgm.isValid() || !vcaSfx.isValid() || !masterBus.isValid())
        {
            InitializeControls();
        }

        if (masterBus.isValid())
        {
            masterBus.setMute(isMuted);
            if (!vcaMaster.isValid()) masterBus.setVolume(isMuted ? 0f : masterVolume);
        }

        if (vcaMaster.isValid()) vcaMaster.setVolume(isMuted ? 0f : masterVolume);
        if (vcaBgm.isValid()) vcaBgm.setVolume(bgmVolume);
        if (vcaSfx.isValid()) vcaSfx.setVolume(sfxVolume);

        if (restartAmbient) PlayBackgroundAmbient();
    }

    private static bool AreBanksReady()
    {
        try { return RuntimeManager.HaveAllBanksLoaded; }
        catch (Exception) { return false; }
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
        InitializeControls();
        UpdateVolume();

        if (currentBgmEventGuid.IsNull && AreBanksReady())
        {
            PlayBackgroundAmbient();
        }
    }

    private void InitializeControls()
    {
        if (!AreBanksReady()) return;

        try
        {
            if (!string.IsNullOrEmpty(masterVcaPath)) vcaMaster = RuntimeManager.GetVCA(masterVcaPath);
            if (!string.IsNullOrEmpty(bgmVcaPath)) vcaBgm = RuntimeManager.GetVCA(bgmVcaPath);
            if (!string.IsNullOrEmpty(sfxVcaPath)) vcaSfx = RuntimeManager.GetVCA(sfxVcaPath);
            if (!string.IsNullOrEmpty(masterBusPath)) masterBus = RuntimeManager.GetBus(masterBusPath);
        }
        catch (Exception) { }
    }

    #region Music
    public void PlayBackgroundAmbient(float fadeDuration = -1f)
    {
        if (!AreBanksReady())
        {
            if (waitForBanksCoroutine == null && isActiveAndEnabled)
                waitForBanksCoroutine = StartCoroutine(WaitForBanksAndStartAmbient());
            return;
        }

        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName.IndexOf("Menu", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            PlayMainMenuMusic(fadeDuration);
        }
        else if (sceneName.IndexOf("Base", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen) PlayMainMenuMusic(fadeDuration);
            else if (KitchenUI.Instance != null && KitchenUI.Instance.IsOpen) PlayCookingMusic(fadeDuration);
            else PlayFarmMusic(fadeDuration);
        }
        else if (sceneName.IndexOf("Dungeon", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            PlayDungeonMusic(fadeDuration);
        }
    }

    public void PlayMainMenuMusic(float fadeDuration = -1f) => PlayBGM(bgmMainMenu, fadeDuration);
    public void PlayFarmMusic(float fadeDuration = -1f) => PlayBGM(bgmFarm, fadeDuration);
    public void PlayCookingMusic(float fadeDuration = -1f) => PlayBGM(bgmCooking, fadeDuration);
    public void PlayDungeonMusic(float fadeDuration = -1f) => PlayBGM(bgmDungeon, fadeDuration);
    public void PlayCombatMusic(float fadeDuration = -1f) => PlayBGM(bgmCombat, fadeDuration);
    public void PlayBossMusic(float fadeDuration = -1f) => PlayBGM(bgmBoss, fadeDuration);
    public void PlayCampMusic(float fadeDuration = -1f) => PlayBGM(bgmCamp, fadeDuration);
    public void PlayMerchantMusic(float fadeDuration = -1f) => PlayBGM(bgmMerchant, fadeDuration);

    public void PlayBGM(EventReference eventRef, float fadeDuration = -1f)
    {
        if (eventRef.IsNull) return;
        if (currentBgmEventGuid.Equals(eventRef.Guid) && IsPlaying()) return;

        if (!vcaMaster.isValid() || !vcaBgm.isValid() || !vcaSfx.isValid() || !masterBus.isValid())
        {
            InitializeControls();
            UpdateVolume();
        }

        STOP_MODE stopMode = Mathf.Approximately(fadeDuration, 0f) ? STOP_MODE.IMMEDIATE : STOP_MODE.ALLOWFADEOUT;
        ReleaseEventInstance(ref activeBgmInstance, stopMode);

        try
        {
            activeBgmInstance = RuntimeManager.CreateInstance(eventRef);
            activeBgmInstance.start();
            currentBgmEventGuid = eventRef.Guid;
        }
        catch (Exception)
        {
            activeBgmInstance = default;
            currentBgmEventGuid = default;
        }
    }

    public void StopMusic(float fadeDuration = 0.8f)
    {
        currentBgmEventGuid = default;
        STOP_MODE stopMode = fadeDuration <= 0.01f ? STOP_MODE.IMMEDIATE : STOP_MODE.ALLOWFADEOUT;
        ReleaseEventInstance(ref activeBgmInstance, stopMode);
    }

    public void PauseMusic() { if (activeBgmInstance.isValid()) activeBgmInstance.setPaused(true); }
    public void ResumeMusic() { if (activeBgmInstance.isValid()) activeBgmInstance.setPaused(false); }
    public bool IsPlaying() => IsInstancePlaying(activeBgmInstance);

    private static bool IsInstancePlaying(EventInstance instance)
    {
        if (!instance.isValid()) return false;
        if (instance.getPlaybackState(out PLAYBACK_STATE state) != FMOD.RESULT.OK) return false;
        return state == PLAYBACK_STATE.PLAYING || state == PLAYBACK_STATE.STARTING;
    }
    #endregion

    #region Jingles & SFX
    public void PlayVictoryJingle(float maxDuration = 5.5f, float fadeDuration = 0.5f, bool resumeDungeonAfter = true)
    {
        StopMusic(0.3f);
        PlayTimedJingle(meVictory, maxDuration, fadeDuration, onComplete: () =>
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
        PlayTimedJingle(meDefeat, maxDuration, fadeDuration);
    }

    public void PlayNewDayJingle(float maxDuration = 3.5f, float fadeDuration = 0.4f) =>
        PlayTimedJingle(meNewDay, maxDuration, fadeDuration);

    public void PlayChestRewardSFX(float maxDuration = 2.5f, float fadeDuration = 0.3f) =>
        PlayTimedJingle(sfxChestReward, maxDuration, fadeDuration);

    public void PlayTimedJingle(EventReference eventRef, float duration, float fadeDuration = 0.4f, Action onComplete = null)
    {
        if (eventRef.IsNull || !isActiveAndEnabled)
        {
            onComplete?.Invoke();
            return;
        }

        if (IsInstancePlaying(activeJingleInstance) && currentJingleEventGuid.Equals(eventRef.Guid))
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

            Action interrupted = pendingJingleCallback;
            pendingJingleCallback = null;
            interrupted?.Invoke();
        }

        try
        {
            activeJingleInstance = RuntimeManager.CreateInstance(eventRef);
        }
        catch (Exception)
        {
            onComplete?.Invoke();
            return;
        }

        currentJingleEventGuid = eventRef.Guid;
        pendingJingleCallback = onComplete;
        jingleCoroutine = StartCoroutine(TimedJingleRoutine(duration, fadeDuration));
    }

    private IEnumerator TimedJingleRoutine(float duration, float fadeDuration)
    {
        if (activeJingleInstance.isValid()) activeJingleInstance.start();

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

        STOP_MODE stopMode = fadeDuration <= 0.01f ? STOP_MODE.IMMEDIATE : STOP_MODE.ALLOWFADEOUT;
        ReleaseEventInstance(ref activeJingleInstance, stopMode);
        currentJingleEventGuid = default;
        jingleCoroutine = null;

        Action completed = pendingJingleCallback;
        pendingJingleCallback = null;
        completed?.Invoke();
    }

    public void PlaySFX(EventReference eventRef, float volumeScale = 1f, float pitchMin = 1f, float pitchMax = 1f)
    {
        if (isMuted || sfxVolume <= 0.001f || eventRef.IsNull) return;

        // Avoid double-scaling when FMOD vca:/SFX is active; only fall back to instance volume if VCA is unavailable.
        float finalVolumeScale = vcaSfx.isValid() ? volumeScale : Mathf.Clamp01(volumeScale * sfxVolume);
        bool customVol = !Mathf.Approximately(finalVolumeScale, 1f);
        bool customPitch = !Mathf.Approximately(pitchMin, 1f) || !Mathf.Approximately(pitchMax, 1f);

        try
        {
            if (!customVol && !customPitch)
            {
                RuntimeManager.PlayOneShot(eventRef);
                return;
            }

            EventInstance instance = RuntimeManager.CreateInstance(eventRef);
            if (customVol) instance.setVolume(Mathf.Clamp01(finalVolumeScale));
            if (customPitch) instance.setPitch(UnityEngine.Random.Range(pitchMin, pitchMax));
            instance.start();
            instance.release();
        }
        catch (Exception) { }
    }

    public void PlayUIClick()
    {
        if (Time.unscaledTime - lastClickSfxTime < 0.04f) return;
        lastClickSfxTime = Time.unscaledTime;
        PlaySFX(sfxUIClick);
    }

    public void PlayUIHover()
    {
        if (Time.unscaledTime - lastHoverSfxTime < 0.045f) return;
        lastHoverSfxTime = Time.unscaledTime;
        PlaySFX(sfxUIHover);
    }

    public void PlayAttackSFX(bool isCrit = false) => PlaySFX(isCrit ? sfxAttackCrit : sfxAttackSlash);
    public void PlayPlayerHurtSFX() => PlaySFX(sfxPlayerHurt);
    public void PlayEnemyHurtSFX() => PlaySFX(sfxEnemyHurt);
    public void PlayEnemyDeathSFX() => PlaySFX(sfxEnemyDeath);
    public void PlayDefendSFX() => PlaySFX(sfxDefend);
    public void PlayEatHealSFX() => PlaySFX(sfxEatHeal);
    public void PlayPlantSFX() => PlaySFX(sfxFarmPlant);
    public void PlayHarvestSFX() => PlaySFX(sfxFarmHarvest);
    public void PlayChestOpenSFX() => PlaySFX(sfxChestOpen);
    public void PlayChestCloseSFX() => PlaySFX(sfxChestClose);
    public void PlayCookStartSFX() => PlaySFX(sfxCookStart);
    public void PlayCookCompleteSFX() => PlaySFX(sfxCookComplete);
    public void PlayTradeSFX() => PlaySFX(sfxCoinTrade);
    public void PlayPickupSFX() => PlaySFX(sfxPickup);
    public void PlayProjectileShootSFX() => PlaySFX(sfxProjectileShoot);
    public void PlayBuffSFX() => PlaySFX(sfxBuff);
    public void PlayDebuffSFX() => PlaySFX(sfxDebuff);
    public void PlayCampRestSFX() => PlaySFX(sfxCampRest);

    public void PlayDialogueBlipSFX()
    {
        if (Time.unscaledTime - lastDialogueBlipTime < 0.055f) return;
        lastDialogueBlipTime = Time.unscaledTime;
        PlaySFX(sfxDialogueBlip);
    }

    public void PlayFootstepSFX(bool isSprinting = false)
    {
        float interval = isSprinting ? 0.24f : 0.35f;
        if (Time.time - lastFootstepTime < interval) return;
        lastFootstepTime = Time.time;
        PlaySFX(sfxFootstep, isSprinting ? 1f : 0.75f);
    }
    #endregion

    private void ReleaseAllInstances()
    {
        ReleaseEventInstance(ref activeBgmInstance);
        ReleaseEventInstance(ref activeJingleInstance);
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
