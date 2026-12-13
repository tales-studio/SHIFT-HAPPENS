using UnityEngine;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Shapes;
using ShiftHappens.Locations.Unity;

public static class TaskLocationResolver
{
    private static readonly IBoundaryOwnership Walls = new SouthWallOwnership();

    public static void Resolve(Vector2 position, out FloorId floor, out SpaceId room)
    {
        if (!LocationServices.IsAvailable)
        {
            floor = FloorId.None;
            room = SpaceId.None;
            return;
        }

        ILocationQuery map = LocationServices.Map;
        room = RoomAt(map, position);
        floor = room.IsValid ? map.Get(room).Floor : map.FloorNear(position);
    }

    public static SpaceId RoomAt(ILocationQuery map, Vector2 position)
    {
        if (map == null) return SpaceId.None;

        Cell cell = map.Layout.CellAt(position.x, position.y);
        SpaceId space = Walls.OwnerOf(map, cell);
        if (!space.IsValid) space = map.NearestSpace(cell);
        return space.IsValid ? map.RootOf(space) : SpaceId.None;
    }
}
