using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Root component on each Top-Down Dungeon Map Prefab Layout.
/// Provides Tilemap biome tinting, camera bounds, and marker queries.
/// </summary>
public class DungeonMapLayout : MonoBehaviour
{
    public string layoutId = "MapLayout_Exploration_A";
    public MapLayoutCategory layoutCategory = MapLayoutCategory.ExplorationA;

    [Header("World Bounds (for CameraController)")]
    public Vector2 boundsMin = new Vector2(-14f, -11f);
    public Vector2 boundsMax = new Vector2(14f, 11f);

    [Header("Tilemap Layers")]
    public Tilemap floorTilemap;
    public Tilemap wallTilemap;
    public Tilemap waterTilemap;
    public Tilemap decorTilemap;

    private DungeonSpawnMarker[] _cachedMarkers;

    public DungeonSpawnMarker[] CollectMarkers()
    {
        if (_cachedMarkers == null || _cachedMarkers.Length == 0)
        {
            _cachedMarkers = GetComponentsInChildren<DungeonSpawnMarker>(true);
        }
        return _cachedMarkers;
    }

    public List<DungeonSpawnMarker> GetMarkers(DungeonMarkerType type)
    {
        var all = CollectMarkers();
        var result = new List<DungeonSpawnMarker>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].markerType == type)
            {
                result.Add(all[i]);
            }
        }
        return result;
    }

    public void ApplyBiomeTheme(DungeonBiome biome, int floorNumber)
    {
        DungeonFloorCatalog.GetBiomePalette(biome, out Color floorTint, out Color wallTint, out Color ambientLight);

        if (floorTilemap != null) floorTilemap.color = floorTint;
        if (wallTilemap != null) wallTilemap.color = wallTint;

        if (waterTilemap != null)
        {
            if (biome == DungeonBiome.GeothermalDepths)
                waterTilemap.color = new Color(1.0f, 0.45f, 0.22f, 1f); // Warm geothermal spring
            else if (biome == DungeonBiome.CrystalCitadel)
                waterTilemap.color = new Color(0.62f, 0.92f, 1.0f, 1f); // Crystal pool
            else if (biome == DungeonBiome.MoonlightSanctum)
                waterTilemap.color = new Color(0.55f, 0.72f, 1.0f, 1f); // Moonlit water
            else
                waterTilemap.color = Color.white;
        }

        // Tint scene Global Light 2D to match biome mood while leaving contrast for local point lights
        bool isSafeOrFarm = DungeonFloorCatalog.IsSafeHubFloor(floorNumber);
        var lights = Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global)
            {
                lights[i].color = ambientLight;
                if (floorNumber == 60 || biome == DungeonBiome.MoonlightSanctum)
                    lights[i].intensity = 0.78f;
                else if (isSafeOrFarm)
                    lights[i].intensity = 0.92f;
                else
                    lights[i].intensity = 0.84f;
            }
        }
    }
}
