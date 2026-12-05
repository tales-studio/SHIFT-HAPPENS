using System.Collections.Generic;

namespace ShiftHappens.Locations.Generation
{
    public sealed class SpaceDraft
    {
        public SpaceDraft(FloorId floor, IEnumerable<Cell> cells)
        {
            Floor = floor;
            Cells = new List<Cell>(cells);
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
        public List<Cell> Cells { get; }

        public CellRect Bounds => CellRect.Enclosing(Cells);
        public bool HasCustomName => !string.IsNullOrEmpty(CustomName);
        public bool HasForcedType => !string.IsNullOrEmpty(ForcedTypeId);

        public LocationSpace ToSpace(SpaceId id) =>
            new LocationSpace(id, Floor, Kind, Parent, string.IsNullOrEmpty(Name) ? $"Space {id.Value}" : Name, Cells, Label, Key);
    }
}
