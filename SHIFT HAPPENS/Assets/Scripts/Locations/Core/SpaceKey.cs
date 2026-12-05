using System;

namespace ShiftHappens.Locations
{
    public readonly struct SpaceKey : IEquatable<SpaceKey>
    {
        public static readonly SpaceKey None = new SpaceKey(-1);

        public readonly int Value;

        public SpaceKey(int value) => Value = value;

        public bool IsValid => Value >= 0;

        public static bool operator ==(SpaceKey a, SpaceKey b) => a.Value == b.Value;
        public static bool operator !=(SpaceKey a, SpaceKey b) => a.Value != b.Value;

        public bool Equals(SpaceKey other) => Value == other.Value;
        public override bool Equals(object obj) => obj is SpaceKey other && Equals(other);
        public override int GetHashCode() => Value;
        public override string ToString() => IsValid ? $"Key {Value}" : "No key";
    }
}
