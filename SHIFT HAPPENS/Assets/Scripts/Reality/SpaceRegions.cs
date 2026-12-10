using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Shapes;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public class SpaceRegions
{
    private static readonly List<RealityRegion> NoRegions = new List<RealityRegion>();
    private static readonly List<Rect> NoShapes = new List<Rect>();

    private readonly ILocationQuery map;
    private readonly IBoundaryOwnership walls = new SouthWallOwnership();
    private readonly SpaceUnitMap<RealityRegion> units;
    private readonly Dictionary<FloorId, List<RealityRegion>> regionsByFloor = new Dictionary<FloorId, List<RealityRegion>>();
    private readonly Dictionary<RealityRegion, List<Rect>> allOutlines = new Dictionary<RealityRegion, List<Rect>>();
    private readonly Dictionary<RealityRegion, List<Rect>> closedOutlines = new Dictionary<RealityRegion, List<Rect>>();

    public SpaceRegions(ILocationQuery map)
    {
        this.map = map;
        if (map != null) units = new SpaceUnitMap<RealityRegion>(map, Create, true);
    }

    public IReadOnlyCollection<RealityRegion> All => units != null ? units.Units : (IReadOnlyCollection<RealityRegion>)NoRegions;

    public RealityRegion At(Vector2 point) => At(point, new Rect(point, Vector2.zero), false);

    public RealityRegion At(Vector2 point, Rect bounds, bool solid = true)
    {
        if (units == null) return null;

        RealityRegion hit = WalkableAt(point) ?? ContainsPoint(closedOutlines, point);
        if (hit != null) return hit;

        if (solid)
        {
            hit = OverlapProp(bounds);
            if (hit != null) return hit;
        }

        hit = ContainsPoint(allOutlines, point);
        if (hit != null) return hit;

        if (!solid)
        {
            hit = OverlapProp(bounds);
            if (hit != null) return hit;
        }

        IReadOnlyList<RealityRegion> floor = OnFloorAt(point);
        Rect target = bounds.size != Vector2.zero ? bounds : new Rect(point, Vector2.zero);
        hit = NearestRegion(floor.Count > 0 ? floor : All, region => region.Shapes, target);
        return hit ?? units.For(SpaceAt(point));
    }

    private RealityRegion OverlapProp(Rect bounds)
    {
        if (bounds.size == Vector2.zero) return null;

        Rect footprint = Rect.MinMaxRect(bounds.xMin, bounds.yMin, bounds.xMax, bounds.center.y);
        return BestOverlap(footprint, PropArea) ?? BestOverlap(bounds, PropArea);
    }

    public RealityRegion At(Rect bounds, bool preferWalkable = false)
    {
        if (units == null) return null;

        RealityRegion best = preferWalkable
            ? BestOverlap(bounds, WalkArea) ?? BestOverlap(bounds, ClosedOutlineArea) ?? BestOverlap(bounds, AllOutlineArea)
            : BestOverlap(bounds, AllOutlineArea) ?? BestOverlap(bounds, WalkArea);
        if (best != null) return best;

        IReadOnlyList<RealityRegion> floor = OnFloorAt(bounds.center);
        IEnumerable<RealityRegion> pool = floor.Count > 0 ? floor : (IEnumerable<RealityRegion>)All;
        return preferWalkable
            ? NearestRegion(pool, region => region.Shapes, bounds)
            : NearestRegion(pool, OutlinesOf, bounds) ?? NearestRegion(pool, region => region.Shapes, bounds);
    }

    public IReadOnlyList<RealityRegion> OnFloorAt(Vector2 point) =>
        map != null && regionsByFloor.TryGetValue(map.FloorNear(point), out List<RealityRegion> regions) ? regions : NoRegions;

    private RealityRegion WalkableAt(Vector2 point)
    {
        SpaceId space = map.SpaceAt(map.Layout.CellAt(point.x, point.y));
        return space.IsValid ? units.For(space) : null;
    }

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
        List<Rect> walkShapes = RectMerger.Merge(cells).Select(rect => map.Layout.WorldRectOf(rect)).ToList();
        List<Rect> outlines = CollectOutlines(owner);
        List<Rect> shapes = walkShapes.Count > 0 ? walkShapes : outlines;
        var region = new RealityRegion(space.Name, shapes);

        if (!regionsByFloor.TryGetValue(space.Floor, out List<RealityRegion> onFloor))
        {
            onFloor = new List<RealityRegion>();
            regionsByFloor[space.Floor] = onFloor;
        }
        onFloor.Add(region);

        if (outlines.Count > 0)
        {
            allOutlines[region] = outlines;
            if (space.Kind == SpaceKind.Closed) closedOutlines[region] = outlines;
        }
        return region;
    }

    private List<Rect> CollectOutlines(SpaceId owner)
    {
        var shapes = new List<Rect>();
        foreach (LocationSpace space in map.Spaces)
        {
            if (map.RootOf(space.Id) != owner) continue;
            if (!map.TryGetOutlines(space.Id, out IReadOnlyList<WorldRect> outlines)) continue;
            foreach (WorldRect rect in outlines)
            {
                shapes.Add(Rect.MinMaxRect(rect.XMin, rect.YMin, rect.XMax, rect.YMax));
            }
        }
        return shapes;
    }

    private static RealityRegion ContainsPoint(Dictionary<RealityRegion, List<Rect>> sets, Vector2 point)
    {
        foreach (KeyValuePair<RealityRegion, List<Rect>> entry in sets)
        {
            List<Rect> shapes = entry.Value;
            for (int i = 0; i < shapes.Count; i++)
            {
                if (shapes[i].Contains(point)) return entry.Key;
            }
        }
        return null;
    }

    private float WalkArea(RealityRegion region, Rect bounds) => OverlapArea(region.Shapes, bounds);

    private float AllOutlineArea(RealityRegion region, Rect bounds) =>
        allOutlines.TryGetValue(region, out List<Rect> shapes) ? OverlapArea(shapes, bounds) : 0f;

    private float ClosedOutlineArea(RealityRegion region, Rect bounds) =>
        closedOutlines.TryGetValue(region, out List<Rect> shapes) ? OverlapArea(shapes, bounds) : 0f;

    private float PropArea(RealityRegion region, Rect bounds) =>
        Mathf.Max(WalkArea(region, bounds), ClosedOutlineArea(region, bounds));

    private RealityRegion BestOverlap(Rect bounds, System.Func<RealityRegion, Rect, float> areaOf)
    {
        RealityRegion best = null;
        float bestArea = 0f;

        foreach (RealityRegion region in All)
        {
            float area = areaOf(region, bounds);
            if (area > bestArea)
            {
                bestArea = area;
                best = region;
            }
        }

        return best;
    }

    private static float OverlapArea(IReadOnlyList<Rect> shapes, Rect bounds)
    {
        float area = 0f;
        for (int i = 0; i < shapes.Count; i++)
        {
            Rect s = shapes[i];
            float w = Mathf.Min(bounds.xMax, s.xMax) - Mathf.Max(bounds.xMin, s.xMin);
            float h = Mathf.Min(bounds.yMax, s.yMax) - Mathf.Max(bounds.yMin, s.yMin);
            if (w > 0f && h > 0f) area += w * h;
        }
        return area;
    }

    private IReadOnlyList<Rect> OutlinesOf(RealityRegion region) =>
        allOutlines.TryGetValue(region, out List<Rect> shapes) ? shapes : NoShapes;

    private static RealityRegion NearestRegion(
        IEnumerable<RealityRegion> candidates,
        System.Func<RealityRegion, IReadOnlyList<Rect>> shapesOf,
        Rect target)
    {
        RealityRegion best = null;
        float bestDistSq = float.MaxValue;

        foreach (RealityRegion region in candidates)
        {
            IReadOnlyList<Rect> shapes = shapesOf(region);
            for (int i = 0; i < shapes.Count; i++)
            {
                float d2 = DistanceSq(shapes[i], target);
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    best = region;
                }
            }
        }

        return best;
    }

    private static float DistanceSq(Rect a, Rect b)
    {
        float dx = b.xMax < a.xMin ? a.xMin - b.xMax : (b.xMin > a.xMax ? b.xMin - a.xMax : 0f);
        float dy = b.yMax < a.yMin ? a.yMin - b.yMax : (b.yMin > a.yMax ? b.yMin - a.yMax : 0f);
        return dx * dx + dy * dy;
    }
}
