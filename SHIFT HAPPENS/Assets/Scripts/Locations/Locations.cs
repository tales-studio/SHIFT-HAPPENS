using System.Collections.Generic;
using UnityEngine;

public static class Locations
{
    private static readonly List<Floor> floors = new List<Floor>();
    private static readonly List<Zone> zones = new List<Zone>();

    public static IReadOnlyList<Floor> Floors => floors;
    public static IReadOnlyList<Zone> Zones => zones;

    public static void Register(Floor floor) => floors.Add(floor);
    public static void Unregister(Floor floor) => floors.Remove(floor);
    public static void Register(Zone zone) => zones.Add(zone);
    public static void Unregister(Zone zone) => zones.Remove(zone);

    public static Floor FloorAt(Vector2 point)
    {
        foreach (Floor floor in floors)
        {
            if (floor.Contains(point)) return floor;
        }

        return null;
    }

    public static Zone ZoneAt(Vector2 point)
    {
        foreach (Zone zone in zones)
        {
            if (zone.Contains(point)) return zone;
        }

        return null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        floors.Clear();
        zones.Clear();
    }
}
