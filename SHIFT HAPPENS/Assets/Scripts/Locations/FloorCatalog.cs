using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(fileName = "FloorCatalog", menuName = "Shift Happens/Locations/Floor Catalog")]
public class FloorCatalog : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public BuildingFloor floor;
        public LocalizedString displayName;
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    [NonSerialized] private Dictionary<BuildingFloor, LocalizedString> lookup;

    public string GetName(BuildingFloor floor)
    {
        if (lookup == null) BuildLookup();
        return lookup.TryGetValue(floor, out LocalizedString displayName) ? Translations.Get(displayName) : floor.ToString();
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<BuildingFloor, LocalizedString>();
        foreach (Entry entry in entries)
        {
            if (entry == null || entry.displayName == null || entry.displayName.IsEmpty) continue;
            if (lookup.ContainsKey(entry.floor))
            {
                Debug.LogWarning($"FloorCatalog: {entry.floor} is listed more than once. The first entry is used.", this);
                continue;
            }
            lookup.Add(entry.floor, entry.displayName);
        }
    }

    private void OnValidate()
    {
        lookup = null;
    }
}
