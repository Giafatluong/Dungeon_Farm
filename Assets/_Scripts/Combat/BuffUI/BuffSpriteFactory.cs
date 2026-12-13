using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Buff/Debuff Icons asset provider.
/// Loads custom imported Figma/art assets from Resources/BuffIcons/<key>.
/// </summary>
public static class BuffSpriteFactory
{
    private static readonly Dictionary<string, Sprite> _cache = new(System.StringComparer.OrdinalIgnoreCase);
    private static Sprite _proceduralFallbackSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _cache.Clear();
        _proceduralFallbackSprite = null;
    }

    public static Sprite GetSprite(string key)
    {
        if (string.IsNullOrEmpty(key)) return GetProceduralFallback();

        if (_cache.TryGetValue(key, out Sprite cached) && cached != null)
        {
            return cached;
        }

        // 1. Standard Resources folder (Assets/Resources/BuffIcons/<key>)
        Sprite custom = Resources.Load<Sprite>($"BuffIcons/{key}");
        if (custom != null)
        {
            _cache[key] = custom;
            return custom;
        }

        // 2. Standalone RuntimeAssetRegistry manifest
        if (RuntimeAssetRegistry.Instance != null)
        {
            Sprite regSprite = RuntimeAssetRegistry.Instance.FindSprite(key);
            if (regSprite != null)
            {
                _cache[key] = regSprite;
                return regSprite;
            }
        }

#if UNITY_EDITOR
        // 3. Editor direct AssetDatabase lookup (Assets/_Resources/BuffIcons/<key>.png)
        string[] editorPaths =
        {
            $"Assets/_Resources/BuffIcons/{key}.png",
            $"Assets/Resources/BuffIcons/{key}.png"
        };
        for (int i = 0; i < editorPaths.Length; i++)
        {
            Sprite edSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(editorPaths[i]);
            if (edSprite != null)
            {
                _cache[key] = edSprite;
                return edSprite;
            }
        }

        string[] diskFolders = { "_Resources/BuffIcons", "Resources/BuffIcons" };
        for (int i = 0; i < diskFolders.Length; i++)
        {
            string pngPath = System.IO.Path.Combine(Application.dataPath, $"{diskFolders[i]}/{key}.png");
            if (System.IO.File.Exists(pngPath))
            {
                byte[] bytes = System.IO.File.ReadAllBytes(pngPath);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                if (ImageConversion.LoadImage(tex, bytes))
                {
                    tex.name = key;
                    Sprite fallback = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 64f);
                    fallback.name = key;
                    _cache[key] = fallback;
                    return fallback;
                }
                Object.DestroyImmediate(tex);
            }
        }
#endif

        return GetProceduralFallback();
    }

    private static Sprite GetProceduralFallback()
    {
        if (_proceduralFallbackSprite != null) return _proceduralFallbackSprite;

#if UNITY_EDITOR
        Sprite blessingEd = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Resources/BuffIcons/blessing.png");
        if (blessingEd != null)
        {
            _proceduralFallbackSprite = blessingEd;
            return _proceduralFallbackSprite;
        }
#endif
        _proceduralFallbackSprite = DungeonUIAssetHelper.FindSprite("Icon_Blessing_Star")
                                 ?? DungeonUIAssetHelper.FindSprite("blessing");
        return _proceduralFallbackSprite;
    }
}
