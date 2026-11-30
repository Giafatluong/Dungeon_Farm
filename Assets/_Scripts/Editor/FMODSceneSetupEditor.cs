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
}
#endif
