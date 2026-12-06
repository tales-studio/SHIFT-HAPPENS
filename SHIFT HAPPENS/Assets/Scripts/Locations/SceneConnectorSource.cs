using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public sealed class SceneConnectorSource : IConnectorSource
{
    private readonly List<Connector> connectors = new List<Connector>();
    private readonly List<Component> objects = new List<Component>();

    public SceneConnectorSource(IEnumerable<Door> doors, IEnumerable<Stair> stairs, CellLayout layout, ICellSource cells, int maxDoorGrow = 4)
    {
        foreach (Door door in doors.Where(door => door != null).OrderBy(door => door.transform.position.x).ThenBy(door => door.transform.position.y))
        {
            Bounds bounds = UnityBoundsUtility.BoundsOf(door.Blocker, door.transform.position);
            CellRect area = layout.Covering(bounds);
            connectors.Add(Connector.Door(DoorSealing.Seal(area, cells.IsWalkable, maxDoorGrow)));
            objects.Add(door);
        }

        foreach (Stair stair in stairs.Where(stair => stair != null && stair.IsValid).OrderBy(stair => stair.transform.position.x).ThenBy(stair => stair.transform.position.y))
        {
            connectors.Add(Connector.Stair(layout.CellAt(stair.LandingA.position), layout.CellAt(stair.LandingB.position)));
            objects.Add(stair);
        }
    }

    public IReadOnlyList<Connector> Connectors => connectors;
    public IReadOnlyList<Component> Objects => objects;

    public static SceneConnectorSource FromScene(CellLayout layout, ICellSource cells, int maxDoorGrow = 4) =>
        new SceneConnectorSource(
            Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            Object.FindObjectsByType<Stair>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            layout,
            cells,
            maxDoorGrow);
}
