using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEditor;

namespace ShiftHappens.Locations.Editor
{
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
            if (change != PlayModeStateChange.ExitingEditMode || !Enabled) return;

            ILocationSetupTarget setup = LocationBaker.FindSetup();
            if (setup == null) return;

            bool versionMismatch = setup.Bake != null && setup.Bake.GeneratorVersion != LocationGenerator.Version;
            if (!LocationDirtyWatcher.MaybeDirty && !versionMismatch) return;

            string reason = versionMismatch
                ? "Bake Locations: generator version changed, baking before Play."
                : "Bake Locations: the scene changed, baking before Play.";
            LocationBaker.BakeIfOutOfDate(setup, reason);
            LocationDirtyWatcher.MarkClean();
        }
    }
}
