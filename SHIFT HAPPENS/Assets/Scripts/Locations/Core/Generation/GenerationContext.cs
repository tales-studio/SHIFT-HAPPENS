using System;
using System.Collections.Generic;
using ShiftHappens.Locations.Identity;

namespace ShiftHappens.Locations.Generation
{
    public sealed class GenerationContext
    {
        private readonly int[] connectorAt;

        public GenerationContext(GenerationInput input)
        {
            Input = input ?? throw new ArgumentNullException(nameof(input));
            Grid = new SpaceGrid(input.Cells.Bounds);
            connectorAt = MapBlockingConnectors();
        }

        public GenerationInput Input { get; }
        public ICellSource Cells => Input.Cells;
        public IReadOnlyList<Connector> Connectors => Input.Connectors;
        public IReadOnlyList<AuthoredSpace> AuthoredSpaces => Input.AuthoredSpaces;
        public IReadOnlyList<Hint> Hints => Input.Hints;
        public IdentitySnapshot Previous => Input.Previous;
        public OverrideData Overrides => Input.Overrides;
        public GenerationSettings Settings => Input.Settings;
        public SpaceGrid Grid { get; }
        public CellRect Bounds => Grid.Bounds;
        public int FloorCount { get; set; }
        public List<SpaceDraft> Spaces { get; } = new List<SpaceDraft>();
        public List<Connection> Connections { get; } = new List<Connection>();
        public List<GenerationIssue> Issues { get; } = new List<GenerationIssue>();

        public bool IsWalkable(Cell cell) => Bounds.Contains(cell) && (Cells.IsWalkable(cell) || IsBlockedByConnector(cell));

        public int BlockingConnectorAt(Cell cell) => Bounds.Contains(cell) ? connectorAt[Bounds.IndexOf(cell)] : -1;

        public bool IsBlockedByConnector(Cell cell) => BlockingConnectorAt(cell) >= 0;

        public SpaceDraft Draft(SpaceId id) => Spaces[id.Value];

        public SpaceId RootOf(SpaceId id)
        {
            SpaceId current = id;
            for (int steps = 0; current.IsValid && Draft(current).Parent.IsValid && steps < Spaces.Count; steps++)
            {
                current = Draft(current).Parent;
            }
            return current;
        }

        public IEnumerable<Cell> FreeWalkableCellsIn(CellRect area)
        {
            for (int index = 0; index < area.Area; index++)
            {
                Cell cell = area.CellAt(index);
                if (IsWalkable(cell) && !Grid.SpaceAt(cell).IsValid) yield return cell;
            }
        }

        public void Claim(Cell cell, SpaceId space)
        {
            Grid.SetSpace(cell, space);
            Draft(space).Cells.Add(cell);
        }

        public void ClaimFreeCells(CellRect area, SpaceId space)
        {
            foreach (Cell cell in FreeWalkableCellsIn(area)) Claim(cell, space);
        }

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
