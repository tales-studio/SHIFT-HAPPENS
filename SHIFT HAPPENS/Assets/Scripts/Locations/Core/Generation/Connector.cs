namespace ShiftHappens.Locations.Generation
{
    public readonly struct Connector
    {
        public readonly ConnectionKind Kind;
        public readonly CellRect Area;
        public readonly Cell CellA;
        public readonly Cell CellB;

        private Connector(ConnectionKind kind, CellRect area, Cell cellA, Cell cellB)
        {
            Kind = kind;
            Area = area;
            CellA = cellA;
            CellB = cellB;
        }

        public bool BlocksSpaces => Kind == ConnectionKind.Door;

        public static Connector Door(CellRect area) =>
            new Connector(ConnectionKind.Door, area, default, default);

        public static Connector Stair(Cell cellA, Cell cellB) =>
            new Connector(ConnectionKind.Stair, CellRect.Empty, cellA, cellB);
    }
}
