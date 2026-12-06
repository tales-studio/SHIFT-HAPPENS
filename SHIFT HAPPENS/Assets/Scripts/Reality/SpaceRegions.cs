using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Shapes;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public class SpaceRegions
{
    private static readonly List<RealityRegion> NoRegions = new List<RealityRegion>();

    private readonly ILocationQuery map;
    private readonly IBoundaryOwnership walls = new SouthWallOwnership();
    private readonly SpaceUnitMap<RealityRegion> units;
    private readonly Dictionary<FloorId, List<RealityRegion>> regionsByFloor = new Dictionary<FloorId, List<RealityRegion>>();

    public SpaceRegions(ILocationQuery map)
    {
        this.map = map;
        if (map != null) units = new SpaceUnitMap<RealityRegion>(map, Create, true, walls);
    }

    public IReadOnlyCollection<RealityRegion> All => units != null ? units.Units : (IReadOnlyCollection<RealityRegion>)NoRegions;

    public RealityRegion At(Vector2 point) => units != null ? units.For(SpaceAt(point)) : null;

    public IReadOnlyList<RealityRegion> OnFloorAt(Vector2 point) =>
        map != null && regionsByFloor.TryGetValue(map.FloorNear(point), out List<RealityRegion> regions) ? regions : NoRegions;

    private SpaceId SpaceAt(Vector2 point)
    {
        Cell cell = map.Layout.CellAt(point.x, point.y);
        SpaceId space = map.SpaceAt(cell);
        if (!space.IsValid) space = walls.OwnerOf(map, cell);
        return space.IsValid ? space : map.NearestSpace(cell);
    }

    private RealityRegion Create(SpaceId owner, IReadOnlyList<Cell> cells)
    {
        LocationSpace space = map.Get(owner);
        List<Rect> shapes = RectMerger.Merge(cells).Select(rect => map.Layout.WorldRectOf(rect)).ToList();
        var region = new RealityRegion(space.Name, shapes);

        if (!regionsByFloor.TryGetValue(space.Floor, out List<RealityRegion> onFloor))
        {
            onFloor = new List<RealityRegion>();
            regionsByFloor[space.Floor] = onFloor;
        }
        onFloor.Add(region);
        return region;
    }
}
