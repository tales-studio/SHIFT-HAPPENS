using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    [DisallowMultipleComponent]
    public sealed class OpenSpaceArea : MonoBehaviour
    {
        [SerializeField] private string spaceName = "Open Space";
        [SerializeField] private bool nameFollowsParent;
        [SerializeField] private Vector2 size = new Vector2(16f, 16f);
        [SerializeField] private Color gizmoColor = new Color(0.2f, 0.8f, 1f, 0.6f);

        public string SpaceName => spaceName;
        public bool NameFollowsParent => nameFollowsParent;

        public Rect WorldRect => new Rect((Vector2)transform.position - size * 0.5f, size);

        private void OnDrawGizmos()
        {
            Rect rect = WorldRect;
            Gizmos.color = gizmoColor;
            Gizmos.DrawWireCube(rect.center, rect.size);
        }
    }
}
