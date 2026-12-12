using UnityEngine;
using UnityEngine.Playables;

namespace ShiftHappens.Cutscenes
{
    [DisallowMultipleComponent]
    public class TimelineCutscenePlayer : CutscenePlayerBase<TimelineCutscene>, IPlaybackClock
    {
        [SerializeField] private Transform stageParent;

        private PlayableDirector director;

        public double PlaybackTime => director != null ? director.time : 0d;

        protected override bool IsPrepared => true;

        private Transform StageParent => stageParent != null ? stageParent : transform;

        private void Update()
        {
            if (HasReachedEnd()) End(CutsceneResult.Completed);
        }

        protected override bool HasContent(TimelineCutscene cutscene) => cutscene.HasStage;

        protected override void BeginPreparing(TimelineCutscene cutscene) { }

        protected override void BeginPlayback(TimelineCutscene cutscene)
        {
            director = Instantiate(cutscene.StagePrefab, StageParent);
            director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.time = 0d;
            director.Play();
        }

        protected override void PausePlayback()
        {
            if (director != null) director.Pause();
        }

        protected override void ResumePlayback()
        {
            if (director != null) director.Resume();
        }

        protected override void RestartPlayback()
        {
            if (director == null) return;

            director.time = 0d;
            director.Evaluate();
            director.Play();
        }

        protected override void StopPlayback()
        {
            if (director == null) return;

            director.Stop();
            Destroy(director.gameObject);
            director = null;
        }

        private bool HasReachedEnd()
        {
            if (director == null || IsPaused) return false;

            return director.time >= director.duration || director.state != PlayState.Playing;
        }
    }
}
