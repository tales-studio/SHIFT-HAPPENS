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

    private readonly struct OutlineEntry
    {
        public readonly RealityRegion Region;
        public readonly List<Rect> Shapes;
        public readonly Rect Bounds;

        public OutlineEntry(RealityRegion region, List<Rect> shapes, Rect bounds)
        {
            Region = region;
            Shapes = shapes;
            Bounds = bounds;
        }
    }

    private readonly ILocationQuery map;
    private readonly IBoundaryOwnership walls = new SouthWallOwnership();
    private readonly SpaceUnitMap<RealityRegion> units;
    private readonly Dictionary<FloorId, List<RealityRegion>> regionsByFloor = new Dictionary<FloorId, List<RealityRegion>>();
    private readonly Dictionary<RealityRegion, List<Rect>> allOutlines = new Dictionary<RealityRegion, List<Rect>>();
    private readonly Dictionary<RealityRegion, List<Rect>> closedOutlines = new Dictionary<RealityRegion, List<Rect>>();
    private readonly List<RealityRegion> allRegionsList = new List<RealityRegion>();
    private readonly List<OutlineEntry> allOutlineEntries = new List<OutlineEntry>();
    private readonly List<OutlineEntry> closedOutlineEntries = new List<OutlineEntry>();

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

        RealityRegion hit = WalkableAt(point) ?? ContainsPoint(closedOutlineEntries, point);
        if (hit != null) return hit;

        if (solid)
        {
            hit = OverlapProp(bounds);
            if (hit != null) return hit;
        }

        hit = ContainsPoint(allOutlineEntries, point);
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
        return BestPropOverlap(footprint) ?? BestPropOverlap(bounds);
    }

    public RealityRegion At(Rect bounds, bool preferWalkable = false)
    {
        if (units == null) return null;

        RealityRegion best = preferWalkable
            ? BestWalkOverlap(bounds) ?? BestOutlineOverlap(closedOutlineEntries, bounds) ?? BestOutlineOverlap(allOutlineEntries, bounds)
            : BestOutlineOverlap(allOutlineEntries, bounds) ?? BestWalkOverlap(bounds);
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
        allRegionsList.Add(region);

        if (!regionsByFloor.TryGetValue(space.Floor, out List<RealityRegion> onFloor))
        {
            onFloor = new List<RealityRegion>();
            regionsByFloor[space.Floor] = onFloor;
        }
        onFloor.Add(region);

        if (outlines.Count > 0)
        {
            allOutlines[region] = outlines;
            var entry = new OutlineEntry(region, outlines, EnclosingOf(outlines));
            allOutlineEntries.Add(entry);
            if (space.Kind == SpaceKind.Closed)
            {
                closedOutlines[region] = outlines;
                closedOutlineEntries.Add(entry);
            }
        }
        return region;
    }

    private static Rect EnclosingOf(List<Rect> rects)
    {
        float xMin = rects[0].xMin;
        float yMin = rects[0].yMin;
        float xMax = rects[0].xMax;
        float yMax = rects[0].yMax;
        for (int i = 1; i < rects.Count; i++)
        {
            Rect r = rects[i];
            if (r.xMin < xMin) xMin = r.xMin;
            if (r.yMin < yMin) yMin = r.yMin;
            if (r.xMax > xMax) xMax = r.xMax;
            if (r.yMax > yMax) yMax = r.yMax;
        }
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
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

    private static RealityRegion ContainsPoint(List<OutlineEntry> entries, Vector2 point)
    {
        for (int e = 0; e < entries.Count; e++)
        {
            OutlineEntry entry = entries[e];
            if (!entry.Bounds.Contains(point)) continue;

            List<Rect> shapes = entry.Shapes;
            for (int i = 0; i < shapes.Count; i++)
            {
                if (shapes[i].Contains(point)) return entry.Region;
            }
        }
        return null;
    }

    private RealityRegion BestWalkOverlap(Rect bounds)
    {
        RealityRegion best = null;
        float bestArea = 0f;

        for (int i = 0; i < allRegionsList.Count; i++)
        {
            RealityRegion region = allRegionsList[i];
            if (!region.Bounds.Overlaps(bounds)) continue;

            float area = OverlapArea(region.Shapes, bounds);
            if (area > bestArea)
            {
                bestArea = area;
                best = region;
            }
        }

        return best;
    }

    private static RealityRegion BestOutlineOverlap(List<OutlineEntry> entries, Rect bounds)
    {
        RealityRegion best = null;
        float bestArea = 0f;

        for (int i = 0; i < entries.Count; i++)
        {
            OutlineEntry entry = entries[i];
            if (!entry.Bounds.Overlaps(bounds)) continue;

            float area = OverlapArea(entry.Shapes, bounds);
            if (area > bestArea)
            {
                bestArea = area;
                best = entry.Region;
            }
        }

        return best;
    }

    private RealityRegion BestPropOverlap(Rect bounds)
    {
        RealityRegion best = null;
        float bestArea = 0f;

        for (int i = 0; i < allRegionsList.Count; i++)
        {
            RealityRegion region = allRegionsList[i];
            if (!region.Bounds.Overlaps(bounds)) continue;

            float area = OverlapArea(region.Shapes, bounds);
            if (area > bestArea)
            {
                bestArea = area;
                best = region;
            }
        }

        for (int i = 0; i < closedOutlineEntries.Count; i++)
        {
            OutlineEntry entry = closedOutlineEntries[i];
            if (!entry.Bounds.Overlaps(bounds)) continue;

            float area = OverlapArea(entry.Shapes, bounds);
            if (area > bestArea)
            {
                bestArea = area;
                best = entry.Region;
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
