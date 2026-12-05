using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations
{
    public readonly struct CellRect : IEquatable<CellRect>
    {
        public static readonly CellRect Empty = new CellRect(0, 0, 0, 0);

        public readonly int XMin;
        public readonly int YMin;
        public readonly int Width;
        public readonly int Height;

        public CellRect(int xMin, int yMin, int width, int height)
        {
            XMin = xMin;
            YMin = yMin;
            Width = Math.Max(0, width);
            Height = Math.Max(0, height);
        }

        public int XMax => XMin + Width - 1;
        public int YMax => YMin + Height - 1;
        public int Area => Width * Height;
        public bool IsEmpty => Area == 0;

        public bool Contains(Cell cell) =>
            cell.X >= XMin && cell.X <= XMax && cell.Y >= YMin && cell.Y <= YMax;

        public int IndexOf(Cell cell) => (cell.Y - YMin) * Width + (cell.X - XMin);

        public Cell CellAt(int index) => new Cell(XMin + index % Width, YMin + index / Width);

        public int CenterDistance(Cell cell)
        {
            int dx = cell.X * 2 - (XMin * 2 + Width - 1);
            int dy = cell.Y * 2 - (YMin * 2 + Height - 1);
            return dx * dx + dy * dy;
        }

        public CellRect Encapsulate(Cell cell)
        {
            if (IsEmpty) return new CellRect(cell.X, cell.Y, 1, 1);

            int xMin = Math.Min(XMin, cell.X);
            int yMin = Math.Min(YMin, cell.Y);
            int xMax = Math.Max(XMax, cell.X);
            int yMax = Math.Max(YMax, cell.Y);
            return new CellRect(xMin, yMin, xMax - xMin + 1, yMax - yMin + 1);
        }

        public static CellRect Enclosing(IEnumerable<Cell> cells)
        {
            CellRect rect = Empty;
            foreach (Cell cell in cells) rect = rect.Encapsulate(cell);
            return rect;
        }

        public bool Equals(CellRect other) =>
            XMin == other.XMin && YMin == other.YMin && Width == other.Width && Height == other.Height;

        public override bool Equals(object obj) => obj is CellRect other && Equals(other);
        public override int GetHashCode() => (XMin, YMin, Width, Height).GetHashCode();
        public override string ToString() => $"[{XMin}, {YMin} {Width}x{Height}]";
    }
}
