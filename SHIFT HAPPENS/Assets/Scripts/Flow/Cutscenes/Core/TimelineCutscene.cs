using UnityEngine;
using UnityEngine.Playables;

namespace ShiftHappens.Cutscenes
{
    [CreateAssetMenu(fileName = "NewTimelineCutscene", menuName = "Shift Happens/Cutscenes/Timeline Cutscene")]
    public class TimelineCutscene : Cutscene
    {
        [SerializeField] private PlayableDirector stagePrefab;

        public PlayableDirector StagePrefab => stagePrefab;
        public bool HasStage => stagePrefab != null && stagePrefab.playableAsset != null;
    }
}
