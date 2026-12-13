using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    private static SceneTransitionManager _instance;
    private static bool _isQuitting = false;
    public static SceneTransitionManager Instance
    {
        get
        {
            if (_isQuitting) return null;
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<SceneTransitionManager>();
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("SceneTransitionManager");
                    _instance = go.AddComponent<SceneTransitionManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
        private set => _instance = value;
    }

    public static bool SpawnAtDungeonEntranceOnBaseLoad = false;
    private string previousSceneName;

    public static void ResetForNewGame()
    {
        SpawnAtDungeonEntranceOnBaseLoad = false;
        if (_instance != null)
        {
            _instance.previousSceneName = null;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _isQuitting = false;
        SpawnAtDungeonEntranceOnBaseLoad = false;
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
        previousSceneName = SceneManager.GetActiveScene().name;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;

        // Clean up UI caches and ensure no stale modal windows or tooltips persist across scenes
        UIEscapeManager.ResetSceneCache();
        UIEscapeManager.CloseAllModals(includeInventory: true);
        ItemTooltipUI.Instance?.Hide(immediate: true);

        if (DayTransitionUI.Instance != null)
        {
            DayTransitionUI.Instance.ResetToHiddenState();
        }

        if (scene.name == "Base")
        {
            // Fail-safe: If returning to Base while run was still marked active (e.g. abrupt exit/reload), clean it up
            if (ProgressionManager.Instance != null && ProgressionManager.Instance.runActive)
            {
                ProgressionManager.Instance.runActive = false;
                ProgressionManager.Instance.ClearRunBlessing();
                DungeonSummaryUI.AdvanceDayOnReturnStatic();
            }
            PlayerPrefs.DeleteKey(GameSaveManager.ActiveDungeonFloorKey);

            bool cameFromDungeon = SpawnAtDungeonEntranceOnBaseLoad 
                                || (previousSceneName != null && previousSceneName.Equals("Dungeon", System.StringComparison.OrdinalIgnoreCase));

            if (cameFromDungeon)
            {
                SpawnAtDungeonEntranceOnBaseLoad = true;
                PositionPlayerAtDungeonEntrance();
                StartCoroutine(EnsurePlayerAtDungeonEntranceRoutine());
            }
            else
            {
                GameSaveManager.RestorePlayerPosition();
                StartCoroutine(EnsureSavedPlayerPositionRoutine());
            }
        }

        previousSceneName = scene.name;
    }

    /// <summary>
    /// Positions the player and camera right outside the Dungeon Entrance portal facing towards the farm.
    /// </summary>
    public static void PositionPlayerAtDungeonEntrance()
    {
        DungeonEntrance entrance = DungeonEntrance.Instance != null ? DungeonEntrance.Instance : Object.FindFirstObjectByType<DungeonEntrance>();
        Vector3 spawnPos = entrance != null ? (entrance.transform.position + new Vector3(-1.6f, 0f, 0f)) : new Vector3(38.9f, -6.3f, 0f);

        GameObject player = null;
        if (PlayerMovement.Instance != null) player = PlayerMovement.Instance.gameObject;
        if (player == null && PlayerStats.Instance != null) player = PlayerStats.Instance.gameObject;
        if (player == null) player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            player.transform.position = spawnPos;
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = spawnPos;
                rb.linearVelocity = Vector2.zero;
            }

            Animator anim = player.GetComponent<Animator>();
            if (anim != null)
            {
                anim.SetFloat("LastHorizontal", -1f);
                anim.SetFloat("LastVertical", 0f);
            }
        }

        // Instantly position Camera at the dungeon entrance so there is no visual jump from the house
        CameraController cam = Object.FindFirstObjectByType<CameraController>();
        if (cam != null)
        {
            float targetZ = !Mathf.Approximately(cam.offset.z, 0f) ? cam.offset.z : -10f;
            cam.transform.position = new Vector3(spawnPos.x + cam.offset.x, spawnPos.y + cam.offset.y, targetZ);
        }
    }

    private System.Collections.IEnumerator EnsurePlayerAtDungeonEntranceRoutine()
    {
        yield return null;
        try
        {
            PositionPlayerAtDungeonEntrance();
        }
        finally
        {
            SpawnAtDungeonEntranceOnBaseLoad = false;
        }
    }

    private System.Collections.IEnumerator EnsureSavedPlayerPositionRoutine()
    {
        yield return null;
        if (!SpawnAtDungeonEntranceOnBaseLoad)
        {
            GameSaveManager.RestorePlayerPosition();
        }
    }

    private void OnApplicationQuit()
    {
        _isQuitting = true;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (_instance == this)
        {
            _instance = null;
        }
    }

    public void LoadDungeon(int floor = -1)
    {
        Time.timeScale = 1f;
        DayTransitionUI.Instance?.ResetToHiddenState();

        int targetFloor = floor >= 0 ? floor : (ProgressionManager.Instance != null ? ProgressionManager.Instance.currentFloor : 1);

        System.Action onBeforeLoad = () =>
        {
            GameSaveManager.SaveAll("LoadDungeon");

            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.StartRun(targetFloor);
            }
            PlayerPrefs.SetInt(GameSaveManager.ActiveDungeonFloorKey, targetFloor);
            PlayerPrefs.Save();
        };

        System.Action onAfterLoad = () =>
        {
            if (DungeonBackgroundController.Instance != null)
            {
                DungeonBackgroundController.Instance.SetFloorTheme(targetFloor);
            }
        };

        LoadingScreenUI loading = LoadingScreenUI.EnsureInstance();
        if (loading != null)
        {
            loading.LoadScene("Dungeon", targetFloor: targetFloor, onBeforeLoad: onBeforeLoad, onAfterLoad: onAfterLoad);
        }
        else
        {
            onBeforeLoad();
            void HandleLoaded(Scene scene, LoadSceneMode mode)
            {
                SceneManager.sceneLoaded -= HandleLoaded;
                onAfterLoad?.Invoke();
            }
            SceneManager.sceneLoaded += HandleLoaded;
            SceneManager.LoadScene("Dungeon");
        }
    }

    public void LoadBase()
    {
        Time.timeScale = 1f;
        DayTransitionUI.Instance?.ResetToHiddenState();

        System.Action onBeforeLoad = () =>
        {
            // Mark that next Base scene load should spawn player at Dungeon Entrance
            SpawnAtDungeonEntranceOnBaseLoad = true;

            // When player leaves Dungeon for Base, all buffs (turn, combat, floor) are cleared:
            PlayerStats.Instance?.ClearTemporaryBuffs();

            // If exiting to Base while expedition is active (day hasn't advanced), automatically advance 1 day:
            if (ProgressionManager.Instance != null && ProgressionManager.Instance.runActive)
            {
                ProgressionManager.Instance.runActive = false;
                ProgressionManager.Instance.ClearRunBlessing();
                DungeonSummaryUI.AdvanceDayOnReturnStatic();
            }
            PlayerPrefs.DeleteKey(GameSaveManager.ActiveDungeonFloorKey);

            GameSaveManager.SaveAll("LoadBase");
        };

        LoadingScreenUI loading = LoadingScreenUI.EnsureInstance();
        if (loading != null)
        {
            loading.LoadScene(
                "Base",
                targetFloor: -1,
                onBeforeLoad: onBeforeLoad,
                onAfterLoad: () =>
                {
                    PositionPlayerAtDungeonEntrance();
                }
            );
        }
        else
        {
            onBeforeLoad();
            void HandleLoaded(Scene scene, LoadSceneMode mode)
            {
                SceneManager.sceneLoaded -= HandleLoaded;
                PositionPlayerAtDungeonEntrance();
            }
            SceneManager.sceneLoaded += HandleLoaded;
            SceneManager.LoadScene("Base");
        }
    }

    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
            return;

        Time.timeScale = 1f;
        DayTransitionUI.Instance?.ResetToHiddenState();

        System.Action onBeforeLoad = () =>
        {
            GameSaveManager.SaveAll("LoadScene_" + sceneName);
        };

        LoadingScreenUI loading = LoadingScreenUI.EnsureInstance();
        if (loading != null)
        {
            loading.LoadScene(sceneName, targetFloor: -1, onBeforeLoad: onBeforeLoad);
        }
        else
        {
            onBeforeLoad();
            SceneManager.LoadScene(sceneName);
        }
    }
}