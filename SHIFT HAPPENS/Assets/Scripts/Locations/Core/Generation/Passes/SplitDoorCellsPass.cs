using System;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class SplitDoorCellsPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            foreach (Connection connection in context.Connections)
            {
                if (connection.Kind == ConnectionKind.Door && connection.Source >= 0 && connection.Source < context.Connectors.Count)
                {
                    Split(context, connection, context.Connectors[connection.Source].Area);
                }
            }
        }

        private static void Split(GenerationContext context, Connection door, CellRect area)
        {
            for (int index = 0; index < area.Area; index++)
            {
                Cell cell = area.CellAt(index);
                if (context.IsWalkable(cell) && !context.Grid.SpaceAt(cell).IsValid)
                {
                    SpaceId side = Distance(cell, door.CellA) <= Distance(cell, door.CellB) ? door.A : door.B;
                    context.Grid.SetSpace(cell, side);
                    context.Draft(side).Cells.Add(cell);
                }
            }
        }

        private static int Distance(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }
}
