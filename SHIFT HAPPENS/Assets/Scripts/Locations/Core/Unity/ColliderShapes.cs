using System.Collections.Generic;
using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    public static class ColliderShapes
    {
        private const int CircleSides = 12;

        public static IEnumerable<List<Vector2>> WorldPolygons(Collider2D collider)
        {
            switch (collider)
            {
                case BoxCollider2D box:
                    yield return Transform(box.transform, Box(box.offset, box.size));
                    break;
                case PolygonCollider2D polygon:
                    for (int i = 0; i < polygon.pathCount; i++) yield return Transform(polygon.transform, Shifted(polygon.GetPath(i), polygon.offset));
                    break;
                case CircleCollider2D circle:
                    yield return Transform(circle.transform, Circle(circle.offset, circle.radius));
                    break;
                case CapsuleCollider2D capsule:
                    yield return Transform(capsule.transform, Box(capsule.offset, capsule.size));
                    break;
                default:
                    yield return BoundsBox(collider.bounds);
                    break;
            }
        }

        private static List<Vector2> Box(Vector2 offset, Vector2 size)
        {
            Vector2 half = size * 0.5f;
            return new List<Vector2>
            {
                offset + new Vector2(-half.x, -half.y),
                offset + new Vector2(half.x, -half.y),
                offset + new Vector2(half.x, half.y),
                offset + new Vector2(-half.x, half.y)
            };
        }

        private static List<Vector2> Circle(Vector2 offset, float radius)
        {
            var points = new List<Vector2>();
            for (int i = 0; i < CircleSides; i++)
            {
                float angle = i * Mathf.PI * 2f / CircleSides;
                points.Add(offset + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
            return points;
        }

        private static List<Vector2> Shifted(Vector2[] path, Vector2 offset)
        {
            var points = new List<Vector2>(path.Length);
            foreach (Vector2 point in path) points.Add(point + offset);
            return points;
        }

        private static List<Vector2> Transform(Transform transform, List<Vector2> local)
        {
            for (int i = 0; i < local.Count; i++) local[i] = transform.TransformPoint(local[i]);
            return local;
        }

        private static List<Vector2> BoundsBox(Bounds bounds) => new List<Vector2>
        {
            new Vector2(bounds.min.x, bounds.min.y),
            new Vector2(bounds.max.x, bounds.min.y),
            new Vector2(bounds.max.x, bounds.max.y),
            new Vector2(bounds.min.x, bounds.max.y)
        };
    }
}
