using System.Collections.Generic;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public static class LocationConnections
{
    private static ILocationQuery builtFor;
    private static Component[] objects = System.Array.Empty<Component>();

    public static void Invalidate()
    {
        builtFor = null;
        objects = System.Array.Empty<Component>();
    }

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
        Cell cellA = map.Layout.CellAt(stair.LandingA.position);
        Cell cellB = map.Layout.CellAt(stair.LandingB.position);
        bool landingAIsCellA = cellA == connection.CellA ||
            (cellB != connection.CellA && DistanceSq(cellA, connection.CellA) <= DistanceSq(cellA, connection.CellB));
        bool wantsCellA = side == connection.A;
        return wantsCellA == landingAIsCellA ? stair.LandingA : stair.LandingB;
    }

    private static int DistanceSq(Cell a, Cell b)
    {
        int dx = a.X - b.X;
        int dy = a.Y - b.Y;
        return dx * dx + dy * dy;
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
        List<Component> sceneObjects = SceneConnectorSource.ObjectsInScene();
        Dictionary<string, Component> byId = MapById(sceneObjects);
        var resolved = new Component[map.Connections.Count];

        for (int i = 0; i < map.Connections.Count; i++)
        {
            resolved[i] = Resolve(map, map.Connections[i], sceneObjects, byId);
        }
        objects = resolved;
    }

    private static Dictionary<string, Component> MapById(List<Component> sceneObjects)
    {
        var byId = new Dictionary<string, Component>();
        foreach (Component item in sceneObjects)
        {
            if (!item.TryGetComponent(out LocationConnectorId connectorId) || string.IsNullOrEmpty(connectorId.Id)) continue;
            if (!byId.TryAdd(connectorId.Id, item))
            {
                Debug.LogWarning($"Locations: duplicate LocationConnectorId '{connectorId.Id}' on '{item.name}'.", item);
            }
        }
        return byId;
    }

    private static Component Resolve(ILocationQuery map, Connection connection, List<Component> sceneObjects, Dictionary<string, Component> byId)
    {
        if (connection.Kind == ConnectionKind.Opening) return null;

        Component found = ResolveById(connection, byId) ?? ResolveByPosition(map, connection, sceneObjects);
        if (found == null) Debug.LogWarning($"Locations: {connection} has no matching door or stair in the scene. Bake the locations again.");
        return found;
    }

    private static Component ResolveById(Connection connection, Dictionary<string, Component> byId)
    {
        if (string.IsNullOrEmpty(connection.SourceId)) return null;
        if (!byId.TryGetValue(connection.SourceId, out Component found)) return null;
        return Matches(connection.Kind, found) ? found : null;
    }

    private static Component ResolveByPosition(ILocationQuery map, Connection connection, List<Component> sceneObjects)
    {
        if (!string.IsNullOrEmpty(connection.SourceId)) return null;

        return connection.Kind == ConnectionKind.Door
            ? FindNearestDoor(map, connection, sceneObjects)
            : FindMatchingStair(map, connection, sceneObjects);
    }

    private static Door FindNearestDoor(ILocationQuery map, Connection connection, List<Component> sceneObjects)
    {
        Vector2 target = (map.Layout.CenterOf(connection.CellA) + map.Layout.CenterOf(connection.CellB)) * 0.5f;
        float maxDistanceSq = Mathf.Pow(map.Layout.CellSize * 2.5f, 2f);
        Door best = null;
        float bestDistanceSq = maxDistanceSq;

        foreach (Component item in sceneObjects)
        {
            if (!(item is Door door)) continue;

            Bounds bounds = UnityBoundsUtility.BoundsOf(door.Blocker, door.transform.position);
            float distanceSq = ((Vector2)bounds.center - target).sqrMagnitude;
            if (distanceSq <= bestDistanceSq)
            {
                bestDistanceSq = distanceSq;
                best = door;
            }
        }
        return best;
    }

    private static Stair FindMatchingStair(ILocationQuery map, Connection connection, List<Component> sceneObjects)
    {
        foreach (Component item in sceneObjects)
        {
            if (!(item is Stair stair)) continue;

            Cell a = map.Layout.CellAt(stair.LandingA.position);
            Cell b = map.Layout.CellAt(stair.LandingB.position);
            if ((a == connection.CellA && b == connection.CellB) || (a == connection.CellB && b == connection.CellA)) return stair;
        }
        return null;
    }

    private static bool Matches(ConnectionKind kind, Component found) =>
        kind == ConnectionKind.Door ? found is Door : kind == ConnectionKind.Stair && found is Stair;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Invalidate();
}
