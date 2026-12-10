using System;
using System.Collections.Generic;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class LocationSetup : MonoBehaviour, ILocationSetupTarget
{
    [Serializable]
    public struct NamedText
    {
        public string name;
        public LocalizedString text;
    }

    [Serializable]
    public struct GenerationConfig
    {
        [Min(0.25f)] public float cellSize;
        [Min(0)] public int marginTiles;
        [Min(0f)] public float minFloorSize;
        public bool ignoreOutside;
        [Min(1)] public int minSpaceArea;
        [Min(0f)] public float minRoomSize;
        [Min(0f)] public float subAreaOpeningWidth;
        [Range(0.05f, 1f)] public float minIdentityOverlap;
        [Min(0)] public int maxDoorGrow;
        public string propFolder;
        public bool includePropColliders;

        public static GenerationConfig Default => new GenerationConfig
        {
            cellSize = 2f,
            marginTiles = 2,
            minFloorSize = 1600f,
            ignoreOutside = true,
            minSpaceArea = 4,
            minRoomSize = 128f,
            subAreaOpeningWidth = 8f,
            minIdentityOverlap = 0.5f,
            maxDoorGrow = 4,
            propFolder = "Assets/Prefabs/Objects/WorldDecor",
            includePropColliders = false
        };

        public GenerationSettings ToSettings() => new GenerationSettings(
            CellsIn(minFloorSize),
            minSpaceArea,
            minIdentityOverlap,
            CellsIn(minRoomSize),
            ignoreOutside,
            Mathf.CeilToInt(subAreaOpeningWidth / cellSize));

        private int CellsIn(float worldArea) => Mathf.CeilToInt(worldArea / (cellSize * cellSize));
    }

    [Header("Runtime Assets & Scene")]
    [SerializeField] private LocationBake bake;
    [SerializeField] private LocationOverrides overrides;
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private List<Tilemap> wallTilemaps = new List<Tilemap>();
    [SerializeField] private List<TileBase> wallTiles = new List<TileBase>();
    [SerializeField] private List<TileBase> ignoredFloorTiles = new List<TileBase>();

    [Header("Runtime Names")]
    [SerializeField] private List<RoomType> roomTypes = new List<RoomType>();
    [SerializeField] private LocalizedString[] floorNames = Array.Empty<LocalizedString>();
    [SerializeField] private List<NamedText> customNames = new List<NamedText>();
    [SerializeField] private LocalizedString partFormat;

    [Header("Generation / Bake")]
    [SerializeField] private GenerationConfig generation = GenerationConfig.Default;

    public static LocationSetup Active { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Active = null;
    }

    public GameObject GameObject => gameObject;
    public LocationBake Bake => bake;
    public LocationOverrides Overrides => overrides;
    public Tilemap FloorTilemap => floorTilemap;
    public IReadOnlyList<Tilemap> WallTilemaps => wallTilemaps;
    public IReadOnlyList<TileBase> WallTiles => wallTiles;
    public IReadOnlyList<TileBase> IgnoredFloorTiles => ignoredFloorTiles;
    public GenerationConfig Generation => generation;
    public float CellSize => generation.cellSize;
    public int MarginTiles => generation.marginTiles;
    public int MaxDoorGrow => generation.maxDoorGrow;
    public string PropFolder => generation.propFolder;
    public bool IncludePropColliders => generation.includePropColliders;
    public LocalizedString PartFormat => partFormat;
    public GenerationSettings Settings => generation.ToSettings();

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
}