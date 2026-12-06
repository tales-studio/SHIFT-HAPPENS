namespace ShiftHappens.Locations.Generation.Passes
{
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
