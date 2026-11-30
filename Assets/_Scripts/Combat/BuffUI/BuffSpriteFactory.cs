using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Buff/Debuff Icons asset provider.
/// Loads custom imported Figma/art assets from Resources/BuffIcons/<key>.
/// </summary>
public static class BuffSpriteFactory
{
    private static readonly Dictionary<string, Sprite> _cache = new(System.StringComparer.OrdinalIgnoreCase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _cache.Clear();
    }

    public static Sprite GetSprite(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;

        if (_cache.TryGetValue(key, out Sprite cached) && cached != null)
        {
            return cached;
        }

        Sprite custom = Resources.Load<Sprite>($"BuffIcons/{key}");
        if (custom != null)
        {
            _cache[key] = custom;
            return custom;
        }

#if UNITY_EDITOR
        string pngPath = System.IO.Path.Combine(Application.dataPath, $"Resources/BuffIcons/{key}.png");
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
#endif

        return null;
    }
}
