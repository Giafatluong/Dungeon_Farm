using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Central helper providing original project pixel-art visual assets and hybrid UI sprites
/// across Base & Dungeon UIs (KitchenUI, StatueUI, MerchantUI, LootUI, CombatUI, etc.).
/// </summary>
public static class DungeonUIAssetHelper
{
    #region Cached Sprites
    private static Sprite _frameSprite;
    private static Sprite _chestSprite;
    private static Sprite _bossSprite;
    private static Sprite _tentSprite;
    private static GameObject _slotPrefab;
    private static readonly Dictionary<string, Sprite> _spriteCache = new(System.StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> _missingSpriteCache = new(System.StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string> s_LegacySpriteAliases = new(System.StringComparer.OrdinalIgnoreCase)
    {
        { "Frame", "UI_Frame" },
        { "Frame_01", "Panel_WoodDark_9Slice" },
        { "CloseBtn", "Btn_CloseX" },
        { "UI_Frame", "UI_Frame" },
        { "UI_Slot", "UI_Slot" },
        { "Ô trống", "Slot_Light_Empty" },
        { "Ô chọn", "Slot_Light_Selected" },
        { "Ô khóa", "Slot_Light_Locked" },
        { "Ô khi rê chuột", "Slot_Light_Hover" },
        { "UI_Toolbar", "UI_Toolbar" },
        { "Food_Card", "Panel_WoodDark_9Slice" },
        { "Atom_Card_Missing", "UI_Frame" },
        { "Atom_Card_Ready", "UI_Frame" },
        { "Atom_Card_Locked", "UI_Frame" },
        { "Btn_Auto_Fill", "Btn_Parchment_Normal" },
        { "Món ăn  (không chọn)", "Btn_Parchment_Normal" },
        { "Btn_Missing_Ingredients", "Btn_Parchment_Disabled" },
        { "Comp_Combat_HPRealFill", "Bar_Fill_Ghost" },
        { "Fill_100", "Bar_Fill_Ghost" },
        { "Comp_Combat_HPGhostFill", "Bar_Fill_Ghost" },
        { "Comp_Combat_HPTrack", "Bar_Track" },
        { "Comp_Camp_RiskGaugeTrack", "Bar_Track" },
        { "RiskGauge_Bg", "Bar_Track" },
        { "Comp_Camp_RiskGaugeFill", "Bar_Fill_Ghost" },
        { "Comp_Combat_SpeedBtn", "Btn_Wood_Normal" },
        { "Comp_Combat_ActionBtn", "Badge_IntentPill" },
        { "Comp_EnterDungeon_StatusBadge", "Badge_IntentPill" },
        { "Comp_Statue_ActionButton", "Btn_Wood_Normal" },
        { "Comp_Statue_RewardBadge", "Badge_IntentPill" },
        { "Comp_Merchant_TradeBtn", "Btn_Wood_Normal" },
        { "Comp_Merchant_TradeRowBase", "Panel_WoodDark_9Slice" },
        { "Comp_Merchant_ItemSlot", "UI_Slot" },
        { "Comp_Merchant_SectionBanner", "Btn_Wood_Wide" },
        { "Comp_Merchant_HeaderPlaque", "Merchant_StallPlaque" },
        { "Comp_Merchant_ArrowBadge", "Icon_Arrow_Trade" }
    };

    private static readonly string[] s_NewUiSubfolders = new[]
    {
        "Assets/_Assets/UI_New/02_Production_Ready/01_Frames",
        "Assets/_Assets/UI_New/02_Production_Ready/02_Buttons_Bars",
        "Assets/_Assets/UI_New/02_Production_Ready/03_Icons",
        "Assets/_Assets/UI_New/02_Production_Ready/04_Specials"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetStatics()
    {
        _frameSprite = null;
        _chestSprite = null;
        _bossSprite = null;
        _tentSprite = null;
        _slotPrefab = null;
        s_CachedRiskFillSprite = null;
        _spriteCache.Clear();
        _missingSpriteCache.Clear();
    }
    #endregion

    #region Sprite Accessors (Original Pixel-Art Assets)
    public static Sprite GetFrameSprite()
    {
        if (_frameSprite != null) return _frameSprite;
        _frameSprite = FindSprite("UI_Frame");
        return _frameSprite;
    }

    public static Sprite GetChestSprite()
    {
        if (_chestSprite != null) return _chestSprite;

#if UNITY_EDITOR
        Object[] sub = UnityEditor.AssetDatabase.LoadAllAssetRepresentationsAtPath("Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/House/Objects/Golden_Chest_Anim.png");
        if (sub != null && sub.Length > 0)
        {
            for (int i = 0; i < sub.Length; i++)
            {
                if (sub[i] is Sprite s && (s.name == "Golden_Chest_Anim_0" || s.name == "Golden_Chest_Anim_4"))
                {
                    _chestSprite = s;
                    return _chestSprite;
                }
            }
        }
#endif

        _chestSprite = FindSprite("Golden_Chest_Anim_0") 
                    ?? FindSprite("Golden_Chest_Anim_4") 
                    ?? FindSprite("TX Props Chest Opened")
                    ?? FindSprite("Chest_Anim_0");
        return _chestSprite;
    }

    public static Sprite GetBossSprite()
    {
        if (_bossSprite != null) return _bossSprite;
        _bossSprite = FindSprite("Boss_Idle_0")
                   ?? FindSprite("Boss_Idle")
                   ?? FindSprite("FE_Idle_0")
                   ?? FindSprite("Boss_Roar_0");
        return _bossSprite;
    }

    public static Sprite GetTentSprite()
    {
        if (_tentSprite != null) return _tentSprite;
        _tentSprite = FindSprite("Tent_Small")
                   ?? FindSprite("Tent_Big")
                   ?? FindSprite("Campfire");
        return _tentSprite;
    }

    public static Sprite GetAltarSprite()
    {
        Sprite altar = Resources.Load<Sprite>("DungeonEvents/TX Props Altar")
                    ?? FindSprite("TX Props Altar")
                    ?? FindSprite("TX Props Altar Rune 1")
                    ?? FindSprite("TX Props Rune Pillar X3 Glow");
        if (altar != null) return altar;

#if UNITY_EDITOR
        Object[] sub = UnityEditor.AssetDatabase.LoadAllAssetRepresentationsAtPath("Assets/Cainos/Pixel Art Top Down - Basic/Texture/TX Props.png");
        if (sub != null && sub.Length > 0)
        {
            for (int i = 0; i < sub.Length; i++)
            {
                if (sub[i] is Sprite s && (s.name == "TX Props Altar" || s.name == "TX Props Altar Rune 1" || s.name.Contains("Altar")))
                {
                    _spriteCache["TX Props Altar"] = s;
                    return s;
                }
            }
        }
#endif
        return null;
    }

    public static Sprite GetExitPortalSprite()
    {
        Sprite portal = FindSprite("Dng_FloorExit_Open")
                     ?? Resources.Load<Sprite>("DungeonEvents/TX Props Rune Pillar X3 Glow")
                     ?? FindSprite("TX Props Rune Pillar X3 Glow")
                     ?? FindSprite("TX Props Rune Pillar X2 Glow")
                     ?? FindSprite("TX Props Altar Rune 1")
                     ?? GetAltarSprite();
        if (portal != null) return portal;

#if UNITY_EDITOR
        Object[] sub = UnityEditor.AssetDatabase.LoadAllAssetRepresentationsAtPath("Assets/Cainos/Pixel Art Top Down - Basic/Texture/TX Props.png");
        if (sub != null && sub.Length > 0)
        {
            for (int i = 0; i < sub.Length; i++)
            {
                if (sub[i] is Sprite s && (s.name.Contains("Rune Pillar") || s.name.Contains("Pillar")))
                {
                    _spriteCache["TX Props Rune Pillar X3 Glow"] = s;
                    return s;
                }
            }
        }
#endif
        return portal ?? GetAltarSprite();
    }
    #endregion

    #region Prefabs & Fonts
    public static GameObject GetSlotPrefab()
    {
        if (_slotPrefab != null) return _slotPrefab;

        if (_slotPrefab == null) _slotPrefab = Resources.Load<GameObject>("inventorySlot");
        if (_slotPrefab == null) _slotPrefab = Resources.Load<GameObject>("Prefabs/inventorySlot");
        if (_slotPrefab != null) return _slotPrefab;

        if (RuntimeAssetRegistry.Instance != null && RuntimeAssetRegistry.Instance.slotPrefab != null)
        {
            _slotPrefab = RuntimeAssetRegistry.Instance.slotPrefab;
            return _slotPrefab;
        }

#if UNITY_EDITOR
        _slotPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/inventorySlot.prefab");
        if (_slotPrefab != null) return _slotPrefab;

        string[] guids = UnityEditor.AssetDatabase.FindAssets("inventorySlot t:Prefab");
        for (int i = 0; i < guids.Length; i++)
        {
            string p = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (go != null && go.GetComponent<InventoryButton>() != null)
            {
                _slotPrefab = go;
                return _slotPrefab;
            }
        }
#endif

        // Fallback: clone from active or inactive scene components only if prefab asset wasn't found
        InventoryPanel invPanel = Object.FindFirstObjectByType<InventoryPanel>(FindObjectsInactive.Include);
        if (invPanel != null)
        {
            InventoryButton btn = invPanel.GetComponentInChildren<InventoryButton>(true);
            if (btn != null) return btn.gameObject;
        }

        RewardUI rewardUI = Object.FindFirstObjectByType<RewardUI>(FindObjectsInactive.Include);
        if (rewardUI != null)
        {
            InventoryButton btn = rewardUI.GetComponentInChildren<InventoryButton>(true);
            if (btn != null) return btn.gameObject;
        }

        LootUI lootUI = Object.FindFirstObjectByType<LootUI>(FindObjectsInactive.Include);
        if (lootUI != null)
        {
            InventoryButton btn = lootUI.GetComponentInChildren<InventoryButton>(true);
            if (btn != null) return btn.gameObject;
        }

        // 4. Search loaded assets in memory
        GameObject[] allPrefabs = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < allPrefabs.Length; i++)
        {
            if (allPrefabs[i] != null && allPrefabs[i].name == "inventorySlot")
            {
                if (allPrefabs[i].scene.name == null)
                {
                    _slotPrefab = allPrefabs[i];
                }
                return allPrefabs[i];
            }
        }

        // 5. Fallback null if not found
        return _slotPrefab;
    }
    #endregion

    #region Styling Methods (Original Pixel-Art Styling)
    private static void StyleSlicedFrame(Image img, Color color)
    {
        if (img == null) return;
        if (img.sprite == null)
        {
            Sprite frame = GetFrameSprite();
            if (frame != null)
            {
                img.sprite = frame;
                img.type = Image.Type.Sliced;
            }
        }
        img.color = color;
    }

    public static Sprite GetRiskGaugeBgSprite(int tier = 0)
    {
        return FindSprite("Comp_Camp_RiskGaugeTrack") ?? FindSprite("RiskGauge_Bg");
    }

    public static Sprite GetRiskGaugeFillSprite()
    {
        if (s_CachedRiskFillSprite != null) return s_CachedRiskFillSprite;
        s_CachedRiskFillSprite = FindSprite("Comp_Camp_RiskGaugeFill") ?? FindSprite("Fill_100");
        return s_CachedRiskFillSprite;
    }
    private static Sprite s_CachedRiskFillSprite;

    public static void StyleButton(Button btn, Image img, Color normalColor, Color? hoverColor = null, Color? pressedColor = null)
    {
        if (btn == null) return;

        btn.transition = Selectable.Transition.None;
        btn.spriteState = default;
        btn.transform.localScale = Vector3.one;

        if (img != null)
        {
            StyleSlicedFrame(img, normalColor);
            img.color = normalColor;
            btn.targetGraphic = img;
            img.preserveAspect = false;
        }

        UIButtonHoverGlow glow = UIButtonHoverGlow.Ensure(btn);
        if (glow != null)
        {
            glow.SetOriginalColor(normalColor);
            glow.RefreshOutline();
        }
    }

    /// <summary>
    /// Applies an exported Figma GOTY component sprite (Assets/_Assets/Assets/Comp_*.png)
    /// defaulting to Color.white so pre-shaded borders and gradients are not darkened.
    /// </summary>
    public static bool ApplyCompSprite(Image img, string compName, bool sliced = true, Color? tint = null)
    {
        if (img == null || string.IsNullOrEmpty(compName)) return false;

        Sprite sp = FindSprite(compName);
        if (sp == null) return false;

        img.sprite = sp;
        bool useSliced = sliced && sp.border != Vector4.zero;
        img.type = useSliced ? Image.Type.Sliced : Image.Type.Simple;
        if (useSliced)
        {
            img.pixelsPerUnitMultiplier = sp.name == "Badge_IntentPill" ? 2.5f : 2f;
        }
        img.color = tint ?? Color.white;
        return true;
    }

    /// <summary>
    /// Applies an exported Figma GOTY component sprite to a Button + its Image and configures hover glow.
    /// </summary>
    public static bool ApplyCompButton(Button btn, Image img, string compName, Color? tint = null)
    {
        if (btn == null) return false;
        if (img == null) img = btn.GetComponent<Image>();
        if (img == null) return false;

        if (!ApplyCompSprite(img, compName, sliced: true, tint: tint)) return false;

        btn.transition = Selectable.Transition.None;
        btn.spriteState = default;
        btn.targetGraphic = img;
        img.preserveAspect = false;

        UIButtonHoverGlow glow = UIButtonHoverGlow.Ensure(btn);
        if (glow != null)
        {
            glow.SetOriginalColor(img.color);
            glow.RefreshOutline();
        }
        return true;
    }

    /// <summary>
    /// Wires SpriteSwap transitions on a Button using named UI sprites (e.g. Btn_Parchment_*, Btn_CloseX_*).
    /// </summary>
    public static void ConfigureButtonSpriteStates(
        Button btn,
        Image img,
        string normalSpriteName,
        string hoverSpriteName,
        string pressedSpriteName,
        string disabledSpriteName = null,
        bool sliced = true)
    {
        if (btn == null) return;
        if (img == null) img = btn.GetComponent<Image>();

        Sprite normalSpr = FindSprite(normalSpriteName);
        Sprite hoverSpr = FindSprite(hoverSpriteName);
        Sprite pressedSpr = FindSprite(pressedSpriteName);
        Sprite disabledSpr = !string.IsNullOrEmpty(disabledSpriteName) ? FindSprite(disabledSpriteName) : null;

        if (img != null && normalSpr != null)
        {
            img.sprite = normalSpr;
            bool useSliced = sliced && normalSpr.border != Vector4.zero;
            img.type = useSliced ? Image.Type.Sliced : Image.Type.Simple;
            btn.targetGraphic = img;
        }

        btn.transition = Selectable.Transition.SpriteSwap;
        SpriteState st = btn.spriteState;
        if (hoverSpr != null) st.highlightedSprite = hoverSpr;
        if (pressedSpr != null) st.pressedSprite = pressedSpr;
        if (hoverSpr != null) st.selectedSprite = hoverSpr;
        if (disabledSpr != null) st.disabledSprite = disabledSpr;
        btn.spriteState = st;
    }
    #endregion

    #region Utilities
    public static Sprite FindSprite(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;
        if (_spriteCache.TryGetValue(spriteName, out Sprite cached) && cached != null)
        {
            return cached;
        }
        if (_missingSpriteCache.Contains(spriteName))
        {
            return null;
        }

        if (s_LegacySpriteAliases.TryGetValue(spriteName, out string mappedName))
        {
            Sprite mapped = FindSpriteDirect(mappedName);
            if (mapped != null)
            {
                _spriteCache[spriteName] = mapped;
                return mapped;
            }
        }

        return FindSpriteDirect(spriteName);
    }

    private static Sprite FindSpriteDirect(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;
        if (_spriteCache.TryGetValue(spriteName, out Sprite cached) && cached != null)
        {
            return cached;
        }
        if (_missingSpriteCache.Contains(spriteName))
        {
            return null;
        }

        Sprite found = null;

#if UNITY_EDITOR
        // 0. Check new Harvest Hollow UI Pack folders first
        for (int i = 0; i < s_NewUiSubfolders.Length; i++)
        {
            Sprite newUiSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"{s_NewUiSubfolders[i]}/{spriteName}.png");
            if (newUiSprite != null)
            {
                _spriteCache[spriteName] = newUiSprite;
                return newUiSprite;
            }
        }

        // 1. Direct path lookup for primary UI and environment assets (instant 0ms resolution)
        string directPath = $"Assets/_Assets/Assets/{spriteName}.png";
        found = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(directPath);
        if (found == null)
        {
            Object[] subAssets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(directPath);
            if (subAssets != null)
            {
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is Sprite s)
                    {
                        found = s;
                        break;
                    }
                }
            }
        }
        if (found == null && spriteName.StartsWith("Dng_", System.StringComparison.OrdinalIgnoreCase))
        {
            found = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Assets/GeneratedSprites/Dungeon/{spriteName}.png");
        }
        if (found == null && spriteName.StartsWith("UI_", System.StringComparison.OrdinalIgnoreCase))
        {
            found = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Assets/Ui_Inventory/{spriteName}.png");
        }
        else if (found == null && ((spriteName.Length >= 3 && (spriteName[0] == 'E' || spriteName[0] == 'e') && char.IsDigit(spriteName[1])) || spriteName.StartsWith("DungeonGround_", System.StringComparison.OrdinalIgnoreCase)))
        {
            found = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Fantasy Adventure Pack/Sprites/Environment Sprites/{spriteName}.png");
        }

        // 1b. If newly exported PNG has not yet been re-imported as a Sprite in Unity Editor, construct runtime Sprite from Texture2D / disk
        if (found == null)
        {
            Texture2D tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(directPath);
            if (tex == null)
            {
                string fullDiskPath = System.IO.Path.Combine(Application.dataPath, directPath.Substring("Assets/".Length));
                if (System.IO.File.Exists(fullDiskPath))
                {
                    byte[] bytes = System.IO.File.ReadAllBytes(fullDiskPath);
                    Texture2D diskTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (ImageConversion.LoadImage(diskTex, bytes))
                    {
                        diskTex.name = spriteName;
                        tex = diskTex;
                    }
                    else
                    {
                        Object.DestroyImmediate(diskTex);
                    }
                }
            }

            if (tex != null)
            {
                float bx = tex.width > 28 ? 12f : Mathf.Min(4f, Mathf.Floor((tex.width - 2) / 3f));
                float by = tex.height > 28 ? 12f : Mathf.Min(4f, Mathf.Floor((tex.height - 2) / 3f));
                Vector4 border = (bx > 0f || by > 0f) ? new Vector4(bx, by, bx, by) : Vector4.zero;
                found = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
                found.name = spriteName;
            }
        }
#endif

        if (found == null && RuntimeAssetRegistry.Instance != null)
        {
            found = RuntimeAssetRegistry.Instance.FindSprite(spriteName);
        }

        // 2. Direct memory scan pass for loaded sprites (reused for fallback contains pass to avoid double native marshaling)
        Sprite[] loadedSprites = null;
        if (found == null)
        {
            loadedSprites = Resources.FindObjectsOfTypeAll<Sprite>();
            for (int i = 0; i < loadedSprites.Length; i++)
            {
                if (loadedSprites[i] != null && loadedSprites[i].name.Equals(spriteName, System.StringComparison.OrdinalIgnoreCase))
                {
                    found = loadedSprites[i];
                    break;
                }
            }
        }

#if UNITY_EDITOR
        // 3. Editor AssetDatabase pass (finds sprites on disk if not preloaded)
        if (found == null)
        {
            if (spriteName.StartsWith("TX Props", System.StringComparison.OrdinalIgnoreCase))
            {
                Object[] txSub = UnityEditor.AssetDatabase.LoadAllAssetRepresentationsAtPath("Assets/Cainos/Pixel Art Top Down - Basic/Texture/TX Props.png");
                if (txSub != null)
                {
                    for (int s = 0; s < txSub.Length; s++)
                    {
                        if (txSub[s] is Sprite subSprite && subSprite.name.Equals(spriteName, System.StringComparison.OrdinalIgnoreCase))
                        {
                            found = subSprite;
                            break;
                        }
                    }
                }
            }
        }

        if (found == null)
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets($"{spriteName} t:Sprite");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                Object[] subAssets = UnityEditor.AssetDatabase.LoadAllAssetRepresentationsAtPath(path);
                if (subAssets != null && subAssets.Length > 0)
                {
                    for (int s = 0; s < subAssets.Length; s++)
                    {
                        if (subAssets[s] is Sprite subSprite && subSprite.name.Equals(spriteName, System.StringComparison.OrdinalIgnoreCase))
                        {
                            found = subSprite;
                            break;
                        }
                    }
                }
                else
                {
                    Sprite edSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (edSprite != null && edSprite.name.Equals(spriteName, System.StringComparison.OrdinalIgnoreCase))
                    {
                        found = edSprite;
                    }
                }
                if (found != null) break;
            }
        }
#endif

        // 4. Fallback contains match (reuses loadedSprites if already fetched above)
        if (found == null)
        {
            if (loadedSprites == null) loadedSprites = Resources.FindObjectsOfTypeAll<Sprite>();
            for (int i = 0; i < loadedSprites.Length; i++)
            {
                if (loadedSprites[i] != null && loadedSprites[i].name.IndexOf(spriteName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    found = loadedSprites[i];
                    break;
                }
            }
        }

        if (found != null)
        {
            _spriteCache[spriteName] = found;
        }
        else
        {
            _missingSpriteCache.Add(spriteName);
        }
        return found;
    }

    /// <summary>
    /// Finds the main screen-space Canvas (Screen Space Overlay / Camera) rather than confusing it with World Space Canvases (e.g. HealthBarCanvas).
    /// </summary>
    public static void EnsureParentCanvasActive(GameObject panel)
    {
        if (panel == null) return;
        Canvas parentCanvas = panel.GetComponentInParent<Canvas>(true);
        if (parentCanvas != null && !parentCanvas.gameObject.activeSelf)
        {
            parentCanvas.gameObject.SetActive(true);
        }
    }

    public static Canvas GetMainScreenCanvas()
    {
        Canvas[] allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allCanvases.Length; i++)
        {
            if (allCanvases[i] != null && allCanvases[i].name.Equals("CombatCanvas", System.StringComparison.OrdinalIgnoreCase))
                return allCanvases[i];
        }
        for (int i = 0; i < allCanvases.Length; i++)
        {
            if (allCanvases[i] != null && allCanvases[i].renderMode != RenderMode.WorldSpace)
                return allCanvases[i];
        }
        return allCanvases.Length > 0 ? allCanvases[0] : null;
    }
    #endregion

    #region World Interactable Placement Helpers
    /// <summary>
    /// Computes the world position for an in-world Dungeon interactable so the bottom of its sprite sits flush on GroundSurfaceY.
    /// </summary>
    public static Vector3 GetGroundedStationPosition(SpriteRenderer renderer, float worldX, float fallbackGroundY = -0.5625f)
    {
        float groundY = DungeonBackgroundController.Instance != null
            ? DungeonBackgroundController.Instance.GroundSurfaceY
            : fallbackGroundY;

        float pivotOffset = 0f;
        if (renderer != null && renderer.sprite != null && renderer.sprite.rect.height > 0f)
        {
            float pivotYNorm = renderer.sprite.pivot.y / renderer.sprite.rect.height;
            pivotOffset = pivotYNorm * renderer.sprite.bounds.size.y;
        }

        return new Vector3(worldX, groundY + pivotOffset, 0f);
    }

    /// <summary>
    /// Centers a trigger BoxCollider2D vertically around the visible sprite bounds.
    /// </summary>
    public static void AlignStationCollider(BoxCollider2D collider, SpriteRenderer renderer, float minWidth = 2.4f, float minHeight = 2.6f)
    {
        if (collider == null) return;

        float w = minWidth;
        float h = minHeight;
        float centerOffsetY = h * 0.5f;

        if (renderer != null && renderer.sprite != null && renderer.sprite.rect.height > 0f)
        {
            Vector2 boundsSize = renderer.sprite.bounds.size;
            w = Mathf.Max(minWidth, boundsSize.x + 0.6f);
            h = Mathf.Max(minHeight, boundsSize.y + 0.4f);
            float pivotYNorm = renderer.sprite.pivot.y / renderer.sprite.rect.height;
            centerOffsetY = (0.5f - pivotYNorm) * boundsSize.y;
        }

        collider.size = new Vector2(w, h);
        collider.offset = new Vector2(0f, centerOffsetY);
    }

    /// <summary>
    /// Projects and clamps a floating world-space interaction prompt cleanly above the interactable sprite bounds.
    /// </summary>
    public static void UpdateWorldPromptPosition(
        RectTransform promptPanelRect,
        Canvas promptCanvas,
        Camera cam,
        SpriteRenderer renderer,
        Vector3 anchorPos,
        float fallbackHeight)
    {
        if (promptPanelRect == null || promptCanvas == null || cam == null) return;

        float topY = (renderer != null && renderer.sprite != null)
            ? (renderer.bounds.max.y + 0.3f)
            : (anchorPos.y + fallbackHeight);

        Vector3 screenPos = cam.WorldToScreenPoint(new Vector3(anchorPos.x, topY, anchorPos.z));
        if (screenPos.z < 0f) return;

        float scale = promptCanvas.scaleFactor > 0f ? promptCanvas.scaleFactor : 1f;
        float promptBob = Mathf.Sin(Time.time * 4f) * 4f;
        float halfW = Mathf.Max(180f, promptPanelRect.rect.width * 0.5f + 16f);
        float maxW = Screen.width / scale;
        float maxH = Screen.height / scale;
        float clampedX = Mathf.Clamp(screenPos.x / scale, halfW, Mathf.Max(halfW, maxW - halfW));
        float clampedY = Mathf.Clamp((screenPos.y + promptBob) / scale, 20f, Mathf.Max(20f, maxH - 104f));
        promptPanelRect.anchoredPosition = new Vector2(clampedX, clampedY);
    }

    /// <summary>
    /// Returns true if any modal UI, bag, main menu, or blocking combat result panel is active.
    /// </summary>
    public static bool IsBlockingCombatOrModalUI()
    {
        if (UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true))
            return true;

        if (CombatUI.Instance != null)
        {
            if ((CombatUI.Instance.foodPanel != null && CombatUI.Instance.foodPanel.activeSelf) ||
                (CombatUI.Instance.rewardPanel != null && CombatUI.Instance.rewardPanel.activeSelf) ||
                (CombatUI.Instance.victoryPanel != null && CombatUI.Instance.victoryPanel.activeSelf) ||
                (CombatUI.Instance.defeatPanel != null && CombatUI.Instance.defeatPanel.activeSelf))
                return true;
        }

        return false;
    }
    #endregion
}
