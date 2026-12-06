namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class MergeSmallSpacesPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            if (context.Settings.MinRoomArea <= 0) return;

            SpaceMerger.MergeUntilStable(context, small => TargetOf(context, small));
        }

        private static SpaceId TargetOf(GenerationContext context, SpaceId small) =>
            context.Draft(small).Cells.Count < context.Settings.MinRoomArea
                ? SpaceLinks.OnlyDoorNeighbour(context, small)
                : SpaceId.None;
    }
}
