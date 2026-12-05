using UnityEngine;

namespace ShiftHappens.Cutscenes
{
    [CreateAssetMenu(fileName = "NewVideoCutscene", menuName = "Shift Happens/Cutscenes/Video Cutscene")]
    public class VideoCutscene : Cutscene
    {
        [SerializeField] private string streamingFile;

        public bool HasVideo => !string.IsNullOrEmpty(streamingFile);
        public string Url => Application.streamingAssetsPath + "/" + streamingFile;
    }
}
