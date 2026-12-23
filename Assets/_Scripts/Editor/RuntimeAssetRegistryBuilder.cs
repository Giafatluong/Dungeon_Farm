#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Populates Assets/Resources/RuntimeAssetRegistry.asset automatically before every build
/// (and via Tools > Sync Standalone Asset Registry) so standalone builds include all
/// ScriptableObjects, prefabs, and runtime sprites without changing project folder layout.
/// </summary>
public class RuntimeAssetRegistryBuilder : IPreprocessBuildWithReport
{
    public const string RegistryAssetPath = "Assets/Resources/RuntimeAssetRegistry.asset";

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        RebuildRegistry();
    }

    [MenuItem("Tools/Sync Standalone Asset Registry")]
    public static void RebuildRegistry()
    {
        string dir = Path.GetDirectoryName(RegistryAssetPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        RuntimeAssetRegistry registry = AssetDatabase.LoadAssetAtPath<RuntimeAssetRegistry>(RegistryAssetPath);
        if (registry == null)
        {
            registry = ScriptableObject.CreateInstance<RuntimeAssetRegistry>();
            AssetDatabase.CreateAsset(registry, RegistryAssetPath);
        }

        string[] soFolder = new[] { "Assets/_Assets/ScriptableObjects" };
        registry.items = LoadAllByType<ItemData>(soFolder);
        registry.crops = LoadAllByType<CropData>(soFolder);
        registry.recipes = LoadAllByType<RecipeData>(soFolder);
        registry.floors = LoadAllByType<FloorData>(soFolder);
        registry.statEffects = LoadAllByType<StatEffectData>(soFolder);
        registry.containers = LoadAllByType<ItemContainer>(soFolder);
        registry.offerings = LoadAllByType<Offering>(soFolder);
        registry.craftingRecipes = LoadAllByType<CraftingRecipeData>(soFolder);

        registry.healthBarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/HealthBar.prefab");
        registry.slotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/inventorySlot.prefab");
        registry.chestCanvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/ChestCanvas.prefab");
        registry.itemTooltipPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/UI/ItemTooltipCanvas.prefab");
        registry.lootUIPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/UI/LootUI.prefab");
        registry.damageNormalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/Damage/normalDame.prefab");
        registry.damageCritPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/Damage/heavyDamege.prefab");
        registry.damageHealPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/Damage/heal.prefab");
        registry.damageTextPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/Damage/text.prefab");
        registry.tutorialFloorData = AssetDatabase.LoadAssetAtPath<FloorData>("Assets/_Assets/ScriptableObjects/Floor/TutorialFloor/Floor_00_Tutorial.asset");
        registry.tutorialCarrotSoup = AssetDatabase.LoadAssetAtPath<FoodData>("Assets/_Assets/ScriptableObjects/Food/Data/Combo/Carrot soup.asset");
        registry.dungeonMapLayouts = LoadAllPrefabsInFolder("Assets/_Assets/_Prefabs/DungeonMaps");
        registry.orePrefabs = LoadAllPrefabsInFolder("Assets/_Assets/_Prefabs/Resources");
        registry.enemyPrefabs = LoadAllPrefabsInFolder("Assets/_Assets/_Prefabs/Enemy");

        registry.p1VfxSprites = LoadSpritesWithPrefix("Assets/Fantasy Adventure Pack/Sprites/Player Sprites/Player1/P1_VFX.png", "P1_VFX_");
        registry.p2VfxSprites = LoadSpritesWithPrefix("Assets/Fantasy Adventure Pack/Sprites/Player Sprites/Player2/P2_VFX.png", "P2_VFX_");
        registry.p3VfxSprites = LoadSpritesWithPrefix("Assets/Fantasy Adventure Pack/Sprites/Player Sprites/Player3/P3_VFX.png", "P3_VFX_");
        registry.leafSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Oak_Leaf_Particle.png");
        registry.enemyProjectileSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Fantasy Adventure Pack/Sprites/Proyectiles & Icons/RE_Projectile.png");

        registry.playerAttackSprites = LoadSpritesWithPrefix("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Player/Player_Attack_NoWeapon.png", "");
        registry.playerWeaponSprites = LoadSpritesWithPrefix("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Player/Player_Attack_OnlyWeapon.png", "");
        registry.playerActionSprites = LoadSpritesWithPrefix("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Player/Player_Actions.png", "Player_Actions_");
        registry.playerFishingSprites = LoadSpritesWithPrefix("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Player/Player_Fishing.png", "Player_Fishing_");
        registry.farmLandSprites = LoadSpritesWithPrefix("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/FarmLand/FarmLand_Tile.png", "FarmLand_Tile_");
        registry.pathMiddleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Grass/Path_Middle.png");
        registry.kenmiToolSprites = LoadSpritesWithPrefix("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Tool_Icons_Outline.png", "Tool_Icons_Outline_");
        registry.kenmiResourceSprites = LoadSpritesWithPrefix("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Resources_Icons_Outline.png", "Resources_Icons_Outline_");
        registry.kenmiFoodSprites = LoadSpritesWithPrefix("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Icons/Outline/Food_Icons_Outline.png", "Food_Icons_Outline_");

        List<Sprite> treeSprites = new List<Sprite>();
        string[] treeSheets = new[]
        {
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Crops/Fruit_Tree_Stages.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Oak_Tree_Small.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Oak_Tree.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Birch_Tree_Small.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Birch_Tree.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Spruce_Tree_Small.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Trees/Spruce_tree.png"
        };
        for (int i = 0; i < treeSheets.Length; i++)
        {
            UnityEngine.Object[] subs = AssetDatabase.LoadAllAssetRepresentationsAtPath(treeSheets[i]);
            if (subs == null) continue;
            for (int s = 0; s < subs.Length; s++)
            {
                if (subs[s] is Sprite sp && sp != null) treeSprites.Add(sp);
            }
        }
        registry.kenmiTreeSprites = treeSprites.ToArray();

        Sprite[] playerIdleSprites = LoadSpritesWithPrefix("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Player/Player.png", "Player_6");
        registry.playerIdleRightSprite = playerIdleSprites.Length > 0 ? playerIdleSprites[0] : null;

        List<Sprite> extraSprites = new List<Sprite>();
        HashSet<Sprite> seen = new HashSet<Sprite>();

        void AddSpritesInFolders(string[] folders)
        {
            List<string> validFolders = new List<string>();
            for (int f = 0; f < folders.Length; f++)
            {
                if (!string.IsNullOrEmpty(folders[f]) && AssetDatabase.IsValidFolder(folders[f]))
                {
                    validFolders.Add(folders[f]);
                }
            }
            if (validFolders.Count == 0) return;

            string[] guids = AssetDatabase.FindAssets("t:Sprite", validFolders.ToArray());
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                UnityEngine.Object[] sub = AssetDatabase.LoadAllAssetRepresentationsAtPath(path);
                if (sub != null && sub.Length > 0)
                {
                    for (int s = 0; s < sub.Length; s++)
                    {
                        if (sub[s] is Sprite sp && sp != null && seen.Add(sp)) extraSprites.Add(sp);
                    }
                }
                Sprite single = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (single != null && seen.Add(single)) extraSprites.Add(single);
            }
        }

        AddSpritesInFolders(new[]
        {
            "Assets/_Assets/GeneratedSprites/Dungeon",
            "Assets/_Assets/UI_New/02_Production_Ready",
            "Assets/_Assets/Assets",
            "Assets/_Assets/Ui_Inventory",
            "Assets/_Resources/BuffIcons",
            "Assets/Resources/BuffIcons",
            "Assets/Resources/DungeonEvents",
            "Assets/Fantasy Adventure Pack/Sprites/Environment Sprites"
        });

        string[] singleSpriteAssets = new[]
        {
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Buildings/Tent/Tent_Big.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Buildings/Tent/Tent_Small.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cave/Cave_Floor_Middle.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Grass/Grass_1_Middle.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Water/Water_Middle.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Walls/Stone_Floor_1.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Walls/Stone_Floor_2.png"
        };
        for (int i = 0; i < singleSpriteAssets.Length; i++)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(singleSpriteAssets[i]);
            if (sp != null && seen.Add(sp)) extraSprites.Add(sp);
        }

        string[] multiSpriteSheets = new[]
        {
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Objects/Anvil_Anim.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Objects/Chest_Anim.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Objects/Metal_Chest_Anim.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Objects/Golden_Chest_Anim.png",
            "Assets/Cainos/Pixel Art Top Down - Basic/Texture/TX Props.png",
            "Assets/Fantasy Adventure Pack/Sprites/Boss Sprites/Boss_Idle.png",
            "Assets/Fantasy Adventure Pack/Sprites/Boss Sprites/Boss_Roar.png",
            "Assets/Fantasy Adventure Pack/Sprites/Enemy Sprites/Flying Enemy/FE_Idle.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Outdoor decoration/Campfire_Anim.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Outdoor decoration/Torch_Anim.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Outdoor decoration/Cave_Decorations.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cave/Cave_Door.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cave/Cave_Floor_Decoration.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cave/Cave_Walls.png",
            "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Tiles/Cliff/Cave_Entrance.png"
        };
        for (int i = 0; i < multiSpriteSheets.Length; i++)
        {
            UnityEngine.Object[] sub = AssetDatabase.LoadAllAssetRepresentationsAtPath(multiSpriteSheets[i]);
            if (sub == null) continue;
            for (int s = 0; s < sub.Length; s++)
            {
                if (sub[s] is Sprite sp && sp != null && seen.Add(sp)) extraSprites.Add(sp);
            }
        }

        registry.uiAndBackgroundSprites = extraSprites.ToArray();

        EditorUtility.SetDirty(registry);
        AssetDatabase.SaveAssets();
        Debug.Log($"[RuntimeAssetRegistry] Synced standalone registry ({registry.items.Length} items, {registry.crops.Length} crops, {registry.recipes.Length} recipes, {registry.floors.Length} floors, {registry.uiAndBackgroundSprites.Length} UI/env sprites).");
    }

    private static GameObject[] LoadAllPrefabsInFolder(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return Array.Empty<GameObject>();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
        var list = new List<GameObject>(guids.Length);
        var seen = new HashSet<GameObject>();
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null && seen.Add(prefab)) list.Add(prefab);
        }
        return list.ToArray();
    }

    private static T[] LoadAllByType<T>(string[] folders) where T : UnityEngine.Object
    {
        string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", folders);
        List<T> list = new List<T>(guids.Length);
        HashSet<T> seen = new HashSet<T>();
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null && seen.Add(asset))
            {
                list.Add(asset);
            }
        }
        return list.ToArray();
    }

    private static Sprite[] LoadSpritesWithPrefix(string assetPath, string prefix)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        List<Sprite> list = new List<Sprite>();
        if (assets != null)
        {
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite s && s != null && (string.IsNullOrEmpty(prefix) || s.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                {
                    list.Add(s);
                }
            }
        }
        return list.ToArray();
    }
}
#endif
