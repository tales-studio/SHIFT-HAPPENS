using System;

namespace ShiftHappens.Locations.Generation
{
    public sealed class GenerationSettings
    {
        public static readonly GenerationSettings Default = new GenerationSettings();

        public GenerationSettings(int minFloorArea = 1, int minSpaceArea = 1)
        {
            MinFloorArea = Math.Max(1, minFloorArea);
            MinSpaceArea = Math.Max(1, minSpaceArea);
        }

        public int MinFloorArea { get; }
        public int MinSpaceArea { get; }
    }
}
