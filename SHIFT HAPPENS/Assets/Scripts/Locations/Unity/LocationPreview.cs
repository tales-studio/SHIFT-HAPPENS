using System;
using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    public static class LocationPreview
    {
        public static bool IsActive { get; private set; }
        public static FloorId Floor { get; private set; } = FloorId.None;
        public static SpaceId Space { get; private set; } = SpaceId.None;

        public static event Action Changed;

        public static void Show(Vector2 point)
        {
            IsActive = true;
            if (!LocationServices.IsAvailable)
            {
                Space = SpaceId.None;
                Floor = FloorId.None;
            }
            else
            {
                ILocationQuery map = LocationServices.Map;
                Cell cell = map.Layout.CellAt(point);
                map.ResolveLocation(cell, out SpaceId space, out FloorId floor);
                Space = space;
                Floor = floor;
            }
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
}
