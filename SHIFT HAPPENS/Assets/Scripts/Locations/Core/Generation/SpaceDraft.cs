using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public sealed class SpaceDraft
    {
        private readonly List<Cell> cells;
        private CellRect bounds;
        private bool boundsDirty;

        public SpaceDraft(FloorId floor, IEnumerable<Cell> cells)
        {
            Floor = floor;
            this.cells = new List<Cell>(cells);
            bounds = CellRect.Enclosing(this.cells);
        }

        public FloorId Floor { get; set; }
        public SpaceKind Kind { get; set; } = SpaceKind.Closed;
        public SpaceId Parent { get; set; } = SpaceId.None;
        public bool Authored { get; set; }
        public string Name { get; set; } = string.Empty;
        public SpaceLabel Label { get; set; }
        public SpaceKey Key { get; set; } = SpaceKey.None;
        public bool KindLocked { get; set; }
        public string ForcedTypeId { get; set; } = string.Empty;
        public string CustomName { get; set; } = string.Empty;
        public Naming.RoomTypeInfo Type { get; set; }
        public bool IsPart { get; set; }
        public string AuthoredName { get; set; } = string.Empty;
        public IReadOnlyList<Cell> Cells => cells;

        public CellRect Bounds
        {
            get
            {
                if (boundsDirty)
                {
                    bounds = CellRect.Enclosing(cells);
                    boundsDirty = false;
                }
                return bounds;
            }
        }

        public bool HasCustomName => !string.IsNullOrEmpty(CustomName);
        public bool HasForcedType => !string.IsNullOrEmpty(ForcedTypeId);

        public void AddCell(Cell cell)
        {
            cells.Add(cell);
            if (!boundsDirty) bounds = bounds.Encapsulate(cell);
        }

        public void AddCells(IEnumerable<Cell> added)
        {
            foreach (Cell cell in added) AddCell(cell);
        }

        public void RemoveCells(Predicate<Cell> match)
        {
            if (cells.RemoveAll(match) > 0) boundsDirty = true;
        }

        public void ClearCells()
        {
            cells.Clear();
            bounds = CellRect.Empty;
            boundsDirty = false;
        }

        public LocationSpace ToSpace(SpaceId id) =>
            new LocationSpace(id, Floor, Kind, Parent, string.IsNullOrEmpty(Name) ? $"Space {id.Value}" : Name, cells, Label, Key);
    }
}
