using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Shapes
{
    public static class RectMerger
    {
        public static List<CellRect> Merge(IEnumerable<Cell> cells)
        {
            var result = new List<CellRect>();
            var open = new Dictionary<(int xMin, int xMax), CellRect>();

            foreach (IGrouping<int, Cell> row in cells.Distinct().GroupBy(cell => cell.Y).OrderBy(group => group.Key))
            {
                var next = new Dictionary<(int, int), CellRect>();
                foreach ((int xMin, int xMax) run in RunsOf(row.Select(cell => cell.X)))
                {
                    next[run] = open.TryGetValue(run, out CellRect rect) && rect.YMax == row.Key - 1
                        ? new CellRect(rect.XMin, rect.YMin, rect.Width, rect.Height + 1)
                        : new CellRect(run.xMin, row.Key, run.xMax - run.xMin + 1, 1);
                }

                result.AddRange(open.Where(pair => !next.ContainsKey(pair.Key) || next[pair.Key].YMin == row.Key).Select(pair => pair.Value));
                open = next;
            }

            result.AddRange(open.Values);
            return result.OrderBy(rect => rect.YMin).ThenBy(rect => rect.XMin).ToList();
        }

        private static IEnumerable<(int xMin, int xMax)> RunsOf(IEnumerable<int> xs)
        {
            int[] sorted = xs.OrderBy(x => x).ToArray();
            int start = 0;
            for (int i = 1; i <= sorted.Length; i++)
            {
                if (i == sorted.Length || sorted[i] != sorted[i - 1] + 1)
                {
                    yield return (sorted[start], sorted[i - 1]);
                    start = i;
                }
            }
        }
    }
}
