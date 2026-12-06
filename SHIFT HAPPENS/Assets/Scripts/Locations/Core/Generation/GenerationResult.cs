using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public sealed class GenerationResult
    {
        public GenerationResult(LocationMap map, IReadOnlyList<GenerationIssue> issues)
        {
            Map = map;
            Issues = issues;
        }

        public LocationMap Map { get; }
        public IReadOnlyList<GenerationIssue> Issues { get; }
        public bool HasIssues => Issues.Count > 0;
    }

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
