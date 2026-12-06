using System;

namespace ShiftHappens.Locations
{
    public enum SpaceLabelStyle
    {
        None,
        Plain,
        Left,
        Right,
        Numbered,
        Custom,
        Part
    }

    public readonly struct SpaceLabel : IEquatable<SpaceLabel>
    {
        public static readonly SpaceLabel None = default;

        public readonly string TypeId;
        public readonly SpaceLabelStyle Style;
        public readonly int Number;

        public SpaceLabel(string typeId, SpaceLabelStyle style, int number = 0)
        {
            TypeId = typeId ?? string.Empty;
            Style = style;
            Number = number;
        }

        public bool HasType => !string.IsNullOrEmpty(TypeId);

        public static SpaceLabel Plain(string typeId) => new SpaceLabel(typeId, SpaceLabelStyle.Plain);
        public static SpaceLabel Left(string typeId) => new SpaceLabel(typeId, SpaceLabelStyle.Left);
        public static SpaceLabel Right(string typeId) => new SpaceLabel(typeId, SpaceLabelStyle.Right);
        public static SpaceLabel Numbered(string typeId, int number) => new SpaceLabel(typeId, SpaceLabelStyle.Numbered, number);
        public static SpaceLabel Custom(string typeId) => new SpaceLabel(typeId, SpaceLabelStyle.Custom);
        public static SpaceLabel Part(string typeId) => new SpaceLabel(typeId, SpaceLabelStyle.Part);

        public bool Equals(SpaceLabel other) =>
            (TypeId ?? string.Empty) == (other.TypeId ?? string.Empty) && Style == other.Style && Number == other.Number;

        public override bool Equals(object obj) => obj is SpaceLabel other && Equals(other);
        public override int GetHashCode() => (TypeId ?? string.Empty, Style, Number).GetHashCode();
        public override string ToString() => Style == SpaceLabelStyle.Numbered ? $"{TypeId} {Style} {Number}" : $"{TypeId} {Style}";
    }
}
