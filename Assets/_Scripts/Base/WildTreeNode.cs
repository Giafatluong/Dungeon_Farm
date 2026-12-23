using UnityEngine;

/// <summary>
/// Multi-stage wild tree spawned organically on non-farmable empty grass areas.
/// Keeps its root Transform and trunk collider anchored at the grass tile while offsetting
/// its child Visual SpriteRenderer vertically so the trunk base stays planted across all stages.
/// </summary>
[RequireComponent(typeof(ResourceNode))]
public class WildTreeNode : MonoBehaviour
{
    public enum TreeSpecies
    {
        Oak = 0,
        Birch = 1,
        Spruce = 2,
        FruitWild = 3
    }

    public string treeId;
    public TreeSpecies species = TreeSpecies.Oak;
    public int stage = 0; // 0 = Sapling, 1 = Young, 2 = Mature
    public int daysInStage = 0;

    private SpriteRenderer visualRenderer;
    private Transform visualTransform;
    private CircleCollider2D trunkCollider;
    private ResourceNode resourceNode;
    private System.Action<WildTreeNode> onChoppedCallback;

    public const int MaxStage = 2;

    private void Awake()
    {
        EnsureVisualChild();
        resourceNode = GetComponent<ResourceNode>();
        trunkCollider = GetComponent<CircleCollider2D>();

        if (resourceNode != null)
        {
            resourceNode.manageLifecycleExternally = true;
            resourceNode.spriteRenderer = visualRenderer;
            resourceNode.OnNodeDepleted -= HandleDepleted;
            resourceNode.OnNodeDepleted += HandleDepleted;
        }
    }

    private void OnDestroy()
    {
        if (resourceNode != null)
        {
            resourceNode.OnNodeDepleted -= HandleDepleted;
        }
    }

    private void EnsureVisualChild()
    {
        if (visualTransform == null)
        {
            visualTransform = transform.Find("Visual");
            if (visualTransform == null)
            {
                GameObject visGO = new GameObject("Visual");
                visGO.transform.SetParent(transform, false);
                visualTransform = visGO.transform;
            }
        }
        if (visualRenderer == null)
        {
            visualRenderer = visualTransform.GetComponent<SpriteRenderer>() ?? visualTransform.gameObject.AddComponent<SpriteRenderer>();
        }
    }

    public void Initialize(string id, TreeSpecies treeSpecies, int initialStage, int initialDaysInStage, System.Action<WildTreeNode> onChopped)
    {
        treeId = id;
        species = treeSpecies;
        stage = Mathf.Clamp(initialStage, 0, MaxStage);
        daysInStage = Mathf.Max(0, initialDaysInStage);
        onChoppedCallback = onChopped;
        ApplyStageVisuals(resetHealth: true);
    }

    /// <summary>
    /// Advances growth by 1 day. Returns true if the visual growth stage changed.
    /// Stage 0 (Sapling) -> Stage 1 (Young) after 1 day.
    /// Stage 1 (Young) -> Stage 2 (Mature) after 2 days.
    /// </summary>
    public bool AdvanceOneDay()
    {
        if (stage >= MaxStage) return false;

        daysInStage++;
        int requiredDays = stage == 0 ? 1 : 2;
        if (daysInStage >= requiredDays)
        {
            stage++;
            daysInStage = 0;
            ApplyStageVisuals(resetHealth: true);
            return true;
        }
        return false;
    }

    public void ApplyStageVisuals(bool resetHealth)
    {
        EnsureVisualChild();
        if (resourceNode == null) resourceNode = GetComponent<ResourceNode>();

        Sprite stageSprite = WildTreeManager.GetStageSprite(species, stage);
        ResourceNodeData stageData = WildTreeManager.GetStageResourceData(stage);

        float scale = stage == 0 ? 0.85f : 1.0f;
        float offsetY = GetVisualOffsetY(species, stage) * scale;

        visualTransform.localPosition = new Vector3(0f, offsetY, 0f);
        visualTransform.localScale = new Vector3(scale, scale, 1f);

        if (visualRenderer != null)
        {
            visualRenderer.sortingLayerID = 0;
            visualRenderer.sortingOrder = 4;
            if (stageSprite != null) visualRenderer.sprite = stageSprite;
            visualRenderer.enabled = true;
        }

        // Collider only on Young & Mature trunks so tiny sprouts never snag walking paths
        if (stage == 0)
        {
            if (trunkCollider != null)
            {
                trunkCollider.enabled = false;
            }
        }
        else
        {
            if (trunkCollider == null)
            {
                trunkCollider = gameObject.AddComponent<CircleCollider2D>();
            }
            trunkCollider.enabled = true;
            trunkCollider.isTrigger = false;
            trunkCollider.radius = stage == 1 ? 0.18f : 0.25f;
            trunkCollider.offset = Vector2.zero;
        }

        if (resourceNode != null)
        {
            resourceNode.manageLifecycleExternally = true;
            resourceNode.spriteRenderer = visualRenderer;
            resourceNode.nodeCollider = trunkCollider;
            resourceNode.SetStageConfiguration(stageData, stageSprite, resetHealth);
        }
    }

    /// <summary>
    /// Compensates for Kenmi's center (0.5, 0.5) sprite pivots across different sheet heights
    /// (64px Fruit_Tree_Stages, 48px Small trees, 80px Big trees) so trunk bases remain planted at local Y=0.
    /// </summary>
    private static float GetVisualOffsetY(TreeSpecies s, int treeStage)
    {
        if (treeStage <= 0) return 1.35f; // Fruit_Tree_Stages (64px = 4u)
        if (treeStage == 1)
        {
            return s == TreeSpecies.FruitWild ? 1.35f : 1.05f; // Small sheets (48px = 3u)
        }
        return s == TreeSpecies.FruitWild ? 1.35f : 1.85f; // Big sheets (80px = 5u)
    }

    private void HandleDepleted(ResourceNode node)
    {
        onChoppedCallback?.Invoke(this);
        Destroy(gameObject);
    }
}
