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

        protected override void StopPlayback()
        {
            video.Stop();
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
            End(CutsceneResult.Completed);
        }

        private void HandleVideoError(VideoPlayer source, string message)
        {
            Debug.LogError("VideoCutscenePlayer: " + message, this);
            End(CutsceneResult.Failed);
        }
    }
}
