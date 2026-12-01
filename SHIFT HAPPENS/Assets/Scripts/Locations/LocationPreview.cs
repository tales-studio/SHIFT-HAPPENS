using System;
using UnityEngine;

public static class LocationPreview
{
    public static bool IsActive { get; private set; }
    public static Floor Floor { get; private set; }
    public static Zone Room { get; private set; }

    public static event Action Changed;

    public static void Show(Vector2 point)
    {
        IsActive = true;
        Floor = Locations.FloorAt(point);
        Room = Locations.ZoneAt(point);
        Changed?.Invoke();
    }

    public static void Clear()
    {
        if (!IsActive) return;

        IsActive = false;
        Floor = null;
        Room = null;
        Changed?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsActive = false;
        Floor = null;
        Room = null;
        Changed = null;
    }
}
