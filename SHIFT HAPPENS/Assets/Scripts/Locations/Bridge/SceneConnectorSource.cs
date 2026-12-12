using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public static class SceneConnectorSource
{
    public static List<Connector> FromScene(CellLayout layout, ICellSource cells, int maxDoorGrow = 4) =>
        DoorsInScene().Select(door => DoorConnector(door, layout, cells, maxDoorGrow)).ToList();

    public static List<Door> DoorsInScene() =>
        Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(door => door != null)
            .OrderBy(door => door.transform.position.x)
            .ThenBy(door => door.transform.position.y)
            .ToList();

    private static Connector DoorConnector(Door door, CellLayout layout, ICellSource cells, int maxDoorGrow)
    {
        Bounds bounds = UnityBoundsUtility.BoundsOf(door.Blocker, door.transform.position);
        CellRect area = layout.Covering(bounds);
        return Connector.Door(DoorSealing.Seal(area, cells.IsWalkable, maxDoorGrow));
    }
}
