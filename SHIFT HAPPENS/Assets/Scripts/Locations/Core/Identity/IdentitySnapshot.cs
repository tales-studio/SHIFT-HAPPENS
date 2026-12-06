using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Identity
{
    public sealed class SpaceIdentity
    {
        public SpaceIdentity(SpaceKey key, IEnumerable<Cell> cells)
        {
            Key = key;
            Cells = new List<Cell>(cells ?? Array.Empty<Cell>()).ToArray();
        }

        public SpaceKey Key { get; }
        public IReadOnlyList<Cell> Cells { get; }
    }

    public sealed class IdentitySnapshot
    {
        public static readonly IdentitySnapshot Empty = new IdentitySnapshot(Array.Empty<SpaceIdentity>());

        private readonly SpaceIdentity[] spaces;

        public IdentitySnapshot(IEnumerable<SpaceIdentity> spaces)
        {
            this.spaces = (spaces ?? Array.Empty<SpaceIdentity>()).Where(space => space.Key.IsValid).ToArray();
        }

        public IReadOnlyList<SpaceIdentity> Spaces => spaces;

        public int HighestKey => spaces.Length == 0 ? -1 : spaces.Max(space => space.Key.Value);

        public static IdentitySnapshot From(LocationMap map) =>
            map == null ? Empty : new IdentitySnapshot(map.Spaces.Select(space => new SpaceIdentity(space.Key, CellsWithParts(map, space))));

        private static IEnumerable<Cell> CellsWithParts(LocationMap map, LocationSpace space) =>
            space.Cells.Concat(map.ChildrenOf(space.Id).Select(map.Get).Where(child => child.IsPart).SelectMany(child => child.Cells));
    }
}
