using System;
using UnityEngine;

[CreateAssetMenu(fileName = "NewCutscene", menuName = "Shift Happens/Cutscene")]
public class Cutscene : ScriptableObject
{
    [Serializable]
    public class SubtitleTrack
    {
        public string localeCode;
        public TextAsset file;
    }

    [SerializeField] private string id;
    [SerializeField] private string streamingFile;
    [SerializeField] private bool skippable = true;
    [SerializeField, Min(0f)] private float skipHoldDuration = 1f;
    [SerializeField] private SubtitleTrack[] subtitles = new SubtitleTrack[0];

    public string Id => string.IsNullOrEmpty(id) ? name : id;
    public bool HasVideo => !string.IsNullOrEmpty(streamingFile);
    public string Url => Application.streamingAssetsPath + "/" + streamingFile;
    public bool Skippable => skippable;
    public float SkipHoldDuration => skipHoldDuration;

    public TextAsset SubtitlesFor(string localeCode)
    {
        TextAsset fallback = null;
        foreach (SubtitleTrack track in subtitles)
        {
            if (track == null || track.file == null) continue;
            if (track.localeCode == localeCode) return track.file;
            if (fallback == null) fallback = track.file;
        }
        return fallback;
    }
}
