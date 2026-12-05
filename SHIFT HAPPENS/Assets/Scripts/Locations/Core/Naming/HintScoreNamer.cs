using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Naming
{
    public sealed class HintScoreNamer : ISpaceNamer
    {
        public static readonly RoomTypeInfo DefaultHallway = new RoomTypeInfo("hallway", "Hallway");
        public static readonly RoomTypeInfo DefaultRoom = new RoomTypeInfo("room", "Room");

        private readonly RoomTypeInfo[] types;

        public HintScoreNamer(IEnumerable<RoomTypeInfo> types = null, RoomTypeInfo openFallback = null, RoomTypeInfo closedFallback = null, float minScore = 0f)
        {
            this.types = (types ?? Array.Empty<RoomTypeInfo>()).Where(type => type != null).ToArray();
            OpenFallback = openFallback ?? DefaultHallway;
            ClosedFallback = closedFallback ?? DefaultRoom;
            MinScore = minScore;
        }

        public IReadOnlyList<RoomTypeInfo> Types => types;
        public RoomTypeInfo OpenFallback { get; }
        public RoomTypeInfo ClosedFallback { get; }
        public float MinScore { get; }

        public RoomTypeInfo Choose(SpaceNameFacts facts)
        {
            RoomTypeInfo best = null;
            float bestScore = MinScore;
            foreach (RoomTypeInfo type in types.Where(type => type.AppliesTo(facts.Kind)))
            {
                float score = ScoreOf(type, facts);
                if (score > bestScore)
                {
                    best = type;
                    bestScore = score;
                }
            }
            return best ?? FallbackFor(facts.Kind);
        }

        public bool UsesHint(string key) => types.Any(type => type.Uses(key));

        public RoomTypeInfo Find(string typeId) =>
            types.FirstOrDefault(type => type.Id == typeId) ?? new[] { OpenFallback, ClosedFallback }.FirstOrDefault(type => type.Id == typeId);

        private RoomTypeInfo FallbackFor(SpaceKind kind) => kind == SpaceKind.Open ? OpenFallback : ClosedFallback;

        private static float ScoreOf(RoomTypeInfo type, SpaceNameFacts facts) =>
            facts.HintCounts.Sum(pair => pair.Value * type.WeightOf(pair.Key));
    }
}
