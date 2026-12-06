using UnityEditor;

namespace ShiftHappens.Locations.Editor
{
    public static class LocationOverlayMenu
    {
        private const string Root = "Tools/Shift Happens/Location Overlay/";
        private const string Spaces = Root + "Spaces";
        private const string Names = Root + "Names";
        private const string Connections = Root + "Connections";
        private const string WallOwners = Root + "Wall Owners";
        private const string Issues = Root + "Issues";
        private const string Outlines = Root + "Room Outlines";

        [MenuItem(Spaces)] private static void ToggleSpaces() => Toggle(LocationOverlayLayer.Spaces);
        [MenuItem(Names)] private static void ToggleNames() => Toggle(LocationOverlayLayer.Names);
        [MenuItem(Connections)] private static void ToggleConnections() => Toggle(LocationOverlayLayer.Connections);
        [MenuItem(WallOwners)] private static void ToggleWallOwners() => Toggle(LocationOverlayLayer.WallOwners);
        [MenuItem(Issues)] private static void ToggleIssues() => Toggle(LocationOverlayLayer.Issues);
        [MenuItem(Outlines)] private static void ToggleOutlines() => Toggle(LocationOverlayLayer.Outlines);

        [MenuItem(Spaces, true)] private static bool CheckSpaces() => Check(Spaces, LocationOverlayLayer.Spaces);
        [MenuItem(Names, true)] private static bool CheckNames() => Check(Names, LocationOverlayLayer.Names);
        [MenuItem(Connections, true)] private static bool CheckConnections() => Check(Connections, LocationOverlayLayer.Connections);
        [MenuItem(WallOwners, true)] private static bool CheckWallOwners() => Check(WallOwners, LocationOverlayLayer.WallOwners);
        [MenuItem(Issues, true)] private static bool CheckIssues() => Check(Issues, LocationOverlayLayer.Issues);
        [MenuItem(Outlines, true)] private static bool CheckOutlines() => Check(Outlines, LocationOverlayLayer.Outlines);

        private static void Toggle(LocationOverlayLayer layer) =>
            LocationOverlaySettings.SetOn(layer, !LocationOverlaySettings.IsOn(layer));

        private static bool Check(string path, LocationOverlayLayer layer)
        {
            Menu.SetChecked(path, LocationOverlaySettings.IsOn(layer));
            return true;
        }
    }
}
