using System;

namespace ShiftHappens.Locations
{
    public static class CellRings
    {
        public static bool TryFindNearest(Cell center, int maxReach, Func<Cell, bool> match, out Cell found, bool belowFirst = false)
        {
            for (int reach = 0; reach <= maxReach; reach++)
            {
                if (TryFindOnRing(center, reach, match, belowFirst, out found)) return true;
            }
            found = center;
            return false;
        }

        private static bool TryFindOnRing(Cell center, int reach, Func<Cell, bool> match, bool belowFirst, out Cell found)
        {
            found = new Cell(center.X, center.Y - reach);
            if (belowFirst && match(found)) return true;

            for (int dy = -reach; dy <= reach; dy++)
            {
                for (int dx = -reach; dx <= reach; dx++)
                {
                    found = new Cell(center.X + dx, center.Y + dy);
                    if (IsOnRing(dx, dy, reach) && match(found)) return true;
                }
            }
            return false;
        }

        private static bool IsOnRing(int dx, int dy, int reach) => Math.Max(Math.Abs(dx), Math.Abs(dy)) == reach;
    }
}
