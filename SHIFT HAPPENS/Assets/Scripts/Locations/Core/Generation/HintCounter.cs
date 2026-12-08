using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public static class HintCounter
    {
        private const int MaxReach = 4;

        public static bool TryPlace(GenerationContext context, Hint hint, out Cell cell) =>
            CellRings.TryFindNearest(hint.Cell, MaxReach, candidate => context.Grid.SpaceAt(candidate).IsValid, out cell, belowFirst: true);

        public static void Add(Dictionary<string, int> counts, string key) =>
            counts[key] = counts.TryGetValue(key, out int count) ? count + 1 : 1;
    }
}
