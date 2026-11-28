using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class RoomShadingDirector : MonoBehaviour
{
    [SerializeField] private RoomShadeSettings settings;

    private Dictionary<LocationArea, IRoomShade> shades = new Dictionary<LocationArea, IRoomShade>();
    private PlayerLocationTracker tracker;

    private void Start()
    {
        if (settings == null)
        {
            Debug.LogWarning("RoomShadingDirector: no RoomShadeSettings assigned, rooms will not be shaded.", this);
            return;
        }

        shades = new RoomShadeBuilder(transform, settings).BuildAll();

        tracker = Player.Instance != null ? Player.Instance.Location : null;
        if (tracker != null) tracker.LocationChanged += HandleLocationChanged;

        Apply(tracker != null ? tracker.Current : LocationInfo.None, true);
    }

    private void OnDestroy()
    {
        if (tracker != null) tracker.LocationChanged -= HandleLocationChanged;
    }

    private void HandleLocationChanged(LocationInfo location)
    {
        Apply(location, false);
    }

    private void Apply(LocationInfo location, bool instant)
    {
        foreach (KeyValuePair<LocationArea, IRoomShade> entry in shades)
        {
            entry.Value.SetLit(entry.Key == location.Area, instant);
        }
    }
}
