using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class SplitFloorsPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            List<List<Cell>> floors = FindFloors(context)
                .OrderBy(cells => cells.Min(cell => cell.Y))
                .ThenBy(cells => cells.Min(cell => cell.X))
                .ToList();

            for (int i = 0; i < floors.Count; i++)
            {
                foreach (Cell cell in floors[i]) context.Grid.SetFloor(cell, new FloorId(i));
            }
            context.FloorCount = floors.Count;
        }

        private static List<List<Cell>> FindFloors(GenerationContext context)
        {
            var floors = new List<List<Cell>>();
            bool[] visited = context.NewMask();
            for (int index = 0; index < context.Bounds.Area; index++)
            {
                Cell cell = context.Bounds.CellAt(index);
                if (!visited[index] && context.IsWalkable(cell))
                {
                    List<Cell> cells = FloodFill.From(cell, context.Bounds, visited, context.IsWalkable);
                    if (cells.Count >= context.Settings.MinFloorArea) floors.Add(cells);
                }
            }
            return floors;
        }
    }
}
