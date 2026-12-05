using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public static class FloodFill
    {
        public static List<Cell> From(Cell start, CellRect bounds, bool[] visited, Func<Cell, bool> canEnter)
        {
            var result = new List<Cell>();
            var open = new Stack<Cell>();
            Visit(start, bounds, visited, canEnter, open);

            while (open.Count > 0)
            {
                Cell cell = open.Pop();
                result.Add(cell);
                foreach (Cell step in Cell.Neighbours) Visit(cell + step, bounds, visited, canEnter, open);
            }
            return result;
        }

        private static void Visit(Cell cell, CellRect bounds, bool[] visited, Func<Cell, bool> canEnter, Stack<Cell> open)
        {
            if (!bounds.Contains(cell)) return;

            int index = bounds.IndexOf(cell);
            if (visited[index] || !canEnter(cell)) return;

            visited[index] = true;
            open.Push(cell);
        }
    }
}
