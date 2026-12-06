using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Identity
{
    public readonly struct SpaceOverride
    {
        public readonly SpaceKey Key;
        public readonly string Name;
        public readonly string TypeId;
        public readonly SpaceKind? Kind;

        public SpaceOverride(SpaceKey key, string name = null, string typeId = null, SpaceKind? kind = null)
        {
            Key = key;
            Name = name ?? string.Empty;
            TypeId = typeId ?? string.Empty;
            Kind = kind;
        }

        public bool HasName => !string.IsNullOrEmpty(Name);
        public bool HasType => !string.IsNullOrEmpty(TypeId);
        public bool HasKind => Kind.HasValue;
    }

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
