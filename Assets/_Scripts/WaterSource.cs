using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Attach to any Well, Pond, or River (Collider2D or Tilemap) so players holding a WateringCan can refill water.
/// </summary>
public class WaterSource : MonoBehaviour
{
    public float interactRange = 2.8f;
    public int refillStaminaCost = 1;

    private Collider2D cachedCollider;
    private Tilemap cachedTilemap;
    private TilemapRenderer cachedTilemapRenderer;
    private Tilemap bridgeTilemap;
    private bool isWellObject;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider2D>();
        cachedTilemap = GetComponent<Tilemap>();
        cachedTilemapRenderer = GetComponent<TilemapRenderer>();
        bridgeTilemap = GameObject.Find("AutoMap_Bridges")?.GetComponent<Tilemap>();
        isWellObject = gameObject.name.IndexOf("Well", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public bool ContainsWorldPoint(Vector3 worldPos)
    {
        if (bridgeTilemap != null && bridgeTilemap.HasTile(bridgeTilemap.WorldToCell(worldPos)))
        {
            return false;
        }
        if (cachedTilemap != null)
        {
            Vector3Int cell = cachedTilemap.WorldToCell(worldPos);
            if (cachedTilemap.HasTile(cell)) return true;
            if (isWellObject)
            {
                if (cachedTilemap.HasTile(cell + Vector3Int.down)) return true;
                if (cachedTilemapRenderer != null)
                {
                    Bounds b = cachedTilemapRenderer.bounds;
                    b.Expand(new Vector3(0.25f, 0.25f, 2f));
                    if (b.Contains(new Vector3(worldPos.x, worldPos.y, b.center.z))) return true;
                }
            }
        }
        if (cachedCollider != null)
        {
            if (cachedCollider.OverlapPoint(worldPos)) return true;
        }
        return false;
    }

    public bool IsPlayerInRange(Vector3 playerPos)
    {
        return IsPlayerInRange(playerPos, transform.position);
    }

    public bool IsPlayerInRange(Vector3 playerPos, Vector3 targetWorldPos)
    {
        if (cachedCollider != null)
        {
            Vector2 closest = cachedCollider.ClosestPoint(playerPos);
            return Vector2.Distance(playerPos, closest) <= interactRange;
        }
        if (isWellObject && cachedTilemapRenderer != null)
        {
            Vector2 closest = cachedTilemapRenderer.bounds.ClosestPoint(playerPos);
            return Vector2.Distance(playerPos, closest) <= interactRange;
        }
        if (cachedTilemap != null)
        {
            return Vector2.Distance(playerPos, targetWorldPos) <= interactRange;
        }
        return Vector2.Distance(playerPos, targetWorldPos) <= interactRange;
    }

    public bool TryRefillWater()
    {
        return TryRefillWater(transform.position);
    }

    public bool TryRefillWater(Vector3 popupPos)
    {
        ItemData selectedItem = PlayerEquipmentManager.ResolveUsableTool(ItemData.ToolType.WateringCan, includeBackpack: false);
        if (selectedItem == null)
        {
            DamagePopupManager.ShowText(popupPos + Vector3.up * 0.6f, "Hãy chọn Bình Tưới trên Hotbar để múc nước!", Color.yellow, 1.8f);
            return false;
        }

        PlayerStats ps = PlayerStats.Instance;
        if (ps == null) return false;

        int maxCap = selectedItem is ToolData td
            ? td.GetEffectiveWaterCapacity()
            : Mathf.Max(20, 20 * Mathf.Max(1, selectedItem.toolTier));
        if (ps.currentWater >= maxCap && ps.maxWater == maxCap)
        {
            DamagePopupManager.ShowText(popupPos + Vector3.up * 0.6f, $"Bình đã đầy nước ({ps.currentWater}/{maxCap})!", new Color(0.45f, 0.88f, 1f), 1.5f);
            return false;
        }

        if (refillStaminaCost > 0 && !ps.ConsumeToolStamina(selectedItem, refillStaminaCost))
        {
            return false;
        }

        ps.RefillWater(maxCap);
        AudioManager.Instance?.PlayPlantSFX();
        PlayerActionAnimator.PlayRefillWaterAction(popupPos);
        DamagePopupManager.ShowText(popupPos + Vector3.up * 0.7f, $"Đã múc đầy nước ({maxCap}/{maxCap})!", new Color(0.35f, 0.90f, 1f), 1.6f);
        return true;
    }
}
