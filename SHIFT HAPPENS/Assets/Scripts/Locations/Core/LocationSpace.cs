using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations
{
    public enum SpaceKind
    {
        Closed,
        Open
    }

    public sealed class LocationSpace
    {
        private readonly Cell[] cells;

        public LocationSpace(SpaceId id, FloorId floor, SpaceKind kind, SpaceId parent, string name, IEnumerable<Cell> cells, SpaceLabel label = default, SpaceKey? key = null)
        {
            if (!id.IsValid) throw new ArgumentException("A space needs a valid id.", nameof(id));
            if (parent == id) throw new ArgumentException("A space can't be its own parent.", nameof(parent));

            Id = id;
            Floor = floor;
            Kind = kind;
            Parent = parent;
            Name = name ?? string.Empty;
            Label = label;
            Key = key ?? SpaceKey.None;
            this.cells = new List<Cell>(cells ?? Array.Empty<Cell>()).ToArray();
            Bounds = CellRect.Enclosing(this.cells);
        }

        public SpaceId Id { get; }
        public FloorId Floor { get; }
        public SpaceKind Kind { get; }
        public SpaceId Parent { get; }
        public string Name { get; }
        public SpaceLabel Label { get; }
        public SpaceKey Key { get; }
        public CellRect Bounds { get; }

        public IReadOnlyList<Cell> Cells => cells;
        public int Area => cells.Length;
        public bool HasParent => Parent.IsValid;
        public bool IsPart => Label.Style == SpaceLabelStyle.Part;

        public override string ToString() => $"{Name} ({Id}, {Kind}, {Floor})";
    }
}
