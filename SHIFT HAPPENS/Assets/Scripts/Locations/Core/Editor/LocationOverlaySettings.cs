using System;
using System.Linq;
using UnityEditor;

namespace ShiftHappens.Locations.Editor
{
    public static class LocationOverlaySettings
    {
        private const string Prefix = "ShiftHappens.Locations.Overlay.";

        public static string StatusNote { get; set; } = string.Empty;

        public static bool IsOn(LocationOverlayLayer layer) => EditorPrefs.GetBool(Prefix + layer, DefaultFor(layer));

        public static void SetOn(LocationOverlayLayer layer, bool on)
        {
            EditorPrefs.SetBool(Prefix + layer, on);
            SceneView.RepaintAll();
        }

        public static bool AnyOn() => Enum.GetValues(typeof(LocationOverlayLayer)).Cast<LocationOverlayLayer>().Any(IsOn);

        private static bool DefaultFor(LocationOverlayLayer layer) => false;
    }
}
