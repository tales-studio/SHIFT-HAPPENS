using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Generation
{
    public sealed class CombinedHintSource : IHintSource
    {
        private readonly List<Hint> hints;

        public CombinedHintSource(params IHintSource[] sources)
        {
            hints = sources.Where(source => source != null).SelectMany(source => source.Hints).ToList();
        }

        public IReadOnlyList<Hint> Hints => hints;
    }
}
