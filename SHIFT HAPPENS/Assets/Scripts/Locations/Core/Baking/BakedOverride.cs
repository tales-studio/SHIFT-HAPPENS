using System;
using ShiftHappens.Locations.Identity;

namespace ShiftHappens.Locations.Baking
{
    [Serializable]
    public sealed class BakedOverride
    {
        public int key = -1;
        public string generatedName;
        public string name;
        public string typeId;
        public bool overrideKind;
        public SpaceKind kind;

        public SpaceOverride ToOverride() =>
            new SpaceOverride(new SpaceKey(key), name, typeId, overrideKind ? kind : (SpaceKind?)null);

        public bool IsEmpty => string.IsNullOrEmpty(name) && string.IsNullOrEmpty(typeId) && !overrideKind;
    }
}
