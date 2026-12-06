using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public static class HintCounter
    {
        private const int MaxReach = 4;

        public static bool TryPlace(GenerationContext context, Hint hint, out Cell cell) =>
            CellRings.TryFindNearest(hint.Cell, MaxReach, candidate => context.Grid.SpaceAt(candidate).IsValid, out cell, belowFirst: true);

        public static Dictionary<string, int> CountIn(GenerationContext context, ICollection<Cell> cells)
        {
            var counts = new Dictionary<string, int>();
            foreach (Hint hint in context.Hints)
            {
                if (TryPlace(context, hint, out Cell cell) && cells.Contains(cell)) Add(counts, hint.Key);
            }
            return counts;
        }

        public static void Add(Dictionary<string, int> counts, string key) =>
            counts[key] = counts.TryGetValue(key, out int count) ? count + 1 : 1;
    }
}
