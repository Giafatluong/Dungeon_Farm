using UnityEngine;

public enum PlaceableKind
{
    WoodChest,
    IronChest,
    GoldenChest
}

/// <summary>
/// Placeable world object item (e.g. extra Storage Chests crafted for Base/Farm zones).
/// </summary>
[CreateAssetMenu(fileName = "New Placeable", menuName = "Crafting/Placeable Item Data")]
public class PlaceableItemData : ItemData
{
    [Header("Placeable Settings")]
    public PlaceableKind placeableKind = PlaceableKind.WoodChest;
    public int chestSlotCapacity = 24;
    public string worldSpriteName = "Chest_Anim_0";
}
