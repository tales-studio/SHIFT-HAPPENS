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
}
