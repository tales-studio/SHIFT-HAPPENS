using System.Collections.Generic;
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

    public ZoneLayout<IRoomShade> BuildAll() => new ZoneLayout<IRoomShade>(Build);

    private IRoomShade Build(string name, Floor floor, List<Rect> shapes)
    {
        if (shapes.Count == 1) return BuildRect(shapes[0], $"Shade - {name}");

        List<IRoomShade> pieces = new List<IRoomShade>();
        foreach (Rect shape in shapes)
        {
            pieces.Add(BuildRect(shape, $"Shade - {name}"));
        }

        return new ShadeGroup(pieces);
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
