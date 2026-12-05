using System;
using UnityEngine;

public abstract class Cutscene : ScriptableObject
{
    [Serializable]
    public class SubtitleTrack
    {
        public string localeCode;
        public TextAsset file;
    }

    [SerializeField] private string id;
    [SerializeField] private bool skippable = true;
    [SerializeField, Min(0f)] private float skipHoldDuration = 1f;
    [SerializeField] private SubtitleTrack[] subtitles = new SubtitleTrack[0];

    public string Id => string.IsNullOrEmpty(id) ? name : id;
    public bool Skippable => skippable;
    public float SkipHoldDuration => skipHoldDuration;

    public TextAsset SubtitlesFor(string localeCode)
    {
        TextAsset fallback = null;
        foreach (SubtitleTrack track in subtitles)
        {
            bool usable = track != null && track.file != null;
            if (usable && track.localeCode == localeCode) return track.file;
            if (usable && fallback == null) fallback = track.file;
        }
        return fallback;
    }
}
