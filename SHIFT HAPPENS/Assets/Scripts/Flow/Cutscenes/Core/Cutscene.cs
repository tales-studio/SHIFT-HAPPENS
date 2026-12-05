using UnityEngine;
using ShiftHappens.Localization;

namespace ShiftHappens.Cutscenes
{
    public abstract class Cutscene : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private bool skippable = true;
        [SerializeField, Min(0f)] private float skipHoldDuration = 1f;
        [SerializeField] private LocalizedTextAsset subtitles = new LocalizedTextAsset();

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public bool Skippable => skippable;
        public float SkipHoldDuration => skipHoldDuration;
        public LocalizedTextAsset Subtitles => subtitles;
    }
}
