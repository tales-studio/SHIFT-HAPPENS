using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class RoomShadingDirector : MonoBehaviour
{
    [SerializeField] private RoomShadeSettings settings;

    private Dictionary<LocationArea, IRoomShade> shades = new Dictionary<LocationArea, IRoomShade>();
    private PlayerLocationTracker tracker;
    private PlayerTeleporter teleporter;

    private void Start()
    {
        if (settings == null)
        {
            Debug.LogWarning("RoomShadingDirector: no RoomShadeSettings assigned, rooms will not be shaded.", this);
            return;
        }

        shades = new RoomShadeBuilder(transform, settings).BuildAll();

        tracker = Player.Instance != null ? Player.Instance.Location : null;
        teleporter = Player.Instance != null ? Player.Instance.Teleporter : null;

        if (tracker != null) tracker.LocationChanged += HandleLocationChanged;
        if (tracker != null && teleporter != null) teleporter.OnTeleported += HandleTeleported;

        Apply(tracker != null ? tracker.Current : LocationInfo.None, true);
    }

    private void OnDestroy()
    {
        if (tracker != null) tracker.LocationChanged -= HandleLocationChanged;
        if (teleporter != null) teleporter.OnTeleported -= HandleTeleported;
    }

    private void HandleLocationChanged(LocationInfo location)
    {
        Apply(location, false);
    }

    private void HandleTeleported()
    {
        tracker.Refresh();
        Apply(tracker.Current, true);
    }

    private void Apply(LocationInfo location, bool instant)
    {
        foreach (KeyValuePair<LocationArea, IRoomShade> entry in shades)
        {
            entry.Value.SetLit(entry.Key == location.Area, instant);
        }
    }
}
