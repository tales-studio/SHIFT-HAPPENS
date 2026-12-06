using System;
using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    public static class LocationServices
    {
        private static ILocationQuery map;

        public static event Action MapChanged;

        public static ILocationQuery Map => map;

        public static bool IsAvailable => map != null;

        public static void Register(ILocationQuery query)
        {
            if (ReferenceEquals(map, query)) return;

            map = query;
            MapChanged?.Invoke();
        }

        public static void Unregister(ILocationQuery query)
        {
            if (!ReferenceEquals(map, query)) return;

            map = null;
            MapChanged?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            map = null;
            MapChanged = null;
        }
    }
}
