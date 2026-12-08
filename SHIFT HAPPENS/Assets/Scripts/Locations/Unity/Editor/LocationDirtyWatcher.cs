using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShiftHappens.Locations.Editor
{
    [InitializeOnLoad]
    public static class LocationDirtyWatcher
    {
        private const string Note = "Scene changed since the last check. Bake to update.";

        static LocationDirtyWatcher()
        {
            Tilemap.tilemapTileChanged += OnTilesChanged;
            ObjectChangeEvents.changesPublished += OnChangesPublished;
        }

        public static bool MaybeDirty { get; private set; } = true;

        public static void MarkClean()
        {
            MaybeDirty = false;
            LocationOverlaySettings.StatusNote = string.Empty;
        }

        public static void MarkDirty()
        {
            if (Application.isPlaying) return;

            MaybeDirty = true;
            LocationOverlaySettings.StatusNote = Note;
        }

        private static void OnTilesChanged(Tilemap tilemap, Tilemap.SyncTile[] tiles) => MarkDirty();

        private static void OnChangesPublished(ref ObjectChangeEventStream stream)
        {
            for (int i = 0; i < stream.length; i++)
            {
                if (!IsBakeChange(ref stream, i))
                {
                    MarkDirty();
                    return;
                }
            }
        }

        private static bool IsBakeChange(ref ObjectChangeEventStream stream, int index)
        {
            if (stream.GetEventType(index) != ObjectChangeKind.ChangeAssetObjectProperties) return false;

            stream.GetChangeAssetObjectPropertiesEvent(index, out ChangeAssetObjectPropertiesEventArgs change);
            return EditorUtility.InstanceIDToObject(change.instanceId) is LocationBake;
        }
    }
}
