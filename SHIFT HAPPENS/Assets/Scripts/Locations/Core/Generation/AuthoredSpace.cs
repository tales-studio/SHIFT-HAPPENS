namespace ShiftHappens.Locations.Generation
{
    public readonly struct AuthoredSpace
    {
        public readonly CellRect Area;
        public readonly string Name;

        public AuthoredSpace(CellRect area, string name)
        {
            Area = area;
            Name = name ?? string.Empty;
        }
    }
}
