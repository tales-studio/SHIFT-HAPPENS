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
        var cells = new SpaceUnitMap<List<Cell>>(map, (owner, unitCells) => unitCells.ToList(), true, new SouthWallOwnership(), separateParts: true);
        var rooms = new Dictionary<SpaceId, List<WorldRect>>();
        foreach (SpaceId owner in cells.Owners)
        {
            if (map.TryGetOutlines(owner, out IReadOnlyList<WorldRect> baked) && baked.Count > 0)
            {
                rooms[owner] = new List<WorldRect>(baked);
            }
            else if (map.Get(owner).Kind == SpaceKind.Closed)
            {
                rooms[owner] = FallbackOutlineOf(map, owner);
            }
        }
        Dictionary<SpaceId, List<WorldRect>> open = OpenShapes(map, cells, rooms);

        return cells.Select((owner, unitCells) => Build(map, owner, rooms.TryGetValue(owner, out List<WorldRect> room) ? room : open[owner]));
    }

    private static List<WorldRect> FallbackOutlineOf(ILocationQuery map, SpaceId room) =>
        RectMerger.Merge(map.Spaces.Where(space => space.Id == room || (map.RootOf(space.Id) == room && !space.IsPart)).SelectMany(space => space.Cells))
            .Select(rect => WorldOf(map.Layout, rect))
            .ToList();

    private static Dictionary<SpaceId, List<WorldRect>> OpenShapes(ILocationQuery map, SpaceUnitMap<List<Cell>> cells, Dictionary<SpaceId, List<WorldRect>> rooms)
    {
        var shapes = new Dictionary<SpaceId, List<WorldRect>>();
        foreach (IGrouping<FloorId, SpaceId> floor in cells.Owners.Where(owner => !rooms.ContainsKey(owner)).GroupBy(owner => map.Get(owner).Floor))
        {
            var roomHoles = rooms.Where(pair => map.Get(pair.Key).Floor == floor.Key).SelectMany(pair => pair.Value).ToList();
            foreach (SpaceId owner in floor)
            {
                List<Cell> ownerCells = ExpandUncoveredAdjacent(map, floor.Key, cells.OfOwner(owner), roomHoles);
                shapes[owner] = RectMerger.Merge(ownerCells)
                    .SelectMany(rect => WorldRect.Subtract(WorldOf(map.Layout, rect), roomHoles))
                    .ToList();
            }
        }
        return shapes;
    }

    private static readonly Cell[] CardinalOffsets =
    {
        new Cell(-1, 0),
        new Cell(1, 0),
        new Cell(0, -1),
        new Cell(0, 1)
    };

    private static List<Cell> ExpandUncoveredAdjacent(ILocationQuery map, FloorId floor, IReadOnlyList<Cell> ownerCells, List<WorldRect> roomHoles)
    {
        var result = new List<Cell>(ownerCells);
        var visited = new HashSet<Cell>(ownerCells);
        var frontier = new List<Cell>(ownerCells);
        var next = new List<Cell>();
        for (int depth = 0; depth < 2 && frontier.Count > 0; depth++)
        {
            next.Clear();
            for (int i = 0; i < frontier.Count; i++)
            {
                Cell cell = frontier[i];
                for (int d = 0; d < 4; d++)
                {
                    Cell offset = CardinalOffsets[d];
                    Cell neighbor = new Cell(cell.X + offset.X, cell.Y + offset.Y);
                    if (!visited.Add(neighbor)) continue;

                    SpaceId space = map.SpaceAt(neighbor);
                    if (!space.IsValid || map.Get(space).Floor != floor || map.Get(space).Kind != SpaceKind.Closed) continue;
                    if (IsCovered(map.Layout, neighbor, roomHoles)) continue;

                    result.Add(neighbor);
                    next.Add(neighbor);
                }
            }
            List<Cell> swap = frontier;
            frontier = next;
            next = swap;
        }
        return result;
    }

    private static bool IsCovered(CellLayout layout, Cell cell, List<WorldRect> holes)
    {
        float cx = layout.CenterX(cell);
        float cy = layout.CenterY(cell);
        for (int i = 0; i < holes.Count; i++)
        {
            if (holes[i].Contains(cx, cy)) return true;
        }
        return false;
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
