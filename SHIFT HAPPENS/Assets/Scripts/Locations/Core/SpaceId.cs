using System;

namespace ShiftHappens.Locations
{
    public readonly struct SpaceId : IEquatable<SpaceId>
    {
        public static readonly SpaceId None = new SpaceId(-1);

        public readonly int Value;

        public SpaceId(int value) => Value = value;

        public bool IsValid => Value >= 0;

        public static bool operator ==(SpaceId a, SpaceId b) => a.Value == b.Value;
        public static bool operator !=(SpaceId a, SpaceId b) => a.Value != b.Value;

        public bool Equals(SpaceId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is SpaceId other && Equals(other);
        public override int GetHashCode() => Value;
        public override string ToString() => IsValid ? $"Space {Value}" : "No space";
    }
}
