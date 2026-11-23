using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;

public static class FixOverlayPanels
{
    [MenuItem("Tools/Fix Overlay Panels")]
    public static void RunFix()
    {
        Debug.Log("[FixOverlayPanels] Starting Fix Overlay Panels in Dungeon scene...");

        string dungeonScenePath = "Assets/_Scenes/Dungeon.unity";
        var scene = EditorSceneManager.OpenScene(dungeonScenePath, OpenSceneMode.Single);

        string[] overlayNames = new string[]
        {
            "RewardPanel",
            "VictoryPanel",
            "DefeatPanel",
            "DungeonSummaryPanel"
        };

        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int fixedCount = 0;

        foreach (Canvas canvas in canvases)
        {
            if (canvas.name != "CombatCanvas") continue;

            for (int i = 0; i < canvas.transform.childCount; i++)
            {
                Transform child = canvas.transform.GetChild(i);
                bool isOverlay = false;
                foreach (string name in overlayNames)
                {
                    if (child.name == name)
                    {
                        isOverlay = true;
                        break;
                    }
                }

                if (isOverlay)
                {
                    // Check if it's full-screen overlay
                    RectTransform rt = child as RectTransform;
                    if (rt != null && rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one)
                    {
                        Image img = child.GetComponent<Image>();
                        if (img != null)
                        {
                            img.sprite = null;
                            img.color = new Color(0f, 0f, 0f, 0.65f);
                            img.type = Image.Type.Simple;
                            EditorUtility.SetDirty(img);
                            EditorUtility.SetDirty(child.gameObject);
                            fixedCount++;
                            Debug.Log($"[FixOverlayPanels] Reset overlay background on '{child.name}' (ID: {child.gameObject.GetInstanceID()}) to 65% dark dim overlay.");
                        }
                    }
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"[FixOverlayPanels] Done! Fixed {fixedCount} overlay panels.");
    }
}
