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

            shades[area] = BuildRect(area.Bounds, $"Room Shade - {area.DisplayName}");
        }

        return shades;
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
            if (area.Floor == floor && !area.IsFloorArea && !area.ShadeWithHallway) rooms.Add(area.Bounds);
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
