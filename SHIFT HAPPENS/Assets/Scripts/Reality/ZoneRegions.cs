using System.Collections.Generic;
using UnityEngine;

public class ZoneRegions
{
    private static readonly List<RealityRegion> NoRegions = new List<RealityRegion>();

    private readonly Dictionary<Floor, List<RealityRegion>> regionsByFloor = new Dictionary<Floor, List<RealityRegion>>();
    private readonly ZoneLayout<RealityRegion> layout;

    public ZoneRegions()
    {
        layout = new ZoneLayout<RealityRegion>(Create);
    }

    public IReadOnlyCollection<RealityRegion> All => layout.Units;

    public RealityRegion At(Vector2 point) => layout.At(point);

    public IReadOnlyList<RealityRegion> OnFloorAt(Vector2 point)
    {
        Floor floor = Locations.FloorAt(point);
        return floor != null && regionsByFloor.TryGetValue(floor, out List<RealityRegion> regions) ? regions : NoRegions;
    }

    private RealityRegion Create(string name, Floor floor, List<Rect> shapes)
    {
        RealityRegion region = new RealityRegion(name, shapes);
        if (floor == null) return region;

        if (!regionsByFloor.ContainsKey(floor)) regionsByFloor[floor] = new List<RealityRegion>();
        regionsByFloor[floor].Add(region);
        return region;
    }
}
