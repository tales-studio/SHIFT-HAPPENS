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
