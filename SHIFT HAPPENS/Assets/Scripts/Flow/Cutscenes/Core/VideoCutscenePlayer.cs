using UnityEngine;
using UnityEngine.Video;

namespace ShiftHappens.Cutscenes
{
    [DisallowMultipleComponent]
    public class VideoCutscenePlayer : CutscenePlayerBase<VideoCutscene>, IPlaybackClock
    {
        [SerializeField] private VideoPlayer video;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private VideoSurface surface = new VideoSurface();

        public double PlaybackTime => video.time;

        protected override bool IsPrepared => video.isPrepared;

        protected override void Awake()
        {
            ConfigureVideo();
            surface.Hide();
            base.Awake();
        }

        private void OnEnable()
        {
            video.loopPointReached += HandleVideoEnded;
            video.errorReceived += HandleVideoError;
        }

        protected override void OnDisable()
        {
            video.loopPointReached -= HandleVideoEnded;
            video.errorReceived -= HandleVideoError;
            base.OnDisable();
        }

        protected override bool HasContent(VideoCutscene cutscene) => cutscene.HasVideo;

        protected override void BeginPreparing(VideoCutscene cutscene)
        {
            video.source = VideoSource.Url;
            video.url = cutscene.Url;
            video.Prepare();
        }

        protected override void BeginPlayback(VideoCutscene cutscene)
        {
            video.targetTexture = surface.Show((int)video.width, (int)video.height);
            video.Play();
        }

        protected override void PausePlayback()
        {
            video.Pause();
            if (audioSource != null && audioSource.isPlaying) audioSource.Pause();
        }

        protected override void ResumePlayback()
        {
            if (audioSource != null) audioSource.UnPause();
            video.Play();
        }

        protected override void RestartPlayback()
        {
            video.time = 0d;
            if (audioSource != null) audioSource.UnPause();
            video.Play();
        }

        protected override void StopPlayback()
        {
            video.Stop();
            if (audioSource != null) audioSource.Stop();
            video.targetTexture = null;
            surface.Hide();
        }

        private void ConfigureVideo()
        {
            video.playOnAwake = false;
            video.isLooping = false;
            video.renderMode = VideoRenderMode.RenderTexture;
            video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            video.audioOutputMode = VideoAudioOutputMode.AudioSource;
            video.SetTargetAudioSource(0, audioSource);
        }

        private void HandleVideoEnded(VideoPlayer source)
        {
            if (IsPaused) return;

            End(CutsceneResult.Completed);
        }

        private void HandleVideoError(VideoPlayer source, string message)
        {
            Debug.LogError("VideoCutscenePlayer: " + message, this);
            End(CutsceneResult.Failed);
        }
    }
}
