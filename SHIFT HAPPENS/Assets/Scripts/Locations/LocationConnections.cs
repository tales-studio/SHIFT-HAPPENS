using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public static class LocationConnections
{
    private const float DoorMatchMargin = 1f;

    private static ILocationQuery builtFor;
    private static Component[] objects = new Component[0];

    public static Door DoorOf(int connection) => ObjectOf(connection) as Door;

    public static Stair StairOf(int connection) => ObjectOf(connection) as Stair;

    public static bool CanPass(int index, Connection connection)
    {
        if (connection.Kind != ConnectionKind.Door) return true;

        Door door = DoorOf(index);
        return door == null || !door.IsLocked;
    }

    public static Transform LandingOn(int index, SpaceId side)
    {
        Stair stair = StairOf(index);
        if (stair == null || !stair.IsValid || !LocationServices.IsAvailable) return null;

        ILocationQuery map = LocationServices.Map;
        Connection connection = map.Connections[index];
        bool landingAIsCellA = map.Layout.CellAt(stair.LandingA.position) == connection.CellA;
        bool wantsCellA = side == connection.A;
        return wantsCellA == landingAIsCellA ? stair.LandingA : stair.LandingB;
    }

    private static Component ObjectOf(int connection)
    {
        if (!LocationServices.IsAvailable) return null;

        Build(LocationServices.Map);
        return connection >= 0 && connection < objects.Length ? objects[connection] : null;
    }

    private static void Build(ILocationQuery map)
    {
        if (ReferenceEquals(builtFor, map)) return;

        builtFor = map;
        Door[] doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Stair[] stairs = Object.FindObjectsByType<Stair>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        objects = map.Connections.Select(connection => Match(map, connection, doors, stairs)).ToArray();
    }

    private static Component Match(ILocationQuery map, Connection connection, Door[] doors, Stair[] stairs)
    {
        switch (connection.Kind)
        {
            case ConnectionKind.Stair:
                return stairs.FirstOrDefault(stair => Connects(map, stair, connection));
            case ConnectionKind.Door:
                return NearestDoor(map, connection, doors);
            default:
                return null;
        }
    }

    private static bool Connects(ILocationQuery map, Stair stair, Connection connection)
    {
        if (stair == null || !stair.IsValid) return false;

        Cell a = map.Layout.CellAt(stair.LandingA.position);
        Cell b = map.Layout.CellAt(stair.LandingB.position);
        return (a == connection.CellA && b == connection.CellB) || (a == connection.CellB && b == connection.CellA);
    }

    private static Door NearestDoor(ILocationQuery map, Connection connection, Door[] doors)
    {
        Vector2 middle = (map.Layout.CenterOf(connection.CellA) + map.Layout.CenterOf(connection.CellB)) * 0.5f;
        return doors
            .Where(door => door != null && Covers(door, middle))
            .OrderBy(door => (DoorCenter(door) - middle).sqrMagnitude)
            .FirstOrDefault();
    }

    private static bool Covers(Door door, Vector2 point)
    {
        if (door.Blocker == null) return false;

        Bounds bounds = BlockerBounds(door.Blocker);
        bounds.Expand(DoorMatchMargin * 2f);
        return bounds.Contains(new Vector3(point.x, point.y, bounds.center.z));
    }

    private static Vector2 DoorCenter(Door door) => door.Blocker != null ? (Vector2)BlockerBounds(door.Blocker).center : (Vector2)door.transform.position;

    private static Bounds BlockerBounds(Collider2D blocker)
    {
        if (!(blocker is BoxCollider2D box)) return blocker.bounds;

        Vector3 center = box.transform.TransformPoint(box.offset);
        Vector3 scale = box.transform.lossyScale;
        return new Bounds(center, new Vector3(Mathf.Abs(box.size.x * scale.x), Mathf.Abs(box.size.y * scale.y), 0f));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        builtFor = null;
        objects = new Component[0];
    }
}
