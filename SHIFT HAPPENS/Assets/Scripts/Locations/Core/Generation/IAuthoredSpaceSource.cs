using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public interface IAuthoredSpaceSource
    {
        IReadOnlyList<AuthoredSpace> AuthoredSpaces { get; }
    }
}
