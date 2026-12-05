using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class ChooseTypesPass : IGenerationPass
    {
        private readonly ISpaceNamer namer;

        public ChooseTypesPass(ISpaceNamer namer)
        {
            this.namer = namer ?? throw new ArgumentNullException(nameof(namer));
        }

        public void Run(GenerationContext context)
        {
            Dictionary<string, int>[] counts = CountHints(context);
            ReportUnknownHints(context);

            for (int i = 0; i < context.Spaces.Count; i++)
            {
                SpaceDraft draft = context.Spaces[i];
                if (!draft.Authored) draft.Type = ChooseType(context, draft, counts[i]);
            }
        }

        private RoomTypeInfo ChooseType(GenerationContext context, SpaceDraft draft, Dictionary<string, int> counts)
        {
            RoomTypeInfo forced = draft.HasForcedType ? namer.Find(draft.ForcedTypeId) : null;
            if (draft.HasForcedType && forced == null)
            {
                context.Report($"Override uses unknown room type '{draft.ForcedTypeId}'", draft.Cells.Count > 0 ? draft.Cells[0] : default);
            }
            return forced ?? namer.Choose(new SpaceNameFacts(draft.Kind, draft.Cells.Count, counts));
        }

        private static Dictionary<string, int>[] CountHints(GenerationContext context)
        {
            var counts = new Dictionary<string, int>[context.Spaces.Count];
            for (int i = 0; i < counts.Length; i++) counts[i] = new Dictionary<string, int>();

            foreach (Hint hint in context.Hints)
            {
                if (HintCounter.TryPlace(context, hint, out Cell cell)) HintCounter.Add(counts[context.Grid.SpaceAt(cell).Value], hint.Key);
                else context.Report($"Hint '{hint.Key}' is outside every space", hint.Cell);
            }
            return counts;
        }

        private void ReportUnknownHints(GenerationContext context)
        {
            var unknown = context.Hints
                .GroupBy(hint => hint.Key)
                .Select(group => group.First())
                .Where(hint => !namer.UsesHint(hint.Key))
                .ToList();
            if (unknown.Count == 0) return;

            string keys = string.Join(", ", unknown.Select(hint => hint.Key).OrderBy(key => key));
            context.Report($"No room type uses these hints: {keys}", unknown[0].Cell);
        }
    }
}
