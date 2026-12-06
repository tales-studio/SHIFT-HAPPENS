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
        bool TryGetOutline(SpaceId id, out WorldRect outline);
    }
}
