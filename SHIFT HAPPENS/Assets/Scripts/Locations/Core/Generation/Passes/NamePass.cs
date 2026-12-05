using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class NamePass : IGenerationPass
    {
        private static readonly Cell[] HintSearch = { new Cell(0, 0), Cell.Down, Cell.Left, Cell.Right, Cell.Up };

        private readonly ISpaceNamer namer;

        public NamePass(ISpaceNamer namer)
        {
            this.namer = namer ?? throw new ArgumentNullException(nameof(namer));
        }

        public void Run(GenerationContext context)
        {
            Dictionary<string, int>[] counts = CountHints(context);
            ReportUnknownHints(context);

            var chosen = new Dictionary<SpaceId, RoomTypeInfo>();
            foreach (SpaceId id in NamedSpaces(context))
            {
                SpaceDraft draft = context.Draft(id);
                chosen[id] = namer.Choose(new SpaceNameFacts(draft.Kind, draft.Cells.Count, counts[id.Value]));
            }

            foreach (var group in chosen.GroupBy(pair => (context.Draft(pair.Key).Floor, pair.Value.Id)))
            {
                LabelGroup(context, group.Select(pair => pair.Key).ToList(), group.First().Value);
            }
        }

        private static void LabelGroup(GenerationContext context, List<SpaceId> spaces, RoomTypeInfo type)
        {
            var bounds = spaces.Select(id => context.Draft(id).Bounds).ToList();
            SpaceLabel[] labels = SpaceNumbering.Label(type, bounds);
            for (int i = 0; i < spaces.Count; i++)
            {
                SpaceDraft draft = context.Draft(spaces[i]);
                draft.Label = labels[i];
                draft.Name = type.NameFor(labels[i]);
            }
        }

        private static IEnumerable<SpaceId> NamedSpaces(GenerationContext context) =>
            Enumerable.Range(0, context.Spaces.Count)
                .Select(index => new SpaceId(index))
                .Where(id => !context.Draft(id).Authored);

        private static Dictionary<string, int>[] CountHints(GenerationContext context)
        {
            var counts = new Dictionary<string, int>[context.Spaces.Count];
            for (int i = 0; i < counts.Length; i++) counts[i] = new Dictionary<string, int>();

            foreach (Hint hint in context.Hints)
            {
                SpaceId space = SpaceForHint(context, hint.Cell);
                if (space.IsValid) counts[space.Value][hint.Key] = counts[space.Value].TryGetValue(hint.Key, out int count) ? count + 1 : 1;
                else context.Report($"Hint '{hint.Key}' is outside every space", hint.Cell);
            }
            return counts;
        }

        private void ReportUnknownHints(GenerationContext context)
        {
            foreach (Hint hint in context.Hints.GroupBy(hint => hint.Key).Select(group => group.First()))
            {
                if (!namer.UsesHint(hint.Key)) context.Report($"No room type uses hint '{hint.Key}'", hint.Cell);
            }
        }

        private static SpaceId SpaceForHint(GenerationContext context, Cell cell)
        {
            foreach (Cell offset in HintSearch)
            {
                SpaceId space = context.Grid.SpaceAt(cell + offset);
                if (space.IsValid) return space;
            }
            return SpaceId.None;
        }
    }
}
