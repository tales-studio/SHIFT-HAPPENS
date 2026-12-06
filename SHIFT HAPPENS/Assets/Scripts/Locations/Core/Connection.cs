using System;

namespace ShiftHappens.Locations
{
    public enum ConnectionKind
    {
        Door,
        Stair,
        Opening
    }

    public readonly struct Connection : IEquatable<Connection>
    {
        public readonly ConnectionKind Kind;
        public readonly SpaceId A;
        public readonly SpaceId B;
        public readonly Cell CellA;
        public readonly Cell CellB;
        public readonly int Source;

        public Connection(ConnectionKind kind, SpaceId a, SpaceId b, Cell cellA, Cell cellB, int source)
        {
            if (!a.IsValid || !b.IsValid) throw new ArgumentException("A connection needs two valid spaces.");
            if (a == b) throw new ArgumentException("A connection can't link a space to itself.");

            Kind = kind;
            A = a;
            B = b;
            CellA = cellA;
            CellB = cellB;
            Source = source;
        }

        public static Connection Door(SpaceId a, SpaceId b, Cell cell, int source) =>
            new Connection(ConnectionKind.Door, a, b, cell, cell, source);

        public static Connection Stair(SpaceId a, SpaceId b, Cell cellA, Cell cellB, int source) =>
            new Connection(ConnectionKind.Stair, a, b, cellA, cellB, source);

        public static Connection Opening(SpaceId a, SpaceId b, Cell cellA, Cell cellB) =>
            new Connection(ConnectionKind.Opening, a, b, cellA, cellB, -1);

        public Connection Relink(SpaceId from, SpaceId to) =>
            new Connection(Kind, A == from ? to : A, B == from ? to : B, CellA, CellB, Source);

        public bool Touches(SpaceId space) => A == space || B == space;

        public SpaceId Other(SpaceId space) => space == A ? B : space == B ? A : SpaceId.None;

        public Cell CellOn(SpaceId space) => space == B ? CellB : CellA;

        public bool Equals(Connection other) =>
            Kind == other.Kind && A == other.A && B == other.B &&
            CellA == other.CellA && CellB == other.CellB && Source == other.Source;

        public override bool Equals(object obj) => obj is Connection other && Equals(other);
        public override int GetHashCode() => (Kind, A, B, CellA, CellB, Source).GetHashCode();
        public override string ToString() => $"{Kind} {A} <-> {B}";
    }
}
