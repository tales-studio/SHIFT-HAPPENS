using System;

namespace ShiftHappens.Locations.Baking
{
    [Serializable]
    public sealed class BakedConnection
    {
        public ConnectionKind kind;
        public int a;
        public int b;
        public int cellAX;
        public int cellAY;
        public int cellBX;
        public int cellBY;
        public int source = -1;
    }
}
