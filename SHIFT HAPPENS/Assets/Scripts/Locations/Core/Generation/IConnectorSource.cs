using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public interface IConnectorSource
    {
        IReadOnlyList<Connector> Connectors { get; }
    }
}
