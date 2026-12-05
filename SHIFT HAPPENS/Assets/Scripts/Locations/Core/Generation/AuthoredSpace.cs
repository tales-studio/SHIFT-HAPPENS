namespace ShiftHappens.Locations.Generation
{
    public readonly struct AuthoredSpace
    {
        public readonly CellRect Area;
        public readonly string Name;
        public readonly bool FollowsParentName;

        public AuthoredSpace(CellRect area, string name, bool followsParentName = false)
        {
            Area = area;
            Name = name ?? string.Empty;
            FollowsParentName = followsParentName;
        }
    }
}
