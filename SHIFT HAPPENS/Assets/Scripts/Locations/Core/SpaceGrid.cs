using System;

namespace ShiftHappens.Locations
{
    public sealed class SpaceGrid
    {
        private readonly int[] spaces;
        private readonly int[] floors;

        public SpaceGrid(CellRect bounds)
        {
            Bounds = bounds;
            spaces = new int[bounds.Area];
            floors = new int[bounds.Area];
            Array.Fill(spaces, SpaceId.None.Value);
            Array.Fill(floors, FloorId.None.Value);
        }

        public CellRect Bounds { get; }

        public SpaceId SpaceAt(Cell cell) =>
            Bounds.Contains(cell) ? new SpaceId(spaces[Bounds.IndexOf(cell)]) : SpaceId.None;

        public FloorId FloorAt(Cell cell) =>
            Bounds.Contains(cell) ? new FloorId(floors[Bounds.IndexOf(cell)]) : FloorId.None;

        public void SetSpace(Cell cell, SpaceId space) => spaces[CheckedIndex(cell)] = space.Value;

        public void SetFloor(Cell cell, FloorId floor) => floors[CheckedIndex(cell)] = floor.Value;

        private int CheckedIndex(Cell cell)
        {
            if (!Bounds.Contains(cell)) throw new ArgumentOutOfRangeException(nameof(cell), $"{cell} is outside {Bounds}.");

            return Bounds.IndexOf(cell);
        }
    }
}
