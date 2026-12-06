namespace ShiftHappens.Locations.Generation
{
    public readonly struct SpaceFacts
    {
        public readonly int Area;
        public readonly int Doors;
        public readonly int Stairs;
        public readonly int DoorRank;

        public SpaceFacts(int area, int doors, int stairs, int doorRank)
        {
            Area = area;
            Doors = doors;
            Stairs = stairs;
            DoorRank = doorRank;
        }

        public bool HasMostDoorsOnFloor => DoorRank == 0;
    }
}
