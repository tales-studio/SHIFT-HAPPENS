using System;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public static class LocationPreview
{
    public static bool IsActive { get; private set; }
    public static FloorId Floor { get; private set; } = FloorId.None;
    public static SpaceId Space { get; private set; } = SpaceId.None;

    public static event Action Changed;

    public static void Show(Vector2 point)
    {
        IsActive = true;
        Space = LocationServices.IsAvailable ? LocationServices.Map.SpaceNear(point) : SpaceId.None;
        Floor = LocationServices.IsAvailable ? LocationServices.Map.FloorNear(point) : FloorId.None;
        Changed?.Invoke();
    }

    public static void Clear()
    {
        if (!IsActive) return;

        IsActive = false;
        Floor = FloorId.None;
        Space = SpaceId.None;
        Changed?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsActive = false;
        Floor = FloorId.None;
        Space = SpaceId.None;
        Changed = null;
    }
}
