using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations
{
    public sealed class LocationMap : ILocationQuery
    {
        private static readonly SpaceId[] NoSpaces = Array.Empty<SpaceId>();
        private static readonly int[] NoConnections = Array.Empty<int>();

        private readonly SpaceGrid grid;
        private readonly LocationSpace[] spaces;
        private readonly Connection[] connections;
        private readonly SpaceId[][] spacesByFloor;
        private readonly SpaceId[][] children;
        private readonly int[][] connectionsBySpace;
        private readonly SpaceId[] roots;
        private readonly Dictionary<SpaceKey, SpaceId> byKey;
        private readonly Dictionary<SpaceId, IReadOnlyList<WorldRect>> outlines;

        public LocationMap(CellLayout layout, SpaceGrid grid, IEnumerable<LocationSpace> spaces, IEnumerable<Connection> connections, int floorCount, IReadOnlyDictionary<SpaceId, IReadOnlyList<WorldRect>> outlines = null)
        {
            if (floorCount < 0) throw new ArgumentOutOfRangeException(nameof(floorCount));

            Layout = layout;
            FloorCount = floorCount;
            this.grid = grid ?? throw new ArgumentNullException(nameof(grid));
            this.spaces = new List<LocationSpace>(spaces ?? Array.Empty<LocationSpace>()).ToArray();
            this.connections = new List<Connection>(connections ?? Array.Empty<Connection>()).ToArray();

            ValidateSpaces();
            ValidateConnections();
            spacesByFloor = GroupByFloor();
            children = GroupChildren();
            connectionsBySpace = GroupConnections();
            roots = FindRoots();
            byKey = MapKeys();
            this.outlines = CopyOutlines(outlines);
        }

        public CellLayout Layout { get; }
        public int FloorCount { get; }
        public IReadOnlyList<LocationSpace> Spaces => spaces;
        public IReadOnlyList<Connection> Connections => connections;
        public CellRect Bounds => grid.Bounds;

        public bool Contains(SpaceId id) => id.Value >= 0 && id.Value < spaces.Length;

        public LocationSpace Get(SpaceId id) => Contains(id) ? spaces[id.Value] : null;

        public SpaceId SpaceAt(Cell cell) => grid.SpaceAt(cell);

        public SpaceId SpaceAt(float x, float y) => grid.SpaceAt(Layout.CellAt(x, y));

        public FloorId FloorAt(Cell cell) => grid.FloorAt(cell);

        public FloorId FloorAt(float x, float y) => grid.FloorAt(Layout.CellAt(x, y));

        public IReadOnlyList<SpaceId> SpacesOn(FloorId floor) =>
            floor.IsValid && floor.Value < FloorCount ? spacesByFloor[floor.Value] : NoSpaces;

        public IReadOnlyList<SpaceId> ChildrenOf(SpaceId id) => Contains(id) ? children[id.Value] : NoSpaces;

        public IReadOnlyList<int> ConnectionsOf(SpaceId id) => Contains(id) ? connectionsBySpace[id.Value] : NoConnections;

        public SpaceId RootOf(SpaceId id) => Contains(id) ? roots[id.Value] : SpaceId.None;

        public SpaceId FindByKey(SpaceKey key) => byKey.TryGetValue(key, out SpaceId id) ? id : SpaceId.None;

        public bool TryGetOutlines(SpaceId id, out IReadOnlyList<WorldRect> spaceOutlines) => outlines.TryGetValue(id, out spaceOutlines);

        public IReadOnlyDictionary<SpaceId, IReadOnlyList<WorldRect>> Outlines => outlines;

        public LocationMap WithOutlines(IReadOnlyDictionary<SpaceId, IReadOnlyList<WorldRect>> measured) =>
            new LocationMap(Layout, grid, spaces, connections, FloorCount, measured);

        private static Dictionary<SpaceId, IReadOnlyList<WorldRect>> CopyOutlines(IReadOnlyDictionary<SpaceId, IReadOnlyList<WorldRect>> source)
        {
            var copy = new Dictionary<SpaceId, IReadOnlyList<WorldRect>>();
            if (source == null) return copy;

            foreach (KeyValuePair<SpaceId, IReadOnlyList<WorldRect>> pair in source)
            {
                copy[pair.Key] = pair.Value != null ? new List<WorldRect>(pair.Value).ToArray() : Array.Empty<WorldRect>();
            }
            return copy;
        }

        private void ValidateSpaces()
        {
            for (int i = 0; i < spaces.Length; i++)
            {
                LocationSpace space = spaces[i];
                if (space == null) throw new ArgumentException($"Space {i} is missing.");
                if (space.Id.Value != i) throw new ArgumentException($"Space at index {i} has id {space.Id.Value}.");
                if (!space.Floor.IsValid || space.Floor.Value >= FloorCount) throw new ArgumentException($"{space} is on an unknown floor.");
                if (space.HasParent && !Contains(space.Parent)) throw new ArgumentException($"{space} has an unknown parent.");
            }
        }

        private void ValidateConnections()
        {
            foreach (Connection connection in connections)
            {
                if (!Contains(connection.A) || !Contains(connection.B)) throw new ArgumentException($"{connection} links an unknown space.");
            }
        }

        private SpaceId[][] GroupByFloor()
        {
            var lists = NewLists<SpaceId>(FloorCount);
            foreach (LocationSpace space in spaces) lists[space.Floor.Value].Add(space.Id);
            return ToArrays(lists);
        }

        private SpaceId[][] GroupChildren()
        {
            var lists = NewLists<SpaceId>(spaces.Length);
            foreach (LocationSpace space in spaces)
            {
                if (space.HasParent) lists[space.Parent.Value].Add(space.Id);
            }
            return ToArrays(lists);
        }

        private int[][] GroupConnections()
        {
            var lists = NewLists<int>(spaces.Length);
            for (int i = 0; i < connections.Length; i++)
            {
                lists[connections[i].A.Value].Add(i);
                lists[connections[i].B.Value].Add(i);
            }
            return ToArrays(lists);
        }

        private Dictionary<SpaceKey, SpaceId> MapKeys()
        {
            var map = new Dictionary<SpaceKey, SpaceId>();
            foreach (LocationSpace space in spaces)
            {
                if (space.Key.IsValid && !map.TryAdd(space.Key, space.Id)) throw new ArgumentException($"{space} shares {space.Key} with another space.");
            }
            return map;
        }

        private SpaceId[] FindRoots()
        {
            var result = new SpaceId[spaces.Length];
            for (int i = 0; i < spaces.Length; i++) result[i] = WalkToRoot(spaces[i]);
            return result;
        }

        private SpaceId WalkToRoot(LocationSpace space)
        {
            LocationSpace current = space;
            for (int steps = 0; current.HasParent; steps++)
            {
                if (steps >= spaces.Length) throw new ArgumentException($"{space} has a parent loop.");

                current = spaces[current.Parent.Value];
            }
            return current.Id;
        }

        private static List<T>[] NewLists<T>(int count)
        {
            var lists = new List<T>[count];
            for (int i = 0; i < count; i++) lists[i] = new List<T>();
            return lists;
        }

        private static T[][] ToArrays<T>(List<T>[] lists)
        {
            var arrays = new T[lists.Length][];
            for (int i = 0; i < lists.Length; i++) arrays[i] = lists[i].ToArray();
            return arrays;
        }
    }
}
