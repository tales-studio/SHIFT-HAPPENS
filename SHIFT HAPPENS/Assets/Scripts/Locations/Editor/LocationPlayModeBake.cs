using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class LocationPlayModeBake
{
    private const string MenuPath = "Tools/Shift Happens/Bake Locations On Play";
    private const string PrefKey = "ShiftHappens.Locations.BakeOnPlay";

    static LocationPlayModeBake()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    public static bool Enabled => EditorPrefs.GetBool(PrefKey, true);

    [MenuItem(MenuPath)]
    private static void Toggle() => EditorPrefs.SetBool(PrefKey, !Enabled);

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.ExitingEditMode || !Enabled || !LocationDirtyWatcher.MaybeDirty) return;

        LocationSetup setup = LocationBaker.FindSetup();
        if (setup == null) return;

        if (LocationBaker.IsOutOfDate(setup))
        {
            Debug.Log("Bake Locations: the scene changed, baking before Play.", setup);
            LocationBaker.Bake(setup);
        }
        LocationDirtyWatcher.MarkClean();
    }
}
