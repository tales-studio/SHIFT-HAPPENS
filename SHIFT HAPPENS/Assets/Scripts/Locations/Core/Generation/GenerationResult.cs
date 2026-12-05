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
}
