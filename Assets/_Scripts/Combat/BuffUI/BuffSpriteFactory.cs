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

        return null;
    }
}
