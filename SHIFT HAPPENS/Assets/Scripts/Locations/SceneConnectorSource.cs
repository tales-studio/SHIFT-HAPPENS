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
            CellRect area = layout.Covering(BlockerBounds(door));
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

    private static Bounds BlockerBounds(Door door)
    {
        Collider2D blocker = door.Blocker;
        if (blocker is BoxCollider2D box) return BoxBounds(box);
        if (blocker != null) return blocker.bounds;
        return new Bounds(door.transform.position, Vector3.zero);
    }

    private static Bounds BoxBounds(BoxCollider2D box)
    {
        Vector3 center = box.transform.TransformPoint(box.offset);
        Vector3 scale = box.transform.lossyScale;
        var size = new Vector3(Mathf.Abs(box.size.x * scale.x), Mathf.Abs(box.size.y * scale.y), 0f);
        return new Bounds(center, size);
    }
}
