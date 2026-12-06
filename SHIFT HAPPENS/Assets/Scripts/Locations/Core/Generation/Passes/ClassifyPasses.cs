using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class ClassifyPass : IGenerationPass
    {
        private readonly ISpaceClassifier classifier;

        public ClassifyPass(ISpaceClassifier classifier)
        {
            this.classifier = classifier ?? throw new ArgumentNullException(nameof(classifier));
        }

        public void Run(GenerationContext context)
        {
            int[] doors = CountConnections(context, ConnectionKind.Door);
            int[] stairs = CountConnections(context, ConnectionKind.Stair);
            foreach (IGrouping<FloorId, SpaceId> floor in ClassifiedSpaces(context).GroupBy(id => context.Draft(id).Floor))
            {
                ClassifyFloor(context, floor.ToList(), doors, stairs);
            }
        }

        private void ClassifyFloor(GenerationContext context, List<SpaceId> spaces, int[] doors, int[] stairs)
        {
            List<SpaceId> byArea = spaces.OrderByDescending(id => context.Draft(id).Cells.Count).ThenBy(id => id.Value).ToList();
            List<SpaceId> byDoors = spaces.OrderByDescending(id => doors[id.Value]).ThenBy(byArea.IndexOf).ToList();

            foreach (SpaceId id in spaces)
            {
                SpaceDraft draft = context.Draft(id);
                var facts = new SpaceFacts(draft.Cells.Count, doors[id.Value], stairs[id.Value], byDoors.IndexOf(id));
                draft.Kind = classifier.Classify(facts);
            }
        }

        private static IEnumerable<SpaceId> ClassifiedSpaces(GenerationContext context) =>
            Enumerable.Range(0, context.Spaces.Count)
                .Select(index => new SpaceId(index))
                .Where(id => !context.Draft(id).Authored && !context.Draft(id).KindLocked);

        private static int[] CountConnections(GenerationContext context, ConnectionKind kind)
        {
            var counts = new int[context.Spaces.Count];
            foreach (Connection connection in context.Connections.Where(connection => connection.Kind == kind))
            {
                counts[context.RootOf(connection.A).Value]++;
                counts[context.RootOf(connection.B).Value]++;
            }
            return counts;
        }
    }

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

    public sealed class MergeSameTypePass : IGenerationPass
    {
        public void Run(GenerationContext context) =>
            SpaceMerger.MergeUntilStable(context, space => TargetOf(context, space));

        private static SpaceId TargetOf(GenerationContext context, SpaceId space)
        {
            SpaceDraft draft = context.Draft(space);
            if (!CanMerge(draft)) return SpaceId.None;

            SpaceId neighbour = SpaceLinks.OnlyDoorNeighbour(context, space);
            return neighbour.IsValid && IsSameKindOfRoom(draft, context.Draft(neighbour)) ? neighbour : SpaceId.None;
        }

        private static bool IsSameKindOfRoom(SpaceDraft draft, SpaceDraft neighbour) =>
            CanMerge(neighbour) && neighbour.Type.Id == draft.Type.Id;

        private static bool CanMerge(SpaceDraft draft) =>
            draft.Type != null &&
            draft.Type.HintWeights.Count > 0 &&
            draft.Kind == SpaceKind.Closed &&
            !draft.Authored &&
            !draft.KindLocked &&
            !draft.HasForcedType &&
            !draft.HasCustomName;
    }
}
