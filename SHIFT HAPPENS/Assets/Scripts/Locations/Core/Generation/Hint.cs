namespace ShiftHappens.Locations.Generation
{
    public readonly struct Hint
    {
        public readonly Cell Cell;
        public readonly string Key;

        public Hint(Cell cell, string key)
        {
            Cell = cell;
            Key = key ?? string.Empty;
        }
    }
}
