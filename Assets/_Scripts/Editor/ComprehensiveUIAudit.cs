using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class ComprehensiveUIAudit
{
    private static int issueCount = 0;
    private static int fixedCount = 0;

    [MenuItem("Tools/Run Comprehensive UI Audit and Fix")]
    public static void RunAudit()
    {
        issueCount = 0;
        fixedCount = 0;
        Debug.Log("=================================================================");
        Debug.Log("[ComprehensiveUIAudit] STARTING FULL UI AUDIT ACROSS ALL SCENES & PREFABS");
        Debug.Log("=================================================================");

        // 1. Audit Base.unity
        AuditAndFixScene("Assets/_Scenes/Base.unity");

        // 2. Audit Dungeon.unity
        AuditAndFixScene("Assets/_Scenes/Dungeon.unity");

        // 3. Audit UI Prefabs in Assets/_Assets/_Prefabs
        AuditAndFixPrefabs();

        AssetDatabase.SaveAssets();

        Debug.Log("=================================================================");
        Debug.Log($"[ComprehensiveUIAudit] AUDIT COMPLETE! Total Issues Found: {issueCount}, Total Fixed: {fixedCount}");
        Debug.Log("=================================================================");
    }

    private static void AuditAndFixScene(string scenePath)
    {
        Debug.Log($"[ComprehensiveUIAudit] Auditing Scene: {scenePath}");
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        bool modified = false;

        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            if (canvas == null) continue;
            AuditHierarchy(canvas.transform, ref modified);
        }

        if (modified)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[ComprehensiveUIAudit] Saved changes to scene {scenePath}");
        }
    }

    private static void AuditAndFixPrefabs()
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new string[] { "Assets/_Assets/_Prefabs" });
        Debug.Log($"[ComprehensiveUIAudit] Auditing {prefabGuids.Length} prefabs in Assets/_Assets/_Prefabs...");

        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(path);
            if (prefabRoot == null) continue;

            bool modified = false;
            AuditHierarchy(prefabRoot.transform, ref modified);

            if (modified)
            {
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                Debug.Log($"[ComprehensiveUIAudit] Saved fixed prefab: {path}");
            }
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    private static void AuditHierarchy(Transform root, ref bool modified)
    {
        // 1. Check Full-Screen Overlay / Dimmer / Backdrop objects
        RectTransform rt = root as RectTransform;
        if (rt != null)
        {
            // If it's a full-screen canvas-stretching object with children
            bool isFullScreen = (rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one);
            if (isFullScreen && rt.childCount > 0 && rt.parent != null && rt.parent.GetComponent<Canvas>() != null)
            {
                // Check if this full-screen container has an Image with a decorative panel/frame sprite
                Image img = rt.GetComponent<Image>();
                if (img != null && img.sprite != null)
                {
                    string sName = img.sprite.name.ToLower();
                    // If sprite is a panel, frame, border, wood, sliced box
                    if (sName.Contains("panel") || sName.Contains("frame") || sName.Contains("wood") || sName.Contains("border") || sName.Contains("modal") || sName.Contains("window"))
                    {
                        issueCount++;
                        Debug.LogWarning($"[ComprehensiveUIAudit] DETECTED ACCIDENTAL DECORATIVE PANEL ON FULL-SCREEN OVERLAY: '{rt.name}' (Sprite: {img.sprite.name}). Resetting to clean 65% dark backdrop.");
                        img.sprite = null;
                        img.color = new Color(0f, 0f, 0f, 0.65f);
                        img.type = Image.Type.Simple;
                        EditorUtility.SetDirty(img);
                        EditorUtility.SetDirty(rt.gameObject);
                        modified = true;
                        fixedCount++;
                    }
                }
            }
        }

        // 2. Check Image 9-slice configuration
        Image selfImg = root.GetComponent<Image>();
        if (selfImg != null && selfImg.sprite != null)
        {
            // If sprite has 9-slice borders (> 0), ensure Image.type is Sliced
            Vector4 borders = selfImg.sprite.border;
            bool hasBorder = (borders.x > 0 || borders.y > 0 || borders.z > 0 || borders.w > 0);
            if (hasBorder && selfImg.type == Image.Type.Simple)
            {
                issueCount++;
                Debug.LogWarning($"[ComprehensiveUIAudit] Image on '{root.name}' has 9-slice sprite '{selfImg.sprite.name}' but type is Simple (distorted corners). Setting type to Sliced.");
                selfImg.type = Image.Type.Sliced;
                EditorUtility.SetDirty(selfImg);
                modified = true;
                fixedCount++;
            }
        }

        // 3. Check TextMeshPro font & characters
        TextMeshProUGUI tmp = root.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
        {
            if (tmp.font == null)
            {
                issueCount++;
                Debug.LogWarning($"[ComprehensiveUIAudit] Missing font on TextMeshProUGUI: '{root.name}'. Assigning LiberationSans SDF.");
                TMP_FontAsset defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                if (defaultFont != null)
                {
                    tmp.font = defaultFont;
                    EditorUtility.SetDirty(tmp);
                    modified = true;
                    fixedCount++;
                }
            }

            // Check for raw rogue emojis in text
            if (!string.IsNullOrEmpty(tmp.text))
            {
                string original = tmp.text;
                string cleaned = original.Replace("\u25B6\u25B6\u25B6", ">>>").Replace("\u25B6\u25B6", ">>").Replace("\u25B6", ">");
                cleaned = Regex.Replace(cleaned, @"[\uD800-\uDBFF][\uDC00-\uDFFF]|[\u2190-\u2BFF\uFE0F\u200D]", "").Trim();
                if (cleaned != original)
                {
                    issueCount++;
                    Debug.LogWarning($"[ComprehensiveUIAudit] Cleaned rogue emoji from TextMeshProUGUI on '{root.name}': was '{original}' -> now '{cleaned}'");
                    tmp.text = cleaned;
                    EditorUtility.SetDirty(tmp);
                    modified = true;
                    fixedCount++;
                }
            }
        }

        // Recurse into children
        for (int i = 0; i < root.childCount; i++)
        {
            AuditHierarchy(root.GetChild(i), ref modified);
        }
    }
}
