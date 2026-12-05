namespace ShiftHappens.Locations.Generation
{
    public readonly struct GenerationIssue
    {
        public readonly string Message;
        public readonly Cell Cell;

        public GenerationIssue(string message, Cell cell)
        {
            Message = message;
            Cell = cell;
        }

        public override string ToString() => $"{Message} at {Cell}";
    }
}
