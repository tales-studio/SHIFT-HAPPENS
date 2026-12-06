using System;
using System.Collections.Generic;
using ShiftHappens.Locations.Generation.Passes;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Generation
{
    public sealed class LocationGenerator
    {
        public const int Version = 9;

        private readonly IGenerationPass[] passes;

        public LocationGenerator(params IGenerationPass[] passes)
        {
            this.passes = passes ?? throw new ArgumentNullException(nameof(passes));
        }

        public IReadOnlyList<IGenerationPass> Passes => passes;

        public static LocationGenerator CreateDefault(ISpaceNamer namer = null)
        {
            ISpaceNamer chosen = namer ?? new HintScoreNamer();
            return new LocationGenerator(
                new SplitFloorsPass(),
                new SplitSpacesPass(),
                new FindConnectionsPass(),
                new MergeSmallSpacesPass(),
                new AddOpenSpacesPass(),
                new SplitDoorCellsPass(),
                new MatchIdentityPass(),
                new ApplyOverridesPass(reportMissing: false),
                new ClassifyPass(new DefaultSpaceClassifier()),
                new ChooseTypesPass(chosen),
                new MergeSameTypePass(),
                new SplitSubAreasPass(chosen),
                new MatchIdentityPass(),
                new ApplyOverridesPass(),
                new NamePass());
        }

        public GenerationResult Generate(GenerationInput input)
        {
            var context = new GenerationContext(input);
            foreach (IGenerationPass pass in passes) pass.Run(context);
            return new GenerationResult(BuildMap(context), context.Issues.ToArray());
        }

        private static LocationMap BuildMap(GenerationContext context)
        {
            var spaces = new LocationSpace[context.Spaces.Count];
            for (int i = 0; i < spaces.Length; i++) spaces[i] = context.Spaces[i].ToSpace(new SpaceId(i));
            return new LocationMap(context.Cells.Layout, context.Grid, spaces, context.Connections, context.FloorCount);
        }
    }
}
