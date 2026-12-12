using System;
using ShiftHappens.Locations.Baking;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Identity;
using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    [CreateAssetMenu(fileName = "LocationBake", menuName = "Shift Happens/Locations/Location Bake")]
    public sealed class LocationBake : ScriptableObject
    {
        [SerializeField] private BakedMap map = new BakedMap();
        [SerializeField] private long fingerprint;
        [SerializeField] private int generatorVersion;
        [SerializeField] private string bakedAt;

        [NonSerialized] private LocationMap cached;

        public bool HasMap => map != null && !map.IsEmpty;
        public ulong Fingerprint => unchecked((ulong)fingerprint);
        public int GeneratorVersion => generatorVersion;
        public string BakedAt => bakedAt;
        public BakedMap Data => map;

        public LocationMap Map => cached ??= HasMap ? map.ToMap() : null;

        public IdentitySnapshot Snapshot() => HasMap ? IdentitySnapshot.From(Map) : IdentitySnapshot.Empty;

        public void Store(GenerationResult result, ulong inputFingerprint)
        {
            map = BakedMap.From(result);
            fingerprint = unchecked((long)inputFingerprint);
            generatorVersion = LocationGenerator.Version;
            bakedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            cached = null;
        }

        private void OnValidate() => cached = null;
    }
}
