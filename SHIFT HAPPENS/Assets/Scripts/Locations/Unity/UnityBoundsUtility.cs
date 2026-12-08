using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    public static class UnityBoundsUtility
    {
        public static Bounds BoundsOf(Collider2D collider, Vector3 fallbackPosition)
        {
            if (collider == null) return new Bounds(fallbackPosition, Vector3.zero);
            if (collider is BoxCollider2D box) return BoxBounds(box);
            return collider.bounds;
        }

        public static Bounds BoxBounds(BoxCollider2D box)
        {
            if (box == null) return new Bounds(Vector3.zero, Vector3.zero);

            Vector3 center = box.transform.TransformPoint(box.offset);
            Vector3 scale = box.transform.lossyScale;
            var size = new Vector3(Mathf.Abs(box.size.x * scale.x), Mathf.Abs(box.size.y * scale.y), 0f);
            return new Bounds(center, size);
        }
    }
}