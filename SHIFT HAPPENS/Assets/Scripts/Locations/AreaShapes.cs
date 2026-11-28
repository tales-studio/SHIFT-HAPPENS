using System.Collections.Generic;
using UnityEngine;

public static class AreaShapes
{
    public static List<Rect> Of(LocationArea area)
    {
        List<Rect> rects = new List<Rect>();

        foreach (RoomShadeShape shape in area.GetComponentsInChildren<RoomShadeShape>())
        {
            if (shape.GetComponentInParent<LocationArea>() == area) rects.Add(shape.Bounds);
        }

        if (rects.Count == 0) rects.Add(area.Bounds);
        return rects;
    }

    public static List<Rect> HallwayOf(LocationArea floorArea)
    {
        return HallwayShape.Subtract(floorArea.Bounds, SeparateRoomsOn(floorArea.Floor));
    }

    private static List<Rect> SeparateRoomsOn(BuildingFloor floor)
    {
        List<Rect> rooms = new List<Rect>();

        foreach (LocationArea area in LocationArea.All)
        {
            if (area.Floor == floor && !area.IsFloorArea && !area.ShadeWithHallway) rooms.AddRange(Of(area));
        }

        return rooms;
    }
}
