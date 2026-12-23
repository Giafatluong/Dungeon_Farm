using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Serialized asset manifest stored in Resources/RuntimeAssetRegistry.asset so all
/// ScriptableObjects, prefabs, and runtime sprites referenced via Editor AssetDatabase
/// are included cleanly in standalone builds without modifying existing asset folders.
/// </summary>
public class RuntimeAssetRegistry : ScriptableObject
{
    private static RuntimeAssetRegistry _instance;
    private static bool _hasAttemptedLoad = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        if (_instance != null) _instance._spriteMap = null;
        _instance = null;
        _hasAttemptedLoad = false;
    }

    public static RuntimeAssetRegistry Instance
    {
        get
        {
            if (_hasAttemptedLoad) return _instance;
            _hasAttemptedLoad = true;
            _instance = Resources.Load<RuntimeAssetRegistry>("RuntimeAssetRegistry");
            return _instance;
        }
    }

    [Header("ScriptableObject Data")]
    public ItemData[] items = Array.Empty<ItemData>();
    public CropData[] crops = Array.Empty<CropData>();
    public RecipeData[] recipes = Array.Empty<RecipeData>();
    public FloorData[] floors = Array.Empty<FloorData>();
    public StatEffectData[] statEffects = Array.Empty<StatEffectData>();
    public ItemContainer[] containers = Array.Empty<ItemContainer>();
    public Offering[] offerings = Array.Empty<Offering>();
    public CraftingRecipeData[] craftingRecipes = Array.Empty<CraftingRecipeData>();

    [Header("Prefabs & Special References")]
    public GameObject healthBarPrefab;
    public GameObject slotPrefab;
    public GameObject chestCanvasPrefab;
    public GameObject itemTooltipPrefab;
    public GameObject lootUIPrefab;
    public GameObject damageNormalPrefab;
    public GameObject damageCritPrefab;
    public GameObject damageHealPrefab;
    public GameObject damageTextPrefab;
    public FloorData tutorialFloorData;
    public FoodData tutorialCarrotSoup;
    public GameObject[] dungeonMapLayouts = Array.Empty<GameObject>();
    public GameObject[] orePrefabs = Array.Empty<GameObject>();
    public GameObject[] enemyPrefabs = Array.Empty<GameObject>();

    [Header("Combat & VFX Sprites")]
    public Sprite[] p1VfxSprites = Array.Empty<Sprite>();
    public Sprite[] p2VfxSprites = Array.Empty<Sprite>();
    public Sprite[] p3VfxSprites = Array.Empty<Sprite>();
    public Sprite leafSprite;
    public Sprite enemyProjectileSprite;
    public Sprite[] playerAttackSprites = Array.Empty<Sprite>();
    public Sprite[] playerWeaponSprites = Array.Empty<Sprite>();
    public Sprite playerIdleRightSprite;
    public Sprite[] playerActionSprites = Array.Empty<Sprite>();
    public Sprite[] playerFishingSprites = Array.Empty<Sprite>();

    [Header("UI, Blessing & Background Sprites")]
    public Sprite[] uiAndBackgroundSprites = Array.Empty<Sprite>();

    [Header("Farming & Tool Sprites")]
    public Sprite[] farmLandSprites = Array.Empty<Sprite>();
    public Sprite pathMiddleSprite;
    public Sprite[] kenmiToolSprites = Array.Empty<Sprite>();
    public Sprite[] kenmiResourceSprites = Array.Empty<Sprite>();
    public Sprite[] kenmiFoodSprites = Array.Empty<Sprite>();
    public Sprite[] kenmiTreeSprites = Array.Empty<Sprite>();

    private Dictionary<string, Sprite> _spriteMap;

    /// <summary>
    /// Adds all registered assets assignable to T into the destination set.
    /// </summary>
    public void CollectAssetsOfType<T>(HashSet<T> target) where T : UnityEngine.Object
    {
        if (target == null) return;

        AddArrayOfType(items, target);
        AddArrayOfType(crops, target);
        AddArrayOfType(recipes, target);
        AddArrayOfType(floors, target);
        AddArrayOfType(statEffects, target);
        AddArrayOfType(containers, target);
        AddArrayOfType(offerings, target);
        AddArrayOfType(craftingRecipes, target);

        if (tutorialFloorData is T tf && tf != null) target.Add(tf);
        if (tutorialCarrotSoup is T tcs && tcs != null) target.Add(tcs);
    }

    private static void AddArrayOfType<TSrc, TDst>(TSrc[] source, HashSet<TDst> target)
        where TSrc : UnityEngine.Object
        where TDst : UnityEngine.Object
    {
        if (source == null) return;
        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] is TDst typed && typed != null)
            {
                target.Add(typed);
            }
        }
    }

    public Sprite FindSprite(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;
        EnsureSpriteMap();
        return _spriteMap.TryGetValue(spriteName, out Sprite sprite) ? sprite : null;
    }

    public Sprite[] FindSpritesByPrefix(string prefix)
    {
        if (string.IsNullOrEmpty(prefix)) return Array.Empty<Sprite>();
        EnsureSpriteMap();

        List<Sprite> matches = new List<Sprite>();
        foreach (var kv in _spriteMap)
        {
            if (kv.Value != null && kv.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(kv.Value);
            }
        }
        return matches.ToArray();
    }

    public GameObject FindMapLayoutPrefab(string layoutId)
    {
        if (dungeonMapLayouts == null || string.IsNullOrEmpty(layoutId)) return null;
        for (int i = 0; i < dungeonMapLayouts.Length; i++)
        {
            if (dungeonMapLayouts[i] != null && string.Equals(dungeonMapLayouts[i].name, layoutId, StringComparison.OrdinalIgnoreCase))
                return dungeonMapLayouts[i];
        }
        return null;
    }

    public GameObject FindOrePrefab(string prefabName)
    {
        if (orePrefabs == null || string.IsNullOrEmpty(prefabName)) return null;
        for (int i = 0; i < orePrefabs.Length; i++)
        {
            if (orePrefabs[i] != null && string.Equals(orePrefabs[i].name, prefabName, StringComparison.OrdinalIgnoreCase))
                return orePrefabs[i];
        }
        return null;
    }

    public GameObject FindEnemyPrefab(string prefabName)
    {
        if (enemyPrefabs == null || string.IsNullOrEmpty(prefabName)) return null;
        for (int i = 0; i < enemyPrefabs.Length; i++)
        {
            if (enemyPrefabs[i] != null && string.Equals(enemyPrefabs[i].name, prefabName, StringComparison.OrdinalIgnoreCase))
                return enemyPrefabs[i];
        }
        return null;
    }

    private void EnsureSpriteMap()
    {
        if (_spriteMap != null) return;
        _spriteMap = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

        RegisterSpriteArray(uiAndBackgroundSprites);
        RegisterSprite(leafSprite);
        RegisterSprite(enemyProjectileSprite);
        RegisterSprite(playerIdleRightSprite);
        RegisterSpriteArray(p1VfxSprites);
        RegisterSpriteArray(p2VfxSprites);
        RegisterSpriteArray(p3VfxSprites);
        RegisterSpriteArray(playerAttackSprites);
        RegisterSpriteArray(playerWeaponSprites);
        RegisterSpriteArray(kenmiTreeSprites);
    }

    private void RegisterSprite(Sprite s)
    {
        if (s != null && !string.IsNullOrEmpty(s.name) && !_spriteMap.ContainsKey(s.name))
        {
            _spriteMap[s.name] = s;
        }
    }

    private void RegisterSpriteArray(Sprite[] arr)
    {
        if (arr == null) return;
        for (int i = 0; i < arr.Length; i++)
        {
            RegisterSprite(arr[i]);
        }
    }
}
