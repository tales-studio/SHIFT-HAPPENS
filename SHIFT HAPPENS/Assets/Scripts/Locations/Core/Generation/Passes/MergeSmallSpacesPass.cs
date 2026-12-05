using System.Linq;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class MergeSmallSpacesPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            if (context.Settings.MinRoomArea <= 0) return;

            var removed = new bool[context.Spaces.Count];
            bool merged = true;
            while (merged)
            {
                merged = false;
                for (int i = 0; i < context.Spaces.Count; i++)
                {
                    if (!removed[i] && TryMerge(context, new SpaceId(i)))
                    {
                        removed[i] = true;
                        merged = true;
                    }
                }
            }
            SpaceMerger.Compact(context, removed);
        }

        private static bool TryMerge(GenerationContext context, SpaceId small)
        {
            if (context.Draft(small).Cells.Count >= context.Settings.MinRoomArea) return false;

            SpaceId neighbour = OnlyDoorNeighbour(context, small);
            if (!neighbour.IsValid) return false;

            SpaceMerger.Merge(context, small, neighbour);
            return true;
        }

        public static SpaceId OnlyDoorNeighbour(GenerationContext context, SpaceId space)
        {
            var links = context.Connections.Where(connection => connection.Touches(space)).ToList();
            if (links.Count == 0 || links.Any(connection => connection.Kind != ConnectionKind.Door)) return SpaceId.None;

            var neighbours = links.Select(connection => connection.Other(space)).Distinct().ToList();
            return neighbours.Count == 1 ? neighbours[0] : SpaceId.None;
        }
    }
}
