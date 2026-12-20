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

    private void Awake()
    {
        cachedCollider = GetComponent<Collider2D>();
        cachedTilemap = GetComponent<Tilemap>();
    }

    public bool ContainsWorldPoint(Vector3 worldPos)
    {
        if (cachedTilemap != null)
        {
            Vector3Int cell = cachedTilemap.WorldToCell(worldPos);
            if (cachedTilemap.HasTile(cell)) return true;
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
        if (cachedTilemap != null)
        {
            return Vector2.Distance(playerPos, targetWorldPos) <= interactRange;
        }
        if (cachedCollider != null)
        {
            Vector2 closest = cachedCollider.ClosestPoint(playerPos);
            return Vector2.Distance(playerPos, closest) <= interactRange;
        }
        return Vector2.Distance(playerPos, targetWorldPos) <= interactRange;
    }

    public bool TryRefillWater()
    {
        return TryRefillWater(transform.position);
    }

    public bool TryRefillWater(Vector3 popupPos)
    {
        ItemData selectedItem = InventoryButton.selectedItem;
        if (selectedItem == null || selectedItem.itemType != ItemData.ItemType.Tool || selectedItem.toolType != ItemData.ToolType.WateringCan)
        {
            DamagePopupManager.ShowText(popupPos + Vector3.up * 0.8f, "Hãy chọn Bình tưới để múc nước!", Color.yellow, 2.2f);
            return false;
        }

        PlayerStats ps = PlayerStats.Instance;
        if (ps == null) return false;

        int maxCap = Mathf.Max(20, 20 * Mathf.Max(1, selectedItem.toolTier));
        if (ps.currentWater >= maxCap && ps.maxWater == maxCap)
        {
            DamagePopupManager.ShowText(popupPos + Vector3.up * 0.8f, "Bình tưới đã đầy nước!", new Color(0.4f, 0.85f, 1f), 2.0f);
            return false;
        }

        if (refillStaminaCost > 0 && !ps.ConsumeStamina(refillStaminaCost))
        {
            return false;
        }

        ps.RefillWater(maxCap);
        AudioManager.Instance?.PlayPlantSFX();
        PlayerActionAnimator.PlayToolAction(ItemData.ToolType.WateringCan, popupPos);
        DamagePopupManager.ShowText(popupPos + Vector3.up * 0.9f, $"Đã múc đầy nước ({ps.currentWater}/{ps.maxWater})", new Color(0.35f, 0.9f, 1f), 2.2f);
        return true;
    }
}
