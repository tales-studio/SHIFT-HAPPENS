using System;
using System.Collections.Generic;
using System.Linq;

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
                CellRect bounds = draft.Bounds;
                var facts = new SpaceFacts(
                    draft.Cells.Count,
                    doors[id.Value],
                    stairs[id.Value],
                    byArea.IndexOf(id),
                    byDoors.IndexOf(id),
                    AspectOf(bounds),
                    bounds.IsEmpty ? 0f : (float)draft.Cells.Count / bounds.Area);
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

        private static float AspectOf(CellRect bounds) =>
            bounds.IsEmpty ? 0f : (float)Math.Max(bounds.Width, bounds.Height) / Math.Min(bounds.Width, bounds.Height);
    }
}
