using System;
using System.Collections.Generic;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class LocationSetup : MonoBehaviour, ILocationBakeHolder
{
    [Serializable]
    public struct NamedText
    {
        public string name;
        public LocalizedString text;
    }

    [Header("Assets")]
    [SerializeField] private LocationBake bake;
    [SerializeField] private LocationOverrides overrides;

    [Header("Scene")]
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private List<Tilemap> wallTilemaps = new List<Tilemap>();

    [Header("Names")]
    [SerializeField] private List<RoomType> roomTypes = new List<RoomType>();
    [SerializeField] private LocalizedString[] floorNames = new LocalizedString[0];
    [SerializeField] private List<NamedText> customNames = new List<NamedText>();
    [SerializeField] private LocalizedString partFormat;

    [Header("Generation")]
    [SerializeField, Min(0.25f)] private float cellSize = 2f;
    [SerializeField, Min(0)] private int marginTiles = 2;
    [SerializeField, Min(0f)] private float minFloorSize = 1600f;
    [SerializeField] private bool ignoreOutside = true;
    [SerializeField, Min(1)] private int minSpaceArea = 4;
    [SerializeField, Min(0f)] private float minRoomSize = 128f;
    [SerializeField, Min(0f)] private float subAreaOpeningWidth = 8f;
    [SerializeField, Min(0f)] private float minSubAreaSize = 128f;
    [SerializeField, Range(0.05f, 1f)] private float minIdentityOverlap = 0.5f;
    [SerializeField, Min(0)] private int maxDoorGrow = 4;
    [SerializeField] private string propFolder = "Assets/Prefabs/Objects/WorldDecor";
    [SerializeField] private bool includePropColliders;

    public static LocationSetup Active { get; private set; }

    public LocationBake Bake => bake;
    public LocationOverrides Overrides => overrides;
    public Tilemap FloorTilemap => floorTilemap;
    public IReadOnlyList<Tilemap> WallTilemaps => wallTilemaps;
    public float CellSize => cellSize;
    public int MarginTiles => marginTiles;
    public int MaxDoorGrow => maxDoorGrow;
    public string PropFolder => propFolder;
    public bool IncludePropColliders => includePropColliders;
    public LocalizedString PartFormat => partFormat;

    public GenerationSettings Settings => new GenerationSettings(CellsIn(minFloorSize), minSpaceArea, minIdentityOverlap, CellsIn(minRoomSize), ignoreOutside, Mathf.CeilToInt(subAreaOpeningWidth / cellSize / 2f), CellsIn(minSubAreaSize));

    private void Awake()
    {
        Active = this;
        if (bake != null && bake.HasMap) LocationServices.Register(bake.Map);
    }

    private void OnDestroy()
    {
        if (bake != null && bake.HasMap) LocationServices.Unregister(bake.Map);
        if (Active == this) Active = null;
    }

    public RoomType FindType(string id) => roomTypes.Find(type => type != null && type.Id == id);

    public LocalizedString FloorName(int floor) => floor >= 0 && floor < floorNames.Length ? floorNames[floor] : null;

    public LocalizedString CustomName(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;

        int index = customNames.FindIndex(entry => entry.name == name);
        return index >= 0 ? customNames[index].text : null;
    }

    private int CellsIn(float worldArea) => Mathf.CeilToInt(worldArea / (cellSize * cellSize));
}
