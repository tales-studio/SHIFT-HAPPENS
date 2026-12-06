using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Identity;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class MatchIdentityPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            IReadOnlyList<SpaceIdentity> previous = context.Previous.Spaces;
            var usedKeys = new HashSet<SpaceKey>(context.Spaces.Where(draft => draft.Key.IsValid).Select(draft => draft.Key));
            var matchedNew = context.Spaces.Select(draft => draft.Key.IsValid).ToArray();
            var matchedOld = previous.Select(identity => usedKeys.Contains(identity.Key)).ToArray();

            foreach (Candidate candidate in FindCandidates(context, previous))
            {
                if (!matchedNew[candidate.Space] && !matchedOld[candidate.Previous])
                {
                    matchedNew[candidate.Space] = true;
                    matchedOld[candidate.Previous] = true;
                    context.Spaces[candidate.Space].Key = previous[candidate.Previous].Key;
                }
            }

            int highestUsed = usedKeys.Count == 0 ? -1 : usedKeys.Max(key => key.Value);
            int next = Math.Max(Math.Max(context.Previous.HighestKey, context.Overrides.HighestKey), highestUsed) + 1;
            for (int i = 0; i < context.Spaces.Count; i++)
            {
                if (!matchedNew[i]) context.Spaces[i].Key = new SpaceKey(next++);
            }
        }

        private static IEnumerable<Candidate> FindCandidates(GenerationContext context, IReadOnlyList<SpaceIdentity> previous)
        {
            var overlaps = new Dictionary<(int space, int previous), int>();
            for (int p = 0; p < previous.Count; p++)
            {
                foreach (Cell cell in previous[p].Cells) CountOverlap(context, cell, p, overlaps);
            }

            return overlaps
                .Select(pair => new Candidate(pair.Key.space, pair.Key.previous, pair.Value, Ratio(context, previous, pair.Key, pair.Value)))
                .Where(candidate => candidate.Ratio >= context.Settings.MinIdentityOverlap)
                .OrderByDescending(candidate => candidate.Ratio)
                .ThenByDescending(candidate => candidate.Overlap)
                .ThenBy(candidate => candidate.Space)
                .ThenBy(candidate => candidate.Previous)
                .ToList();
        }

        private static void CountOverlap(GenerationContext context, Cell cell, int previous, Dictionary<(int, int), int> overlaps)
        {
            SpaceId space = context.Grid.SpaceAt(cell);
            if (!space.IsValid) return;

            var key = (space.Value, previous);
            overlaps[key] = overlaps.TryGetValue(key, out int count) ? count + 1 : 1;
        }

        private static float Ratio(GenerationContext context, IReadOnlyList<SpaceIdentity> previous, (int space, int previous) pair, int overlap)
        {
            int largest = Math.Max(context.Spaces[pair.space].Cells.Count, previous[pair.previous].Cells.Count);
            return largest == 0 ? 0f : (float)overlap / largest;
        }

        private readonly struct Candidate
        {
            public readonly int Space;
            public readonly int Previous;
            public readonly int Overlap;
            public readonly float Ratio;

            public Candidate(int space, int previous, int overlap, float ratio)
            {
                Space = space;
                Previous = previous;
                Overlap = overlap;
                Ratio = ratio;
            }
        }
    }

    public sealed class ApplyOverridesPass : IGenerationPass
    {
        private readonly bool reportMissing;

        public ApplyOverridesPass(bool reportMissing = true)
        {
            this.reportMissing = reportMissing;
        }

        public void Run(GenerationContext context)
        {
            var byKey = new Dictionary<SpaceKey, SpaceDraft>();
            foreach (SpaceDraft draft in context.Spaces)
            {
                if (draft.Key.IsValid) byKey[draft.Key] = draft;
            }

            foreach (SpaceOverride entry in context.Overrides.All)
            {
                if (byKey.TryGetValue(entry.Key, out SpaceDraft draft)) Apply(entry, draft);
                else if (reportMissing) context.Report($"Override for {entry.Key} ('{entry.Name}') has no space anymore", default);
            }
        }

        private static void Apply(SpaceOverride entry, SpaceDraft draft)
        {
            if (entry.HasKind)
            {
                draft.Kind = entry.Kind.Value;
                draft.KindLocked = true;
            }
            if (entry.HasType) draft.ForcedTypeId = entry.TypeId;
            if (entry.HasName) draft.CustomName = entry.Name;
        }
    }
}
