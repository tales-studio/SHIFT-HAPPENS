using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public static class SceneConnectorSource
{
    public static List<Connector> FromScene(CellLayout layout, ICellSource cells, int maxDoorGrow = 4) =>
        ObjectsInScene().Select(item => ToConnector(item, layout, cells, maxDoorGrow)).ToList();

    public static List<Component> ObjectsInScene() =>
        InBakeOrder(
            Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            Object.FindObjectsByType<Stair>(FindObjectsInactive.Include, FindObjectsSortMode.None));

    public static List<Component> InBakeOrder(IEnumerable<Door> doors, IEnumerable<Stair> stairs) =>
        doors.Where(door => door != null).OrderBy(door => door.transform.position.x).ThenBy(door => door.transform.position.y).Cast<Component>()
            .Concat(stairs.Where(stair => stair != null && stair.IsValid).OrderBy(stair => stair.transform.position.x).ThenBy(stair => stair.transform.position.y))
            .ToList();

    private static Connector ToConnector(Component item, CellLayout layout, ICellSource cells, int maxDoorGrow) =>
        item is Stair stair ? StairConnector(stair, layout) : DoorConnector((Door)item, layout, cells, maxDoorGrow);

    private static Connector DoorConnector(Door door, CellLayout layout, ICellSource cells, int maxDoorGrow)
    {
        Bounds bounds = UnityBoundsUtility.BoundsOf(door.Blocker, door.transform.position);
        CellRect area = layout.Covering(bounds);
        return Connector.Door(DoorSealing.Seal(area, cells.IsWalkable, maxDoorGrow), IdOf(door));
    }

    private static Connector StairConnector(Stair stair, CellLayout layout) =>
        Connector.Stair(layout.CellAt(stair.LandingA.position), layout.CellAt(stair.LandingB.position), IdOf(stair));

    private static string IdOf(Component item) =>
        item.TryGetComponent(out LocationConnectorId connectorId) ? connectorId.Id : string.Empty;
}
