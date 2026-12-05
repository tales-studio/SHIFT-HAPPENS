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
            SpaceLinks.RelinkMovedEnds(context, parent, child);
            if (!SpaceLinks.TryAddOpening(context, parent, child))
            {
                context.Report($"Open space '{authored.Name}' doesn't touch its parent", corner);
            }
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
                IsPart = authored.FollowsParentName,
                AuthoredName = authored.Name,
                Name = authored.Name
            });

            var taken = new HashSet<Cell>(cells);
            parentDraft.Cells.RemoveAll(taken.Contains);
            foreach (Cell cell in cells) context.Grid.SetSpace(cell, id);
            return id;
        }

        private static IEnumerable<Cell> CellsIn(CellRect area)
        {
            for (int index = 0; index < area.Area; index++) yield return area.CellAt(index);
        }
    }
}
