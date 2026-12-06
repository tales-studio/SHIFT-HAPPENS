namespace ShiftHappens.Locations
{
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