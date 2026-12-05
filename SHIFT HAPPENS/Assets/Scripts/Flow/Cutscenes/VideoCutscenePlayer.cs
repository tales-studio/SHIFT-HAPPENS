using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[DisallowMultipleComponent]
public class VideoCutscenePlayer : MonoBehaviour, ICutscenePlayer, IPlaybackClock
{
    [SerializeField] private VideoPlayer video;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private GameObject screen;
    [SerializeField] private RawImage display;
    [SerializeField] private AspectRatioFitter fitter;

    private Cutscene current;
    private RenderTexture texture;
    private bool finished;
    private CutsceneResult result;

    public bool IsPlaying { get; private set; }
    public double PlaybackTime => video.time;

    public event Action<Cutscene> Started;
    public event Action<Cutscene, CutsceneResult> Finished;

    private void Awake()
    {
        video.playOnAwake = false;
        video.isLooping = false;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        video.audioOutputMode = VideoAudioOutputMode.AudioSource;
        video.SetTargetAudioSource(0, audioSource);

        screen.SetActive(false);
        CutsceneServices.Register(this);
    }

    private void OnEnable()
    {
        video.loopPointReached += HandleVideoEnded;
        video.errorReceived += HandleVideoError;
    }

    private void OnDisable()
    {
        video.loopPointReached -= HandleVideoEnded;
        video.errorReceived -= HandleVideoError;
    }

    private void OnDestroy()
    {
        CutsceneServices.Unregister(this);
    }

    public CutsceneHandle Play(Cutscene cutscene)
    {
        if (cutscene == null) return CutsceneHandle.Failed(null);

        if (IsPlaying)
        {
            Debug.LogWarning("VideoCutscenePlayer: " + cutscene.name + " was asked to play while another cutscene is playing.", cutscene);
            return CutsceneHandle.Failed(cutscene);
        }

        if (!cutscene.HasVideo)
        {
            Debug.LogWarning("VideoCutscenePlayer: " + cutscene.name + " has no video file.", cutscene);
            return CutsceneHandle.Failed(cutscene);
        }

        CutsceneHandle handle = new CutsceneHandle(cutscene);
        IsPlaying = true;
        StartCoroutine(PlayRoutine(handle));
        return handle;
    }

    public void Skip()
    {
        if (!IsPlaying || current == null || !current.Skippable) return;

        End(CutsceneResult.Skipped);
    }

    private void End(CutsceneResult endResult)
    {
        if (finished) return;

        finished = true;
        result = endResult;
    }

    private IEnumerator PlayRoutine(CutsceneHandle handle)
    {
        Cutscene cutscene = handle.Cutscene;
        current = cutscene;
        finished = false;

        video.source = VideoSource.Url;
        video.url = cutscene.Url;
        video.Prepare();
        while (!video.isPrepared && !finished) yield return null;

        if (!finished)
        {
            CreateTexture((int)video.width, (int)video.height);
            screen.SetActive(true);
            video.Play();
            Started?.Invoke(cutscene);

            yield return SceneServices.Fader.FadeIn();

            while (!finished) yield return null;

            yield return SceneServices.Fader.FadeOut();
        }

        video.Stop();
        screen.SetActive(false);
        ReleaseTexture();

        current = null;
        IsPlaying = false;
        handle.Complete(result);
        Finished?.Invoke(cutscene, result);
    }

    private void CreateTexture(int videoWidth, int videoHeight)
    {
        int width = Mathf.Max(1, videoWidth);
        int height = Mathf.Max(1, videoHeight);

        texture = new RenderTexture(width, height, 0);
        video.targetTexture = texture;
        display.texture = texture;
        fitter.aspectRatio = (float)width / height;
    }

    private void ReleaseTexture()
    {
        video.targetTexture = null;
        display.texture = null;

        if (texture == null) return;
        texture.Release();
        Destroy(texture);
        texture = null;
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
