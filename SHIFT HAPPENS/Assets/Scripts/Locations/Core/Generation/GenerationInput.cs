using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public sealed class GenerationInput
    {
        public GenerationInput(
            ICellSource cells,
            IConnectorSource connectors = null,
            IAuthoredSpaceSource authoredSpaces = null,
            IHintSource hints = null,
            GenerationSettings settings = null)
        {
            Cells = cells ?? throw new ArgumentNullException(nameof(cells));
            Connectors = connectors?.Connectors ?? Array.Empty<Connector>();
            AuthoredSpaces = authoredSpaces?.AuthoredSpaces ?? Array.Empty<AuthoredSpace>();
            Hints = hints?.Hints ?? Array.Empty<Hint>();
            Settings = settings ?? GenerationSettings.Default;
        }

        public ICellSource Cells { get; }
        public IReadOnlyList<Connector> Connectors { get; }
        public IReadOnlyList<AuthoredSpace> AuthoredSpaces { get; }
        public IReadOnlyList<Hint> Hints { get; }
        public GenerationSettings Settings { get; }
    }
}
