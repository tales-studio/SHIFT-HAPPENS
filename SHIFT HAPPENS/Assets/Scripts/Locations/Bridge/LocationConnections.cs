using System.Collections.Generic;
using System.Linq;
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
        List<Component> inBakeOrder = SceneConnectorSource.ObjectsInScene();
        objects = map.Connections.Select(connection => ObjectFor(connection, inBakeOrder)).ToArray();
    }

    private static Component ObjectFor(Connection connection, List<Component> inBakeOrder)
    {
        if (connection.Source < 0) return null;

        Component found = connection.Source < inBakeOrder.Count ? inBakeOrder[connection.Source] : null;
        if (!Matches(connection.Kind, found)) Debug.LogWarning($"Locations: {connection} has no matching door or stair in the scene. Bake the locations again.");
        return Matches(connection.Kind, found) ? found : null;
    }

    private static bool Matches(ConnectionKind kind, Component found) =>
        kind == ConnectionKind.Door ? found is Door : kind == ConnectionKind.Stair && found is Stair;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Invalidate();
}
