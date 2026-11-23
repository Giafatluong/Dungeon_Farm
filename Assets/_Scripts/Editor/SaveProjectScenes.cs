#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SaveProjectScenes
{
    [MenuItem("Tools/Save All Project Scenes")]
    public static void SaveAll()
    {
        string[] scenePaths = new string[]
        {
            "Assets/_Scenes/Base.unity",
            "Assets/_Scenes/Dungeon.unity"
        };

        foreach (string path in scenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene);
                Debug.Log($"[SaveProjectScenes] Saved scene: {path} (Success: {saved})");
            }
            else
            {
                Debug.LogWarning($"[SaveProjectScenes] Could not open scene: {path}");
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[SaveProjectScenes] AssetDatabase.SaveAssets() completed successfully.");
    }
}
#endif
