namespace ShiftHappens.Locations.Shapes
{
    public interface IBoundaryOwnership
    {
        SpaceId OwnerOf(ILocationQuery map, Cell cell);
    }
}
