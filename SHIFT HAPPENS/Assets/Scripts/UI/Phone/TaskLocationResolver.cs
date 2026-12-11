using UnityEngine;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;

public static class TaskLocationResolver
{
    public static void Resolve(Vector2 position, out FloorId floor, out SpaceId room)
    {
        if (!LocationServices.IsAvailable)
        {
            floor = FloorId.None;
            room = SpaceId.None;
            return;
        }

        ILocationQuery map = LocationServices.Map;
        floor = map.FloorNear(position);
        room = RoomAt(map, position);
    }

    public static SpaceId RoomAt(ILocationQuery map, Vector2 position)
    {
        if (map == null) return SpaceId.None;

        SpaceId root = map.RootOf(map.SpaceNear(position));
        return map.IsHallway(root) ? SpaceId.None : root;
    }
}
