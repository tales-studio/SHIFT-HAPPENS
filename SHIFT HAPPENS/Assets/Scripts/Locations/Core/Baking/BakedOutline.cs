using System;

namespace ShiftHappens.Locations.Baking
{
    [Serializable]
    public sealed class BakedOutline
    {
        public int space;
        public float xMin;
        public float yMin;
        public float xMax;
        public float yMax;

        public WorldRect Rect => new WorldRect(xMin, yMin, xMax, yMax);

        public static BakedOutline From(SpaceId space, WorldRect rect) =>
            new BakedOutline { space = space.Value, xMin = rect.XMin, yMin = rect.YMin, xMax = rect.XMax, yMax = rect.YMax };
    }
}
