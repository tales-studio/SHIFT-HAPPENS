using System;
using ShiftHappens.Locations.Generation;

namespace ShiftHappens.Locations.Baking
{
    [Serializable]
    public sealed class BakedIssue
    {
        public string message;
        public int cellX;
        public int cellY;

        public Cell Cell => new Cell(cellX, cellY);

        public static BakedIssue From(GenerationIssue issue) =>
            new BakedIssue { message = issue.Message, cellX = issue.Cell.X, cellY = issue.Cell.Y };

        public override string ToString() => $"{message} at {Cell}";
    }
}
