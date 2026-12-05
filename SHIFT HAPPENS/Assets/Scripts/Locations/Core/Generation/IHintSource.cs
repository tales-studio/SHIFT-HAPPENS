using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public interface IHintSource
    {
        IReadOnlyList<Hint> Hints { get; }
    }
}
