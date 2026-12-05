using System;
using System.Collections.Generic;
using System.Numerics;

namespace ShiftHappens.Locations.Shapes
{
    public static class PolygonRaster
    {
        public static void Mark(IReadOnlyList<Vector2> polygon, CellLayout layout, CellRect bounds, bool[] mask, float inset = 0.01f)
        {
            if (polygon == null || polygon.Count < 3) return;

            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Vector2 point in polygon)
            {
                minX = Math.Min(minX, point.X);
                minY = Math.Min(minY, point.Y);
                maxX = Math.Max(maxX, point.X);
                maxY = Math.Max(maxY, point.Y);
            }

            Cell from = layout.CellAt(minX, minY);
            Cell to = layout.CellAt(maxX, maxY);
            for (int y = Math.Max(from.Y, bounds.YMin); y <= Math.Min(to.Y, bounds.YMax); y++)
            {
                for (int x = Math.Max(from.X, bounds.XMin); x <= Math.Min(to.X, bounds.XMax); x++)
                {
                    var cell = new Cell(x, y);
                    if (Overlaps(polygon, layout, cell, inset)) mask[bounds.IndexOf(cell)] = true;
                }
            }
        }

        public static bool Overlaps(IReadOnlyList<Vector2> polygon, CellLayout layout, Cell cell, float inset = 0.01f)
        {
            float x0 = layout.CornerX(cell.X) + inset;
            float y0 = layout.CornerY(cell.Y) + inset;
            float x1 = layout.CornerX(cell.X + 1) - inset;
            float y1 = layout.CornerY(cell.Y + 1) - inset;

            for (int i = 0; i < polygon.Count; i++)
            {
                if (SegmentHitsRect(polygon[i], polygon[(i + 1) % polygon.Count], x0, y0, x1, y1)) return true;
            }
            return Contains(polygon, new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f));
        }

        public static bool Contains(IReadOnlyList<Vector2> polygon, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[j];
                if ((a.Y > point.Y) != (b.Y > point.Y) && point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static bool SegmentHitsRect(Vector2 a, Vector2 b, float x0, float y0, float x1, float y1)
        {
            float t0 = 0f;
            float t1 = 1f;
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            return Clip(-dx, a.X - x0, ref t0, ref t1)
                && Clip(dx, x1 - a.X, ref t0, ref t1)
                && Clip(-dy, a.Y - y0, ref t0, ref t1)
                && Clip(dy, y1 - a.Y, ref t0, ref t1);
        }

        private static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (Math.Abs(p) < 1e-9f) return q >= 0f;

            float t = q / p;
            if (p < 0f)
            {
                if (t > t1) return false;
                t0 = Math.Max(t0, t);
            }
            else
            {
                if (t < t0) return false;
                t1 = Math.Min(t1, t);
            }
            return true;
        }
    }
}
