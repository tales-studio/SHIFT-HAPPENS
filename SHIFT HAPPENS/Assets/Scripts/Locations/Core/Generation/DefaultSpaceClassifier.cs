using System;

namespace ShiftHappens.Locations.Generation
{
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
}
