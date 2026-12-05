using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Baking;
using ShiftHappens.Locations.Identity;
using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    [CreateAssetMenu(fileName = "LocationOverrides", menuName = "Shift Happens/Locations/Location Overrides")]
    public sealed class LocationOverrides : ScriptableObject
    {
        [SerializeField] private List<BakedOverride> entries = new List<BakedOverride>();

        public IReadOnlyList<BakedOverride> Entries => entries;

        public OverrideData ToData() =>
            new OverrideData(entries.Where(entry => entry != null && !entry.IsEmpty).Select(entry => entry.ToOverride()));

        public BakedOverride Find(SpaceKey key) => entries.FirstOrDefault(entry => entry != null && entry.key == key.Value);

        public BakedOverride GetOrAdd(SpaceKey key, string generatedName)
        {
            BakedOverride entry = Find(key);
            if (entry != null) return entry;

            entry = new BakedOverride { key = key.Value, generatedName = generatedName };
            entries.Add(entry);
            return entry;
        }

        public void RemoveEmpty() => entries.RemoveAll(entry => entry == null || entry.IsEmpty);
    }
}
