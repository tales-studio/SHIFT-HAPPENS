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
        private readonly bool separateParts;
        private readonly Dictionary<SpaceId, T> byOwner;

        private SpaceUnitMap(ILocationQuery map, bool followParent, bool separateParts, Dictionary<SpaceId, T> units)
        {
            this.map = map;
            this.followParent = followParent;
            this.separateParts = separateParts;
            byOwner = units;
        }

        public SpaceUnitMap(ILocationQuery map, Func<SpaceId, IReadOnlyList<Cell>, T> create, bool followParent = true, IBoundaryOwnership boundaries = null, bool separateParts = false)
        {
            this.map = map ?? throw new ArgumentNullException(nameof(map));
            this.followParent = followParent;
            this.separateParts = separateParts;
            if (create == null) throw new ArgumentNullException(nameof(create));
            byOwner = new Dictionary<SpaceId, T>();

            Dictionary<SpaceId, List<Cell>> cells = CollectCells(boundaries);
            foreach (KeyValuePair<SpaceId, List<Cell>> pair in cells) byOwner[pair.Key] = create(pair.Key, pair.Value);
        }

        public IReadOnlyCollection<T> Units => byOwner.Values;
        public IReadOnlyCollection<SpaceId> Owners => byOwner.Keys;

        public SpaceId OwnerOf(SpaceId space) =>
            !followParent || (separateParts && map.Contains(space) && map.Get(space).IsPart) ? space : map.RootOf(space);

        public T For(SpaceId space) => space.IsValid && byOwner.TryGetValue(OwnerOf(space), out T unit) ? unit : null;

        public T OfOwner(SpaceId owner) => byOwner.TryGetValue(owner, out T unit) ? unit : null;

        public SpaceUnitMap<TOut> Select<TOut>(Func<SpaceId, T, TOut> convert) where TOut : class =>
            new SpaceUnitMap<TOut>(map, followParent, separateParts, byOwner.ToDictionary(pair => pair.Key, pair => convert(pair.Key, pair.Value)));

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
            if (boundaries is IBatchBoundaryOwnership batch)
            {
                batch.CollectOwners(map, (cell, rawOwner) => AddBoundaryCell(rawOwner, cell, cells));
                return;
            }

            CellRect bounds = map.Bounds;
            for (int index = 0; index < bounds.Area; index++)
            {
                Cell cell = bounds.CellAt(index);
                if (map.SpaceAt(cell).IsValid) continue;

                SpaceId rawOwner = boundaries.OwnerOf(map, cell);
                if (rawOwner.IsValid) AddBoundaryCell(rawOwner, cell, cells);
            }
        }

        private void AddBoundaryCell(SpaceId rawOwner, Cell cell, Dictionary<SpaceId, List<Cell>> cells)
        {
            SpaceId owner = OwnerOf(rawOwner);
            if (cells.TryGetValue(owner, out List<Cell> ownerCells)) ownerCells.Add(cell);
        }
    }
}
