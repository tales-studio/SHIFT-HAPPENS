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

    private void Awake()
    {
        confiner = GetComponent<CinemachineConfiner2D>();
        cinemachineCamera = GetComponent<CinemachineCamera>();
    }

    private void Start()
    {
        if (!LocationServices.IsAvailable)
        {
            Debug.LogWarning("FloorCamera: no baked locations, the camera keeps its current bounds.", this);
            return;
        }

        BuildShapes(LocationServices.Map);

        tracker = Player.Instance != null ? Player.Instance.Tracker : null;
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
        int paddingCells = Mathf.CeilToInt(padding / map.Layout.CellSize);

        for (int floor = 0; floor < map.FloorCount; floor++)
        {
            var id = new FloorId(floor);
            List<Cell[]> loops = FloorOutline.Of(map, map.Bounds, id, paddingCells);
            if (loops.Count > 0) shapes[id] = BuildShape(root.transform, map.Layout, id, loops);
        }
    }

    private static PolygonCollider2D BuildShape(Transform parent, CellLayout layout, FloorId floor, List<Cell[]> loops)
    {
        var shapeObject = new GameObject($"Floor {floor.Value} Bounds");
        shapeObject.layer = IgnoreRaycastLayer;
        shapeObject.transform.SetParent(parent, false);

        var shape = shapeObject.AddComponent<PolygonCollider2D>();
        shape.isTrigger = true;
        shape.pathCount = loops.Count;
        for (int i = 0; i < loops.Count; i++) shape.SetPath(i, Corners(layout, loops[i]));
        return shape;
    }

    private static Vector2[] Corners(CellLayout layout, Cell[] loop)
    {
        var points = new Vector2[loop.Length];
        for (int i = 0; i < loop.Length; i++) points[i] = layout.CornerOf(loop[i]);
        return points;
    }
}
