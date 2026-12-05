using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class FindConnectionsPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            for (int i = 0; i < context.Connectors.Count; i++)
            {
                Connector connector = context.Connectors[i];
                if (connector.Kind == ConnectionKind.Stair) ConnectStair(context, connector, i);
                else ConnectDoor(context, connector, i);
            }
        }

        private static void ConnectDoor(GenerationContext context, Connector door, int source)
        {
            Dictionary<SpaceId, Cell> sides = FindSides(context, door.Area);
            Cell corner = new Cell(door.Area.XMin, door.Area.YMin);

            if (sides.Count == 2) AddDoor(context, sides, source);
            else if (sides.Count == 1) Absorb(context, sides.Keys.First(), door.Area);
            else if (sides.Count == 0) context.Report("Door touches no space", corner);
            else context.Report($"Door touches {sides.Count} spaces", corner);
        }

        private static void AddDoor(GenerationContext context, Dictionary<SpaceId, Cell> sides, int source)
        {
            SpaceId[] spaces = sides.Keys.OrderBy(id => id.Value).ToArray();
            SpaceId a = spaces[0];
            SpaceId b = spaces[1];
            context.Connections.Add(new Connection(ConnectionKind.Door, a, b, sides[a], sides[b], source));
        }

        private static Dictionary<SpaceId, Cell> FindSides(GenerationContext context, CellRect area)
        {
            var sides = new Dictionary<SpaceId, Cell>();
            for (int index = 0; index < area.Area; index++)
            {
                Cell cell = area.CellAt(index);
                foreach (Cell step in Cell.Neighbours) KeepNearest(context, area, cell + step, sides);
            }
            return sides;
        }

        private static void KeepNearest(GenerationContext context, CellRect area, Cell cell, Dictionary<SpaceId, Cell> sides)
        {
            if (area.Contains(cell)) return;

            SpaceId space = context.Grid.SpaceAt(cell);
            if (!space.IsValid) return;

            if (!sides.TryGetValue(space, out Cell best) || DistanceToCenter(area, cell) < DistanceToCenter(area, best))
            {
                sides[space] = cell;
            }
        }

        private static int DistanceToCenter(CellRect area, Cell cell)
        {
            int dx = cell.X * 2 - (area.XMin * 2 + area.Width - 1);
            int dy = cell.Y * 2 - (area.YMin * 2 + area.Height - 1);
            return dx * dx + dy * dy;
        }

        private static void Absorb(GenerationContext context, SpaceId space, CellRect area)
        {
            SpaceDraft draft = context.Draft(space);
            for (int index = 0; index < area.Area; index++)
            {
                Cell cell = area.CellAt(index);
                if (context.IsWalkable(cell) && context.Grid.SpaceAt(cell) == SpaceId.None)
                {
                    context.Grid.SetSpace(cell, space);
                    draft.Cells.Add(cell);
                }
            }
        }

        private static void ConnectStair(GenerationContext context, Connector stair, int source)
        {
            SpaceId a = context.Grid.SpaceAt(stair.CellA);
            SpaceId b = context.Grid.SpaceAt(stair.CellB);

            if (!a.IsValid) context.Report("Stair end has no space", stair.CellA);
            else if (!b.IsValid) context.Report("Stair end has no space", stair.CellB);
            else if (a == b) context.Report("Stair ends are in the same space", stair.CellA);
            else context.Connections.Add(Connection.Stair(a, b, stair.CellA, stair.CellB, source));
        }
    }
}
