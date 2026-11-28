using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class RealityDirector : MonoBehaviour
{
    private readonly Dictionary<IRealityView, RealityRoom> roomOfView = new Dictionary<IRealityView, RealityRoom>();

    private Dictionary<LocationArea, RealityRoom> rooms = new Dictionary<LocationArea, RealityRoom>();
    private HashSet<RealityRoom> uniqueRooms = new HashSet<RealityRoom>();

    public IEnumerable<RealityRoom> Rooms => uniqueRooms;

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
    }

    private void OnDestroy()
    {
        RealityViews.Added -= Assign;
        RealityViews.Removed -= Unassign;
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
            Gizmos.color = room.Layer == RealityLayer.Squizo ? new Color(0.8f, 0.2f, 1f, 0.8f) : new Color(0.2f, 1f, 0.4f, 0.5f);

            foreach (Rect shape in room.Shapes)
            {
                Gizmos.DrawWireCube(shape.center, shape.size);
            }
        }
    }
}
