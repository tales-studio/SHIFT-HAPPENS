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

    public Dictionary<LocationArea, IRoomShade> BuildAll()
    {
        Dictionary<LocationArea, IRoomShade> shades = new Dictionary<LocationArea, IRoomShade>();
        Dictionary<BuildingFloor, IRoomShade> hallways = new Dictionary<BuildingFloor, IRoomShade>();

        foreach (LocationArea area in LocationArea.All)
        {
            if (area.IsFloorArea)
            {
                IRoomShade hallway = BuildHallway(area);
                hallways[area.Floor] = hallway;
                shades[area] = hallway;
            }
        }

        foreach (LocationArea area in LocationArea.All)
        {
            if (!area.IsFloorArea)
            {
                if (area.ShadeWithHallway && hallways.TryGetValue(area.Floor, out IRoomShade hallway))
                    shades[area] = hallway;
                else
                    shades[area] = BuildRoom(area);
            }
        }

        return shades;
    }

    private IRoomShade BuildRoom(LocationArea room)
    {
        List<Rect> rects = AreaShapes.Of(room);
        if (rects.Count == 1) return BuildRect(rects[0], $"Room Shade - {room.DisplayName}");

        List<IRoomShade> pieces = new List<IRoomShade>();
        foreach (Rect rect in rects)
        {
            pieces.Add(BuildRect(rect, $"Room Shade - {room.DisplayName}"));
        }

        return new ShadeGroup(pieces);
    }

    private IRoomShade BuildHallway(LocationArea floorArea)
    {
        List<IRoomShade> pieces = new List<IRoomShade>();

        foreach (Rect piece in AreaShapes.HallwayOf(floorArea))
        {
            pieces.Add(BuildRect(piece, $"Hallway Shade - {floorArea.DisplayName}"));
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
