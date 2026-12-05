using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Shapes;

namespace ShiftHappens.Locations
{
    public sealed class SpaceUnitMap<T> where T : class
    {
        private readonly ILocationQuery map;
        private readonly bool followParent;
        private readonly Dictionary<SpaceId, T> byOwner = new Dictionary<SpaceId, T>();

        public SpaceUnitMap(ILocationQuery map, Func<SpaceId, IReadOnlyList<Cell>, T> create, bool followParent = true, IBoundaryOwnership boundaries = null)
        {
            this.map = map ?? throw new ArgumentNullException(nameof(map));
            this.followParent = followParent;
            if (create == null) throw new ArgumentNullException(nameof(create));

            Dictionary<SpaceId, List<Cell>> cells = CollectCells(boundaries);
            foreach (KeyValuePair<SpaceId, List<Cell>> pair in cells) byOwner[pair.Key] = create(pair.Key, pair.Value);
        }

        public IReadOnlyCollection<T> Units => byOwner.Values;

        public SpaceId OwnerOf(SpaceId space) => followParent ? map.RootOf(space) : space;

        public T For(SpaceId space) => space.IsValid && byOwner.TryGetValue(OwnerOf(space), out T unit) ? unit : null;

        private Dictionary<SpaceId, List<Cell>> CollectCells(IBoundaryOwnership boundaries)
        {
            var cells = map.Spaces
                .Select(space => OwnerOf(space.Id))
                .Distinct()
                .ToDictionary(owner => owner, _ => new List<Cell>());

            foreach (LocationSpace space in map.Spaces) cells[OwnerOf(space.Id)].AddRange(space.Cells);
            if (boundaries != null) AddBoundaries(boundaries, cells);
            return cells;
        }

        private void AddBoundaries(IBoundaryOwnership boundaries, Dictionary<SpaceId, List<Cell>> cells)
        {
            CellRect bounds = BoundsOf(map);
            for (int index = 0; index < bounds.Area; index++)
            {
                Cell cell = bounds.CellAt(index);
                SpaceId owner = map.SpaceAt(cell).IsValid ? SpaceId.None : boundaries.OwnerOf(map, cell);
                if (owner.IsValid) cells[OwnerOf(owner)].Add(cell);
            }
        }

        private static CellRect BoundsOf(ILocationQuery map) =>
            map is LocationMap concrete ? concrete.Bounds : CellRect.Enclosing(map.Spaces.SelectMany(space => space.Cells));
    }
}
