using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations
{
    public readonly struct WorldRect : IEquatable<WorldRect>
    {
        public readonly float XMin;
        public readonly float YMin;
        public readonly float XMax;
        public readonly float YMax;

        public WorldRect(float xMin, float yMin, float xMax, float yMax)
        {
            XMin = Math.Min(xMin, xMax);
            YMin = Math.Min(yMin, yMax);
            XMax = Math.Max(xMin, xMax);
            YMax = Math.Max(yMin, yMax);
        }

        public float Width => XMax - XMin;
        public float Height => YMax - YMin;
        public bool IsEmpty => Width <= 0f || Height <= 0f;

        public bool Contains(float x, float y) => x >= XMin && x <= XMax && y >= YMin && y <= YMax;

        public bool Overlaps(WorldRect other) =>
            other.XMin < XMax && other.XMax > XMin && other.YMin < YMax && other.YMax > YMin;

        public static List<WorldRect> Subtract(WorldRect from, IEnumerable<WorldRect> holes)
        {
            var pieces = new List<WorldRect> { from };
            foreach (WorldRect hole in holes)
            {
                var next = new List<WorldRect>();
                foreach (WorldRect piece in pieces) next.AddRange(piece.Minus(hole));
                pieces = next;
            }
            return pieces;
        }

        public IEnumerable<WorldRect> Minus(WorldRect hole)
        {
            if (!Overlaps(hole))
            {
                yield return this;
                yield break;
            }

            float cutXMin = Math.Max(XMin, hole.XMin);
            float cutXMax = Math.Min(XMax, hole.XMax);
            float cutYMin = Math.Max(YMin, hole.YMin);
            float cutYMax = Math.Min(YMax, hole.YMax);

            if (YMax > cutYMax) yield return new WorldRect(XMin, cutYMax, XMax, YMax);
            if (cutYMin > YMin) yield return new WorldRect(XMin, YMin, XMax, cutYMin);
            if (cutXMin > XMin) yield return new WorldRect(XMin, cutYMin, cutXMin, cutYMax);
            if (XMax > cutXMax) yield return new WorldRect(cutXMax, cutYMin, XMax, cutYMax);
        }

        public bool Equals(WorldRect other) => XMin == other.XMin && YMin == other.YMin && XMax == other.XMax && YMax == other.YMax;
        public override bool Equals(object obj) => obj is WorldRect other && Equals(other);
        public override int GetHashCode() => (XMin, YMin, XMax, YMax).GetHashCode();
        public override string ToString() => $"[{XMin:0.##}, {YMin:0.##} .. {XMax:0.##}, {YMax:0.##}]";
    }
}
