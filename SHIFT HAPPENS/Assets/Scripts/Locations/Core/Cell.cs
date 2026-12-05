using System;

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
}
