using System.Collections.Generic;
using ShiftHappens.Locations.Identity;

namespace ShiftHappens.Locations.Generation.Passes
{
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
