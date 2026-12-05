using System;
using System.Collections.Generic;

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
}
