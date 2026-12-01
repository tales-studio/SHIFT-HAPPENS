using System.Collections.Generic;
using UnityEngine;

public class ZoneLayout<T> where T : class
{
    public delegate T Factory(string name, Floor floor, List<Rect> shapes);

    private readonly Dictionary<Floor, T> hallways = new Dictionary<Floor, T>();
    private readonly Dictionary<Zone, T> rooms = new Dictionary<Zone, T>();
    private readonly HashSet<T> units = new HashSet<T>();

    public IReadOnlyCollection<T> Units => units;

    public ZoneLayout(Factory create)
    {
        foreach (Floor floor in Locations.Floors)
        {
            Add(hallways, floor, create(floor.name, floor, HallwayShapesOf(floor)));
        }

        foreach (Zone zone in Locations.Zones)
        {
            Add(rooms, zone, UnitFor(zone, create));
        }
    }

    public T For(Floor floor, Zone room)
    {
        if (room != null && rooms.TryGetValue(room, out T unit)) return unit;
        return floor != null && hallways.TryGetValue(floor, out T hallway) ? hallway : null;
    }

    public T At(Vector2 point)
    {
        Zone zone = Locations.ZoneAt(point);
        return For(zone != null ? zone.Floor : Locations.FloorAt(point), zone);
    }

    private T UnitFor(Zone zone, Factory create)
    {
        if (zone.ShadesWithHallway && zone.Floor != null && hallways.TryGetValue(zone.Floor, out T hallway)) return hallway;
        return create(zone.name, zone.Floor, zone.ShapeRects());
    }

    private void Add<TKey>(Dictionary<TKey, T> map, TKey key, T unit)
    {
        map[key] = unit;
        units.Add(unit);
    }

    private static List<Rect> HallwayShapesOf(Floor floor)
    {
        List<Rect> rooms = new List<Rect>();
        foreach (Zone zone in Locations.Zones)
        {
            if (zone.Floor == floor && !zone.ShadesWithHallway) rooms.AddRange(zone.ShapeRects());
        }

        return HallwayShape.Subtract(floor.Bounds, rooms);
    }
}
