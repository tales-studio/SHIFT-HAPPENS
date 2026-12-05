using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class AddOpenSpacesPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            foreach (AuthoredSpace authored in context.AuthoredSpaces.OrderByDescending(space => space.Area.Area))
            {
                Add(context, authored);
            }
        }

        private static void Add(GenerationContext context, AuthoredSpace authored)
        {
            Cell corner = new Cell(authored.Area.XMin, authored.Area.YMin);
            Dictionary<SpaceId, int> owners = CountOwners(context, authored.Area);
            if (owners.Count == 0)
            {
                context.Report($"Open space '{authored.Name}' covers no space", corner);
                return;
            }

            SpaceId parent = owners.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key.Value).First().Key;
            if (owners.Count > 1) context.Report($"Open space '{authored.Name}' crosses into another space", corner);

            SpaceDraft parentDraft = context.Draft(parent);
            if (owners[parent] >= parentDraft.Cells.Count)
            {
                context.Report($"Open space '{authored.Name}' covers its whole parent", corner);
                return;
            }

            SpaceId child = Carve(context, authored, parent);
            RelinkConnections(context, parent, child);
            AddOpening(context, parent, child);
        }

        private static Dictionary<SpaceId, int> CountOwners(GenerationContext context, CellRect area)
        {
            var owners = new Dictionary<SpaceId, int>();
            foreach (Cell cell in CellsIn(area))
            {
                SpaceId space = context.Grid.SpaceAt(cell);
                if (space.IsValid) owners[space] = owners.TryGetValue(space, out int count) ? count + 1 : 1;
            }
            return owners;
        }

        private static SpaceId Carve(GenerationContext context, AuthoredSpace authored, SpaceId parent)
        {
            SpaceDraft parentDraft = context.Draft(parent);
            var cells = CellsIn(authored.Area).Where(cell => context.Grid.SpaceAt(cell) == parent).ToList();
            var id = new SpaceId(context.Spaces.Count);

            context.Spaces.Add(new SpaceDraft(parentDraft.Floor, cells)
            {
                Kind = SpaceKind.Open,
                Parent = parent,
                Authored = true,
                Name = authored.Name
            });

            var taken = new HashSet<Cell>(cells);
            parentDraft.Cells.RemoveAll(taken.Contains);
            foreach (Cell cell in cells) context.Grid.SetSpace(cell, id);
            return id;
        }

        private static void RelinkConnections(GenerationContext context, SpaceId parent, SpaceId child)
        {
            for (int i = 0; i < context.Connections.Count; i++)
            {
                Connection connection = context.Connections[i];
                if (connection.Touches(parent) && context.Grid.SpaceAt(connection.CellOn(parent)) == child)
                {
                    context.Connections[i] = connection.Relink(parent, child);
                }
            }
        }

        private static void AddOpening(GenerationContext context, SpaceId parent, SpaceId child)
        {
            SpaceDraft draft = context.Draft(child);
            CellRect bounds = draft.Bounds;
            bool found = false;
            Cell bestInside = default;
            Cell bestOutside = default;
            int bestDistance = int.MaxValue;

            foreach (Cell inside in draft.Cells)
            {
                foreach (Cell step in Cell.Neighbours)
                {
                    Cell outside = inside + step;
                    int distance = bounds.CenterDistance(inside);
                    if (context.Grid.SpaceAt(outside) == parent && distance < bestDistance)
                    {
                        found = true;
                        bestInside = inside;
                        bestOutside = outside;
                        bestDistance = distance;
                    }
                }
            }

            if (found) context.Connections.Add(Connection.Opening(parent, child, bestOutside, bestInside));
            else context.Report($"Open space '{draft.Name}' doesn't touch its parent", new Cell(bounds.XMin, bounds.YMin));
        }

        private static IEnumerable<Cell> CellsIn(CellRect area)
        {
            for (int index = 0; index < area.Area; index++) yield return area.CellAt(index);
        }
    }
}
