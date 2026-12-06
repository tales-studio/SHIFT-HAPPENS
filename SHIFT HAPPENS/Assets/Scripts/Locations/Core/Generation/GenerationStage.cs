using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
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
}
