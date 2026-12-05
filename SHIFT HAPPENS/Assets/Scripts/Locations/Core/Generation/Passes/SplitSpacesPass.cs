using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Generation.Passes
{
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
