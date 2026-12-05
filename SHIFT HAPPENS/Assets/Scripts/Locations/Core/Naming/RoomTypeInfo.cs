using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations.Naming
{
    public sealed class RoomTypeInfo
    {
        private readonly Dictionary<string, float> hintWeights;

        public RoomTypeInfo(string id, string name, IReadOnlyDictionary<string, float> hintWeights = null, string leftName = null, string rightName = null)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A room type needs an id.", nameof(id));

            Id = id;
            Name = string.IsNullOrEmpty(name) ? id : name;
            LeftName = leftName ?? string.Empty;
            RightName = rightName ?? string.Empty;
            this.hintWeights = new Dictionary<string, float>();
            foreach (KeyValuePair<string, float> pair in hintWeights ?? new Dictionary<string, float>()) this.hintWeights[pair.Key] = pair.Value;
        }

        public string Id { get; }
        public string Name { get; }
        public string LeftName { get; }
        public string RightName { get; }
        public IReadOnlyDictionary<string, float> HintWeights => hintWeights;

        public bool HasPairNames => LeftName.Length > 0 && RightName.Length > 0;

        public float WeightOf(string key) => hintWeights.TryGetValue(key, out float weight) ? weight : 0f;

        public bool Uses(string key) => hintWeights.ContainsKey(key);

        public string NameFor(SpaceLabel label) => label.Style switch
        {
            SpaceLabelStyle.Left => LeftName,
            SpaceLabelStyle.Right => RightName,
            SpaceLabelStyle.Numbered => $"{Name} {label.Number}",
            _ => Name
        };

        public override string ToString() => Id;
    }
}
