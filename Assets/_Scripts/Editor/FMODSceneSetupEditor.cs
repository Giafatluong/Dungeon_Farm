#if UNITY_EDITOR
using System.IO;
using FMODUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FMODSceneSetupEditor
{
    private static readonly string[] ScenePaths =
    {
        "Assets/_Scenes/Base.unity",
        "Assets/_Scenes/Dungeon.unity"
    };

    [MenuItem("Tools/FMOD/Apply FMOD Setup To Scenes (Base & Dungeon)")]
    public static void ApplyFMODSetupToScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        string originalScenePath = SceneManager.GetActiveScene().path;
        int updatedScenes = 0;

        foreach (string scenePath in ScenePaths)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[FMODSceneSetup] Scene not found: {scenePath}");
                continue;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            bool modified = false;

            // Replace legacy AudioListener components with FMOD StudioListener on Main Camera
            AudioListener[] legacyListeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (AudioListener listener in legacyListeners)
            {
                if (listener == null) continue;
                GameObject go = listener.gameObject;
                Object.DestroyImmediate(listener, true);
                if (!go.TryGetComponent<StudioListener>(out _))
                {
                    go.AddComponent<StudioListener>();
                }
                modified = true;
            }

            Camera mainCam = Camera.main;
            if (mainCam != null && !mainCam.TryGetComponent<StudioListener>(out _))
            {
                mainCam.gameObject.AddComponent<StudioListener>();
                modified = true;
            }

            // Remove legacy AudioSource components from AudioManager GameObjects
            AudioManager[] managers = Object.FindObjectsByType<AudioManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (AudioManager manager in managers)
            {
                if (manager == null) continue;
                AudioSource[] sources = manager.GetComponents<AudioSource>();
                foreach (AudioSource src in sources)
                {
                    if (src != null)
                    {
                        Object.DestroyImmediate(src, true);
                        modified = true;
                    }
                }
            }

            if (modified)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                updatedScenes++;
                Debug.Log($"[FMODSceneSetup] Updated and saved: {scenePath}");
            }
            else
            {
                Debug.Log($"[FMODSceneSetup] Already clean: {scenePath}");
            }
        }

        EventManager.RefreshBanks();

        if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
        {
            EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
        }

        Debug.Log($"[FMODSceneSetup] Done. Updated {updatedScenes} scene(s) and refreshed FMOD banks.");
    }

    private static readonly string[] RequiredEvents =
    {
        "event:/BGM/MainMenu", "event:/BGM/Farm", "event:/BGM/Cooking", "event:/BGM/Dungeon",
        "event:/BGM/Combat", "event:/BGM/Boss", "event:/BGM/Camp", "event:/BGM/Merchant",
        "event:/ME/Victory", "event:/ME/Defeat", "event:/ME/NewDay",
        "event:/SFX/UI_Click", "event:/SFX/UI_Hover", "event:/SFX/Dialogue_Blip",
        "event:/SFX/Attack_Slash", "event:/SFX/Attack_Crit", "event:/SFX/Player_Hurt",
        "event:/SFX/Enemy_Hurt", "event:/SFX/Enemy_Death", "event:/SFX/Defend",
        "event:/SFX/Eat_Heal", "event:/SFX/Farm_Plant", "event:/SFX/Farm_Harvest",
        "event:/SFX/Chest_Open", "event:/SFX/Chest_Close", "event:/SFX/Chest_Reward",
        "event:/SFX/Cook_Start", "event:/SFX/Cook_Complete", "event:/SFX/Coin_Trade",
        "event:/SFX/Pickup", "event:/SFX/Projectile_Shoot", "event:/SFX/Buff",
        "event:/SFX/Debuff", "event:/SFX/Camp_Rest", "event:/SFX/Footstep"
    };

    private static readonly string[] RequiredBankFiles =
    {
        "Master.bank", "Master.strings.bank", "BGM.bank", "SFX.bank"
    };

    [MenuItem("Tools/FMOD/Verify FMOD Audio Health")]
    public static void VerifyFMODAudioHealth()
    {
        EditorUtils.ValidateSource(out bool sourceValid, out string reason);
        if (!sourceValid)
        {
            Debug.LogError($"[FMODHealth] Source validation failed: {reason}");
        }

        EventManager.RefreshBanks();

        int missingBanks = 0;
        foreach (string bankFile in RequiredBankFiles)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, bankFile);
            if (!File.Exists(fullPath))
            {
                missingBanks++;
                Debug.LogError($"[FMODHealth] Missing StreamingAssets bank: {fullPath}");
            }
        }

        int resolvedEvents = 0;
        foreach (string eventPath in RequiredEvents)
        {
            if (EventManager.EventFromPath(eventPath) != null)
            {
                resolvedEvents++;
            }
            else
            {
                Debug.LogError($"[FMODHealth] Missing FMOD event in bank cache: {eventPath}");
            }
        }

        if (sourceValid && missingBanks == 0 && resolvedEvents == RequiredEvents.Length)
        {
            Debug.Log($"[FMODHealth] PASS: Source valid, {RequiredBankFiles.Length}/{RequiredBankFiles.Length} StreamingAssets banks present, {resolvedEvents}/{RequiredEvents.Length} events resolved.");
        }
        else
        {
            Debug.LogWarning($"[FMODHealth] INCOMPLETE: sourceValid={sourceValid}, missingBanks={missingBanks}, events={resolvedEvents}/{RequiredEvents.Length}.");
        }
    }
}
#endif
