using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Identity
{
    public sealed class OverrideData
    {
        public static readonly OverrideData Empty = new OverrideData(Array.Empty<SpaceOverride>());

        private readonly SpaceOverride[] overrides;
        private readonly Dictionary<SpaceKey, SpaceOverride> byKey = new Dictionary<SpaceKey, SpaceOverride>();

        public OverrideData(IEnumerable<SpaceOverride> overrides)
        {
            this.overrides = (overrides ?? Array.Empty<SpaceOverride>()).ToArray();
            foreach (SpaceOverride entry in this.overrides) byKey[entry.Key] = entry;
        }

        public IReadOnlyList<SpaceOverride> All => overrides;

        public bool TryGet(SpaceKey key, out SpaceOverride entry) => byKey.TryGetValue(key, out entry);

        public int HighestKey => overrides.Length == 0 ? -1 : overrides.Max(entry => entry.Key.Value);
    }
}
