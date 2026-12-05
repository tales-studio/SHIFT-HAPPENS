using System.Collections.Generic;

namespace ShiftHappens.Locations.Naming
{
    public readonly struct SpaceNameFacts
    {
        public readonly SpaceKind Kind;
        public readonly int Area;
        public readonly IReadOnlyDictionary<string, int> HintCounts;

        public SpaceNameFacts(SpaceKind kind, int area, IReadOnlyDictionary<string, int> hintCounts)
        {
            Kind = kind;
            Area = area;
            HintCounts = hintCounts ?? new Dictionary<string, int>();
        }
    }
}
