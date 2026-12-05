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
}
