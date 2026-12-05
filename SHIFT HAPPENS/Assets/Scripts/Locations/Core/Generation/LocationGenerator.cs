using System;
using System.Collections.Generic;
using ShiftHappens.Locations.Generation.Passes;

namespace ShiftHappens.Locations.Generation
{
    public sealed class LocationGenerator
    {
        private readonly IGenerationPass[] passes;

        public LocationGenerator(params IGenerationPass[] passes)
        {
            this.passes = passes ?? throw new ArgumentNullException(nameof(passes));
        }

        public IReadOnlyList<IGenerationPass> Passes => passes;

        public static LocationGenerator CreateDefault() =>
            new LocationGenerator(new SplitFloorsPass(), new SplitSpacesPass(), new FindConnectionsPass());

        public GenerationResult Generate(ICellSource cells, IConnectorSource connectors, GenerationSettings settings = null)
        {
            var context = new GenerationContext(cells, connectors, settings);
            foreach (IGenerationPass pass in passes) pass.Run(context);
            return new GenerationResult(BuildMap(context), context.Issues.ToArray());
        }

        private static LocationMap BuildMap(GenerationContext context)
        {
            var spaces = new Space[context.Spaces.Count];
            for (int i = 0; i < spaces.Length; i++) spaces[i] = context.Spaces[i].ToSpace(new SpaceId(i));
            return new LocationMap(context.Cells.Layout, context.Grid, spaces, context.Connections, context.FloorCount);
        }
    }
}
