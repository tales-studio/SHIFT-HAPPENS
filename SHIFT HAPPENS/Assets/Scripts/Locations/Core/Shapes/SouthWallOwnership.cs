using System;

namespace ShiftHappens.Locations.Shapes
{
    public interface IBoundaryOwnership
    {
        SpaceId OwnerOf(ILocationQuery map, Cell cell);
    }

    public sealed class SouthWallOwnership : IBoundaryOwnership
    {
        private static readonly Cell[] SearchOrder = { Cell.Down, Cell.Up, Cell.Right, Cell.Left };

        public SouthWallOwnership(int maxDepth = 6)
        {
            MaxDepth = Math.Max(1, maxDepth);
        }

        public int MaxDepth { get; }

        public SpaceId OwnerOf(ILocationQuery map, Cell cell)
        {
            SpaceId own = map.SpaceAt(cell);
            if (own.IsValid) return own;

            foreach (Cell direction in SearchOrder)
            {
                SpaceId found = Search(map, cell, direction);
                if (found.IsValid) return found;
            }
            return SpaceId.None;
        }

        private SpaceId Search(ILocationQuery map, Cell start, Cell direction)
        {
            Cell cell = start;
            for (int step = 0; step < MaxDepth; step++)
            {
                cell += direction;
                SpaceId space = map.SpaceAt(cell);
                if (space.IsValid) return space;
            }
            return SpaceId.None;
        }
    }
}
