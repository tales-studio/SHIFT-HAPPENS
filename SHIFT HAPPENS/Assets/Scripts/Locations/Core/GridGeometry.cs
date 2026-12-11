using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations
{
    public readonly struct Cell : IEquatable<Cell>
    {
        public static readonly Cell Up = new Cell(0, 1);
        public static readonly Cell Down = new Cell(0, -1);
        public static readonly Cell Left = new Cell(-1, 0);
        public static readonly Cell Right = new Cell(1, 0);

        public static readonly Cell[] Neighbours = { Up, Right, Down, Left };

        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);
        public static Cell operator -(Cell a, Cell b) => new Cell(a.X - b.X, a.Y - b.Y);
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => (X * 73856093) ^ (Y * 19349663);
        public override string ToString() => $"({X}, {Y})";
    }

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

    public readonly struct CellLayout
    {
        public readonly float OriginX;
        public readonly float OriginY;
        public readonly float CellSize;

        public CellLayout(float originX, float originY, float cellSize)
        {
            if (cellSize <= 0f) throw new ArgumentOutOfRangeException(nameof(cellSize));

            OriginX = originX;
            OriginY = originY;
            CellSize = cellSize;
        }

        public Cell CellAt(float x, float y) =>
            new Cell((int)Math.Floor((x - OriginX) / CellSize), (int)Math.Floor((y - OriginY) / CellSize));

        public float CenterX(Cell cell) => OriginX + (cell.X + 0.5f) * CellSize;
        public float CenterY(Cell cell) => OriginY + (cell.Y + 0.5f) * CellSize;

        public float CornerX(int x) => OriginX + x * CellSize;
        public float CornerY(int y) => OriginY + y * CellSize;
    }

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

    public readonly struct WorldRect : IEquatable<WorldRect>
    {
        public readonly float XMin;
        public readonly float YMin;
        public readonly float XMax;
        public readonly float YMax;

        public WorldRect(float xMin, float yMin, float xMax, float yMax)
        {
            XMin = Math.Min(xMin, xMax);
            YMin = Math.Min(yMin, yMax);
            XMax = Math.Max(xMin, xMax);
            YMax = Math.Max(yMin, yMax);
        }

        public float Width => XMax - XMin;
        public float Height => YMax - YMin;
        public bool IsEmpty => Width <= 0f || Height <= 0f;

        public bool Contains(float x, float y) => x >= XMin && x <= XMax && y >= YMin && y <= YMax;

        public bool Overlaps(WorldRect other) =>
            other.XMin < XMax && other.XMax > XMin && other.YMin < YMax && other.YMax > YMin;

        public static List<WorldRect> Subtract(WorldRect from, IEnumerable<WorldRect> holes)
        {
            var pieces = new List<WorldRect> { from };
            var next = new List<WorldRect>();
            foreach (WorldRect hole in holes)
            {
                if (!from.Overlaps(hole)) continue;

                next.Clear();
                for (int i = 0; i < pieces.Count; i++)
                {
                    pieces[i].AppendMinus(hole, next);
                }

                List<WorldRect> swap = pieces;
                pieces = next;
                next = swap;
                if (pieces.Count == 0) break;
            }
            return pieces;
        }

        public IEnumerable<WorldRect> Minus(WorldRect hole)
        {
            if (!Overlaps(hole))
            {
                yield return this;
                yield break;
            }

            float cutXMin = Math.Max(XMin, hole.XMin);
            float cutXMax = Math.Min(XMax, hole.XMax);
            float cutYMin = Math.Max(YMin, hole.YMin);
            float cutYMax = Math.Min(YMax, hole.YMax);

            if (YMax > cutYMax) yield return new WorldRect(XMin, cutYMax, XMax, YMax);
            if (cutYMin > YMin) yield return new WorldRect(XMin, YMin, XMax, cutYMin);
            if (cutXMin > XMin) yield return new WorldRect(XMin, cutYMin, cutXMin, cutYMax);
            if (XMax > cutXMax) yield return new WorldRect(cutXMax, cutYMin, XMax, cutYMax);
        }

        private void AppendMinus(WorldRect hole, List<WorldRect> output)
        {
            if (!Overlaps(hole))
            {
                output.Add(this);
                return;
            }

            float cutXMin = Math.Max(XMin, hole.XMin);
            float cutXMax = Math.Min(XMax, hole.XMax);
            float cutYMin = Math.Max(YMin, hole.YMin);
            float cutYMax = Math.Min(YMax, hole.YMax);

            if (YMax > cutYMax) output.Add(new WorldRect(XMin, cutYMax, XMax, YMax));
            if (cutYMin > YMin) output.Add(new WorldRect(XMin, YMin, XMax, cutYMin));
            if (cutXMin > XMin) output.Add(new WorldRect(XMin, cutYMin, cutXMin, cutYMax));
            if (XMax > cutXMax) output.Add(new WorldRect(cutXMax, cutYMin, XMax, cutYMax));
        }

        public bool Equals(WorldRect other) => XMin == other.XMin && YMin == other.YMin && XMax == other.XMax && YMax == other.YMax;
        public override bool Equals(object obj) => obj is WorldRect other && Equals(other);
        public override int GetHashCode() => (XMin, YMin, XMax, YMax).GetHashCode();
        public override string ToString() => $"[{XMin:0.##}, {YMin:0.##} .. {XMax:0.##}, {YMax:0.##}]";
    }
}
