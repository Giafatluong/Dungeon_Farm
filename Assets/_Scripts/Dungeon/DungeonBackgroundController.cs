using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controls the multi-layered parallax scrolling background and solid ground in the Dungeon scene.
/// Features:
/// - Solid platformer ground beneath player & enemy feet (similar to Mario/platformers),
///   filling the lower screen completely with subterranean earth/stone strata.
/// - 3 Parallax Layers (Back, Mid, Overhead Front) with micro-overlap to guarantee zero seams/gaps.
/// - Dynamic segment count calculation based on camera aspect ratio and sprite dimensions.
/// - Strict ordered queue wrapping: segments remain perfectly contiguous and seamless forever.
/// - Synchronized walking with PlayerCombatVisual and WaveManager transition states.
/// - Floor themes: Floor 1 (Ancient Dungeon), Floor 2 (Swamp), Floor 3 (Demon Citadel).
/// </summary>
public class DungeonBackgroundController : MonoBehaviour
{
    public static DungeonBackgroundController Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        _envSpriteCache.Clear();
    }

    [System.Serializable]
    public class BackgroundTheme
    {
        public int floorNumber = 1;
        public string themeName = "Ancient Dungeon";
        public Sprite backgroundSprite;
        public Sprite midgroundSprite;
        public Sprite foregroundSprite;
        public Sprite customGroundSprite;
        public Color backgroundColor = new Color(0.92f, 0.92f, 0.95f, 1f);
        public Color midgroundColor = Color.white;
        public Color foregroundColor = Color.white;

        [Header("Ground Palette")]
        public Color groundHighlightColor = new Color(0.58f, 0.64f, 0.74f, 1f);
        public Color groundBaseColor = new Color(0.20f, 0.22f, 0.29f, 1f);
        public Color groundShadowColor = new Color(0.09f, 0.09f, 0.13f, 1f);
    }

    [System.Serializable]
    public class ParallaxLayer
    {
        public string name = "Layer";
        public Sprite sprite;
        public Color tint = Color.white;
        [Range(0f, 2f)] public float speedMultiplier = 1f;
        public float yOffset = 0f;
        public int sortingOrder = -10;
        public Vector2 pivot = new Vector2(0.5f, 0.5f);

        [HideInInspector] public GameObject container;
        [HideInInspector] public List<SpriteRenderer> segments = new List<SpriteRenderer>();
        [HideInInspector] public float segmentWidth = 8f;
        [HideInInspector] public int segmentCount = 6;
    }

    [Header("Floor Themes")]
    [SerializeField] private List<BackgroundTheme> themes = new List<BackgroundTheme>();
    [SerializeField] private int currentFloor = 1;

    [Header("Parallax Settings")]
    [SerializeField] private float baseMoveSpeed = 4.5f;
    [SerializeField] private float acceleration = 8f;
    [SerializeField] private float deceleration = 10f;
    [SerializeField] private float baseScale = 2.7f;
    [Tooltip("Micro-overlap between adjacent tiles (in world units) to prevent 1-pixel subpixel rasterization gaps.")]
    [SerializeField] private float overlapAmount = 0.04f;

    [Header("Ground Floor (Platform Surface & Underground Strata)")]
    [Tooltip("Y position of the top walking surface (where player and enemies stand).")]
    [SerializeField] private float groundSurfaceY = -0.5625f;

    public float GroundSurfaceY => groundSurfaceY;

    [SerializeField]
    private ParallaxLayer groundLayer = new ParallaxLayer
    {
        name = "GroundLayer",
        speedMultiplier = 1.0f,
        yOffset = -0.5625f,
        sortingOrder = -2,
        pivot = new Vector2(0.5f, 1.0f),
        tint = Color.white
    };

    [Header("Background & Overhead Layers Configuration")]
    [SerializeField]
    private ParallaxLayer backgroundLayer = new ParallaxLayer
    {
        name = "BackLayer",
        speedMultiplier = 0.22f,
        yOffset = 0.5f,
        sortingOrder = -30,
        pivot = new Vector2(0.5f, 0.5f),
        tint = new Color(0.88f, 0.88f, 0.95f, 1f)
    };

    [SerializeField]
    private ParallaxLayer midgroundLayer = new ParallaxLayer
    {
        name = "MidLayer",
        speedMultiplier = 0.52f,
        yOffset = -0.2f,
        sortingOrder = -20,
        pivot = new Vector2(0.5f, 0.5f),
        tint = Color.white
    };

    [SerializeField]
    private ParallaxLayer foregroundLayer = new ParallaxLayer
    {
        name = "FrontLayer",
        speedMultiplier = 1.0f,
        yOffset = 0.85f,
        sortingOrder = -10,
        pivot = new Vector2(0.5f, 0.5f),
        tint = Color.white
    };

    private readonly List<ParallaxLayer> allLayers = new List<ParallaxLayer>();
    private float currentScrollSpeed = 0f;
    private bool isPlayerMoving = false;
    private bool isForcedMoving = false;
    private Coroutine forcedMoveRoutine;
    private Camera targetCamera;
    private PlayerCombatVisual cachedPlayerVisual;
    private float nextVisualSearchTime = 0f;
    private float lastCameraWidth = 0f;
    private readonly Dictionary<int, Sprite> runtimeGeneratedGroundSprites = new Dictionary<int, Sprite>();

    public float CurrentScrollSpeed => currentScrollSpeed;
    public bool IsMoving => isPlayerMoving || isForcedMoving || currentScrollSpeed > 0.05f;

    public static DungeonBackgroundController EnsureInstance()
    {
        if (Instance != null) return Instance;

        DungeonBackgroundController existing = FindFirstObjectByType<DungeonBackgroundController>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        GameObject go = new GameObject("[DungeonBackgroundController]");
        go.transform.position = Vector3.zero;
        Instance = go.AddComponent<DungeonBackgroundController>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        targetCamera = Camera.main;
        if (targetCamera == null) targetCamera = FindFirstObjectByType<Camera>();

        EnsureDefaultThemes();
        SetupLayersList();

        int initialFloor = 1;
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor >= 0)
        {
            initialFloor = ProgressionManager.Instance.currentFloor;
        }
        SetFloorTheme(initialFloor);

        // Subscribe to transition state events
        PlayerCombatVisual.OnMoveTransitionStateChanged += HandlePlayerMoveTransitionChanged;
    }

    private void Start()
    {
        // Ensure seamless coverage after Camera aspect ratio and resolution are established
        RebuildAllLayers();
    }

    private void OnDisable()
    {
        if (forcedMoveRoutine != null)
        {
            StopCoroutine(forcedMoveRoutine);
            forcedMoveRoutine = null;
        }
        isForcedMoving = false;
        isPlayerMoving = false;
        currentScrollSpeed = 0f;
    }

    private void OnDestroy()
    {
        PlayerCombatVisual.OnMoveTransitionStateChanged -= HandlePlayerMoveTransitionChanged;
        foreach (var kv in runtimeGeneratedGroundSprites)
        {
            Sprite s = kv.Value;
            if (s != null)
            {
                if (s.texture != null)
                {
                    Destroy(s.texture);
                }
                Destroy(s);
            }
        }
        runtimeGeneratedGroundSprites.Clear();
        if (Instance == this) Instance = null;
    }

    private void HandlePlayerMoveTransitionChanged(bool moving)
    {
        isPlayerMoving = moving;
    }

    private void SetupLayersList()
    {
        allLayers.Clear();
        allLayers.Add(backgroundLayer);
        allLayers.Add(midgroundLayer);
        allLayers.Add(foregroundLayer);
        allLayers.Add(groundLayer);
    }

    private static readonly Dictionary<string, Sprite> _envSpriteCache = new(System.StringComparer.OrdinalIgnoreCase);

    private static Sprite LoadEnvironmentSprite(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;
        if (_envSpriteCache.TryGetValue(spriteName, out Sprite cached)) return cached;

        Sprite found = null;
#if UNITY_EDITOR
        string path = $"Assets/Fantasy Adventure Pack/Sprites/Environment Sprites/{spriteName}.png";
        found = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
#endif
        if (found == null && RuntimeAssetRegistry.Instance != null)
        {
            found = RuntimeAssetRegistry.Instance.FindSprite(spriteName);
        }
        if (found == null)
        {
            Sprite[] loaded = Resources.FindObjectsOfTypeAll<Sprite>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].name.Equals(spriteName, System.StringComparison.OrdinalIgnoreCase))
                {
                    found = loaded[i];
                    break;
                }
            }
        }

        _envSpriteCache[spriteName] = found;
        return found;
    }

    private void EnsureDefaultThemes()
    {
        if (themes == null)
        {
            themes = new List<BackgroundTheme>();
        }

        HashSet<int> existingFloors = new HashSet<int>();
        for (int i = 0; i < themes.Count; i++)
        {
            if (themes[i] != null)
            {
                existingFloors.Add(themes[i].floorNumber);
            }
        }

        void AddThemeIfMissing(BackgroundTheme theme)
        {
            if (theme != null && existingFloors.Add(theme.floorNumber))
            {
                themes.Add(theme);
            }
        }

        // Floor 0 Theme: Dedicated Tutorial Catacombs
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 0,
            themeName = "Tutorial Catacombs",
            backgroundSprite = LoadEnvironmentSprite("E1_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E1_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E1_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor1"),
            backgroundColor = new Color(0.85f, 0.88f, 0.95f, 1f),
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(0.62f, 0.68f, 0.80f, 1f),
            groundBaseColor = new Color(0.22f, 0.24f, 0.32f, 1f),
            groundShadowColor = new Color(0.09f, 0.09f, 0.13f, 1f)
        });

        // Floor 1 Theme: Ancient Dungeon (E1 - Catacombs & Ancient Stone)
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 1,
            themeName = "Ancient Dungeon",
            backgroundSprite = LoadEnvironmentSprite("E1_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E1_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E1_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor1"),
            backgroundColor = new Color(0.85f, 0.88f, 0.95f, 1f),
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(0.62f, 0.68f, 0.80f, 1f),
            groundBaseColor = new Color(0.22f, 0.24f, 0.32f, 1f),
            groundShadowColor = new Color(0.09f, 0.09f, 0.13f, 1f)
        });

        // Floor 2 Theme: Monster Swamp (E2 - Murky Peat & Overgrown Stone)
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 2,
            themeName = "Monster Swamp",
            backgroundSprite = LoadEnvironmentSprite("E2_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E2_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E2_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor2"),
            backgroundColor = new Color(0.82f, 0.95f, 0.85f, 1f),
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(0.52f, 0.70f, 0.45f, 1f),
            groundBaseColor = new Color(0.18f, 0.26f, 0.19f, 1f),
            groundShadowColor = new Color(0.08f, 0.12f, 0.08f, 1f)
        });

        // Floor 3 Theme: Demon Citadel (E3 - Basalt Pavement & Volcanic Strata)
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 3,
            themeName = "Demon Citadel",
            backgroundSprite = LoadEnvironmentSprite("E3_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E3_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E3_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor3"),
            backgroundColor = new Color(0.95f, 0.85f, 0.85f, 1f),
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(0.78f, 0.42f, 0.36f, 1f),
            groundBaseColor = new Color(0.26f, 0.17f, 0.20f, 1f),
            groundShadowColor = new Color(0.11f, 0.06f, 0.08f, 1f)
        });

        // Floor 4 Theme: Magma Caverns (E4 - Native Magma Cavern Art)
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 4,
            themeName = "Magma Caverns",
            backgroundSprite = LoadEnvironmentSprite("E4_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E4_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E4_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor4"),
            backgroundColor = Color.white,
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(0.92f, 0.52f, 0.22f, 1f),
            groundBaseColor = new Color(0.32f, 0.16f, 0.12f, 1f),
            groundShadowColor = new Color(0.14f, 0.06f, 0.05f, 1f)
        });

        // Floor 5 Theme: Frost Catacombs (E5 - Native Frost Catacomb Art)
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 5,
            themeName = "Frost Catacombs",
            backgroundSprite = LoadEnvironmentSprite("E5_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E5_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E5_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor5"),
            backgroundColor = Color.white,
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(0.60f, 0.85f, 0.98f, 1f),
            groundBaseColor = new Color(0.18f, 0.28f, 0.38f, 1f),
            groundShadowColor = new Color(0.08f, 0.12f, 0.18f, 1f)
        });

        // Floor 6 Theme: Toxic Spore Hollow (E6 - Native Toxic Mushroom Hollow Art)
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 6,
            themeName = "Toxic Spore Hollow",
            backgroundSprite = LoadEnvironmentSprite("E6_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E6_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E6_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor6"),
            backgroundColor = Color.white,
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(0.40f, 0.85f, 0.45f, 1f),
            groundBaseColor = new Color(0.14f, 0.30f, 0.16f, 1f),
            groundShadowColor = new Color(0.06f, 0.14f, 0.07f, 1f)
        });

        // Floor 7 Theme: Bloodfang Lair (E7 - Native Crimson Bloodstone Art)
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 7,
            themeName = "Bloodfang Lair",
            backgroundSprite = LoadEnvironmentSprite("E7_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E7_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E7_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor7"),
            backgroundColor = Color.white,
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(0.85f, 0.30f, 0.30f, 1f),
            groundBaseColor = new Color(0.32f, 0.10f, 0.12f, 1f),
            groundShadowColor = new Color(0.14f, 0.04f, 0.05f, 1f)
        });

        // Floor 8 Theme: Ruins of the Void (E8 - Native Twilight Violet Ruins Art)
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 8,
            themeName = "Ruins of the Void",
            backgroundSprite = LoadEnvironmentSprite("E8_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E8_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E8_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor8"),
            backgroundColor = Color.white,
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(0.68f, 0.48f, 0.90f, 1f),
            groundBaseColor = new Color(0.24f, 0.16f, 0.34f, 1f),
            groundShadowColor = new Color(0.10f, 0.06f, 0.15f, 1f)
        });

        // Floor 9 Theme: Abyssal Depths (E9 - Native Abyssal Crystal Trench Art)
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 9,
            themeName = "Abyssal Depths",
            backgroundSprite = LoadEnvironmentSprite("E9_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E9_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E9_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor9"),
            backgroundColor = Color.white,
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(0.35f, 0.60f, 0.80f, 1f),
            groundBaseColor = new Color(0.12f, 0.20f, 0.30f, 1f),
            groundShadowColor = new Color(0.05f, 0.08f, 0.14f, 1f)
        });

        // Floor 10 Theme: The Eternal Throne (E10 - Native Eternal Throne Cathedral Art)
        AddThemeIfMissing(new BackgroundTheme
        {
            floorNumber = 10,
            themeName = "The Eternal Throne",
            backgroundSprite = LoadEnvironmentSprite("E10_BackgroundLayer"),
            midgroundSprite = LoadEnvironmentSprite("E10_MidLayer"),
            foregroundSprite = LoadEnvironmentSprite("E10_FrontLayer"),
            customGroundSprite = LoadEnvironmentSprite("DungeonGround_Floor10"),
            backgroundColor = Color.white,
            midgroundColor = Color.white,
            foregroundColor = Color.white,
            groundHighlightColor = new Color(1.0f, 0.82f, 0.30f, 1f),
            groundBaseColor = new Color(0.28f, 0.22f, 0.14f, 1f),
            groundShadowColor = new Color(0.12f, 0.09f, 0.05f, 1f)
        });
    }

    public void SetFloorTheme(int floorNum)
    {
        currentFloor = floorNum;
        BackgroundTheme selectedTheme = GetThemeForFloor(floorNum);
        if (selectedTheme == null) return;

        backgroundLayer.sprite = selectedTheme.backgroundSprite;
        backgroundLayer.tint = selectedTheme.backgroundColor;

        midgroundLayer.sprite = selectedTheme.midgroundSprite;
        midgroundLayer.tint = selectedTheme.midgroundColor;

        foregroundLayer.sprite = selectedTheme.foregroundSprite;
        foregroundLayer.tint = selectedTheme.foregroundColor;

        // Ground sprite: use custom if provided, otherwise find or generate themed procedural pixel-art ground
        Sprite groundSpr = selectedTheme.customGroundSprite;
        if (groundSpr == null)
        {
            groundSpr = LoadEnvironmentSprite($"DungeonGround_Floor{floorNum}");

            if (groundSpr == null)
            {
                if (!runtimeGeneratedGroundSprites.TryGetValue(floorNum, out groundSpr) || groundSpr == null)
                {
                    groundSpr = GenerateGroundSprite(selectedTheme);
                    runtimeGeneratedGroundSprites[floorNum] = groundSpr;
                }
            }
        }
        groundLayer.sprite = groundSpr;
        groundLayer.yOffset = groundSurfaceY;

        RebuildAllLayers();
    }

    private BackgroundTheme GetThemeForFloor(int floorNum)
    {
        if (themes == null || themes.Count == 0) return null;

        for (int i = 0; i < themes.Count; i++)
        {
            if (themes[i] != null && themes[i].floorNumber == floorNum)
            {
                return themes[i];
            }
        }

        int cycleIndex = Mathf.Abs((floorNum - 1) % themes.Count);
        return themes[cycleIndex];
    }

    /// <summary>
    /// Generates a high-quality 256x480 pixel art ground block with a crisp surface curb/flagstone
    /// where player and enemy boots stand, and rich subterranean bedrock filling all the way down.
    /// </summary>
    private Sprite GenerateGroundSprite(BackgroundTheme theme)
    {
        int width = 256;
        int height = 480;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;

        Color highlight = theme != null ? theme.groundHighlightColor : new Color(0.60f, 0.66f, 0.76f, 1f);
        Color baseCol = theme != null ? theme.groundBaseColor : new Color(0.22f, 0.24f, 0.32f, 1f);
        Color shadow = theme != null ? theme.groundShadowColor : new Color(0.09f, 0.09f, 0.13f, 1f);
        Color mortar = Color.Lerp(shadow, Color.black, 0.45f);

        Color[] pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            float t = (float)y / (height - 1);
            Color rowBase = Color.Lerp(shadow, baseCol, Mathf.Pow(t, 0.72f));

            for (int x = 0; x < width; x++)
            {
                int idx = y * width + x;

                // 1. Top Rim / Walking Surface (top 42 pixels: y from 438 to 479)
                if (y >= 475)
                {
                    // Bright upper highlight edge right under player's feet
                    pixels[idx] = highlight;
                }
                else if (y >= 440)
                {
                    // Paved flagstone curb blocks
                    bool isMortarX = (x % 32 == 0);
                    if (isMortarX)
                    {
                        pixels[idx] = mortar;
                    }
                    else
                    {
                        float stoneShade = ((x + y * 3) % 7 == 0) ? 0.04f : 0f;
                        pixels[idx] = Color.Lerp(baseCol, highlight, 0.45f + stoneShade);
                    }
                }
                else if (y >= 436)
                {
                    // Dark mortar groove beneath top curb
                    pixels[idx] = mortar;
                }
                else
                {
                    // 2. Subterranean Earth & Stone Masonry (y < 436)
                    int row = y / 28;
                    int offsetX = (row % 2 == 0) ? 0 : 24;
                    bool isJointX = ((x + offsetX) % 48 == 0);
                    bool isJointY = (y % 28 == 0);

                    if (isJointX || isJointY)
                    {
                        pixels[idx] = Color.Lerp(mortar, shadow, 0.5f);
                    }
                    else
                    {
                        float speckle = ((x * 17 + y * 31) % 11 == 0) ? 0.03f : (((x * 13 + y * 7) % 13 == 0) ? -0.03f : 0f);
                        pixels[idx] = new Color(
                            Mathf.Clamp01(rowBase.r + speckle),
                            Mathf.Clamp01(rowBase.g + speckle),
                            Mathf.Clamp01(rowBase.b + speckle),
                            1f
                        );
                    }
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, false);

        // Pivot at Top-Center (0.5f, 1.0f) so the surface anchors exactly at groundSurfaceY
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 1.0f), 100f);
    }

    /// <summary>
    /// Rebuilds all layer segment objects and places them seamlessly edge-to-edge.
    /// </summary>
    public void RebuildAllLayers()
    {
        if (targetCamera == null) targetCamera = Camera.main ?? FindFirstObjectByType<Camera>();
        float camWidth = 18f;
        if (targetCamera != null)
        {
            camWidth = targetCamera.orthographicSize * targetCamera.aspect * 2f;
        }
        lastCameraWidth = camWidth;

        foreach (ParallaxLayer layer in allLayers)
        {
            BuildLayerSegments(layer, camWidth);
        }
    }

    private void BuildLayerSegments(ParallaxLayer layer, float camWidth)
    {
        if (layer == null) return;

        if (layer.container == null)
        {
            Transform existing = transform.Find(layer.name);
            if (existing != null)
            {
                layer.container = existing.gameObject;
            }
            else
            {
                layer.container = new GameObject(layer.name);
                layer.container.transform.SetParent(transform, false);
            }
        }

        layer.container.transform.localPosition = new Vector3(0f, layer.yOffset, 0f);

        // Ground layer uses scale 1.0 (since it's already 4.8 units tall), others use baseScale
        float scale = (layer == groundLayer) ? 1.0f : baseScale;
        float nativeWidth = (layer.sprite != null) ? layer.sprite.bounds.size.x : 0f;

        // If native width is not ready from sprite, try to inspect existing child
        if (nativeWidth <= 0.01f)
        {
            SpriteRenderer firstChildSr = layer.container.GetComponentInChildren<SpriteRenderer>();
            if (firstChildSr != null && firstChildSr.sprite != null)
            {
                nativeWidth = firstChildSr.sprite.bounds.size.x;
                if (layer.sprite == null) layer.sprite = firstChildSr.sprite;
            }
        }

        if (nativeWidth <= 0.01f)
        {
            nativeWidth = (layer == groundLayer) ? 2.56f : 1.6f;
        }

        float pieceWidth = nativeWidth * scale;
        if (pieceWidth < 0.2f)
        {
            pieceWidth = (layer == groundLayer) ? 2.56f : (1.6f * baseScale);
        }
        layer.segmentWidth = pieceWidth;

        // Step distance with micro-overlap to eliminate any subpixel gap
        float stepX = Mathf.Max(0.1f, pieceWidth - overlapAmount);

        // Required span: covers entire camera view plus large safety buffer on both sides
        float spanNeeded = camWidth * 2.8f;
        int count = Mathf.Max(7, Mathf.CeilToInt(spanNeeded / stepX));
        if (count % 2 == 0) count++;
        layer.segmentCount = count;

        int half = count / 2;
        float startX = -half * stepX;

        // Collect existing child transforms under layer.container
        List<Transform> existingChildren = new List<Transform>();
        foreach (Transform child in layer.container.transform)
        {
            existingChildren.Add(child);
        }

        layer.segments.Clear();

        for (int i = 0; i < count; i++)
        {
            Transform segTrans;
            SpriteRenderer sr;

            if (i < existingChildren.Count)
            {
                segTrans = existingChildren[i];
                sr = segTrans.GetComponent<SpriteRenderer>();
                if (sr == null) sr = segTrans.gameObject.AddComponent<SpriteRenderer>();
            }
            else
            {
                GameObject segGo = new GameObject($"{layer.name}_Seg_{i}");
                segGo.transform.SetParent(layer.container.transform, false);
                segTrans = segGo.transform;
                sr = segGo.AddComponent<SpriteRenderer>();
            }

            segTrans.localPosition = new Vector3(startX + i * stepX, 0f, 0f);
            segTrans.localScale = new Vector3(scale, scale, 1f);

            if (layer.sprite != null) sr.sprite = layer.sprite;
            sr.color = layer.tint;
            sr.sortingOrder = layer.sortingOrder;

            layer.segments.Add(sr);
        }

        // Clean up any surplus children
        for (int i = count; i < existingChildren.Count; i++)
        {
            if (existingChildren[i] != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(existingChildren[i].gameObject);
                }
                else
                {
                    DestroyImmediate(existingChildren[i].gameObject);
                }
            }
        }
    }

    private void Update()
    {
        // Detect camera resize / resolution changes
        if (targetCamera != null)
        {
            float curCamWidth = targetCamera.orthographicSize * targetCamera.aspect * 2f;
            if (Mathf.Abs(curCamWidth - lastCameraWidth) > 0.5f)
            {
                RebuildAllLayers();
            }
        }

        // Resolve active PlayerCombatVisual so stale event state cannot leave parallax scrolling stuck
        if (cachedPlayerVisual == null && Time.time >= nextVisualSearchTime)
        {
            nextVisualSearchTime = Time.time + 0.5f;
            cachedPlayerVisual = FindFirstObjectByType<PlayerCombatVisual>();
        }

        bool movingNow;
        if (cachedPlayerVisual != null)
        {
            bool playerActuallyMoving = cachedPlayerVisual.isActiveAndEnabled && cachedPlayerVisual.IsMovingTransition;
            isPlayerMoving = playerActuallyMoving;
            movingNow = isForcedMoving || playerActuallyMoving;
        }
        else
        {
            movingNow = isForcedMoving || isPlayerMoving || (WaveManager.Instance != null && WaveManager.Instance.IsTransitioning);
        }

        // Smooth acceleration & deceleration
        float targetSpeed = movingNow ? baseMoveSpeed : 0f;
        float rate = movingNow ? acceleration : deceleration;
        currentScrollSpeed = Mathf.MoveTowards(currentScrollSpeed, targetSpeed, rate * Time.deltaTime);

        // Move background & ground layers backward (to the left)
        if (currentScrollSpeed > 0.0001f)
        {
            ScrollLayers(currentScrollSpeed * Time.deltaTime);
        }
    }

    private void ScrollLayers(float distance)
    {
        float camLeftWorld = -9f;
        if (targetCamera != null)
        {
            float camHalfWidth = targetCamera.orthographicSize * targetCamera.aspect;
            camLeftWorld = targetCamera.transform.position.x - camHalfWidth;
        }

        for (int l = 0; l < allLayers.Count; l++)
        {
            ParallaxLayer layer = allLayers[l];
            if (layer.segments == null || layer.segments.Count == 0) continue;

            float stepX = Mathf.Max(0.1f, layer.segmentWidth - overlapAmount);
            float layerMove = distance * layer.speedMultiplier;
            int segCount = layer.segments.Count;

            // Determine left threshold in layer.container's local coordinate space
            float camLeftInLayer = camLeftWorld;
            if (layer.container != null)
            {
                Transform ct = layer.container.transform;
                Vector3 cPos = ct.position;
                Vector3 cScale = ct.lossyScale;
                if (Mathf.Abs(cPos.x) > 0.0001f || Mathf.Abs(cScale.x - 1f) > 0.0001f)
                {
                    camLeftInLayer = ct.InverseTransformPoint(new Vector3(camLeftWorld, 0f, 0f)).x;
                }
            }

            float leftThreshold = camLeftInLayer - 1.0f;
            float halfSegWidth = layer.segmentWidth * 0.5f;
            float maxRightX = float.MinValue;

            // 1. Shift all segments to the left and track current rightmost X in one pass
            for (int i = 0; i < segCount; i++)
            {
                SpriteRenderer sr = layer.segments[i];
                if (sr == null) continue;

                Transform tr = sr.transform;
                Vector3 pos = tr.localPosition;
                pos.x -= layerMove;
                tr.localPosition = pos;

                if (pos.x > maxRightX)
                {
                    maxRightX = pos.x;
                }
            }

            // 2. Wrap any segment whose right edge cleared leftThreshold without List.RemoveAt(0) array shifting
            if (segCount > 1 && maxRightX > float.MinValue)
            {
                for (int i = 0; i < segCount; i++)
                {
                    SpriteRenderer sr = layer.segments[i];
                    if (sr == null) continue;

                    Transform tr = sr.transform;
                    Vector3 pos = tr.localPosition;
                    if (pos.x + halfSegWidth < leftThreshold)
                    {
                        maxRightX += stepX;
                        pos.x = maxRightX;
                        tr.localPosition = pos;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Programmatically triggers background and ground movement for a specified duration.
    /// </summary>
    public void TriggerMove(float duration)
    {
        if (!isActiveAndEnabled) return;
        if (forcedMoveRoutine != null)
        {
            StopCoroutine(forcedMoveRoutine);
            forcedMoveRoutine = null;
        }
        forcedMoveRoutine = StartCoroutine(ForcedMoveRoutine(duration));
    }

    private System.Collections.IEnumerator ForcedMoveRoutine(float duration)
    {
        isForcedMoving = true;
        try
        {
            yield return new WaitForSeconds(duration);
        }
        finally
        {
            isForcedMoving = false;
            forcedMoveRoutine = null;
        }
    }
}
