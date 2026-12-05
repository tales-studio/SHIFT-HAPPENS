using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public sealed class GenerationContext
    {
        private readonly int[] connectorAt;

        public GenerationContext(ICellSource cells, IConnectorSource connectors, GenerationSettings settings)
        {
            Cells = cells ?? throw new ArgumentNullException(nameof(cells));
            Connectors = connectors?.Connectors ?? Array.Empty<Connector>();
            Settings = settings ?? GenerationSettings.Default;
            Grid = new SpaceGrid(cells.Bounds);
            connectorAt = MapBlockingConnectors();
        }

        public ICellSource Cells { get; }
        public IReadOnlyList<Connector> Connectors { get; }
        public GenerationSettings Settings { get; }
        public SpaceGrid Grid { get; }
        public CellRect Bounds => Grid.Bounds;
        public int FloorCount { get; set; }
        public List<SpaceDraft> Spaces { get; } = new List<SpaceDraft>();
        public List<Connection> Connections { get; } = new List<Connection>();
        public List<GenerationIssue> Issues { get; } = new List<GenerationIssue>();

        public bool IsWalkable(Cell cell) => Bounds.Contains(cell) && Cells.IsWalkable(cell);

        public int BlockingConnectorAt(Cell cell) => Bounds.Contains(cell) ? connectorAt[Bounds.IndexOf(cell)] : -1;

        public bool IsBlockedByConnector(Cell cell) => BlockingConnectorAt(cell) >= 0;

        public SpaceDraft Draft(SpaceId id) => Spaces[id.Value];

        public void Report(string message, Cell cell) => Issues.Add(new GenerationIssue(message, cell));

        public bool[] NewMask() => new bool[Bounds.Area];

        private int[] MapBlockingConnectors()
        {
            var map = new int[Bounds.Area];
            Array.Fill(map, -1);
            for (int i = 0; i < Connectors.Count; i++)
            {
                if (Connectors[i].BlocksSpaces) Mark(map, Connectors[i].Area, i);
            }
            return map;
        }

        private void Mark(int[] map, CellRect area, int connector)
        {
            for (int index = 0; index < area.Area; index++)
            {
                Cell cell = area.CellAt(index);
                if (Bounds.Contains(cell)) map[Bounds.IndexOf(cell)] = connector;
            }
        }
    }
}
