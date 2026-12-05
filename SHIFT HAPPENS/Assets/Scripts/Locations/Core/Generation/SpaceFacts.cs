namespace ShiftHappens.Locations.Generation
{
    public readonly struct SpaceFacts
    {
        public readonly int Area;
        public readonly int Doors;
        public readonly int Stairs;
        public readonly int AreaRank;
        public readonly int DoorRank;
        public readonly float Aspect;
        public readonly float Fill;

        public SpaceFacts(int area, int doors, int stairs, int areaRank, int doorRank, float aspect, float fill)
        {
            Area = area;
            Doors = doors;
            Stairs = stairs;
            AreaRank = areaRank;
            DoorRank = doorRank;
            Aspect = aspect;
            Fill = fill;
        }

        public bool IsBiggestOnFloor => AreaRank == 0;
        public bool HasMostDoorsOnFloor => DoorRank == 0;
    }
}
