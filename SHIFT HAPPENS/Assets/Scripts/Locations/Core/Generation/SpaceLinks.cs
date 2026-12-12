using System.Linq;

namespace ShiftHappens.Locations.Generation
{
    public static class SpaceLinks
    {
        public static SpaceId OnlyDoorNeighbour(GenerationContext context, SpaceId space)
        {
            var links = context.Connections.Where(connection => connection.Touches(space)).ToList();
            if (links.Count == 0 || links.Any(connection => connection.Kind != ConnectionKind.Door)) return SpaceId.None;

            var neighbours = links.Select(connection => connection.Other(space)).Distinct().ToList();
            return neighbours.Count == 1 ? neighbours[0] : SpaceId.None;
        }

        public static SpaceId SpaceAtOrNear(GenerationContext context, Cell cell, int reach = LocationQueryExtensions.DefaultReach)
        {
            SpaceId direct = context.Grid.SpaceAt(cell);
            if (direct.IsValid) return direct;

            return CellRings.TryFindNearest(cell, reach, candidate => context.Grid.SpaceAt(candidate).IsValid, out Cell found, belowFirst: true)
                ? context.Grid.SpaceAt(found)
                : SpaceId.None;
        }

        public static void RelinkMovedEnds(GenerationContext context, SpaceId from, SpaceId to)
        {
            for (int i = 0; i < context.Connections.Count; i++)
            {
                Connection connection = context.Connections[i];
                if (connection.Touches(from) && SpaceAtOrNear(context, connection.CellOn(from)) == to)
                {
                    context.Connections[i] = connection.Relink(from, to);
                }
            }
        }

        public static bool TryAddOpening(GenerationContext context, SpaceId a, SpaceId b)
        {
            SpaceDraft draft = context.Draft(b);
            CellRect bounds = draft.Bounds;
            bool found = false;
            Cell bestInside = default;
            Cell bestOutside = default;
            int bestDistance = int.MaxValue;

            foreach (Cell inside in draft.Cells)
            {
                int distance = bounds.CenterDistance(inside);
                foreach (Cell step in Cell.Neighbours)
                {
                    Cell outside = inside + step;
                    if (distance < bestDistance && context.Grid.SpaceAt(outside) == a)
                    {
                        found = true;
                        bestInside = inside;
                        bestOutside = outside;
                        bestDistance = distance;
                    }
                }
            }

            if (found) context.Connections.Add(Connection.Opening(a, b, bestOutside, bestInside));
            return found;
        }
    }
}
