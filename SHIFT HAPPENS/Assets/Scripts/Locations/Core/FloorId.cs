using System;

namespace ShiftHappens.Locations
{
    public readonly struct FloorId : IEquatable<FloorId>
    {
        public static readonly FloorId None = new FloorId(-1);

        public readonly int Value;

        public FloorId(int value) => Value = value;

        public bool IsValid => Value >= 0;

        public static bool operator ==(FloorId a, FloorId b) => a.Value == b.Value;
        public static bool operator !=(FloorId a, FloorId b) => a.Value != b.Value;

        public bool Equals(FloorId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is FloorId other && Equals(other);
        public override int GetHashCode() => Value;
        public override string ToString() => IsValid ? $"Floor {Value}" : "No floor";
    }
}
