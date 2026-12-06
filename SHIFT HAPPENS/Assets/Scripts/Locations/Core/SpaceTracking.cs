using System;

namespace ShiftHappens.Locations
{
    public readonly struct SpaceChange
    {
        public readonly SpaceId From;
        public readonly SpaceId To;
        public readonly FloorId FromFloor;
        public readonly FloorId ToFloor;
        public readonly bool IsJump;

        public SpaceChange(SpaceId from, SpaceId to, FloorId fromFloor, FloorId toFloor, bool isJump)
        {
            From = from;
            To = to;
            FromFloor = fromFloor;
            ToFloor = toFloor;
            IsJump = isJump;
        }

        public bool FloorChanged => FromFloor != ToFloor;

        public override string ToString() => $"{From} -> {To} ({FromFloor} -> {ToFloor}{(IsJump ? ", jump" : string.Empty)})";
    }

    public sealed class SpaceTracking
    {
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
            if (space.IsValid)
            {
                Set(space, map.Get(space).Floor, false);
                return;
            }

            FloorId floor = map.FloorAt(cell);
            if (floor.IsValid) Set(SpaceId.None, floor, false);
        }

        private void Land(Cell cell)
        {
            map.ResolveLocation(cell, out SpaceId space, out FloorId floor);
            Set(space, floor, true);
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
