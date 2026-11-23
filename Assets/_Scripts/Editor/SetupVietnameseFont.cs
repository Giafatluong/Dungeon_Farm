using UnityEngine;
using UnityEditor;
using TMPro;
using System.Collections.Generic;
using System.IO;

public static class SetupVietnameseFont
{
    private const string FONT_SOURCE_PATH = "Assets/TextMesh Pro/Fonts/Arial.ttf";
    private const string FONT_ASSET_DIR = "Assets/TextMesh Pro/Resources/Fonts & Materials";
    private const string FONT_ASSET_PATH = FONT_ASSET_DIR + "/Arial SDF.asset";
    private const string LIB_SDF_PATH = FONT_ASSET_DIR + "/LiberationSans SDF.asset";
    private const string LIB_FALLBACK_PATH = FONT_ASSET_DIR + "/LiberationSans SDF - Fallback.asset";
    private const string TMP_SETTINGS_PATH = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

    [MenuItem("Tools/Setup Vietnamese Font")]
    public static void RunSetup()
    {
        Debug.Log("[SetupVietnameseFont] Starting Vietnamese Font Setup...");

        // 1. Check if Arial.ttf exists in project
        if (!File.Exists(FONT_SOURCE_PATH))
        {
            string winFont = @"C:\Windows\Fonts\arial.ttf";
            if (File.Exists(winFont))
            {
                File.Copy(winFont, FONT_SOURCE_PATH, true);
                Debug.Log($"[SetupVietnameseFont] Copied {winFont} to {FONT_SOURCE_PATH}");
            }
            else
            {
                Debug.LogError($"[SetupVietnameseFont] Windows Arial font not found at {winFont}!");
                return;
            }
        }

        AssetDatabase.ImportAsset(FONT_SOURCE_PATH, ImportAssetOptions.ForceUpdate);
        Font arialFont = AssetDatabase.LoadAssetAtPath<Font>(FONT_SOURCE_PATH);
        if (arialFont == null)
        {
            Debug.LogError($"[SetupVietnameseFont] Failed to load Font at {FONT_SOURCE_PATH}!");
            return;
        }

        // 2. Create or Load Arial SDF TMP_FontAsset
        TMP_FontAsset arialSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_ASSET_PATH);
        if (arialSdf == null)
        {
            Debug.Log($"[SetupVietnameseFont] Creating dynamic Arial SDF at {FONT_ASSET_PATH}...");
            arialSdf = TMP_FontAsset.CreateFontAsset(
                arialFont,
                90,
                9,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic
            );
            arialSdf.name = "Arial SDF";

            // Save subassets
            AssetDatabase.CreateAsset(arialSdf, FONT_ASSET_PATH);
            if (arialSdf.material != null)
            {
                arialSdf.material.name = "Arial SDF Material";
                AssetDatabase.AddObjectToAsset(arialSdf.material, arialSdf);
            }
            if (arialSdf.atlasTextures != null)
            {
                for (int i = 0; i < arialSdf.atlasTextures.Length; i++)
                {
                    if (arialSdf.atlasTextures[i] != null)
                    {
                        arialSdf.atlasTextures[i].name = $"Arial SDF Atlas {i}";
                        AssetDatabase.AddObjectToAsset(arialSdf.atlasTextures[i], arialSdf);
                    }
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[SetupVietnameseFont] Created dynamic Arial SDF successfully.");
        }
        else
        {
            Debug.Log($"[SetupVietnameseFont] Existing Arial SDF found.");
        }

        // Ensure dynamic mode
        if (arialSdf.atlasPopulationMode != AtlasPopulationMode.Dynamic)
        {
            arialSdf.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            EditorUtility.SetDirty(arialSdf);
        }

        // 3. Add to LiberationSans SDF fallback list
        TMP_FontAsset libSans = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LIB_SDF_PATH);
        if (libSans != null)
        {
            if (libSans.fallbackFontAssetTable == null)
                libSans.fallbackFontAssetTable = new List<TMP_FontAsset>();

            if (!libSans.fallbackFontAssetTable.Contains(arialSdf))
            {
                libSans.fallbackFontAssetTable.Insert(0, arialSdf);
                EditorUtility.SetDirty(libSans);
                Debug.Log("[SetupVietnameseFont] Added Arial SDF to LiberationSans SDF fallback table.");
            }
        }

        // 4. Add to LiberationSans SDF - Fallback list
        TMP_FontAsset libSansFallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LIB_FALLBACK_PATH);
        if (libSansFallback != null)
        {
            if (libSansFallback.fallbackFontAssetTable == null)
                libSansFallback.fallbackFontAssetTable = new List<TMP_FontAsset>();

            if (!libSansFallback.fallbackFontAssetTable.Contains(arialSdf))
            {
                libSansFallback.fallbackFontAssetTable.Insert(0, arialSdf);
                EditorUtility.SetDirty(libSansFallback);
                Debug.Log("[SetupVietnameseFont] Added Arial SDF to LiberationSans SDF - Fallback table.");
            }
        }

        // 5. Update TMP Settings asset
        TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TMP_SETTINGS_PATH);
        if (settings != null)
        {
            SerializedObject so = new SerializedObject(settings);
            SerializedProperty fallbacksProp = so.FindProperty("m_fallbackFontAssets");
            if (fallbacksProp != null)
            {
                bool exists = false;
                for (int i = 0; i < fallbacksProp.arraySize; i++)
                {
                    SerializedProperty elem = fallbacksProp.GetArrayElementAtIndex(i);
                    if (elem.objectReferenceValue == arialSdf)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    fallbacksProp.InsertArrayElementAtIndex(0);
                    fallbacksProp.GetArrayElementAtIndex(0).objectReferenceValue = arialSdf;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(settings);
                    Debug.Log("[SetupVietnameseFont] Added Arial SDF to TMP Settings fallback list.");
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 6. Verification: Test Vietnamese Characters
        string testVietnamese = "Chào mừng bạn đến với nông trại! Nấu ăn sôi sùng sục, phước lành, chiến đấu dũng cảm, vũ khí sắc bén, áo giáp kiên cố.";
        bool allFound = true;
        foreach (char c in testVietnamese)
        {
            if (c == ' ') continue;
            bool found = arialSdf.HasCharacter(c, true, true);
            if (!found)
            {
                Debug.LogWarning($"[SetupVietnameseFont] Glyph missing for '{c}' (U+{(int)c:X4})");
                allFound = false;
            }
        }

        if (allFound)
        {
            Debug.Log($"[SetupVietnameseFont] VERIFICATION SUCCESS: All Vietnamese characters successfully rasterized into Arial SDF!");
        }
        else
        {
            Debug.LogError("[SetupVietnameseFont] Some Vietnamese characters could not be found!");
        }

        Debug.Log("[SetupVietnameseFont] Setup completed successfully!");
    }
}
