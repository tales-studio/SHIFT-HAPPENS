using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Shapes
{
    public static class FloorOutline
    {
        private static readonly Cell[] Turns = { Cell.Up, Cell.Left, Cell.Down, Cell.Right };

        public static List<Cell[]> Of(ILocationQuery map, CellRect bounds, FloorId floor, int padding = 0, bool fillHoles = true)
        {
            var cells = new List<Cell>();
            for (int index = 0; index < bounds.Area; index++)
            {
                Cell cell = bounds.CellAt(index);
                if (map.FloorAt(cell) == floor) cells.Add(cell);
            }
            return Trace(Grow(cells, padding), fillHoles);
        }

        public static HashSet<Cell> Grow(IEnumerable<Cell> cells, int padding)
        {
            var grown = new HashSet<Cell>(cells);
            if (padding <= 0) return grown;

            foreach (Cell cell in grown.ToList())
            {
                for (int dy = -padding; dy <= padding; dy++)
                {
                    for (int dx = -padding; dx <= padding; dx++) grown.Add(new Cell(cell.X + dx, cell.Y + dy));
                }
            }
            return grown;
        }

        public static List<Cell[]> Trace(IEnumerable<Cell> cells, bool fillHoles = true)
        {
            var set = new HashSet<Cell>(cells);
            Dictionary<Cell, List<Cell>> edges = BoundaryEdges(set);
            var loops = new List<Cell[]>();

            while (edges.Count > 0)
            {
                Cell[] loop = Simplify(Walk(edges));
                if (!fillHoles || SignedArea(loop) > 0) loops.Add(loop);
            }
            return loops;
        }

        public static long SignedArea(IReadOnlyList<Cell> loop)
        {
            long twice = 0;
            for (int i = 0; i < loop.Count; i++)
            {
                Cell a = loop[i];
                Cell b = loop[(i + 1) % loop.Count];
                twice += (long)a.X * b.Y - (long)b.X * a.Y;
            }
            return twice / 2;
        }

        private static Dictionary<Cell, List<Cell>> BoundaryEdges(HashSet<Cell> set)
        {
            var edges = new Dictionary<Cell, List<Cell>>();
            foreach (Cell cell in set)
            {
                int x = cell.X;
                int y = cell.Y;
                if (!set.Contains(cell + Cell.Down)) AddEdge(edges, new Cell(x, y), new Cell(x + 1, y));
                if (!set.Contains(cell + Cell.Right)) AddEdge(edges, new Cell(x + 1, y), new Cell(x + 1, y + 1));
                if (!set.Contains(cell + Cell.Up)) AddEdge(edges, new Cell(x + 1, y + 1), new Cell(x, y + 1));
                if (!set.Contains(cell + Cell.Left)) AddEdge(edges, new Cell(x, y + 1), new Cell(x, y));
            }
            return edges;
        }

        private static void AddEdge(Dictionary<Cell, List<Cell>> edges, Cell from, Cell to)
        {
            if (!edges.TryGetValue(from, out List<Cell> targets))
            {
                targets = new List<Cell>();
                edges[from] = targets;
            }
            targets.Add(to);
        }

        private static List<Cell> Walk(Dictionary<Cell, List<Cell>> edges)
        {
            Cell start = edges.Keys.OrderBy(point => point.Y).ThenBy(point => point.X).First();
            var points = new List<Cell> { start };
            Cell current = start;
            Cell heading = Cell.Right;

            do
            {
                Cell next = TakeEdge(edges, current, heading);
                heading = next - current;
                current = next;
                points.Add(current);
            }
            while (current != start);

            points.RemoveAt(points.Count - 1);
            return points;
        }

        private static Cell TakeEdge(Dictionary<Cell, List<Cell>> edges, Cell from, Cell heading)
        {
            List<Cell> targets = edges[from];
            Cell chosen = targets.OrderBy(target => TurnRank(heading, target - from)).First();
            targets.Remove(chosen);
            if (targets.Count == 0) edges.Remove(from);
            return chosen;
        }

        private static int TurnRank(Cell heading, Cell direction)
        {
            int headingIndex = System.Array.IndexOf(Turns, heading);
            int directionIndex = System.Array.IndexOf(Turns, direction);
            int turn = (directionIndex - headingIndex + 4) % 4;
            return turn == 1 ? 0 : turn == 0 ? 1 : turn == 3 ? 2 : 3;
        }

        private static Cell[] Simplify(List<Cell> points)
        {
            var kept = new List<Cell>();
            for (int i = 0; i < points.Count; i++)
            {
                Cell previous = points[(i + points.Count - 1) % points.Count];
                Cell next = points[(i + 1) % points.Count];
                if (!IsStraight(previous, points[i], next)) kept.Add(points[i]);
            }
            return kept.ToArray();
        }

        private static bool IsStraight(Cell previous, Cell point, Cell next)
        {
            Cell a = point - previous;
            Cell b = next - point;
            return (long)a.X * b.Y - (long)a.Y * b.X == 0;
        }
    }
}
