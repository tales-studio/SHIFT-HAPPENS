using System.Linq;
using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEngine;

namespace ShiftHappens.Locations.Editor
{
    [InitializeOnLoad]
    public static class LocationSceneOverlay
    {
        private static LocationOverlayCache cache;
        private static ILocationBakeHolder holder;
        private static bool holderSearched;

        static LocationSceneOverlay()
        {
            SceneView.duringSceneGui += Draw;
            EditorApplication.hierarchyChanged += ForgetHolder;
        }

        public static LocationBake FindBake()
        {
            if (!holderSearched || holder as Object == null)
            {
                holder = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .OfType<ILocationBakeHolder>()
                    .FirstOrDefault();
                holderSearched = true;
            }
            return holder?.Bake;
        }

        private static void ForgetHolder() => holderSearched = false;

        private static void Draw(SceneView view)
        {
            if (Event.current.type != EventType.Repaint || !LocationOverlaySettings.AnyOn()) return;

            LocationBake bake = FindBake();
            if (bake == null || !bake.HasMap) return;

            if (cache == null || !cache.IsFor(bake)) cache = LocationOverlayCache.Build(bake);

            if (LocationOverlaySettings.IsOn(LocationOverlayLayer.WallOwners)) DrawAreas(cache.WallOwners, 0.45f, false);
            if (LocationOverlaySettings.IsOn(LocationOverlayLayer.Spaces)) DrawAreas(cache.Spaces, 0.2f, false);
            if (LocationOverlaySettings.IsOn(LocationOverlayLayer.Names)) DrawAreas(cache.Spaces, 0f, true);
            if (LocationOverlaySettings.IsOn(LocationOverlayLayer.Connections)) DrawLinks(cache);
            if (LocationOverlaySettings.IsOn(LocationOverlayLayer.Issues)) DrawIssues(cache);
            if (LocationOverlaySettings.IsOn(LocationOverlayLayer.Outlines)) DrawOutlines(cache);
        }

        private static void DrawAreas(System.Collections.Generic.List<LocationOverlayCache.Area> areas, float fill, bool labels)
        {
            foreach (LocationOverlayCache.Area area in areas)
            {
                if (fill > 0f)
                {
                    var face = new Color(area.Color.r, area.Color.g, area.Color.b, fill);
                    var edge = new Color(area.Color.r, area.Color.g, area.Color.b, 0.9f);
                    foreach (Rect rect in area.Rects) Handles.DrawSolidRectangleWithOutline(rect, face, edge);
                }
                if (labels) Handles.Label(area.LabelPosition, area.Label, EditorStyles.whiteBoldLabel);
            }
        }

        private static void DrawLinks(LocationOverlayCache data)
        {
            foreach (LocationOverlayCache.Link link in data.Links)
            {
                Handles.color = ColorOf(link.Kind);
                Handles.DrawLine(link.From, link.To, 3f);
                Handles.DrawSolidDisc(link.From, Vector3.forward, 0.6f);
                Handles.DrawSolidDisc(link.To, Vector3.forward, 0.6f);
            }
        }

        private static void DrawOutlines(LocationOverlayCache data)
        {
            foreach (Rect outline in data.Outlines) Handles.DrawSolidRectangleWithOutline(outline, new Color(1f, 1f, 1f, 0.08f), Color.white);
        }

        private static void DrawIssues(LocationOverlayCache data)
        {
            Handles.color = Color.red;
            foreach ((Vector2 position, string message) in data.Issues)
            {
                Handles.DrawWireDisc(position, Vector3.forward, 2f, 3f);
                Handles.Label(position + Vector2.up * 2.5f, message, EditorStyles.boldLabel);
            }
        }

        private static Color ColorOf(ConnectionKind kind) => kind switch
        {
            ConnectionKind.Stair => Color.yellow,
            ConnectionKind.Opening => Color.green,
            _ => Color.cyan
        };
    }
}
