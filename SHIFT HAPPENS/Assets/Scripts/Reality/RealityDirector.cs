using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class RealityDirector : MonoBehaviour
{
    [SerializeField, Min(0.05f)] private float checkInterval = 0.2f;

    private readonly Dictionary<IRealityView, RealityRoom> roomOfView = new Dictionary<IRealityView, RealityRoom>();
    private readonly HashSet<RealityRoom> lockedRooms = new HashSet<RealityRoom>();

    private Dictionary<LocationArea, RealityRoom> rooms = new Dictionary<LocationArea, RealityRoom>();
    private HashSet<RealityRoom> uniqueRooms = new HashSet<RealityRoom>();
    private IRealityObserver observer;
    private IRealityPolicy policy;
    private PlayerTeleporter teleporter;
    private BuildingFloor playerFloor;
    private float nextCheckTime;

    public IEnumerable<RealityRoom> Rooms => uniqueRooms;

    private void Awake()
    {
        observer = GetComponent<IRealityObserver>();
        policy = GetComponent<IRealityPolicy>();

        if (observer == null) Debug.LogWarning("RealityDirector: no IRealityObserver on this object, rooms will not change on their own.", this);
        if (policy == null) Debug.LogWarning("RealityDirector: no IRealityPolicy on this object, rooms will not change on their own.", this);
    }

    private void Start()
    {
        rooms = new RealityRoomBuilder().BuildAll();
        uniqueRooms = new HashSet<RealityRoom>(rooms.Values);

        foreach (IRealityView view in RealityViews.All)
        {
            Assign(view);
        }

        RealityViews.Added += Assign;
        RealityViews.Removed += Unassign;

        teleporter = Player.Instance != null ? Player.Instance.Teleporter : null;
        if (teleporter != null) teleporter.OnTeleported += HandleTeleported;
    }

    private void OnDestroy()
    {
        RealityViews.Added -= Assign;
        RealityViews.Removed -= Unassign;

        if (teleporter != null) teleporter.OnTeleported -= HandleTeleported;
    }

    private void HandleTeleported()
    {
        if (!teleporter.IsTeleporting || policy == null) return;

        Player.Instance.Location.Refresh();
        UpdatePlayerFloor();
        RerollFloor(playerFloor);
    }

    private void RerollFloor(BuildingFloor floor)
    {
        foreach (RealityRoom room in uniqueRooms)
        {
            if (room.Floor == floor)
            {
                room.SetLayer(policy.DecideRoom(room));
                lockedRooms.Remove(room);
            }
        }
    }

    private void Update()
    {
        if (observer == null || policy == null || Time.time < nextCheckTime) return;

        nextCheckTime = Time.time + checkInterval;
        CheckRooms();
    }

    private void CheckRooms()
    {
        Rect lockRect = observer.LockRect;
        if (lockRect == Rect.zero) return;

        UpdatePlayerFloor();

        foreach (RealityRoom room in uniqueRooms)
        {
            if (room.Floor == playerFloor) CheckRoom(room, lockRect);
        }
    }

    private void CheckRoom(RealityRoom room, Rect lockRect)
    {
        bool isLocked = room.Touches(lockRect);
        bool wasLocked = lockedRooms.Contains(room);

        if (isLocked) lockedRooms.Add(room);
        else lockedRooms.Remove(room);

        if (wasLocked && !isLocked) room.SetLayer(policy.DecideRoom(room));
    }

    private void UpdatePlayerFloor()
    {
        LocationInfo location = Player.Instance != null ? Player.Instance.Location.Current : LocationInfo.None;
        if (location.HasArea) playerFloor = location.Floor;
    }

    public RealityRoom RoomAt(Vector2 point)
    {
        LocationArea area = LocationArea.At(point);
        return area != null && rooms.TryGetValue(area, out RealityRoom room) ? room : null;
    }

    private void Assign(IRealityView view)
    {
        RealityRoom room = RoomAt(view.Position);
        if (room == null) return;

        room.Add(view);
        roomOfView[view] = room;
    }

    private void Unassign(IRealityView view)
    {
        if (!roomOfView.TryGetValue(view, out RealityRoom room)) return;

        room.Remove(view);
        roomOfView.Remove(view);
    }

    private RealityRoom PlayerRoom()
    {
        LocationArea area = Player.Instance != null ? Player.Instance.Location.Current.Area : null;
        return area != null && rooms.TryGetValue(area, out RealityRoom room) ? room : null;
    }

    [ContextMenu("Make Player Room Squizo")]
    private void MakePlayerRoomSquizo() => PlayerRoom()?.SetLayer(RealityLayer.Squizo);

    [ContextMenu("Make Player Room Normal")]
    private void MakePlayerRoomNormal() => PlayerRoom()?.SetLayer(RealityLayer.Normal);

    [ContextMenu("Make Everything Normal")]
    private void MakeEverythingNormal()
    {
        foreach (RealityRoom room in uniqueRooms)
        {
            room.SetLayer(RealityLayer.Normal);
        }
    }

    private void OnDrawGizmosSelected()
    {
        foreach (RealityRoom room in uniqueRooms)
        {
            Gizmos.color = GizmoColor(room);

            foreach (Rect shape in room.Shapes)
            {
                Gizmos.DrawWireCube(shape.center, shape.size);
            }
        }
    }

    private Color GizmoColor(RealityRoom room)
    {
        Color color = room.Layer == RealityLayer.Squizo ? new Color(0.8f, 0.2f, 1f) : new Color(0.2f, 1f, 0.4f);
        color.a = lockedRooms.Contains(room) ? 1f : 0.35f;
        return color;
    }
}
