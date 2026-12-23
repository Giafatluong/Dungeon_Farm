using UnityEngine;

public enum DungeonMarkerType
{
    PlayerSpawn,
    EntrancePortal,
    ExitPortal,
    EnemyPatrol,
    BossSpawn,
    ResourceOre,
    ResourceTree,
    EventAltar = 7,
    MerchantNPC = 8,
    TreasureChest = 9,
    FarmPlot = 13,
    WaterSource = 14,
    MineDescent = 15,
    Campfire = 16,
    ShortcutPortal = 17,
    LandmarkProp = 18
}

/// <summary>
/// Placed on designated child transforms inside a DungeonMapLayout prefab
/// to mark where runtime entities (enemies, ores, farm plots, portals) spawn.
/// </summary>
public class DungeonSpawnMarker : MonoBehaviour
{
    public DungeonMarkerType markerType = DungeonMarkerType.ResourceOre;
    public int subIndex = 0;
    [Range(0f, 1f)]
    public float spawnChance = 1f;

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = GetGizmoColor();
        Gizmos.DrawWireCube(transform.position, new Vector3(0.7f, 0.7f, 0.1f));
    }

    private Color GetGizmoColor()
    {
        switch (markerType)
        {
            case DungeonMarkerType.PlayerSpawn:
            case DungeonMarkerType.EntrancePortal: return Color.cyan;
            case DungeonMarkerType.ExitPortal: return Color.green;
            case DungeonMarkerType.EnemyPatrol: return new Color(1f, 0.45f, 0.25f);
            case DungeonMarkerType.BossSpawn: return Color.red;
            case DungeonMarkerType.ResourceOre: return new Color(0.85f, 0.75f, 0.35f);
            case DungeonMarkerType.ResourceTree: return new Color(0.3f, 0.8f, 0.35f);
            case DungeonMarkerType.EventAltar: return new Color(0.75f, 0.45f, 1f);
            case DungeonMarkerType.MerchantNPC: return Color.yellow;
            case DungeonMarkerType.FarmPlot: return new Color(0.6f, 0.4f, 0.2f);
            case DungeonMarkerType.WaterSource: return new Color(0.2f, 0.6f, 1f);
            case DungeonMarkerType.MineDescent: return new Color(1f, 0.6f, 0.1f);
            case DungeonMarkerType.ShortcutPortal: return new Color(0.85f, 0.45f, 1f);
            case DungeonMarkerType.LandmarkProp: return new Color(0.75f, 0.75f, 0.75f);
            default: return Color.white;
        }
    }
#endif
}
