using System;

namespace ShiftHappens.Locations.Generation
{
    public interface ISpaceClassifier
    {
        SpaceKind Classify(SpaceFacts facts);
    }

    public sealed class DefaultSpaceClassifier : ISpaceClassifier
    {
        public DefaultSpaceClassifier(int minHubDoors = 2)
        {
            MinHubDoors = Math.Max(1, minHubDoors);
        }

        public int MinHubDoors { get; }

        public SpaceKind Classify(SpaceFacts facts) =>
            IsHallway(facts) ? SpaceKind.Open : SpaceKind.Closed;

        private bool IsHallway(SpaceFacts facts) =>
            facts.Stairs > 0 || (facts.HasMostDoorsOnFloor && facts.Doors >= MinHubDoors);
    }

    public readonly struct SpaceFacts
    {
        public readonly int Area;
        public readonly int Doors;
        public readonly int Stairs;
        public readonly int DoorRank;

        public SpaceFacts(int area, int doors, int stairs, int doorRank)
        {
            Area = area;
            Doors = doors;
            Stairs = stairs;
            DoorRank = doorRank;
        }

        public bool HasMostDoorsOnFloor => DoorRank == 0;
    }
}
