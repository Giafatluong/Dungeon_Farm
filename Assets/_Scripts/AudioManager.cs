using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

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
                _instance = FindFirstObjectByType<AudioManager>();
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

    [Header("Short Jingles & SFX (Auto-loads from Resources/Audio if empty)")]
    [SerializeField] private AudioClip meVictory;
    [SerializeField] private AudioClip meDefeat;
    [SerializeField] private AudioClip meNewDay;
    [SerializeField] private AudioClip sfxChestReward;

    [Header("Volume Settings (0.0 to 1.0)")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.8f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;

    [Header("Crossfade Config")]
    [SerializeField] private float defaultCrossfadeDuration = 1.2f;

    private AudioSource bgmSourceA;
    private AudioSource bgmSourceB;
    private AudioSource sfxSource;
    private bool isUsingSourceA = true;
    private Coroutine crossfadeCoroutine;
    private AudioClip currentBGMClip;

    private const string MasterVolKey = "Audio_MasterVolume";
    private const string BGMVolKey = "Audio_BGMVolume";
    private const string SFXVolKey = "Audio_SFXVolume";

    public float MasterVolume
    {
        get => masterVolume;
        set
        {
            masterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterVolKey, masterVolume);
            ApplyVolumeUpdates();
        }
    }

    public float BGMVolume
    {
        get => bgmVolume;
        set
        {
            bgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(BGMVolKey, bgmVolume);
            ApplyVolumeUpdates();
        }
    }

    public float SFXVolume
    {
        get => sfxVolume;
        set
        {
            sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SFXVolKey, sfxVolume);
            ApplyVolumeUpdates();
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        // Load saved preferences
        masterVolume = PlayerPrefs.GetFloat(MasterVolKey, masterVolume);
        bgmVolume = PlayerPrefs.GetFloat(BGMVolKey, bgmVolume);
        sfxVolume = PlayerPrefs.GetFloat(SFXVolKey, sfxVolume);

        InitializeAudioSources();
        AutoLoadClipsFromResources();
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
        // Play appropriate music on initial startup only if no music is already playing
        if (currentBGMClip == null)
        {
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }
    }

    private void InitializeAudioSources()
    {
        if (bgmSourceA == null)
        {
            bgmSourceA = gameObject.AddComponent<AudioSource>();
            bgmSourceA.loop = true;
            bgmSourceA.playOnAwake = false;
        }

        if (bgmSourceB == null)
        {
            bgmSourceB = gameObject.AddComponent<AudioSource>();
            bgmSourceB.loop = true;
            bgmSourceB.playOnAwake = false;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }

        if (jingleSource == null)
        {
            jingleSource = gameObject.AddComponent<AudioSource>();
            jingleSource.loop = false;
            jingleSource.playOnAwake = false;
        }

        ApplyVolumeUpdates();
    }

    private void AutoLoadClipsFromResources()
    {
        if (bgmMainMenu == null) bgmMainMenu = Resources.Load<AudioClip>("Audio/BGM_MainMenu");
        if (bgmFarm == null) bgmFarm = Resources.Load<AudioClip>("Audio/BGM_Farm");
        if (bgmCooking == null) bgmCooking = Resources.Load<AudioClip>("Audio/BGM_Cooking");
        if (bgmDungeon == null) bgmDungeon = Resources.Load<AudioClip>("Audio/BGM_Dungeon");
        if (bgmCombat == null) bgmCombat = Resources.Load<AudioClip>("Audio/BGM_Combat");
        if (bgmBoss == null) bgmBoss = Resources.Load<AudioClip>("Audio/BGM_Boss");
        if (bgmCamp == null) bgmCamp = Resources.Load<AudioClip>("Audio/BGM_Camp");
        if (bgmMerchant == null) bgmMerchant = Resources.Load<AudioClip>("Audio/BGM_Merchant");

        if (meVictory == null) meVictory = Resources.Load<AudioClip>("Audio/ME_Victory_Trimmed");
        if (meVictory == null) meVictory = Resources.Load<AudioClip>("Audio/ME_Victory");

        if (meDefeat == null) meDefeat = Resources.Load<AudioClip>("Audio/ME_Defeat_Trimmed");
        if (meDefeat == null) meDefeat = Resources.Load<AudioClip>("Audio/ME_Defeat");

        if (meNewDay == null) meNewDay = Resources.Load<AudioClip>("Audio/ME_NewDay_Trimmed");
        if (meNewDay == null) meNewDay = Resources.Load<AudioClip>("Audio/ME_NewDay");

        if (sfxChestReward == null) sfxChestReward = Resources.Load<AudioClip>("Audio/SFX_Chest_Reward_Trimmed");
        if (sfxChestReward == null) sfxChestReward = Resources.Load<AudioClip>("Audio/SFX_Chest_Reward");
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string sceneName = scene.name;
        if (sceneName == "MainMenu" || sceneName.Contains("Menu") || sceneName.Contains("Title"))
        {
            PlayMainMenuMusic();
        }
        else if (sceneName == "Base" || sceneName.Contains("Base"))
        {
            PlayFarmMusic();
        }
        else if (sceneName == "Dungeon" || sceneName.Contains("Dungeon"))
        {
            PlayDungeonMusic();
        }
    }

    #region Music Player Methods
    public void PlayMainMenuMusic(float fadeDuration = -1f) => PlayBGM(bgmMainMenu, fadeDuration);
    public void PlayFarmMusic(float fadeDuration = -1f) => PlayBGM(bgmFarm, fadeDuration);
    public void PlayCookingMusic(float fadeDuration = -1f) => PlayBGM(bgmCooking, fadeDuration);
    public void PlayDungeonMusic(float fadeDuration = -1f) => PlayBGM(bgmDungeon, fadeDuration);
    public void PlayCombatMusic(float fadeDuration = -1f) => PlayBGM(bgmCombat, fadeDuration);
    public void PlayBossMusic(float fadeDuration = -1f) => PlayBGM(bgmBoss, fadeDuration);
    public void PlayCampMusic(float fadeDuration = -1f) => PlayBGM(bgmCamp, fadeDuration);
    public void PlayMerchantMusic(float fadeDuration = -1f) => PlayBGM(bgmMerchant, fadeDuration);

    public void PlayBGM(AudioClip clip, float fadeDuration = -1f)
    {
        if (clip == null) return;
        if (currentBGMClip == clip && IsPlaying()) return; // Already playing this track

        currentBGMClip = clip;
        float duration = fadeDuration >= 0f ? fadeDuration : defaultCrossfadeDuration;

        if (crossfadeCoroutine != null)
        {
            StopCoroutine(crossfadeCoroutine);
        }

        crossfadeCoroutine = StartCoroutine(CrossfadeRoutine(clip, duration));
    }

    private IEnumerator CrossfadeRoutine(AudioClip newClip, float duration)
    {
        AudioSource activeSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
        AudioSource targetSource = isUsingSourceA ? bgmSourceB : bgmSourceA;

        targetSource.clip = newClip;
        targetSource.volume = 0f;
        targetSource.Play();

        float startActiveVol = activeSource.volume;
        float targetMaxVol = masterVolume * bgmVolume;
        float timer = 0f;

        if (duration <= 0.05f)
        {
            activeSource.volume = 0f;
            activeSource.Stop();
            targetSource.volume = targetMaxVol;
        }
        else
        {
            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(timer / duration);

                activeSource.volume = Mathf.Lerp(startActiveVol, 0f, progress);
                targetSource.volume = Mathf.Lerp(0f, targetMaxVol, progress);

                yield return null;
            }

            activeSource.volume = 0f;
            activeSource.Stop();
            targetSource.volume = targetMaxVol;
        }

        isUsingSourceA = !isUsingSourceA;
        crossfadeCoroutine = null;
    }

    public void StopMusic(float fadeDuration = 0.8f)
    {
        currentBGMClip = null;
        if (crossfadeCoroutine != null) StopCoroutine(crossfadeCoroutine);
        StartCoroutine(FadeOutCurrent(fadeDuration));
    }

    private IEnumerator FadeOutCurrent(float duration)
    {
        AudioSource activeSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
        float startVol = activeSource.volume;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            activeSource.volume = Mathf.Lerp(startVol, 0f, timer / duration);
            yield return null;
        }

        activeSource.volume = 0f;
        activeSource.Stop();
    }

    public void PauseMusic()
    {
        bgmSourceA.Pause();
        bgmSourceB.Pause();
    }

    public void ResumeMusic()
    {
        bgmSourceA.UnPause();
        bgmSourceB.UnPause();
    }

    public bool IsPlaying()
    {
        return (bgmSourceA != null && bgmSourceA.isPlaying) || (bgmSourceB != null && bgmSourceB.isPlaying);
    }
    #endregion

    #region SFX & Jingle Methods
    private Coroutine jingleCoroutine;
    private AudioSource jingleSource;

    public void PlayVictoryJingle(float maxDuration = 5.5f, float fadeDuration = 0.5f, bool resumeDungeonAfter = true)
    {
        // Stop combat music so fanfare is loud and clear
        StopMusic(0.3f);
        PlayTimedJingle(meVictory, maxDuration, fadeDuration, onComplete: () =>
        {
            if (resumeDungeonAfter)
            {
                Scene activeScene = SceneManager.GetActiveScene();
                if (activeScene.IsValid() && (activeScene.name == "Dungeon" || activeScene.name.Contains("Dungeon")))
                {
                    PlayDungeonMusic(1.5f);
                }
                else if (activeScene.IsValid() && (activeScene.name == "Base" || activeScene.name.Contains("Base")))
                {
                    PlayFarmMusic(1.5f);
                }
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
        if (clip == null)
        {
            onComplete?.Invoke();
            return;
        }

        // If this exact jingle is already playing, let it continue playing without stuttering
        if (jingleSource != null && jingleSource.isPlaying && jingleSource.clip == clip)
        {
            return;
        }

        if (jingleSource == null)
        {
            jingleSource = gameObject.AddComponent<AudioSource>();
            jingleSource.loop = false;
            jingleSource.playOnAwake = false;
        }

        if (jingleCoroutine != null) StopCoroutine(jingleCoroutine);
        jingleCoroutine = StartCoroutine(TimedJingleRoutine(clip, duration, fadeDuration, onComplete));
    }

    private IEnumerator TimedJingleRoutine(AudioClip clip, float duration, float fadeDuration, System.Action onComplete)
    {
        jingleSource.clip = clip;
        float maxVol = masterVolume * sfxVolume;
        jingleSource.volume = maxVol;
        jingleSource.Play();

        float playDuration = Mathf.Max(0.1f, duration - fadeDuration);
        yield return new WaitForSecondsRealtime(playDuration);

        float timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;
            jingleSource.volume = Mathf.Lerp(maxVol, 0f, timer / fadeDuration);
            yield return null;
        }

        jingleSource.volume = 0f;
        jingleSource.Stop();
        jingleCoroutine = null;

        onComplete?.Invoke();
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null) return;
        if (sfxSource == null) InitializeAudioSources();

        sfxSource.PlayOneShot(clip, masterVolume * sfxVolume * Mathf.Clamp01(volumeScale));
    }
    #endregion

    private void ApplyVolumeUpdates()
    {
        float targetBGM = masterVolume * bgmVolume;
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

        if (sfxSource != null)
        {
            sfxSource.volume = masterVolume * sfxVolume;
        }

        if (jingleSource != null)
        {
            jingleSource.volume = masterVolume * sfxVolume;
        }
    }
}
