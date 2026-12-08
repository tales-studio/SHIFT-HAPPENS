using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    [DisallowMultipleComponent]
    public sealed class ExcludedArea : MonoBehaviour
    {
        [SerializeField] private Vector2 size = new Vector2(16f, 16f);
        [SerializeField] private Color gizmoColor = new Color(1f, 0.3f, 0.3f, 0.6f);

        public Rect WorldRect => new Rect((Vector2)transform.position - size * 0.5f, size);

        public static List<Rect> WorldRectsInScene() =>
            Object.FindObjectsByType<ExcludedArea>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(area => area.isActiveAndEnabled)
                .Select(area => area.WorldRect)
                .ToList();

        public static List<CellRect> FromScene(CellLayout layout) =>
            WorldRectsInScene().Select(rect => layout.CenteredIn(rect)).ToList();

        private void OnDrawGizmos()
        {
            Rect rect = WorldRect;
            Gizmos.color = gizmoColor;
            Gizmos.DrawWireCube(rect.center, rect.size);
            Gizmos.DrawLine(rect.min, rect.max);
            Gizmos.DrawLine(new Vector2(rect.xMin, rect.yMax), new Vector2(rect.xMax, rect.yMin));
        }
    }
}
