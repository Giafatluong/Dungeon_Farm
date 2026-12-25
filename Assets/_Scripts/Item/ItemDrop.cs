using UnityEngine;
using System.Collections;

public class ItemDrop : MonoBehaviour
{
    public ItemData itemData;
    public int amount;

    public float moveSpeed = 10f;
    public GameObject player;
    public ItemContainer itemContainer;

    private bool isMoving;
    private Rigidbody2D rb;
    private float collectCooldownUntil;
    private float nextPlayerSearchTime;

    [Header("Drop Effect")]
    public float jumpForce = 3f;
    public float horizontalForce = 2f;
    public float dropTime = 0.38f; // Snappy bouncy hop with visible rarity glow
    public bool canCollect = false;

    private SpriteRenderer glowRenderer;
    private SpriteRenderer beamRenderer;
    private SpriteRenderer beamCoreRenderer;
    private ParticleSystem sparkParticles;
    private Color glowBaseColor = Color.white;
    private float glowPulseOffset;
    private Vector3 beamBaseScale = Vector3.one;
    private Vector3 beamCoreBaseScale = Vector3.one;
    private static Sprite _cachedGlowSprite;
    private static Sprite _cachedBeamSprite;
    private static Texture2D _cachedSparkTex;
    private static Material _cachedGlowMat;
    private static Material _cachedBeamMat;
    private static Material _cachedSparkMat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _cachedGlowSprite = null;
        _cachedBeamSprite = null;
        _cachedSparkTex = null;
        _cachedGlowMat = null;
        _cachedBeamMat = null;
        _cachedSparkMat = null;
    }

    public bool IsMoving => isMoving;
    public bool CanStartMove => canCollect && !isMoving && Time.time >= collectCooldownUntil;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    /// <summary>
    /// Spawns a runtime world ItemDrop even when ItemData.dropPrefab is not assigned,
    /// guaranteeing items are never silently lost when containers are full.
    /// </summary>
    public static ItemDrop SpawnRuntimeDrop(ItemData data, int dropAmount, Vector3 position, ItemContainer targetContainer = null, GameObject targetPlayer = null)
    {
        if (data == null || dropAmount <= 0) return null;

        GameObject go = new GameObject($"ItemDrop_{data.name}");
        go.transform.position = position;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = data.itemIcon;
        sr.sortingOrder = 15;

        // Normalize runtime drop size (~0.55 world units) so 16x16 PPU=16 icons don't appear 1 full tile wide
        if (sr.sprite != null)
        {
            float maxDim = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
            if (maxDim > 0.01f)
            {
                float targetScale = Mathf.Clamp(0.55f / maxDim, 0.35f, 0.85f);
                go.transform.localScale = new Vector3(targetScale, targetScale, 1f);
            }
        }
        else
        {
            go.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
        }

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.gravityScale = 0.8f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Discrete;

        ItemDrop drop = go.AddComponent<ItemDrop>();
        drop.itemData = data;
        drop.amount = dropAmount;
        drop.itemContainer = targetContainer;
        drop.player = targetPlayer;
        drop.PlayDropEffect();
        return drop;
    }

    /// <summary>
    /// Spawns a runtime world ItemDrop that hops in a 2.5D parabolic arc from startPos to endPos
    /// (used for caught fish jumping out of the water toward the player).
    /// </summary>
    public static ItemDrop SpawnRuntimeDropArc(ItemData data, int dropAmount, Vector3 startPos, Vector3 endPos, float arcHeight = 0.95f, float duration = 0.56f, ItemContainer targetContainer = null, GameObject targetPlayer = null)
    {
        if (data == null || dropAmount <= 0) return null;

        GameObject go = new GameObject($"ItemDrop_{data.name}");
        startPos.z = 0f;
        endPos.z = 0f;
        go.transform.position = startPos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = data.itemIcon;
        sr.sortingOrder = 15;

        if (sr.sprite != null)
        {
            float maxDim = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
            if (maxDim > 0.01f)
            {
                float targetScale = Mathf.Clamp(0.55f / maxDim, 0.35f, 0.85f);
                go.transform.localScale = new Vector3(targetScale, targetScale, 1f);
            }
        }
        else
        {
            go.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
        }

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.bodyType = RigidbodyType2D.Kinematic;
        body.collisionDetectionMode = CollisionDetectionMode2D.Discrete;

        ItemDrop drop = go.AddComponent<ItemDrop>();
        drop.itemData = data;
        drop.amount = dropAmount;
        drop.itemContainer = targetContainer;
        drop.player = targetPlayer;
        drop.PlayDirectedArcDrop(startPos, endPos, arcHeight, duration);
        return drop;
    }

    private void Start()
    {
        UpdateVisual();
        DungeonTopDownManager.Instance?.AttachToCurrentMap(transform);
    }

    private void OnDisable()
    {
        // The dungeon map is switched off during combat, which stops the drop animation: land right here,
        // otherwise the item could never be picked up afterwards
        if (canCollect) return;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        canCollect = true;
    }

    /// <summary>
    /// Ensures that if the prefab's default sprite does not match itemData, the sprite is updated to itemData.itemIcon.
    /// </summary>
    public void UpdateVisual()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (itemData != null && itemData.itemIcon != null)
        {
            if (sr != null && sr.sprite != itemData.itemIcon)
            {
                sr.sprite = itemData.itemIcon;
            }
        }
        EnsureRarityGlow(sr);
    }

    private void EnsureRarityGlow(SpriteRenderer itemSr)
    {
        if (itemData == null) return;

        if (glowRenderer == null)
        {
            Transform existing = transform.Find("RarityGlow");
            if (existing != null)
            {
                glowRenderer = existing.GetComponent<SpriteRenderer>();
            }
            if (glowRenderer == null)
            {
                GameObject glowGO = new GameObject("RarityGlow");
                glowGO.transform.SetParent(transform, false);
                glowGO.transform.localPosition = new Vector3(0f, -0.10f, 0f);
                glowRenderer = glowGO.AddComponent<SpriteRenderer>();
            }
            else
            {
                glowRenderer.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            }
        }

        if (_cachedGlowSprite == null)
        {
            _cachedGlowSprite = CreateRadialGlowSprite();
        }
        if (_cachedGlowMat == null)
        {
            _cachedGlowMat = CreateAdditiveMaterial(_cachedGlowSprite.texture);
        }

        glowRenderer.sprite = _cachedGlowSprite;
        if (_cachedGlowMat != null) glowRenderer.sharedMaterial = _cachedGlowMat;
        if (itemSr != null)
        {
            glowRenderer.sortingLayerID = itemSr.sortingLayerID;
            glowRenderer.sortingOrder = Mathf.Max(0, itemSr.sortingOrder - 1);
        }

        float itemWorldSpan = 0.6f;
        if (itemSr != null && itemSr.sprite != null)
        {
            itemWorldSpan = Mathf.Max(itemSr.sprite.bounds.size.x, itemSr.sprite.bounds.size.y);
        }

        ItemData.ItemRarity rarity = itemData.GetRarity();
        glowBaseColor = rarity switch
        {
            ItemData.ItemRarity.Epic => new Color(1.0f, 0.56f, 0.10f, 0.62f),   // Vàng cam rực cháy
            ItemData.ItemRarity.Rare => new Color(0.28f, 0.68f, 1.0f, 0.48f),  // Xanh lam phép thuật
            _ => new Color(0.88f, 0.93f, 1.0f, 0.28f)                          // Trắng bạc dịu
        };
        float rarityMult = rarity switch
        {
            ItemData.ItemRarity.Epic => 1.25f,
            ItemData.ItemRarity.Rare => 1.05f,
            _ => 0.85f
        };
        glowBaseScale = itemWorldSpan * rarityMult;
        glowRenderer.transform.localScale = new Vector3(glowBaseScale, glowBaseScale * 0.55f, 1f);
        glowRenderer.color = glowBaseColor;
        glowPulseOffset = Random.Range(0f, Mathf.PI * 2f);

        // Vertical light beam (outer colored glow + white-hot core) shooting straight up
        if (_cachedBeamSprite == null)
        {
            _cachedBeamSprite = CreateVerticalBeamSprite();
        }
        if (_cachedBeamMat == null)
        {
            _cachedBeamMat = CreateAdditiveMaterial(_cachedBeamSprite.texture);
        }

        if (beamRenderer == null)
        {
            Transform existingBeam = transform.Find("LootBeam");
            if (existingBeam != null) beamRenderer = existingBeam.GetComponent<SpriteRenderer>();
            if (beamRenderer == null)
            {
                GameObject beamGO = new GameObject("LootBeam");
                beamGO.transform.SetParent(transform, false);
                beamGO.transform.localPosition = new Vector3(0f, -itemWorldSpan * 0.18f, 0f);
                beamRenderer = beamGO.AddComponent<SpriteRenderer>();
            }
        }

        beamRenderer.sprite = _cachedBeamSprite;
        if (_cachedBeamMat != null) beamRenderer.sharedMaterial = _cachedBeamMat;
        if (itemSr != null)
        {
            beamRenderer.sortingLayerID = itemSr.sortingLayerID;
            beamRenderer.sortingOrder = Mathf.Max(0, itemSr.sortingOrder - 1);
        }

        if (beamCoreRenderer == null)
        {
            Transform existingCore = transform.Find("LootBeamCore");
            if (existingCore != null) beamCoreRenderer = existingCore.GetComponent<SpriteRenderer>();
            if (beamCoreRenderer == null)
            {
                GameObject coreGO = new GameObject("LootBeamCore");
                coreGO.transform.SetParent(transform, false);
                coreGO.transform.localPosition = new Vector3(0f, -itemWorldSpan * 0.18f, 0f);
                beamCoreRenderer = coreGO.AddComponent<SpriteRenderer>();
            }
        }

        beamCoreRenderer.sprite = _cachedBeamSprite;
        if (_cachedBeamMat != null) beamCoreRenderer.sharedMaterial = _cachedBeamMat;
        if (itemSr != null)
        {
            beamCoreRenderer.sortingLayerID = itemSr.sortingLayerID;
            beamCoreRenderer.sortingOrder = Mathf.Max(0, itemSr.sortingOrder - 1);
        }

        // Compensate for parent transform scale so beam dimensions stay consistent in world units
        float parentScaleY = Mathf.Max(0.25f, Mathf.Abs(transform.localScale.y));
        float parentScaleX = Mathf.Max(0.25f, Mathf.Abs(transform.localScale.x));
        float beamWorldWidth = rarity switch
        {
            ItemData.ItemRarity.Epic => 0.68f,
            ItemData.ItemRarity.Rare => 0.36f,
            _ => 0.14f
        };
        float beamWorldHeight = rarity switch
        {
            ItemData.ItemRarity.Epic => 4.2f,
            ItemData.ItemRarity.Rare => 2.5f,
            _ => 1.0f
        };

        beamBaseScale = new Vector3(beamWorldWidth / parentScaleX, beamWorldHeight / parentScaleY, 1f);
        beamRenderer.transform.localScale = beamBaseScale;
        Color beamCol = glowBaseColor;
        beamCol.a = rarity switch
        {
            ItemData.ItemRarity.Epic => 0.94f,
            ItemData.ItemRarity.Rare => 0.76f,
            _ => 0.32f
        };
        beamRenderer.color = beamCol;

        // White-hot inner beam core
        float coreRatio = rarity switch
        {
            ItemData.ItemRarity.Epic => 0.34f,
            ItemData.ItemRarity.Rare => 0.30f,
            _ => 0.24f
        };
        beamCoreBaseScale = new Vector3((beamWorldWidth * coreRatio) / parentScaleX, (beamWorldHeight * 0.94f) / parentScaleY, 1f);
        beamCoreRenderer.transform.localScale = beamCoreBaseScale;
        beamCoreRenderer.color = new Color(1f, 0.98f, 0.94f, rarity switch
        {
            ItemData.ItemRarity.Epic => 0.94f,
            ItemData.ItemRarity.Rare => 0.70f,
            _ => 0.26f
        });

        // Rising light sparks for Rare & Epic drops
        if (rarity != ItemData.ItemRarity.Common)
        {
            EnsureBeamSparks(rarity, itemSr, glowBaseColor, beamWorldHeight / parentScaleY, parentScaleX, parentScaleY);
        }
        else if (sparkParticles != null && sparkParticles.isPlaying)
        {
            sparkParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void EnsureBeamSparks(ItemData.ItemRarity rarity, SpriteRenderer itemSr, Color color, float localHeight, float parentScaleX, float parentScaleY)
    {
        if (sparkParticles == null)
        {
            Transform existing = transform.Find("LootSparks");
            if (existing != null) sparkParticles = existing.GetComponent<ParticleSystem>();
            if (sparkParticles == null)
            {
                GameObject psGO = new GameObject("LootSparks");
                psGO.transform.SetParent(transform, false);
                psGO.transform.localPosition = Vector3.zero;
                sparkParticles = psGO.AddComponent<ParticleSystem>();
            }
        }

        if (_cachedSparkTex == null) _cachedSparkTex = CreateSparkTexture();
        if (_cachedSparkMat == null) _cachedSparkMat = CreateAdditiveMaterial(_cachedSparkTex);

        var main = sparkParticles.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.startColor = new Color(Mathf.Lerp(color.r, 1f, 0.35f), Mathf.Lerp(color.g, 1f, 0.35f), Mathf.Lerp(color.b, 1f, 0.35f), 0.95f);
        main.maxParticles = 18;

        var emission = sparkParticles.emission;
        emission.rateOverTime = rarity == ItemData.ItemRarity.Epic ? 14f : 7f;

        var shape = sparkParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        float sparkWidth = rarity == ItemData.ItemRarity.Epic ? 0.42f : 0.24f;
        shape.scale = new Vector3(sparkWidth / parentScaleX, 0.08f / parentScaleY, 0.01f);

        var vel = sparkParticles.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.10f, 0.10f);
        vel.y = new ParticleSystem.MinMaxCurve(localHeight * 0.45f, localHeight * 0.72f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var colLife = sparkParticles.colorOverLifetime;
        colLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.5f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = grad;

        var psRenderer = sparkParticles.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            if (_cachedSparkMat != null) psRenderer.sharedMaterial = _cachedSparkMat;
            if (itemSr != null)
            {
                psRenderer.sortingLayerID = itemSr.sortingLayerID;
                psRenderer.sortingOrder = itemSr.sortingOrder + 1;
            }
        }

        if (!sparkParticles.isPlaying) sparkParticles.Play();
    }

    private static Material CreateAdditiveMaterial(Texture2D texture)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                     ?? Shader.Find("Sprites/Default");
        if (shader == null) return null;

        Material mat = new Material(shader);
        if (texture != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
        }

        if (shader.name.Contains("Particles/Unlit"))
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // Additive
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }
        return mat;
    }

    private static Texture2D CreateSparkTexture()
    {
        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / (size * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return tex;
    }

    private float glowBaseScale = 1f;

    private static Sprite CreateVerticalBeamSprite()
    {
        const int width = 16;
        const int height = 64;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        float centerX = (width - 1) * 0.5f;

        for (int y = 0; y < height; y++)
        {
            float y01 = y / (float)(height - 1);
            // Smooth base fade-in at bottom, strong lower shaft, long fade-out toward top
            float vFade = Mathf.Clamp01(y01 / 0.10f) * Mathf.Pow(1f - y01, 1.45f);

            for (int x = 0; x < width; x++)
            {
                float dx01 = Mathf.Abs(x - centerX) / (width * 0.5f);
                float hFade = Mathf.Exp(-Mathf.Pow(dx01 / 0.42f, 2f)) * Mathf.Clamp01(1f - dx01);
                float alpha = Mathf.Clamp01(hFade * vFade);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.06f), 64f);
    }

    private static Sprite CreateRadialGlowSprite()
    {
        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = (size - 1) * 0.5f;
        float maxRadius = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist01 = Mathf.Sqrt(dx * dx + dy * dy) / maxRadius;
                float alpha = 0f;
                if (dist01 < 1f)
                {
                    // Smooth compact base flare without a thick outer border ring
                    alpha = Mathf.Pow(1f - dist01, 2.2f) * 0.72f;
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
    }

    public void PlayDropEffect()
    {
        UpdateVisual();
        float randomX = Random.Range(-horizontalForce, horizontalForce);

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.linearVelocity = new Vector2(randomX, jumpForce);
        }

        StartCoroutine(StopDrop());
    }

    public void PlayDirectedArcDrop(Vector3 startPos, Vector3 endPos, float arcHeight = 0.95f, float duration = 0.56f)
    {
        UpdateVisual();
        canCollect = false;
        isMoving = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
        }

        StartCoroutine(DirectedArcRoutine(startPos, endPos, arcHeight, duration));
    }

    private IEnumerator DirectedArcRoutine(Vector3 startPos, Vector3 endPos, float arcHeight, float duration)
    {
        startPos.z = 0f;
        endPos.z = 0f;
        float safeDuration = Mathf.Max(0.15f, duration);
        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            Vector3 flatPos = Vector3.Lerp(startPos, endPos, t);
            float hopOffset = Mathf.Sin(t * Mathf.PI) * arcHeight;
            transform.position = flatPos + new Vector3(0f, hopOffset, 0f);
            yield return null;
        }

        transform.position = endPos;
        collectCooldownUntil = Time.time + 0.14f;
        canCollect = true;
    }

    private IEnumerator StopDrop()
    {
        yield return new WaitForSeconds(dropTime);

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        canCollect = true;
    }

    public void StartMove(GameObject targetPlayer)
    {
        if (isMoving || Time.time < collectCooldownUntil) return;
        EnsureItemContainer();
        if (itemContainer != null && itemData != null && !itemContainer.CanAddItem(itemData, Mathf.Max(1, amount)))
        {
            return;
        }

        player = targetPlayer;
        isMoving = true;

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void Update()
    {
        if (glowRenderer != null)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f + glowPulseOffset);
            Color c = glowBaseColor;
            c.a = glowBaseColor.a * Mathf.Lerp(0.65f, 1.0f, pulse);
            glowRenderer.color = c;
            float s = glowBaseScale * Mathf.Lerp(0.94f, 1.08f, pulse);
            glowRenderer.transform.localScale = new Vector3(s, s * 0.55f, 1f);

            if (beamRenderer != null)
            {
                Color bc = glowBaseColor;
                float maxBeamAlpha = itemData != null && itemData.GetRarity() == ItemData.ItemRarity.Epic ? 0.94f :
                                     (itemData != null && itemData.GetRarity() == ItemData.ItemRarity.Rare ? 0.76f : 0.32f);
                bc.a = maxBeamAlpha * Mathf.Lerp(0.75f, 1.0f, pulse);
                beamRenderer.color = bc;
                beamRenderer.transform.localScale = new Vector3(
                    beamBaseScale.x * Mathf.Lerp(0.92f, 1.06f, pulse),
                    beamBaseScale.y * Mathf.Lerp(0.95f, 1.08f, pulse),
                    1f
                );
            }

            if (beamCoreRenderer != null)
            {
                float coreAlpha = itemData != null && itemData.GetRarity() == ItemData.ItemRarity.Epic ? 0.94f :
                                  (itemData != null && itemData.GetRarity() == ItemData.ItemRarity.Rare ? 0.70f : 0.26f);
                beamCoreRenderer.color = new Color(1f, 0.98f, 0.94f, coreAlpha * Mathf.Lerp(0.78f, 1.0f, pulse));
                beamCoreRenderer.transform.localScale = new Vector3(
                    beamCoreBaseScale.x * Mathf.Lerp(0.90f, 1.08f, pulse),
                    beamCoreBaseScale.y * Mathf.Lerp(0.95f, 1.08f, pulse),
                    1f
                );
            }
        }

        if (player == null)
        {
            EnsurePlayer();
            if (player == null) return;
        }

        // Auto-magnet: If player is within 3.0m AND bag has room, automatically pull item into player's bag
        if (canCollect && !isMoving && Time.time >= collectCooldownUntil)
        {
            float distSq = (transform.position - player.transform.position).sqrMagnitude;
            if (distSq <= 9.0f) // 3.0m radius
            {
                EnsureItemContainer();
                bool hasRoom = itemContainer == null || itemData == null || itemContainer.CanAddItem(itemData, Mathf.Max(1, amount));
                if (hasRoom)
                {
                    StartMove(player);
                }
                else if (distSq <= 0.45f)
                {
                    collectCooldownUntil = Time.time + 3.5f;
                    DamagePopupManager.ShowText(transform.position + Vector3.up * 0.6f, "Ba Lô Đã Đầy!", new Color(1f, 0.4f, 0.4f), 2.8f);
                }
            }
        }

        if (!isMoving || !canCollect) return;

        float dist = Vector3.Distance(transform.position, player.transform.position);
        float currentSpeed = Mathf.Max(moveSpeed, moveSpeed * (2.8f / Mathf.Max(0.4f, dist)));

        transform.position = Vector3.MoveTowards(
            transform.position,
            player.transform.position,
            currentSpeed * Time.deltaTime
        );

        if ((transform.position - player.transform.position).sqrMagnitude < 0.6f)
        {
            Collect();
        }
    }

    private void EnsurePlayer()
    {
        if (player != null) return;
        if (PlayerMovement.Instance != null) player = PlayerMovement.Instance.gameObject;
        else if (PlayerStats.Instance != null) player = PlayerStats.Instance.gameObject;
        else if (Time.time >= nextPlayerSearchTime)
        {
            nextPlayerSearchTime = Time.time + 0.5f;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p;
        }
    }

    private void EnsureItemContainer()
    {
        if (itemContainer != null) return;
        if (PlayerStats.Instance != null && PlayerStats.Instance.itemContainer != null)
        {
            itemContainer = PlayerStats.Instance.itemContainer;
        }
        else if (player != null && player.TryGetComponent(out PlayerStats ps))
        {
            itemContainer = ps.itemContainer;
        }
        else
        {
            PlayerStats foundPs = FindFirstObjectByType<PlayerStats>();
            if (foundPs != null) itemContainer = foundPs.itemContainer;
        }
    }

    private void Collect()
    {
        EnsureItemContainer();

        if (itemContainer == null || itemData == null)
        {
            isMoving = false;
            collectCooldownUntil = Time.time + 0.5f;
            return;
        }

        int addAmt = Mathf.Max(1, amount);
        if (!itemContainer.CanAddItem(itemData, addAmt))
        {
            // Backpack full: Do not collect or destroy dropped item; long cooldown avoids spam
            isMoving = false;
            collectCooldownUntil = Time.time + 3.5f;
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.6f, "Ba Lô Đã Đầy!", new Color(1f, 0.4f, 0.4f), 2.8f);
            return;
        }

        bool added = itemContainer.AddItem(itemData, addAmt);
        if (!added)
        {
            isMoving = false;
            collectCooldownUntil = Time.time + 1.5f;
            return;
        }

        canCollect = false;
        isMoving = false;
        PlayerStats.Instance?.SaveBackpack(false);

        if (VFXManager.Instance != null)
        {
            VFXManager.Instance.PlayItemPickup(transform.position);
        }

        Destroy(gameObject);
    }
}