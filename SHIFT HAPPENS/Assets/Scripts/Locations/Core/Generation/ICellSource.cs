namespace ShiftHappens.Locations.Generation
{
    public interface ICellSource
    {
        CellLayout Layout { get; }
        CellRect Bounds { get; }

        bool IsWalkable(Cell cell);
        bool IsVoid(Cell cell);
    }
}
