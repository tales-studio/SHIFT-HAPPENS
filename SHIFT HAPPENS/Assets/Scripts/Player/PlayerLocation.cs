using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerLocation : MonoBehaviour
{
    private readonly List<Zone> rooms = new List<Zone>();

    private Rigidbody2D body;
    private PlayerTeleporter teleporter;

    public Floor Floor { get; private set; }
    public Zone Room => rooms.Count > 0 ? rooms[rooms.Count - 1] : null;
    public bool InHallway => Room == null;
    public IReadOnlyList<Zone> Rooms => rooms;

    public event Action Changed;

    private Vector2 Position => body != null ? body.position : (Vector2)transform.position;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        teleporter = GetComponent<PlayerTeleporter>();
    }

    private void OnEnable()
    {
        if (teleporter != null) teleporter.OnTeleported += HandleTeleported;
    }

    private void OnDisable()
    {
        if (teleporter != null) teleporter.OnTeleported -= HandleTeleported;
    }

    private void Start() => ResetTo(Position, true);

    public void Enter(Zone zone)
    {
        if (zone == null || zone == Room) return;

        rooms.Add(zone);
        Changed?.Invoke();
    }

    public void Exit(Zone zone)
    {
        int index = rooms.LastIndexOf(zone);
        if (index < 0) return;

        rooms.RemoveRange(index, rooms.Count - index);
        Changed?.Invoke();
    }

    public void RestoreTo(Floor floor, IEnumerable<Zone> zones)
    {
        Floor = floor;
        rooms.Clear();
        rooms.AddRange(zones);
        Changed?.Invoke();
    }

    private void HandleTeleported() => ResetTo(Position, !teleporter.IsTeleporting);

    private void ResetTo(Vector2 point, bool includeRoom)
    {
        Floor previousFloor = Floor;
        Zone previousRoom = Room;
        int previousCount = rooms.Count;

        Floor = Locations.FloorAt(point);
        rooms.Clear();

        Zone zone = includeRoom ? Locations.ZoneAt(point) : null;
        if (zone != null) rooms.Add(zone);

        if (Floor == previousFloor && Room == previousRoom && rooms.Count == previousCount) return;
        Changed?.Invoke();
    }
}
