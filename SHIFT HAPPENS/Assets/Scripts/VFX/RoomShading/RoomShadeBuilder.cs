using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Shapes;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public class RoomShadeBuilder
{
    private readonly Transform parent;
    private readonly RoomShadeSettings settings;

    public RoomShadeBuilder(Transform parent, RoomShadeSettings settings)
    {
        this.parent = parent;
        this.settings = settings;
    }

    public SpaceUnitMap<IRoomShade> BuildAll(ILocationQuery map)
    {
        var cells = new SpaceUnitMap<List<Cell>>(map, (owner, unitCells) => unitCells.ToList(), true, new SouthWallOwnership());
        var rooms = cells.Owners
            .Where(owner => map.Get(owner).Kind == SpaceKind.Closed)
            .ToDictionary(owner => owner, owner => OutlineOf(map, owner));
        Dictionary<SpaceId, List<WorldRect>> open = OpenShapes(map, cells, rooms);

        return cells.Select((owner, unitCells) => Build(map, owner, rooms.TryGetValue(owner, out WorldRect room) ? new List<WorldRect> { room } : open[owner]));
    }

    private static WorldRect OutlineOf(ILocationQuery map, SpaceId room)
    {
        if (map.TryGetOutline(room, out WorldRect outline)) return outline;

        CellRect cells = CellRect.Enclosing(map.Spaces.Where(space => map.RootOf(space.Id) == room).SelectMany(space => space.Cells));
        return WorldOf(map.Layout, cells);
    }

    private static Dictionary<SpaceId, List<WorldRect>> OpenShapes(ILocationQuery map, SpaceUnitMap<List<Cell>> cells, Dictionary<SpaceId, WorldRect> rooms)
    {
        var shapes = new Dictionary<SpaceId, List<WorldRect>>();
        foreach (IGrouping<FloorId, SpaceId> floor in cells.Owners.Where(owner => !rooms.ContainsKey(owner)).GroupBy(owner => map.Get(owner).Floor))
        {
            var holes = rooms.Where(pair => map.Get(pair.Key).Floor == floor.Key).Select(pair => pair.Value).ToList();
            SpaceId main = floor.OrderByDescending(owner => cells.OfOwner(owner).Count).First();
            CellRect area = CellRect.Enclosing(cells.Owners.Where(owner => map.Get(owner).Floor == floor.Key).SelectMany(owner => cells.OfOwner(owner)));

            foreach (SpaceId other in floor.Where(owner => owner != main))
            {
                holes.AddRange(RectMerger.Merge(cells.OfOwner(other)).Select(rect => WorldOf(map.Layout, rect)));
            }
            shapes[main] = WorldRect.Subtract(WorldOf(map.Layout, area), holes);

            foreach (SpaceId other in floor.Where(owner => owner != main))
            {
                var otherHoles = rooms.Where(pair => map.Get(pair.Key).Floor == floor.Key).Select(pair => pair.Value).ToList();
                shapes[other] = RectMerger.Merge(cells.OfOwner(other)).SelectMany(rect => WorldRect.Subtract(WorldOf(map.Layout, rect), otherHoles)).ToList();
            }
        }
        return shapes;
    }

    private static WorldRect WorldOf(CellLayout layout, CellRect rect) =>
        new WorldRect(layout.CornerX(rect.XMin), layout.CornerY(rect.YMin), layout.CornerX(rect.XMax + 1), layout.CornerY(rect.YMax + 1));

    private IRoomShade Build(ILocationQuery map, SpaceId owner, List<WorldRect> rects)
    {
        string name = $"Shade - {map.Get(owner).Name}";
        List<IRoomShade> pieces = rects
            .Where(rect => !rect.IsEmpty)
            .Select(rect => (IRoomShade)BuildRect(Rect.MinMaxRect(rect.XMin, rect.YMin, rect.XMax, rect.YMax), name))
            .ToList();

        return pieces.Count == 1 ? pieces[0] : new ShadeGroup(pieces);
    }

    private RoomShade BuildRect(Rect bounds, string name)
    {
        GameObject shadeObject = new GameObject(name);
        shadeObject.transform.SetParent(parent, false);

        RoomShade shade = shadeObject.AddComponent<RoomShade>();
        shade.Initialize(bounds, settings);
        return shade;
    }
}
