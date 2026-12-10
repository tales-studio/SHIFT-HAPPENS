using System;
using System.Collections.Generic;
using ShiftHappens.Locations.Generation.Passes;
using ShiftHappens.Locations.Naming;
using ShiftHappens.Locations.Shapes;

namespace ShiftHappens.Locations.Generation
{
    public interface IGenerationPass
    {
        void Run(GenerationContext context);
    }

    public sealed class GenerationStage : IGenerationPass
    {
        private readonly IGenerationPass[] passes;

        public GenerationStage(string name, params IGenerationPass[] passes)
        {
            Name = string.IsNullOrEmpty(name) ? throw new ArgumentException("A stage needs a name.", nameof(name)) : name;
            this.passes = passes ?? throw new ArgumentNullException(nameof(passes));
        }

        public string Name { get; }
        public IReadOnlyList<IGenerationPass> Passes => passes;

        public void Run(GenerationContext context)
        {
            foreach (IGenerationPass pass in passes) pass.Run(context);
        }

        public override string ToString() => Name;
    }

    public sealed class LocationGenerator
    {
        public const int Version = 23;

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
                FindSpaces(),
                Connect(),
                PreviewIdentity(),
                Classify(chosen),
                Identify(),
                Name());
        }

        public static GenerationStage FindSpaces() =>
            new GenerationStage(nameof(FindSpaces),
                new SplitFloorsPass(),
                new SplitSpacesPass());

        public static GenerationStage Connect() =>
            new GenerationStage(nameof(Connect),
                new FindConnectionsPass(),
                new MergeSmallSpacesPass(),
                new AddOpenSpacesPass(),
                new SplitDoorCellsPass());

        public static GenerationStage PreviewIdentity() =>
            new GenerationStage(nameof(PreviewIdentity),
                new MatchIdentityPass(),
                new ApplyOverridesPass(reportMissing: false));

        public static GenerationStage Classify(ISpaceNamer namer) =>
            new GenerationStage(nameof(Classify),
                new ClassifyPass(new DefaultSpaceClassifier()),
                new ChooseTypesPass(namer),
                new MergeSameTypePass(),
                new SplitSubAreasPass(namer));

        public static GenerationStage Identify() =>
            new GenerationStage(nameof(Identify),
                new MatchIdentityPass(),
                new ApplyOverridesPass());

        public static GenerationStage Name() =>
            new GenerationStage(nameof(Name),
                new NamePass());

        public GenerationResult Generate(GenerationInput input, RoomOutlines outlines = null)
        {
            var context = new GenerationContext(input);
            foreach (IGenerationPass pass in passes) pass.Run(context);
            return new GenerationResult(AddOutlines(BuildMap(context), outlines), context.Issues.ToArray());
        }

        private static LocationMap AddOutlines(LocationMap map, RoomOutlines outlines) =>
            outlines == null ? map : map.WithOutlines(outlines.Measure(map));

        private static LocationMap BuildMap(GenerationContext context)
        {
            var spaces = new LocationSpace[context.Spaces.Count];
            for (int i = 0; i < spaces.Length; i++) spaces[i] = context.Spaces[i].ToSpace(new SpaceId(i));
            return new LocationMap(context.Cells.Layout, context.Grid, spaces, context.Connections, context.FloorCount);
        }
    }
}
