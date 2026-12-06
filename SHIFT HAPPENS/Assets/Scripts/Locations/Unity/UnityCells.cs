using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    public static class UnityCells
    {
        public static Cell CellAt(this CellLayout layout, Vector2 point) => layout.CellAt(point.x, point.y);

        public static Cell CellAt(this CellLayout layout, Vector3 point) => layout.CellAt(point.x, point.y);

        public static Vector2 CenterOf(this CellLayout layout, Cell cell) => new Vector2(layout.CenterX(cell), layout.CenterY(cell));

        public static Vector2 CornerOf(this CellLayout layout, Cell corner) => new Vector2(layout.CornerX(corner.X), layout.CornerY(corner.Y));

        public static CellRect Covering(this CellLayout layout, Bounds bounds)
        {
            Cell min = layout.CellAt(bounds.min.x, bounds.min.y);
            Cell max = layout.CellAt(bounds.max.x, bounds.max.y);
            return new CellRect(min.X, min.Y, max.X - min.X + 1, max.Y - min.Y + 1);
        }

        public static CellRect CenteredIn(this CellLayout layout, Rect rect)
        {
            Cell min = layout.CellAt(rect.xMin + layout.CellSize * 0.5f, rect.yMin + layout.CellSize * 0.5f);
            Cell max = layout.CellAt(rect.xMax - layout.CellSize * 0.5f, rect.yMax - layout.CellSize * 0.5f);
            return new CellRect(min.X, min.Y, max.X - min.X + 1, max.Y - min.Y + 1);
        }

        public static SpaceId SpaceNear(this ILocationQuery map, Vector2 point) => map.NearestSpace(map.Layout.CellAt(point.x, point.y));

        public static FloorId FloorNear(this ILocationQuery map, Vector2 point) => map.FloorNear(map.Layout.CellAt(point.x, point.y));

        public static Rect WorldRectOf(this CellLayout layout, CellRect rect) =>
            Rect.MinMaxRect(layout.CornerX(rect.XMin), layout.CornerY(rect.YMin), layout.CornerX(rect.XMax + 1), layout.CornerY(rect.YMax + 1));
    }
}
