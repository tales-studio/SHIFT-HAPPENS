using System;

namespace ShiftHappens.Locations
{
    public sealed class SpaceTracking
    {
        private const int LandingSearch = 4;

        private readonly ILocationQuery map;
        private readonly int jumpCells;
        private Cell lastCell;

        public SpaceTracking(ILocationQuery map, int jumpCells = 3)
        {
            this.map = map ?? throw new ArgumentNullException(nameof(map));
            this.jumpCells = Math.Max(1, jumpCells);
        }

        public SpaceId Space { get; private set; } = SpaceId.None;
        public FloorId Floor { get; private set; } = FloorId.None;
        public bool HasPosition { get; private set; }

        public event Action<SpaceChange> Changed;

        public void MoveTo(Cell cell)
        {
            if (HasPosition && cell == lastCell) return;

            bool jump = !HasPosition || DistanceTo(cell) > jumpCells;
            lastCell = cell;
            HasPosition = true;
            if (jump) Land(cell);
            else Step(cell);
        }

        public void JumpTo(Cell cell)
        {
            lastCell = cell;
            HasPosition = true;
            Land(cell);
        }

        private void Step(Cell cell)
        {
            SpaceId space = map.SpaceAt(cell);
            if (space.IsValid) Set(space, map.Get(space).Floor, false);
        }

        private void Land(Cell cell)
        {
            SpaceId space = NearestSpace(cell);
            FloorId floor = space.IsValid ? map.Get(space).Floor : map.FloorAt(cell);
            Set(space, floor, true);
        }

        private SpaceId NearestSpace(Cell cell)
        {
            for (int reach = 0; reach <= LandingSearch; reach++)
            {
                SpaceId found = SpaceOnRing(cell, reach);
                if (found.IsValid) return found;
            }
            return SpaceId.None;
        }

        private SpaceId SpaceOnRing(Cell center, int reach)
        {
            for (int dy = -reach; dy <= reach; dy++)
            {
                for (int dx = -reach; dx <= reach; dx++)
                {
                    SpaceId space = Math.Max(Math.Abs(dx), Math.Abs(dy)) == reach ? map.SpaceAt(new Cell(center.X + dx, center.Y + dy)) : SpaceId.None;
                    if (space.IsValid) return space;
                }
            }
            return SpaceId.None;
        }

        private void Set(SpaceId space, FloorId floor, bool jump)
        {
            if (space == Space && floor == Floor) return;

            var change = new SpaceChange(Space, space, Floor, floor, jump);
            Space = space;
            Floor = floor;
            Changed?.Invoke(change);
        }

        private int DistanceTo(Cell cell) => Math.Max(Math.Abs(cell.X - lastCell.X), Math.Abs(cell.Y - lastCell.Y));
    }
}
