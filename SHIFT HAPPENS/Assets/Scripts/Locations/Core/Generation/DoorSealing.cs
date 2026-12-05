using System;

namespace ShiftHappens.Locations.Generation
{
    public static class DoorSealing
    {
        public static CellRect Seal(CellRect area, Func<Cell, bool> isWalkable, int maxGrow = 4)
        {
            if (area.IsEmpty) return area;

            CellRect across = area;
            bool acrossSealed = GrowSide(ref across, Cell.Left, isWalkable, maxGrow) && GrowSide(ref across, Cell.Right, isWalkable, maxGrow);

            CellRect along = area;
            bool alongSealed = GrowSide(ref along, Cell.Down, isWalkable, maxGrow) && GrowSide(ref along, Cell.Up, isWalkable, maxGrow);

            if (acrossSealed && alongSealed) return across.Area <= along.Area ? across : along;
            if (acrossSealed) return across;
            return alongSealed ? along : area;
        }

        private static bool GrowSide(ref CellRect rect, Cell direction, Func<Cell, bool> isWalkable, int maxGrow)
        {
            for (int step = 0; step <= maxGrow; step++)
            {
                if (!isWalkable(NextOnCenterLine(rect, direction))) return true;
                if (step == maxGrow) return false;

                rect = Extend(rect, direction);
            }
            return false;
        }

        private static Cell NextOnCenterLine(CellRect rect, Cell direction)
        {
            int centerX = rect.XMin + (rect.Width - 1) / 2;
            int centerY = rect.YMin + (rect.Height - 1) / 2;
            if (direction == Cell.Left) return new Cell(rect.XMin - 1, centerY);
            if (direction == Cell.Right) return new Cell(rect.XMax + 1, centerY);
            if (direction == Cell.Down) return new Cell(centerX, rect.YMin - 1);
            return new Cell(centerX, rect.YMax + 1);
        }

        private static CellRect Extend(CellRect rect, Cell direction)
        {
            if (direction == Cell.Left) return new CellRect(rect.XMin - 1, rect.YMin, rect.Width + 1, rect.Height);
            if (direction == Cell.Right) return new CellRect(rect.XMin, rect.YMin, rect.Width + 1, rect.Height);
            if (direction == Cell.Down) return new CellRect(rect.XMin, rect.YMin - 1, rect.Width, rect.Height + 1);
            return new CellRect(rect.XMin, rect.YMin, rect.Width, rect.Height + 1);
        }
    }
}
