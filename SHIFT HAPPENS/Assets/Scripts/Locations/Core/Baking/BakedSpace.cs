using System;

namespace ShiftHappens.Locations.Baking
{
    [Serializable]
    public sealed class BakedSpace
    {
        public int floor;
        public SpaceKind kind;
        public int parent = -1;
        public string name;
        public int key = -1;
        public string typeId;
        public SpaceLabelStyle labelStyle;
        public int labelNumber;
    }
}
