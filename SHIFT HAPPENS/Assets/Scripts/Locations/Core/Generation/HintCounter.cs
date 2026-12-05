using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public static class HintCounter
    {
        private const int MaxReach = 4;

        public static bool TryPlace(GenerationContext context, Hint hint, out Cell cell)
        {
            for (int reach = 0; reach <= MaxReach; reach++)
            {
                if (TryRing(context, hint.Cell, reach, out cell)) return true;
            }
            cell = hint.Cell;
            return false;
        }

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

        private static bool TryRing(GenerationContext context, Cell center, int reach, out Cell cell)
        {
            cell = new Cell(center.X, center.Y - reach);
            if (context.Grid.SpaceAt(cell).IsValid) return true;

            for (int dy = -reach; dy <= reach; dy++)
            {
                for (int dx = -reach; dx <= reach; dx++)
                {
                    cell = new Cell(center.X + dx, center.Y + dy);
                    bool onRing = System.Math.Max(System.Math.Abs(dx), System.Math.Abs(dy)) == reach;
                    if (onRing && context.Grid.SpaceAt(cell).IsValid) return true;
                }
            }
            return false;
        }
    }
}
