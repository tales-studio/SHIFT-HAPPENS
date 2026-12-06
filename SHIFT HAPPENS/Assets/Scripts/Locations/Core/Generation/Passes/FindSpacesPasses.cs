using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class SplitFloorsPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            bool[] exterior = context.Settings.DropOutsideFloors ? ExteriorVoid(context) : null;
            List<List<Cell>> floors = FindFloors(context, exterior)
                .OrderBy(cells => cells.Min(cell => cell.Y))
                .ThenBy(cells => cells.Min(cell => cell.X))
                .ToList();

            for (int i = 0; i < floors.Count; i++)
            {
                foreach (Cell cell in floors[i]) context.Grid.SetFloor(cell, new FloorId(i));
            }
            context.FloorCount = floors.Count;
        }

        private static List<List<Cell>> FindFloors(GenerationContext context, bool[] exterior)
        {
            var floors = new List<List<Cell>>();
            bool[] visited = context.NewMask();
            for (int index = 0; index < context.Bounds.Area; index++)
            {
                Cell cell = context.Bounds.CellAt(index);
                if (!visited[index] && context.IsWalkable(cell))
                {
                    List<Cell> cells = FloodFill.From(cell, context.Bounds, visited, context.IsWalkable);
                    if (cells.Count >= context.Settings.MinFloorArea && !IsOutside(context, cells, exterior)) floors.Add(cells);
                }
            }
            return floors;
        }

        private static bool[] ExteriorVoid(GenerationContext context)
        {
            CellRect bounds = context.Bounds;
            bool[] exterior = context.NewMask();
            for (int index = 0; index < bounds.Area; index++)
            {
                Cell cell = bounds.CellAt(index);
                if (!exterior[index] && IsOnEdge(bounds, cell) && context.Cells.IsVoid(cell))
                {
                    FloodFill.From(cell, bounds, exterior, context.Cells.IsVoid);
                }
            }
            return exterior;
        }

        private static bool IsOutside(GenerationContext context, List<Cell> cells, bool[] exterior) =>
            exterior != null && cells.Any(cell => Cell.Neighbours.Any(step => IsExterior(context.Bounds, exterior, cell + step)));

        private static bool IsExterior(CellRect bounds, bool[] exterior, Cell cell) =>
            !bounds.Contains(cell) || exterior[bounds.IndexOf(cell)];

        private static bool IsOnEdge(CellRect bounds, Cell cell) =>
            cell.X == bounds.XMin || cell.X == bounds.XMax || cell.Y == bounds.YMin || cell.Y == bounds.YMax;
    }

    public sealed class SplitSpacesPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            foreach (SpaceDraft draft in FindSpaces(context).OrderBy(draft => draft.Floor.Value))
            {
                var id = new SpaceId(context.Spaces.Count);
                foreach (Cell cell in draft.Cells) context.Grid.SetSpace(cell, id);
                context.Spaces.Add(draft);
            }
        }

        private static List<SpaceDraft> FindSpaces(GenerationContext context)
        {
            var drafts = new List<SpaceDraft>();
            bool[] visited = context.NewMask();
            for (int index = 0; index < context.Bounds.Area; index++)
            {
                Cell cell = context.Bounds.CellAt(index);
                FloorId floor = context.Grid.FloorAt(cell);
                if (!visited[index] && CanEnter(context, cell, floor))
                {
                    List<Cell> cells = FloodFill.From(cell, context.Bounds, visited, next => CanEnter(context, next, floor));
                    if (cells.Count >= context.Settings.MinSpaceArea) drafts.Add(new SpaceDraft(floor, cells));
                }
            }
            return drafts;
        }

        private static bool CanEnter(GenerationContext context, Cell cell, FloorId floor) =>
            floor.IsValid &&
            context.Grid.FloorAt(cell) == floor &&
            context.Grid.SpaceAt(cell) == SpaceId.None &&
            !context.IsBlockedByConnector(cell);
    }
}
