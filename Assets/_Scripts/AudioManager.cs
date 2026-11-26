using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Semantic SFX & Jingle triggers modeled after LapTrinhAmThanh (ExampleAudioManager + AudioDescription).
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

public class AudioManager : MonoBehaviour
{
    private static AudioManager _instance;
    private static bool isQuitting = false;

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

    // Alias matching ExampleAudioManager convention
    public static AudioManager instance => Instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        isQuitting = false;
    }

    [Header("BGM Audio Clips (Optional: Auto-loads from Resources/Audio if empty)")]
    [SerializeField] private AudioClip bgmMainMenu;
    [SerializeField] private AudioClip bgmFarm;
    [SerializeField] private AudioClip bgmCooking;
    [SerializeField] private AudioClip bgmDungeon;
    [SerializeField] private AudioClip bgmCombat;
    [SerializeField] private AudioClip bgmBoss;
    [SerializeField] private AudioClip bgmCamp;
    [SerializeField] private AudioClip bgmMerchant;

    [Header("Background Playlists (Optional Multi-Track Rotation)")]
    [SerializeField] private AudioClip[] backgroundMainMenu;
    [SerializeField] private AudioClip[] backgroundFarm;
    [SerializeField] private AudioClip[] backgroundCooking;
    [SerializeField] private AudioClip[] backgroundDungeon;
    [SerializeField] private AudioClip[] backgroundCombat;
    [SerializeField] private AudioClip[] backgroundBoss;
    [SerializeField] private AudioClip[] backgroundCamp;
    [SerializeField] private AudioClip[] backgroundMerchant;
    [SerializeField] private bool enablePlaylistRotation = true;

    [Header("Short Jingles & SFX (Auto-loads from Resources/Audio if empty)")]
    [SerializeField] private AudioClip meVictory;
    [SerializeField] private AudioClip meDefeat;
    [SerializeField] private AudioClip meNewDay;
    [SerializeField] private AudioClip sfxChestReward;

    [Header("Gameplay & UI SFX (Auto-loads from Resources/Audio if empty)")]
    [SerializeField] private AudioClip sfxUIClick;
    [SerializeField] private AudioClip sfxUIHover;
    [SerializeField] private AudioClip sfxAttackSlash;
    [SerializeField] private AudioClip sfxAttackCrit;
    [SerializeField] private AudioClip sfxPlayerHurt;
    [SerializeField] private AudioClip sfxEnemyHurt;
    [SerializeField] private AudioClip sfxEnemyDeath;
    [SerializeField] private AudioClip sfxDefend;
    [SerializeField] private AudioClip sfxEatHeal;
    [SerializeField] private AudioClip sfxFarmPlant;
    [SerializeField] private AudioClip sfxFarmHarvest;
    [SerializeField] private AudioClip sfxChestOpen;
    [SerializeField] private AudioClip sfxCookComplete;
    [SerializeField] private AudioClip sfxCoinTrade;
    [SerializeField] private AudioClip sfxPickup;
    [SerializeField] private AudioClip sfxChestClose;
    [SerializeField] private AudioClip sfxCookStart;
    [SerializeField] private AudioClip sfxProjectileShoot;
    [SerializeField] private AudioClip sfxBuff;
    [SerializeField] private AudioClip sfxDebuff;
    [SerializeField] private AudioClip sfxCampRest;
    [SerializeField] private AudioClip sfxDialogueBlip;
    [SerializeField] private AudioClip sfxFootstep;

    [Header("Volume Settings (0.0 to 1.0)")]
    [Range(0f, 1f)][SerializeField] private float masterVolume = 1f;
    [Range(0f, 1f)][SerializeField] private float bgmVolume = 0.8f;
    [Range(0f, 1f)][SerializeField] private float sfxVolume = 1f;

    [Header("Crossfade & Ducking Config")]
    [SerializeField] private float defaultCrossfadeDuration = 1.2f;
    [SerializeField] private float duckVolumeMultiplier = 0.45f;
    [SerializeField] private float duckFadeSpeed = 8f;

    [Header("Audio Mixer & Sources (Scene Container)")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioMixerGroup bgmMixerGroup;
    [SerializeField] private AudioMixerGroup sfxDuckMixerGroup;
    [SerializeField] private AudioMixerGroup sfxNonDuckMixerGroup;
    [SerializeField] private string masterVolumeParam = "MasterVolume";
    [SerializeField] private string musicVolumeParam = "MusicVolume";
    [SerializeField] private string sfxVolumeParam = "SFXVolume";
    [SerializeField] private AudioSource bgmSourceA;
    [SerializeField] private AudioSource bgmSourceB;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource triggerNotDuckSource;
    [SerializeField] private AudioSource jingleSource;

    private bool isUsingSourceA = true;
    private Coroutine crossfadeCoroutine;
    private Coroutine fadeOutCoroutine;
    private AudioClip currentBGMClip;
    private BackgroundTrack currentTrack = BackgroundTrack.Farm;
    private bool isMuted = false;
    private bool mixerHasMasterParam = false;
    private bool mixerHasMusicParam = false;
    private bool mixerHasSfxParam = false;

    private float backgroundChangeTime = -1f;
    private float currentDuckMultiplier = 1f;
    private float duckUntilUnscaledTime = -1f;
    private bool needsDuckVolumeSync = false;

    private float lastHoverSfxTime = -1f;
    private float lastClickSfxTime = -1f;
    private float lastDialogueBlipTime = -1f;
    private float lastFootstepTime = -1f;

    private const string MasterVolKey = "Audio_MasterVolume";
    private const string BGMVolKey = "Audio_BGMVolume";
    private const string SFXVolKey = "Audio_SFXVolume";
    private const string MutedKey = "Audio_Muted";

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

    // Convenience UI slider/button bindings (matching MusicManager.cs)
    public void SetMasterVolume(float volume) => MasterVolume = volume;
    public void SetBGMVolume(float volume) => BGMVolume = volume;
    public void SetSFXVolume(float volume) => SFXVolume = volume;
    public void ToggleMute() => IsMuted = !IsMuted;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            _instance.CopyMissingClipsFrom(this);
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolKey, masterVolume));
        bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BGMVolKey, bgmVolume));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SFXVolKey, sfxVolume));
        isMuted = PlayerPrefs.GetInt(MutedKey, 0) == 1;

        AudioListener.pause = false;

        InitializeAudioSources();
        AutoLoadClipsFromResources();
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
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void Start()
    {
        if (currentBGMClip == null)
        {
            PlayBackgroundAmbient();
        }
    }

    private void Update()
    {
        // 1. Multi-track playlist rotation when configured (> 1 clip in playlist)
        if (enablePlaylistRotation && backgroundChangeTime > 0f)
        {
            AudioSource active = isUsingSourceA ? bgmSourceA : bgmSourceB;
            if (active != null && active.isPlaying)
            {
                backgroundChangeTime -= Time.unscaledDeltaTime;
                if (backgroundChangeTime <= 0f)
                {
                    backgroundChangeTime = -1f;
                    PlayBackground(currentTrack);
                }
            }
        }

        // 2. Smooth software BGM ducking recovery when no AudioMixer DSP duck group is active
        if (IsSoftwareDuckingActive() && (needsDuckVolumeSync || !Mathf.Approximately(currentDuckMultiplier, 1f)))
        {
            float targetDuck = Time.unscaledTime < duckUntilUnscaledTime
                ? Mathf.Clamp(duckVolumeMultiplier, 0.1f, 1f)
                : 1f;

            currentDuckMultiplier = Mathf.MoveTowards(currentDuckMultiplier, targetDuck, Time.unscaledDeltaTime * duckFadeSpeed);
            ApplyActiveBgmDuckVolume();

            if (Time.unscaledTime >= duckUntilUnscaledTime && Mathf.Approximately(currentDuckMultiplier, 1f))
            {
                needsDuckVolumeSync = false;
            }
        }

        // 3. Global UI click detection (covers Toggles & plain Buttons without UIButtonHoverGlow)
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
                                PlayTriggerSound(TriggerSound.ClickUI, isDuck: false, volumeScale: 0.8f, pitchMin: 0.96f, pitchMax: 1.04f);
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
        AudioListener.volume = isMuted ? 0f : 1f;

        if (mixer != null)
        {
            mixerHasMasterParam = !string.IsNullOrEmpty(masterVolumeParam) && mixer.SetFloat(masterVolumeParam, LinearToDecibel(isMuted ? 0f : masterVolume));
            mixerHasMusicParam = !string.IsNullOrEmpty(musicVolumeParam) && mixer.SetFloat(musicVolumeParam, LinearToDecibel(bgmVolume));
            mixerHasSfxParam = !string.IsNullOrEmpty(sfxVolumeParam) && mixer.SetFloat(sfxVolumeParam, LinearToDecibel(sfxVolume));
        }
        else
        {
            mixerHasMasterParam = false;
            mixerHasMusicParam = false;
            mixerHasSfxParam = false;
        }

        ApplyVolumeUpdates();

        if (restartAmbient)
        {
            PlayBackgroundAmbient();
        }
    }

    private bool IsSoftwareDuckingActive() => mixer == null || sfxDuckMixerGroup == null;

    private float GetEffectiveBgmScale()
    {
        float master = mixerHasMasterParam ? 1f : masterVolume;
        float bgm = mixerHasMusicParam ? 1f : bgmVolume;
        float duck = IsSoftwareDuckingActive() ? currentDuckMultiplier : 1f;
        return master * bgm * duck;
    }

    private float GetEffectiveSfxScale()
    {
        float master = mixerHasMasterParam ? 1f : masterVolume;
        float sfx = mixerHasSfxParam ? 1f : sfxVolume;
        return master * sfx;
    }

    private static float LinearToDecibel(float linear)
    {
        if (linear <= 0.0001f) return -80f;
        return Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f;
    }

    private void InitializeAudioSources()
    {
        if (mixer == null)
        {
            mixer = Resources.Load<AudioMixer>("Audio/GameAudioMixer")
                 ?? Resources.Load<AudioMixer>("Audio/AudioMixer");
        }

        AudioSource[] existingSources = GetComponents<AudioSource>();
        int nextExisting = 0;

        bgmSourceA = ResolveAudioSource(bgmSourceA, existingSources, ref nextExisting, loop: true, bgmMixerGroup);
        bgmSourceB = ResolveAudioSource(bgmSourceB, existingSources, ref nextExisting, loop: true, bgmMixerGroup);
        sfxSource = ResolveAudioSource(sfxSource, existingSources, ref nextExisting, loop: false, sfxDuckMixerGroup);
        jingleSource = ResolveAudioSource(jingleSource, existingSources, ref nextExisting, loop: false, sfxDuckMixerGroup);
        triggerNotDuckSource = ResolveAudioSource(triggerNotDuckSource, existingSources, ref nextExisting, loop: false, sfxNonDuckMixerGroup);

        ApplyVolumeUpdates();
    }

    private AudioSource ResolveAudioSource(
        AudioSource assigned,
        AudioSource[] existingSources,
        ref int nextExisting,
        bool loop,
        AudioMixerGroup group)
    {
        AudioSource src = assigned;
        while (src == null && nextExisting < existingSources.Length)
        {
            AudioSource candidate = existingSources[nextExisting++];
            if (candidate != bgmSourceA
                && candidate != bgmSourceB
                && candidate != sfxSource
                && candidate != jingleSource
                && candidate != triggerNotDuckSource)
            {
                src = candidate;
            }
        }
        if (src == null)
        {
            src = gameObject.AddComponent<AudioSource>();
        }

        src.loop = loop;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        if (group != null && src.outputAudioMixerGroup == null)
        {
            src.outputAudioMixerGroup = group;
        }
        return src;
    }

    private void AutoLoadClipsFromResources()
    {
        if (bgmMainMenu == null) bgmMainMenu = TryLoadAudioClip("BGM_MainMenu");
        if (bgmFarm == null) bgmFarm = TryLoadAudioClip("BGM_Farm");
        if (bgmCooking == null) bgmCooking = TryLoadAudioClip("BGM_Cooking");
        if (bgmDungeon == null) bgmDungeon = TryLoadAudioClip("BGM_Dungeon");
        if (bgmCombat == null) bgmCombat = TryLoadAudioClip("BGM_Combat");
        if (bgmBoss == null) bgmBoss = TryLoadAudioClip("BGM_Boss");
        if (bgmCamp == null) bgmCamp = TryLoadAudioClip("BGM_Camp");
        if (bgmMerchant == null) bgmMerchant = TryLoadAudioClip("BGM_Merchant");

        if (meVictory == null) meVictory = TryLoadAudioClip("ME_Victory_Trimmed") ?? TryLoadAudioClip("ME_Victory");
        if (meDefeat == null) meDefeat = TryLoadAudioClip("ME_Defeat_Trimmed") ?? TryLoadAudioClip("ME_Defeat");
        if (meNewDay == null) meNewDay = TryLoadAudioClip("ME_NewDay_Trimmed") ?? TryLoadAudioClip("ME_NewDay");
        if (sfxChestReward == null) sfxChestReward = TryLoadAudioClip("SFX_Chest_Reward_Trimmed") ?? TryLoadAudioClip("SFX_Chest_Reward");

        if (sfxUIClick == null) sfxUIClick = TryLoadAudioClip("SFX_UI_Click");
        if (sfxUIHover == null) sfxUIHover = TryLoadAudioClip("SFX_UI_Hover");
        if (sfxAttackSlash == null) sfxAttackSlash = TryLoadAudioClip("SFX_Attack_Slash");
        if (sfxAttackCrit == null) sfxAttackCrit = TryLoadAudioClip("SFX_Attack_Crit");
        if (sfxPlayerHurt == null) sfxPlayerHurt = TryLoadAudioClip("SFX_Player_Hurt");
        if (sfxEnemyHurt == null) sfxEnemyHurt = TryLoadAudioClip("SFX_Enemy_Hurt");
        if (sfxEnemyDeath == null) sfxEnemyDeath = TryLoadAudioClip("SFX_Enemy_Death");
        if (sfxDefend == null) sfxDefend = TryLoadAudioClip("SFX_Defend");
        if (sfxEatHeal == null) sfxEatHeal = TryLoadAudioClip("SFX_Eat_Heal");
        if (sfxFarmPlant == null) sfxFarmPlant = TryLoadAudioClip("SFX_Farm_Plant");
        if (sfxFarmHarvest == null) sfxFarmHarvest = TryLoadAudioClip("SFX_Farm_Harvest");
        if (sfxChestOpen == null) sfxChestOpen = TryLoadAudioClip("SFX_Chest_Open");
        if (sfxCookComplete == null) sfxCookComplete = TryLoadAudioClip("SFX_Cook_Complete");
        if (sfxCoinTrade == null) sfxCoinTrade = TryLoadAudioClip("SFX_Coin_Trade");
        if (sfxPickup == null) sfxPickup = TryLoadAudioClip("SFX_Pickup");
        if (sfxChestClose == null) sfxChestClose = TryLoadAudioClip("SFX_Chest_Close");
        if (sfxCookStart == null) sfxCookStart = TryLoadAudioClip("SFX_Cook_Start");
        if (sfxProjectileShoot == null) sfxProjectileShoot = TryLoadAudioClip("SFX_Projectile_Shoot");
        if (sfxBuff == null) sfxBuff = TryLoadAudioClip("SFX_Buff");
        if (sfxDebuff == null) sfxDebuff = TryLoadAudioClip("SFX_Debuff");
        if (sfxCampRest == null) sfxCampRest = TryLoadAudioClip("SFX_Camp_Rest");
        if (sfxDialogueBlip == null) sfxDialogueBlip = TryLoadAudioClip("SFX_Dialogue_Blip");
        if (sfxFootstep == null) sfxFootstep = TryLoadAudioClip("SFX_Footstep");

        if (bgmMainMenu == null && bgmFarm == null && bgmDungeon == null)
        {
            Debug.LogWarning("[AudioManager] Chưa có AudioClip hợp lệ (.wav/.ogg/.mp3) được gán trên AudioManager hoặc trong Assets/Resources/Audio.");
        }
    }

    private void CopyMissingClipsFrom(AudioManager other)
    {
        if (other == null) return;
        if (mixer == null) mixer = other.mixer;
        if (bgmMixerGroup == null) bgmMixerGroup = other.bgmMixerGroup;
        if (sfxDuckMixerGroup == null) sfxDuckMixerGroup = other.sfxDuckMixerGroup;
        if (sfxNonDuckMixerGroup == null) sfxNonDuckMixerGroup = other.sfxNonDuckMixerGroup;

        if (bgmMainMenu == null) bgmMainMenu = other.bgmMainMenu;
        if (bgmFarm == null) bgmFarm = other.bgmFarm;
        if (bgmCooking == null) bgmCooking = other.bgmCooking;
        if (bgmDungeon == null) bgmDungeon = other.bgmDungeon;
        if (bgmCombat == null) bgmCombat = other.bgmCombat;
        if (bgmBoss == null) bgmBoss = other.bgmBoss;
        if (bgmCamp == null) bgmCamp = other.bgmCamp;
        if (bgmMerchant == null) bgmMerchant = other.bgmMerchant;

        if (backgroundMainMenu == null || backgroundMainMenu.Length == 0) backgroundMainMenu = other.backgroundMainMenu;
        if (backgroundFarm == null || backgroundFarm.Length == 0) backgroundFarm = other.backgroundFarm;
        if (backgroundCooking == null || backgroundCooking.Length == 0) backgroundCooking = other.backgroundCooking;
        if (backgroundDungeon == null || backgroundDungeon.Length == 0) backgroundDungeon = other.backgroundDungeon;
        if (backgroundCombat == null || backgroundCombat.Length == 0) backgroundCombat = other.backgroundCombat;
        if (backgroundBoss == null || backgroundBoss.Length == 0) backgroundBoss = other.backgroundBoss;
        if (backgroundCamp == null || backgroundCamp.Length == 0) backgroundCamp = other.backgroundCamp;
        if (backgroundMerchant == null || backgroundMerchant.Length == 0) backgroundMerchant = other.backgroundMerchant;

        if (meVictory == null) meVictory = other.meVictory;
        if (meDefeat == null) meDefeat = other.meDefeat;
        if (meNewDay == null) meNewDay = other.meNewDay;
        if (sfxChestReward == null) sfxChestReward = other.sfxChestReward;
        if (sfxUIClick == null) sfxUIClick = other.sfxUIClick;
        if (sfxUIHover == null) sfxUIHover = other.sfxUIHover;
        if (sfxAttackSlash == null) sfxAttackSlash = other.sfxAttackSlash;
        if (sfxAttackCrit == null) sfxAttackCrit = other.sfxAttackCrit;
        if (sfxPlayerHurt == null) sfxPlayerHurt = other.sfxPlayerHurt;
        if (sfxEnemyHurt == null) sfxEnemyHurt = other.sfxEnemyHurt;
        if (sfxEnemyDeath == null) sfxEnemyDeath = other.sfxEnemyDeath;
        if (sfxDefend == null) sfxDefend = other.sfxDefend;
        if (sfxEatHeal == null) sfxEatHeal = other.sfxEatHeal;
        if (sfxFarmPlant == null) sfxFarmPlant = other.sfxFarmPlant;
        if (sfxFarmHarvest == null) sfxFarmHarvest = other.sfxFarmHarvest;
        if (sfxChestOpen == null) sfxChestOpen = other.sfxChestOpen;
        if (sfxCookComplete == null) sfxCookComplete = other.sfxCookComplete;
        if (sfxCoinTrade == null) sfxCoinTrade = other.sfxCoinTrade;
        if (sfxPickup == null) sfxPickup = other.sfxPickup;
        if (sfxChestClose == null) sfxChestClose = other.sfxChestClose;
        if (sfxCookStart == null) sfxCookStart = other.sfxCookStart;
        if (sfxProjectileShoot == null) sfxProjectileShoot = other.sfxProjectileShoot;
        if (sfxBuff == null) sfxBuff = other.sfxBuff;
        if (sfxDebuff == null) sfxDebuff = other.sfxDebuff;
        if (sfxCampRest == null) sfxCampRest = other.sfxCampRest;
        if (sfxDialogueBlip == null) sfxDialogueBlip = other.sfxDialogueBlip;
        if (sfxFootstep == null) sfxFootstep = other.sfxFootstep;
    }

    private static AudioClip TryLoadAudioClip(string clipName)
    {
        AudioClip clip = Resources.Load<AudioClip>($"Audio/{clipName}");
        if (clip != null) return clip;

#if UNITY_EDITOR
        clip = TryLoadEditorClip(clipName);
#endif
        return clip;
    }

#if UNITY_EDITOR
    private static AudioClip TryLoadEditorClip(string clipName)
    {
        string[] folders = { "Assets/Resources/Audio", "Assets/_Assets/Audio", "Assets/Music" };
        string[] exts = { ".wav", ".ogg", ".mp3", ".aif", ".aiff" };

        for (int f = 0; f < folders.Length; f++)
        {
            for (int e = 0; e < exts.Length; e++)
            {
                string path = $"{folders[f]}/{clipName}{exts[e]}";
                AudioClip loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (loaded != null) return loaded;
            }
        }
        return null;
    }
#endif

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayBackgroundAmbient();
    }

    #region Music Player Methods
    public void PlayBackgroundAmbient(float fadeDuration = -1f)
    {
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
        AudioClip[] playlist = GetPlaylistForTrack(track);
        AudioClip fallback = GetSingleClipForTrack(track);

        AudioClip chosen = (playlist != null && playlist.Length > 0)
            ? SelectRandomAudio(playlist, exclude: playlist.Length > 1 ? currentBGMClip : null)
            : fallback;

        if (chosen == null) chosen = fallback;
        if (chosen == null) return;

        bool hasPlaylistRotation = enablePlaylistRotation && playlist != null && playlist.Length > 1;
        backgroundChangeTime = hasPlaylistRotation
            ? Random.Range(0.3f * chosen.length, 0.8f * chosen.length)
            : -1f;

        PlayBGM(chosen, fadeDuration);
    }

    private AudioClip[] GetPlaylistForTrack(BackgroundTrack track)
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

    private AudioClip GetSingleClipForTrack(BackgroundTrack track)
    {
        return track switch
        {
            BackgroundTrack.MainMenu => bgmMainMenu,
            BackgroundTrack.Farm => bgmFarm,
            BackgroundTrack.Cooking => bgmCooking,
            BackgroundTrack.Dungeon => bgmDungeon,
            BackgroundTrack.Combat => bgmCombat,
            BackgroundTrack.Boss => bgmBoss,
            BackgroundTrack.Camp => bgmCamp,
            BackgroundTrack.Merchant => bgmMerchant,
            _ => bgmFarm
        };
    }

    private static AudioClip SelectRandomAudio(AudioClip[] clips, AudioClip exclude = null)
    {
        if (clips == null || clips.Length == 0) return null;
        if (clips.Length == 1) return clips[0];

        int rand = Random.Range(0, clips.Length);
        if (clips[rand] != null && clips[rand] != exclude) return clips[rand];

        for (int i = 0; i < clips.Length; i++)
        {
            AudioClip candidate = clips[(rand + i) % clips.Length];
            if (candidate != null && candidate != exclude) return candidate;
        }
        return clips[rand];
    }

    public void PlayBGM(AudioClip clip, float fadeDuration = -1f)
    {
        if (clip == null) return;
        if (bgmSourceA == null || bgmSourceB == null) InitializeAudioSources();
        if (currentBGMClip == clip && IsPlaying()) return;

        currentBGMClip = clip;
        float duration = fadeDuration >= 0f ? fadeDuration : defaultCrossfadeDuration;

        if (fadeOutCoroutine != null)
        {
            StopCoroutine(fadeOutCoroutine);
            fadeOutCoroutine = null;
        }
        if (crossfadeCoroutine != null)
        {
            StopCoroutine(crossfadeCoroutine);
            crossfadeCoroutine = null;
        }

        if (!isActiveAndEnabled)
        {
            AudioSource activeSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
            AudioSource otherSource = isUsingSourceA ? bgmSourceB : bgmSourceA;
            if (otherSource != null) { otherSource.volume = 0f; otherSource.Stop(); }
            if (activeSource != null)
            {
                activeSource.clip = clip;
                activeSource.volume = GetTargetBgmVolume();
                activeSource.Play();
            }
            return;
        }

        crossfadeCoroutine = StartCoroutine(CrossfadeRoutine(clip, duration));
    }

    private float GetTargetBgmVolume()
    {
        return GetEffectiveBgmScale();
    }

    private IEnumerator CrossfadeRoutine(AudioClip newClip, float duration)
    {
        AudioSource activeSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
        AudioSource targetSource = isUsingSourceA ? bgmSourceB : bgmSourceA;

        targetSource.clip = newClip;
        targetSource.volume = 0f;
        targetSource.Play();

        float startActiveVol = activeSource.volume;
        float timer = 0f;

        if (duration <= 0.05f)
        {
            activeSource.volume = 0f;
            activeSource.Stop();
            targetSource.volume = GetTargetBgmVolume();
        }
        else
        {
            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(timer / duration);
                float liveTargetMax = GetTargetBgmVolume();

                activeSource.volume = Mathf.Lerp(startActiveVol, 0f, progress);
                targetSource.volume = Mathf.Lerp(0f, liveTargetMax, progress);

                yield return null;
            }

            activeSource.volume = 0f;
            activeSource.Stop();
            targetSource.volume = GetTargetBgmVolume();
        }

        isUsingSourceA = !isUsingSourceA;
        crossfadeCoroutine = null;
    }

    public void StopMusic(float fadeDuration = 0.8f)
    {
        currentBGMClip = null;
        backgroundChangeTime = -1f;
        if (bgmSourceA == null || bgmSourceB == null) return;

        if (crossfadeCoroutine != null)
        {
            StopCoroutine(crossfadeCoroutine);
            crossfadeCoroutine = null;
        }
        if (fadeOutCoroutine != null)
        {
            StopCoroutine(fadeOutCoroutine);
            fadeOutCoroutine = null;
        }

        if (!isActiveAndEnabled)
        {
            if (bgmSourceA != null) { bgmSourceA.volume = 0f; bgmSourceA.Stop(); }
            if (bgmSourceB != null) { bgmSourceB.volume = 0f; bgmSourceB.Stop(); }
            return;
        }

        fadeOutCoroutine = StartCoroutine(FadeOutAllMusic(fadeDuration));
    }

    private IEnumerator FadeOutAllMusic(float duration)
    {
        float startA = bgmSourceA != null ? bgmSourceA.volume : 0f;
        float startB = bgmSourceB != null ? bgmSourceB.volume : 0f;
        float timer = 0f;

        if (duration > 0.01f)
        {
            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(timer / duration);
                if (bgmSourceA != null) bgmSourceA.volume = Mathf.Lerp(startA, 0f, t);
                if (bgmSourceB != null) bgmSourceB.volume = Mathf.Lerp(startB, 0f, t);
                yield return null;
            }
        }

        if (bgmSourceA != null) { bgmSourceA.volume = 0f; bgmSourceA.Stop(); }
        if (bgmSourceB != null) { bgmSourceB.volume = 0f; bgmSourceB.Stop(); }
        fadeOutCoroutine = null;
    }

    public void PauseMusic()
    {
        if (bgmSourceA != null) bgmSourceA.Pause();
        if (bgmSourceB != null) bgmSourceB.Pause();
    }

    public void ResumeMusic()
    {
        if (bgmSourceA != null) bgmSourceA.UnPause();
        if (bgmSourceB != null) bgmSourceB.UnPause();
    }

    public bool IsPlaying()
    {
        return (bgmSourceA != null && bgmSourceA.isPlaying) || (bgmSourceB != null && bgmSourceB.isPlaying);
    }
    #endregion

    #region SFX, Jingles & TriggerSound Router
    private Coroutine jingleCoroutine;
    private System.Action pendingJingleCallback;

    public void PlayVictoryJingle(float maxDuration = 5.5f, float fadeDuration = 0.5f, bool resumeDungeonAfter = true)
    {
        StopMusic(0.3f);
        PlayTimedJingle(meVictory, maxDuration, fadeDuration, onComplete: () =>
        {
            if (resumeDungeonAfter && currentBGMClip == null)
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

    public void PlayNewDayJingle(float maxDuration = 3.5f, float fadeDuration = 0.4f)
    {
        PlayTimedJingle(meNewDay, maxDuration, fadeDuration);
    }

    public void PlayChestRewardSFX(float maxDuration = 2.5f, float fadeDuration = 0.3f)
    {
        PlayTimedJingle(sfxChestReward, maxDuration, fadeDuration);
    }

    public void PlayTimedJingle(AudioClip clip, float duration, float fadeDuration = 0.4f, System.Action onComplete = null)
    {
        if (clip == null || !isActiveAndEnabled)
        {
            onComplete?.Invoke();
            return;
        }

        if (jingleSource != null && jingleSource.isPlaying && jingleSource.clip == clip)
        {
            if (onComplete != null) pendingJingleCallback += onComplete;
            return;
        }

        if (jingleSource == null)
        {
            InitializeAudioSources();
        }

        if (jingleCoroutine != null)
        {
            StopCoroutine(jingleCoroutine);
            jingleCoroutine = null;
            var interruptedCallback = pendingJingleCallback;
            pendingJingleCallback = null;
            interruptedCallback?.Invoke();
        }

        pendingJingleCallback = onComplete;
        jingleCoroutine = StartCoroutine(TimedJingleRoutine(clip, duration, fadeDuration));
    }

    private IEnumerator TimedJingleRoutine(AudioClip clip, float duration, float fadeDuration)
    {
        jingleSource.clip = clip;
        float maxVol = GetEffectiveSfxScale();
        jingleSource.volume = maxVol;
        jingleSource.Play();

        float playDuration = Mathf.Max(0.1f, duration - fadeDuration);
        float waitElapsed = 0f;
        while (waitElapsed < playDuration)
        {
            waitElapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        float timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;
            jingleSource.volume = Mathf.Lerp(maxVol, 0f, Mathf.Clamp01(timer / Mathf.Max(0.01f, fadeDuration)));
            yield return null;
        }

        jingleSource.volume = 0f;
        jingleSource.Stop();
        jingleCoroutine = null;

        var completedCallback = pendingJingleCallback;
        pendingJingleCallback = null;
        completedCallback?.Invoke();
    }

    /// <summary>
    /// Plays any TriggerSound by enum, supporting both Duck (sfxSource) and Non-Duck (triggerNotDuckSource) routing.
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

        AudioClip clip = ResolveClipForTrigger(sound);
        if (isMuted || clip == null) return;
        if (sfxSource == null || triggerNotDuckSource == null) InitializeAudioSources();

        AudioSource source = isDuck ? sfxSource : triggerNotDuckSource;
        if (source == null) return;

        source.loop = false;
        source.pitch = (Mathf.Approximately(pitchMin, 1f) && Mathf.Approximately(pitchMax, 1f))
            ? 1f
            : Random.Range(pitchMin, pitchMax);

        source.volume = GetEffectiveSfxScale();
        source.PlayOneShot(clip, Mathf.Clamp01(volumeScale));

        if (isDuck && IsSoftwareDuckingActive())
        {
            TriggerBgmDuck(Mathf.Clamp(clip.length, 0.12f, 0.55f));
        }
    }

    private AudioClip ResolveClipForTrigger(TriggerSound sound)
    {
        return sound switch
        {
            TriggerSound.ClickUI => sfxUIClick,
            TriggerSound.HoverUI => sfxUIHover,
            TriggerSound.ClickDialog => sfxDialogueBlip,
            TriggerSound.AttackSlash => sfxAttackSlash,
            TriggerSound.AttackCrit => sfxAttackCrit,
            TriggerSound.PlayerHurt => sfxPlayerHurt,
            TriggerSound.EnemyHurt => sfxEnemyHurt,
            TriggerSound.EnemyDeath => sfxEnemyDeath,
            TriggerSound.Defend => sfxDefend,
            TriggerSound.EatHeal => sfxEatHeal,
            TriggerSound.FarmPlant => sfxFarmPlant,
            TriggerSound.FarmHarvest => sfxFarmHarvest,
            TriggerSound.ChestOpen => sfxChestOpen,
            TriggerSound.ChestClose => sfxChestClose,
            TriggerSound.ChestReward => sfxChestReward,
            TriggerSound.CookStart => sfxCookStart,
            TriggerSound.CookComplete => sfxCookComplete,
            TriggerSound.CoinTrade => sfxCoinTrade,
            TriggerSound.Pickup => sfxPickup,
            TriggerSound.ProjectileShoot => sfxProjectileShoot,
            TriggerSound.Buff => sfxBuff,
            TriggerSound.Debuff => sfxDebuff,
            TriggerSound.CampRest => sfxCampRest,
            TriggerSound.Footstep => sfxFootstep,
            TriggerSound.Win => meVictory,
            TriggerSound.Fail => meDefeat,
            TriggerSound.NewDay => meNewDay,
            _ => null
        };
    }

    private void TriggerBgmDuck(float holdDuration)
    {
        float targetUntil = Time.unscaledTime + holdDuration;
        if (targetUntil > duckUntilUnscaledTime)
        {
            duckUntilUnscaledTime = targetUntil;
        }
        needsDuckVolumeSync = true;
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1f, float pitchMin = 1f, float pitchMax = 1f)
    {
        if (isMuted || clip == null) return;
        if (sfxSource == null) InitializeAudioSources();

        sfxSource.pitch = (Mathf.Approximately(pitchMin, 1f) && Mathf.Approximately(pitchMax, 1f))
            ? 1f
            : Random.Range(pitchMin, pitchMax);

        sfxSource.volume = GetEffectiveSfxScale();
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
    }

    public void PlayUIClick()
    {
        if (Time.unscaledTime - lastClickSfxTime < 0.04f) return;
        lastClickSfxTime = Time.unscaledTime;
        PlayTriggerSound(TriggerSound.ClickUI, isDuck: false, 0.75f, 0.96f, 1.04f);
    }

    public void PlayUIHover()
    {
        if (Time.unscaledTime - lastHoverSfxTime < 0.045f) return;
        lastHoverSfxTime = Time.unscaledTime;
        PlayTriggerSound(TriggerSound.HoverUI, isDuck: false, 0.45f, 0.98f, 1.03f);
    }

    public void PlayAttackSFX(bool isCrit = false)
    {
        TriggerSound sound = isCrit && sfxAttackCrit != null ? TriggerSound.AttackCrit : TriggerSound.AttackSlash;
        PlayTriggerSound(sound, isDuck: true, isCrit ? 0.95f : 0.85f, 0.93f, 1.07f);
    }

    public void PlayPlayerHurtSFX() => PlayTriggerSound(TriggerSound.PlayerHurt, isDuck: true, 0.9f, 0.94f, 1.06f);
    public void PlayEnemyHurtSFX() => PlayTriggerSound(TriggerSound.EnemyHurt, isDuck: false, 0.85f, 0.92f, 1.08f);
    public void PlayEnemyDeathSFX() => PlayTriggerSound(TriggerSound.EnemyDeath, isDuck: true, 0.9f, 0.95f, 1.05f);
    public void PlayDefendSFX() => PlayTriggerSound(TriggerSound.Defend, isDuck: true, 0.85f, 0.95f, 1.05f);
    public void PlayEatHealSFX() => PlayTriggerSound(TriggerSound.EatHeal, isDuck: true, 0.85f, 0.97f, 1.03f);
    public void PlayPlantSFX() => PlayTriggerSound(TriggerSound.FarmPlant, isDuck: false, 0.8f, 0.92f, 1.08f);
    public void PlayHarvestSFX() => PlayTriggerSound(TriggerSound.FarmHarvest, isDuck: true, 0.85f, 0.95f, 1.05f);
    public void PlayChestOpenSFX() => PlayTriggerSound(TriggerSound.ChestOpen, isDuck: true, 0.85f, 0.97f, 1.03f);
    public void PlayChestCloseSFX() => PlayTriggerSound(TriggerSound.ChestClose, isDuck: false, 0.8f, 0.96f, 1.04f);
    public void PlayCookStartSFX() => PlayTriggerSound(TriggerSound.CookStart, isDuck: true, 0.8f, 0.95f, 1.05f);
    public void PlayCookCompleteSFX() => PlayTriggerSound(TriggerSound.CookComplete, isDuck: true, 0.9f);
    public void PlayTradeSFX() => PlayTriggerSound(TriggerSound.CoinTrade, isDuck: true, 0.85f, 0.96f, 1.04f);
    public void PlayPickupSFX() => PlayTriggerSound(TriggerSound.Pickup, isDuck: false, 0.8f, 0.96f, 1.04f);
    public void PlayProjectileShootSFX() => PlayTriggerSound(TriggerSound.ProjectileShoot, isDuck: false, 0.8f, 0.92f, 1.08f);
    public void PlayBuffSFX() => PlayTriggerSound(TriggerSound.Buff, isDuck: true, 0.8f, 0.97f, 1.03f);
    public void PlayDebuffSFX() => PlayTriggerSound(TriggerSound.Debuff, isDuck: true, 0.8f, 0.95f, 1.05f);
    public void PlayCampRestSFX() => PlayTriggerSound(TriggerSound.CampRest, isDuck: true, 0.85f);

    public void PlayDialogueBlipSFX()
    {
        if (Time.unscaledTime - lastDialogueBlipTime < 0.055f) return;
        lastDialogueBlipTime = Time.unscaledTime;
        PlayTriggerSound(TriggerSound.ClickDialog, isDuck: false, 0.45f, 0.92f, 1.12f);
    }

    public void PlayFootstepSFX(bool isSprinting = false)
    {
        float interval = isSprinting ? 0.24f : 0.35f;
        if (Time.time - lastFootstepTime < interval) return;
        lastFootstepTime = Time.time;
        PlayTriggerSound(TriggerSound.Footstep, isDuck: false, isSprinting ? 0.50f : 0.38f, 0.88f, 1.14f);
    }
    #endregion

    private void ApplyActiveBgmDuckVolume()
    {
        if (crossfadeCoroutine != null || fadeOutCoroutine != null) return;
        float targetBGM = GetTargetBgmVolume();
        if (isUsingSourceA)
        {
            if (bgmSourceA != null) bgmSourceA.volume = targetBGM;
        }
        else
        {
            if (bgmSourceB != null) bgmSourceB.volume = targetBGM;
        }
    }

    private void ApplyVolumeUpdates()
    {
        if (crossfadeCoroutine == null && fadeOutCoroutine == null)
        {
            float targetBGM = GetTargetBgmVolume();
            if (isUsingSourceA)
            {
                if (bgmSourceA != null) bgmSourceA.volume = targetBGM;
                if (bgmSourceB != null) bgmSourceB.volume = 0f;
            }
            else
            {
                if (bgmSourceB != null) bgmSourceB.volume = targetBGM;
                if (bgmSourceA != null) bgmSourceA.volume = 0f;
            }
        }

        float targetSfx = GetEffectiveSfxScale();
        if (sfxSource != null) sfxSource.volume = targetSfx;
        if (triggerNotDuckSource != null) triggerNotDuckSource.volume = targetSfx;
        if (jingleSource != null) jingleSource.volume = targetSfx;
    }
}
