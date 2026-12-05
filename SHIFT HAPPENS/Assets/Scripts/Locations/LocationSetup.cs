using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class LocationSetup : MonoBehaviour, ILocationBakeHolder
{
    [Header("Assets")]
    [SerializeField] private LocationBake bake;
    [SerializeField] private LocationOverrides overrides;

    [Header("Scene")]
    [SerializeField] private Tilemap floorTilemap;

    [Header("Generation")]
    [SerializeField, Min(0.25f)] private float cellSize = 2f;
    [SerializeField, Min(0)] private int marginTiles = 2;
    [SerializeField, Min(1)] private int minFloorArea = 16;
    [SerializeField, Min(1)] private int minSpaceArea = 4;
    [SerializeField, Min(0f)] private float minRoomSize = 256f;
    [SerializeField, Range(0.05f, 1f)] private float minIdentityOverlap = 0.5f;
    [SerializeField, Min(0)] private int maxDoorGrow = 4;
    [SerializeField] private string propFolder = "Assets/Prefabs/Objects/WorldDecor";

    public LocationBake Bake => bake;
    public LocationOverrides Overrides => overrides;
    public Tilemap FloorTilemap => floorTilemap;
    public float CellSize => cellSize;
    public int MarginTiles => marginTiles;
    public int MaxDoorGrow => maxDoorGrow;
    public string PropFolder => propFolder;

    public GenerationSettings Settings => new GenerationSettings(minFloorArea, minSpaceArea, minIdentityOverlap, Mathf.CeilToInt(minRoomSize / (cellSize * cellSize)));
}
