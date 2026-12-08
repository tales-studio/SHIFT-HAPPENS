using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations.Shapes
{
    public interface IBoundaryOwnership
    {
        SpaceId OwnerOf(ILocationQuery map, Cell cell);
    }

    public interface IBatchBoundaryOwnership : IBoundaryOwnership
    {
        void CollectOwners(ILocationQuery map, Action<Cell, SpaceId> onOwned);
    }

    public sealed class SouthWallOwnership : IBatchBoundaryOwnership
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

        public void CollectOwners(ILocationQuery map, Action<Cell, SpaceId> onOwned)
        {
            if (map == null || onOwned == null) return;

            CellRect bounds = map.Bounds;
            var claimed = new bool[bounds.Area];

            foreach (Cell direction in SearchOrder)
            {
                Cell offset = new Cell(-direction.X, -direction.Y);
                CollectInDirection(map, bounds, offset, claimed, onOwned);
            }
        }

        private void CollectInDirection(ILocationQuery map, CellRect bounds, Cell offset, bool[] claimed, Action<Cell, SpaceId> onOwned)
        {
            foreach (LocationSpace space in map.Spaces)
            {
                foreach (Cell cell in space.Cells)
                {
                    if (map.SpaceAt(cell + offset).IsValid) continue;
                    WalkFromEdge(map, bounds, cell, offset, space.Id, claimed, onOwned);
                }
            }
        }

        private void WalkFromEdge(ILocationQuery map, CellRect bounds, Cell start, Cell offset, SpaceId owner, bool[] claimed, Action<Cell, SpaceId> onOwned)
        {
            Cell cell = start;
            for (int step = 0; step < MaxDepth; step++)
            {
                cell += offset;
                if (!bounds.Contains(cell) || map.SpaceAt(cell).IsValid) break;

                int index = bounds.IndexOf(cell);
                if (claimed[index]) continue;

                claimed[index] = true;
                onOwned(cell, owner);
            }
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
