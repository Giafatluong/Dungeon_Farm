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

    [Header("Audio Sources (Scene Container)")]
    [SerializeField] private AudioSource bgmSourceA;
    [SerializeField] private AudioSource bgmSourceB;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource jingleSource;

    private bool isUsingSourceA = true;
    private Coroutine crossfadeCoroutine;
    private Coroutine fadeOutCoroutine;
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
            _instance.CopyMissingClipsFrom(this);
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        // Load saved preferences (respecting explicit 0f mute while defaulting when unset)
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolKey, masterVolume));
        bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BGMVolKey, bgmVolume));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SFXVolKey, sfxVolume));

        AudioListener.pause = false;
        if (AudioListener.volume <= 0.001f)
        {
            AudioListener.volume = 1f;
        }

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
        AudioSource[] existingSources = GetComponents<AudioSource>();
        int nextExisting = 0;

        bgmSourceA = ResolveAudioSource(bgmSourceA, existingSources, ref nextExisting, loop: true);
        bgmSourceB = ResolveAudioSource(bgmSourceB, existingSources, ref nextExisting, loop: true);
        sfxSource = ResolveAudioSource(sfxSource, existingSources, ref nextExisting, loop: false);
        jingleSource = ResolveAudioSource(jingleSource, existingSources, ref nextExisting, loop: false);

        ApplyVolumeUpdates();
    }

    private AudioSource ResolveAudioSource(AudioSource assigned, AudioSource[] existingSources, ref int nextExisting, bool loop)
    {
        AudioSource src = assigned;
        while (src == null && nextExisting < existingSources.Length)
        {
            AudioSource candidate = existingSources[nextExisting++];
            if (candidate != bgmSourceA && candidate != bgmSourceB && candidate != sfxSource && candidate != jingleSource)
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

        if (bgmMainMenu == null && bgmFarm == null && bgmDungeon == null)
        {
            Debug.LogWarning("[AudioManager] Chưa có AudioClip hợp lệ (.wav/.ogg/.mp3) được gán trên GameObject AudioManager trong Scene hoặc trong Assets/Resources/Audio.");
        }
    }

    private void CopyMissingClipsFrom(AudioManager other)
    {
        if (other == null) return;
        if (bgmMainMenu == null) bgmMainMenu = other.bgmMainMenu;
        if (bgmFarm == null) bgmFarm = other.bgmFarm;
        if (bgmCooking == null) bgmCooking = other.bgmCooking;
        if (bgmDungeon == null) bgmDungeon = other.bgmDungeon;
        if (bgmCombat == null) bgmCombat = other.bgmCombat;
        if (bgmBoss == null) bgmBoss = other.bgmBoss;
        if (bgmCamp == null) bgmCamp = other.bgmCamp;
        if (bgmMerchant == null) bgmMerchant = other.bgmMerchant;
        if (meVictory == null) meVictory = other.meVictory;
        if (meDefeat == null) meDefeat = other.meDefeat;
        if (meNewDay == null) meNewDay = other.meNewDay;
        if (sfxChestReward == null) sfxChestReward = other.sfxChestReward;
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
        string sceneName = scene.name;
        if (sceneName == "MainMenu" || sceneName.Contains("Menu") || sceneName.Contains("Title"))
        {
            PlayMainMenuMusic();
        }
        else if (sceneName == "Base" || sceneName.Contains("Base"))
        {
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen)
            {
                PlayMainMenuMusic();
            }
            else
            {
                PlayFarmMusic();
            }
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
        if (bgmSourceA == null || bgmSourceB == null) InitializeAudioSources();
        if (currentBGMClip == clip && IsPlaying()) return; // Already playing this track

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
        float timer = 0f;

        if (duration <= 0.05f)
        {
            activeSource.volume = 0f;
            activeSource.Stop();
            targetSource.volume = masterVolume * bgmVolume;
        }
        else
        {
            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(timer / duration);
                float liveTargetMax = masterVolume * bgmVolume;

                activeSource.volume = Mathf.Lerp(startActiveVol, 0f, progress);
                targetSource.volume = Mathf.Lerp(0f, liveTargetMax, progress);

                yield return null;
            }

            activeSource.volume = 0f;
            activeSource.Stop();
            targetSource.volume = masterVolume * bgmVolume;
        }

        isUsingSourceA = !isUsingSourceA;
        crossfadeCoroutine = null;
    }

    public void StopMusic(float fadeDuration = 0.8f)
    {
        currentBGMClip = null;
        if (bgmSourceA == null || bgmSourceB == null) return;
        if (crossfadeCoroutine != null)
        {
            StopCoroutine(crossfadeCoroutine);
            crossfadeCoroutine = null;
        }
        if (fadeOutCoroutine != null)
        {
            StopCoroutine(fadeOutCoroutine);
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

    #region SFX & Jingle Methods
    private Coroutine jingleCoroutine;
    private System.Action pendingJingleCallback;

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

        // If this exact jingle is already playing, preserve any new completion callback without stuttering
        if (jingleSource != null && jingleSource.isPlaying && jingleSource.clip == clip)
        {
            if (onComplete != null) pendingJingleCallback += onComplete;
            return;
        }

        if (jingleSource == null)
        {
            jingleSource = gameObject.AddComponent<AudioSource>();
            jingleSource.loop = false;
            jingleSource.playOnAwake = false;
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

        var completedCallback = pendingJingleCallback;
        pendingJingleCallback = null;
        completedCallback?.Invoke();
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
        if (crossfadeCoroutine == null && fadeOutCoroutine == null)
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
