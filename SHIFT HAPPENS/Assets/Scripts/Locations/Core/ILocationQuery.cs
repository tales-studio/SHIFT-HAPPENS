using System.Collections.Generic;

namespace ShiftHappens.Locations
{
    public interface ILocationQuery
    {
        CellLayout Layout { get; }
        CellRect Bounds { get; }
        IReadOnlyList<LocationSpace> Spaces { get; }
        IReadOnlyList<Connection> Connections { get; }
        int FloorCount { get; }

        LocationSpace Get(SpaceId id);
        bool Contains(SpaceId id);

        SpaceId SpaceAt(Cell cell);
        SpaceId SpaceAt(float x, float y);
        FloorId FloorAt(Cell cell);
        FloorId FloorAt(float x, float y);

        IReadOnlyList<SpaceId> SpacesOn(FloorId floor);
        IReadOnlyList<SpaceId> ChildrenOf(SpaceId id);
        IReadOnlyList<int> ConnectionsOf(SpaceId id);
        SpaceId RootOf(SpaceId id);
        SpaceId FindByKey(SpaceKey key);
        bool TryGetOutlines(SpaceId id, out IReadOnlyList<WorldRect> outlines);
    }

    public static class LocationQueryExtensions
    {
        public const int DefaultReach = 4;

        public static SpaceId NearestSpace(this ILocationQuery map, Cell cell, int reach = DefaultReach) =>
            CellRings.TryFindNearest(cell, reach, candidate => map.SpaceAt(candidate).IsValid, out Cell found)
                ? map.SpaceAt(found)
                : SpaceId.None;

        public static FloorId FloorNear(this ILocationQuery map, Cell cell, int reach = DefaultReach)
        {
            FloorId floor = map.FloorAt(cell);
            if (floor.IsValid) return floor;

            SpaceId space = map.NearestSpace(cell, reach);
            return space.IsValid ? map.Get(space).Floor : FloorId.None;
        }

        public static void ResolveLocation(this ILocationQuery map, Cell cell, out SpaceId space, out FloorId floor, int reach = DefaultReach)
        {
            space = map.NearestSpace(cell, reach);
            floor = space.IsValid ? map.Get(space).Floor : map.FloorAt(cell);
        }

        public static bool IsHallway(this ILocationQuery map, SpaceId id)
        {
            LocationSpace space = map.Get(id);
            return space != null && space.Kind == SpaceKind.Open && !space.HasParent;
        }
    }
}
