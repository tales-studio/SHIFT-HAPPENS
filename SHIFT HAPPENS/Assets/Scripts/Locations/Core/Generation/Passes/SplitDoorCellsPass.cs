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
            foreach (Cell cell in context.FreeWalkableCellsIn(area)) context.Claim(cell, NearerSide(door, cell));
        }

        private static SpaceId NearerSide(Connection door, Cell cell) =>
            Distance(cell, door.CellA) <= Distance(cell, door.CellB) ? door.A : door.B;

        private static int Distance(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }
}
