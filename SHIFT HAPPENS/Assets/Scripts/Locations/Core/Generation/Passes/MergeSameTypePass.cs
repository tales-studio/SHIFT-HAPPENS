namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class MergeSameTypePass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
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

        private static bool TryMerge(GenerationContext context, SpaceId space)
        {
            SpaceDraft draft = context.Draft(space);
            if (!CanMerge(draft)) return false;

            SpaceId neighbour = MergeSmallSpacesPass.OnlyDoorNeighbour(context, space);
            if (!neighbour.IsValid || !CanMerge(context.Draft(neighbour)) || context.Draft(neighbour).Type.Id != draft.Type.Id) return false;

            SpaceMerger.Merge(context, space, neighbour);
            return true;
        }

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
