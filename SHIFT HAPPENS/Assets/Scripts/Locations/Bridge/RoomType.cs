using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Naming;
using ShiftHappens.Locations.Unity;
using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(fileName = "NewRoomType", menuName = "Shift Happens/Locations/Room Type")]
public class RoomType : ScriptableObject
{
    [Serializable]
    public struct TaskHint
    {
        public TaskData task;
        public float weight;
    }

    [Serializable]
    public struct PropHint
    {
        public GameObject prefab;
        public float weight;
    }

    [Serializable]
    public struct GenerationHints
    {
        public List<TaskHint> tasks;
        public List<PropHint> props;
    }

    [SerializeField] private string id;
    [SerializeField] private RoomTypeRole role;
    [SerializeField] private bool appliesToHallways;

    [Header("Names")]
    [SerializeField] private string displayName;
    [SerializeField] private string leftName;
    [SerializeField] private string rightName;
    [SerializeField] private LocalizedString localizedName;
    [SerializeField] private LocalizedString localizedLeftName;
    [SerializeField] private LocalizedString localizedRightName;

    [Header("Generation Hints")]
    [SerializeField]
    private GenerationHints hints = new GenerationHints
    {
        tasks = new List<TaskHint>(),
        props = new List<PropHint>()
    };

    public string Id => string.IsNullOrEmpty(id) ? name : id;
    public RoomTypeRole Role => role;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public LocalizedString LocalizedName => localizedName;
    public LocalizedString LocalizedLeftName => localizedLeftName;
    public LocalizedString LocalizedRightName => localizedRightName;
    public GenerationHints Hints => hints;
    public IReadOnlyList<TaskHint> TaskHints => hints.tasks ?? (IReadOnlyList<TaskHint>)Array.Empty<TaskHint>();
    public IReadOnlyList<PropHint> PropHints => hints.props ?? (IReadOnlyList<PropHint>)Array.Empty<PropHint>();

    public RoomTypeInfo ToInfo() => new RoomTypeInfo(Id, DisplayName, HintWeights(), leftName, rightName, appliesToHallways);

    private Dictionary<string, float> HintWeights()
    {
        var weights = new Dictionary<string, float>();
        foreach (TaskHint hint in TaskHints.Where(hint => hint.task != null)) weights[hint.task.name] = hint.weight;
        foreach (PropHint hint in PropHints.Where(hint => hint.prefab != null)) weights[hint.prefab.name] = hint.weight;
        return weights;
    }
}