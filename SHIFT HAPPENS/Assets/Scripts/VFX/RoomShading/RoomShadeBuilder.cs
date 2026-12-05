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

    public SpaceUnitMap<IRoomShade> BuildAll(ILocationQuery map) =>
        new SpaceUnitMap<IRoomShade>(map, (owner, cells) => Build(map, owner, cells), true, new SouthWallOwnership());

    private IRoomShade Build(ILocationQuery map, SpaceId owner, IReadOnlyList<Cell> cells)
    {
        string name = $"Shade - {map.Get(owner).Name}";
        List<IRoomShade> pieces = RectMerger.Merge(cells)
            .Select(rect => (IRoomShade)BuildRect(map.Layout.WorldRectOf(rect), name))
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
