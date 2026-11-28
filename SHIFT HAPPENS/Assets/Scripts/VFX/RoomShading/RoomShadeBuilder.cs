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
            if (!area.IsFloorArea) continue;

            IRoomShade hallway = BuildHallway(area);
            hallways[area.Floor] = hallway;
            shades[area] = hallway;
        }

        foreach (LocationArea area in LocationArea.All)
        {
            if (area.IsFloorArea) continue;

            if (area.ShadeWithHallway && hallways.TryGetValue(area.Floor, out IRoomShade hallway))
            {
                shades[area] = hallway;
                continue;
            }

            shades[area] = BuildRoom(area);
        }

        return shades;
    }

    private IRoomShade BuildRoom(LocationArea room)
    {
        List<Rect> rects = ShapeOf(room);
        if (rects.Count == 1) return BuildRect(rects[0], $"Room Shade - {room.DisplayName}");

        List<IRoomShade> pieces = new List<IRoomShade>();
        foreach (Rect rect in rects)
        {
            pieces.Add(BuildRect(rect, $"Room Shade - {room.DisplayName}"));
        }

        return new ShadeGroup(pieces);
    }

    private static List<Rect> ShapeOf(LocationArea room)
    {
        List<Rect> rects = new List<Rect>();

        foreach (RoomShadeShape shape in room.GetComponentsInChildren<RoomShadeShape>())
        {
            if (shape.GetComponentInParent<LocationArea>() == room) rects.Add(shape.Bounds);
        }

        if (rects.Count == 0) rects.Add(room.Bounds);
        return rects;
    }

    private IRoomShade BuildHallway(LocationArea floorArea)
    {
        List<IRoomShade> pieces = new List<IRoomShade>();

        foreach (Rect piece in HallwayShape.Subtract(floorArea.Bounds, RoomBoundsOn(floorArea.Floor)))
        {
            pieces.Add(BuildRect(piece, $"Hallway Shade - {floorArea.DisplayName}"));
        }

        return new ShadeGroup(pieces);
    }

    private static List<Rect> RoomBoundsOn(BuildingFloor floor)
    {
        List<Rect> rooms = new List<Rect>();

        foreach (LocationArea area in LocationArea.All)
        {
            if (area.Floor == floor && !area.IsFloorArea && !area.ShadeWithHallway) rooms.AddRange(ShapeOf(area));
        }

        return rooms;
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
