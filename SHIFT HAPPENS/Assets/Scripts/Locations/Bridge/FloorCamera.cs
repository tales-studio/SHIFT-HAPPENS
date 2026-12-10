using System.Collections.Generic;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Shapes;
using ShiftHappens.Locations.Unity;
using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CinemachineConfiner2D))]
public class FloorCamera : MonoBehaviour
{
    private const int IgnoreRaycastLayer = 2;

    [SerializeField, Min(0f)] private float padding = 8f;

    private readonly Dictionary<FloorId, PolygonCollider2D> shapes = new Dictionary<FloorId, PolygonCollider2D>();

    private CinemachineConfiner2D confiner;
    private CinemachineCamera cinemachineCamera;
    private SpaceTracker tracker;
    private bool initialized;

    private void Awake()
    {
        confiner = GetComponent<CinemachineConfiner2D>();
        cinemachineCamera = GetComponent<CinemachineCamera>();
    }

    private void Start()
    {
        if (initialized) return;

        ILocationQuery map = LocationServices.IsAvailable ? LocationServices.Map : null;
        SpaceTracker defaultTracker = Player.Instance != null ? Player.Instance.Tracker : null;
        Initialize(map, defaultTracker);
    }

    public void Initialize(ILocationQuery map, SpaceTracker spaceTracker)
    {
        if (map == null)
        {
            Debug.LogWarning("FloorCamera: no baked locations, the camera keeps its current bounds.", this);
            return;
        }

        if (tracker != null) tracker.Changed -= HandleSpaceChanged;

        BuildShapes(map);
        tracker = spaceTracker;
        initialized = true;

        if (tracker == null) return;

        tracker.Changed += HandleSpaceChanged;
        ShowFloor(tracker.Floor, true);
    }

    private void OnDestroy()
    {
        if (tracker != null) tracker.Changed -= HandleSpaceChanged;
    }

    private void HandleSpaceChanged(SpaceChange change)
    {
        if (change.FloorChanged) ShowFloor(change.ToFloor, change.IsJump);
    }

    private void ShowFloor(FloorId floor, bool snap)
    {
        if (!shapes.TryGetValue(floor, out PolygonCollider2D shape)) return;

        confiner.BoundingShape2D = shape;
        confiner.InvalidateBoundingShapeCache();
        if (snap && cinemachineCamera != null) cinemachineCamera.PreviousStateIsValid = false;
    }

    private void BuildShapes(ILocationQuery map)
    {
        var root = new GameObject("Floor Camera Bounds");
        root.layer = IgnoreRaycastLayer;

        int floorCount = map.FloorCount;
        if (floorCount <= 0) return;

        var hasCells = new bool[floorCount];
        var xMin = new int[floorCount];
        var yMin = new int[floorCount];
        var xMax = new int[floorCount];
        var yMax = new int[floorCount];

        CellRect mapBounds = map.Bounds;
        int area = mapBounds.Area;
        for (int index = 0; index < area; index++)
        {
            Cell cell = mapBounds.CellAt(index);
            FloorId floor = map.FloorAt(cell);
            if (!floor.IsValid || floor.Value >= floorCount) continue;

            int f = floor.Value;
            if (!hasCells[f])
            {
                hasCells[f] = true;
                xMin[f] = xMax[f] = cell.X;
                yMin[f] = yMax[f] = cell.Y;
            }
            else
            {
                if (cell.X < xMin[f]) xMin[f] = cell.X;
                if (cell.Y < yMin[f]) yMin[f] = cell.Y;
                if (cell.X > xMax[f]) xMax[f] = cell.X;
                if (cell.Y > yMax[f]) yMax[f] = cell.Y;
            }
        }

        for (int floor = 0; floor < floorCount; floor++)
        {
            if (!hasCells[floor]) continue;

            var id = new FloorId(floor);
            var cells = new CellRect(xMin[floor], yMin[floor], xMax[floor] - xMin[floor] + 1, yMax[floor] - yMin[floor] + 1);
            shapes[id] = BuildShape(root.transform, id, PaddedRect(map.Layout, cells));
        }
    }

    private Rect PaddedRect(CellLayout layout, CellRect cells) =>
        Rect.MinMaxRect(layout.CornerX(cells.XMin) - padding, layout.CornerY(cells.YMin) - padding, layout.CornerX(cells.XMax + 1) + padding, layout.CornerY(cells.YMax + 1) + padding);

    private static PolygonCollider2D BuildShape(Transform parent, FloorId floor, Rect rect)
    {
        var shapeObject = new GameObject($"Floor {floor.Value} Bounds");
        shapeObject.layer = IgnoreRaycastLayer;
        shapeObject.transform.SetParent(parent, false);

        var shape = shapeObject.AddComponent<PolygonCollider2D>();
        shape.isTrigger = true;
        shape.SetPath(0, new[] { new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin), new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax) });
        return shape;
    }
}