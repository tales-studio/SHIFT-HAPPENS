using System;

namespace ShiftHappens.Locations.Generation
{
    public sealed class GenerationSettings
    {
        public static readonly GenerationSettings Default = new GenerationSettings();

        public GenerationSettings(int minFloorArea = 1, int minSpaceArea = 1, float minIdentityOverlap = 0.5f, int minRoomArea = 0, bool dropOutsideFloors = false, int subAreaErosion = 0, int minSubAreaCore = 16)
        {
            MinFloorArea = Math.Max(1, minFloorArea);
            MinSpaceArea = Math.Max(1, minSpaceArea);
            MinIdentityOverlap = Math.Clamp(minIdentityOverlap, 0.01f, 1f);
            MinRoomArea = Math.Max(0, minRoomArea);
            DropOutsideFloors = dropOutsideFloors;
            SubAreaErosion = Math.Max(0, subAreaErosion);
            MinSubAreaCore = Math.Max(1, minSubAreaCore);
        }

        public int MinFloorArea { get; }
        public int MinSpaceArea { get; }
        public float MinIdentityOverlap { get; }
        public int MinRoomArea { get; }
        public bool DropOutsideFloors { get; }
        public int SubAreaErosion { get; }
        public int MinSubAreaCore { get; }
    }
}
