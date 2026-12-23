using TMPro;
using UnityEngine;

/// <summary>
/// Mine Hub (Floor 10) shaft ladder allowing players to descend deeper into Mine Depths (1, 2, 3...)
/// where rarer ores spawn alongside stronger enemies.
/// </summary>
[DisallowMultipleComponent]
public class MineDescentInteractable : MonoBehaviour
{
    public int currentMineDepth = 1;
    public bool playerInRange { get; private set; }

    private DungeonTopDownManager manager;
    private SpriteRenderer sr;
    private CircleCollider2D triggerCol;
    private TextMeshPro worldBadge;
    private Transform playerTransform;
    private float nextSearchTime;

    public void Initialize(DungeonTopDownManager mgr, int depth)
    {
        manager = mgr;
        currentMineDepth = Mathf.Max(1, depth);
        SetupVisuals();
        RefreshLabel();
    }

    private void SetupVisuals()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 2; // Floor shaft pit stays below Y-sorted actors (10)
        sr.sprite = DungeonProceduralMapBuilder.LoadGeneratedSprite("Dng_MineShaftLadder")
                 ?? (RuntimeAssetRegistry.Instance != null ? RuntimeAssetRegistry.Instance.FindSprite("Cave_Entrance_0") : null);
        if (sr.sprite == null)
        {
            sr.sprite = CreateLadderSprite();
        }

        triggerCol = GetComponent<CircleCollider2D>();
        if (triggerCol == null) triggerCol = gameObject.AddComponent<CircleCollider2D>();
        triggerCol.isTrigger = true;
        triggerCol.radius = 1.6f;

        if (worldBadge == null)
        {
            GameObject go = new GameObject("MineDepthBadge");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            worldBadge = go.AddComponent<TextMeshPro>();
            worldBadge.fontSize = 2.9f;
            worldBadge.enableAutoSizing = true;
            worldBadge.fontSizeMin = 2.1f;
            worldBadge.fontSizeMax = 2.9f;
            worldBadge.textWrappingMode = TextWrappingModes.Normal;
            worldBadge.overflowMode = TextOverflowModes.Ellipsis;
            worldBadge.alignment = TextAlignmentOptions.Center;
            worldBadge.sortingOrder = 35;
            worldBadge.rectTransform.sizeDelta = new Vector2(7.0f, 1.8f);
            go.SetActive(false);
        }

        DungeonProceduralMapBuilder.AttachPointLight2D(gameObject, new Color(1f, 0.78f, 0.35f), 1.05f, 4.0f, 0.3f);
    }

    public void RefreshLabel()
    {
        if (worldBadge == null) return;
        int nextDepth = currentMineDepth + 1;
        int nextOreTier = DungeonOreTable.GetEffectiveDepthForMineDepth(nextDepth);
        string ores = DungeonOreTable.GetOreSummaryLabel(nextOreTier);
        worldBadge.text = $"<color=#FBBF24>[XUỐNG MỎ ĐỘ SÂU {nextDepth}]\nQuặng: {ores}</color>";
    }

    public string GetPromptLabel()
    {
        return $"Xuống Độ Sâu {currentMineDepth + 1}";
    }

    private void Update()
    {
        if (playerTransform == null && Time.time >= nextSearchTime)
        {
            nextSearchTime = Time.time + 0.5f;
            if (PlayerMovement.Instance != null) playerTransform = PlayerMovement.Instance.transform;
            else if (PlayerStats.Instance != null) playerTransform = PlayerStats.Instance.transform;
        }

        if (playerTransform != null)
        {
            float sqr = ((Vector2)transform.position - (Vector2)playerTransform.position).sqrMagnitude;
            playerInRange = sqr <= (2.0f * 2.0f);
            if (worldBadge != null)
            {
                bool showNear = sqr <= (4.8f * 4.8f);
                if (worldBadge.gameObject.activeSelf != showNear) worldBadge.gameObject.SetActive(showNear);
            }
        }

        if (playerInRange && WorldInteractionRouter.TryConsumeForTarget(this))
        {
            manager?.DescendMineDepth();
        }
    }

    private static Sprite CreateLadderSprite()
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16 * 16];
        Color bg = new Color(0.12f, 0.10f, 0.14f, 1f);
        Color wood = new Color(0.68f, 0.45f, 0.24f, 1f);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool rail = (x == 3 || x == 4 || x == 11 || x == 12);
                bool rung = (y == 3 || y == 7 || y == 11 || y == 14) && x >= 4 && x <= 11;
                pixels[y * 16 + x] = (rail || rung) ? wood : bg;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}
