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
    [SerializeField, Min(0.1f)] private float prepareTimeout = 10f;

    private CutsceneHandle handle;
    private Coroutine routine;
    private RenderTexture texture;
    private bool started;
    private bool finished;
    private bool quitting;
    private CutsceneResult result;

    public bool IsPlaying => handle != null;
    public double PlaybackTime => video.time;

    private Cutscene Current => handle != null ? handle.Cutscene : null;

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
        Application.quitting += HandleQuitting;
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

        if (IsPlaying) Abort();
    }

    private void OnDestroy()
    {
        Application.quitting -= HandleQuitting;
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

        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("VideoCutscenePlayer: " + cutscene.name + " was asked to play while the player is disabled.", cutscene);
            return CutsceneHandle.Failed(cutscene);
        }

        handle = new CutsceneHandle(cutscene);
        started = false;
        finished = false;
        routine = StartCoroutine(PlayRoutine(cutscene));
        return handle;
    }

    public void Skip()
    {
        if (!IsPlaying || !Current.Skippable) return;

        End(CutsceneResult.Skipped);
    }

    private void End(CutsceneResult endResult)
    {
        if (finished) return;

        finished = true;
        result = endResult;
    }

    private IEnumerator PlayRoutine(Cutscene cutscene)
    {
        ICutsceneTransition transition = CutsceneServices.Transition;
        float prepareStart = Time.unscaledTime;

        StartPreparing(cutscene);
        yield return transition.FadeOut();
        yield return WaitUntilPrepared(cutscene, prepareStart);

        if (!finished)
        {
            CreateTexture((int)video.width, (int)video.height);
            screen.SetActive(true);
            video.Play();
            started = true;
            Started?.Invoke(cutscene);

            yield return transition.FadeIn();

            while (!finished) yield return null;

            yield return transition.FadeOut();
        }

        routine = null;
        Finish();
    }

    private void StartPreparing(Cutscene cutscene)
    {
        video.source = VideoSource.Url;
        video.url = cutscene.Url;
        video.Prepare();
    }

    private IEnumerator WaitUntilPrepared(Cutscene cutscene, float prepareStart)
    {
        while (!video.isPrepared && !finished)
        {
            if (Time.unscaledTime - prepareStart >= prepareTimeout) TimeOutPrepare(cutscene);
            yield return null;
        }
    }

    private void TimeOutPrepare(Cutscene cutscene)
    {
        Debug.LogError("VideoCutscenePlayer: " + cutscene.name + " did not finish preparing within " + prepareTimeout + "s.", cutscene);
        End(CutsceneResult.Failed);
    }

    private void Abort()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;

        End(CutsceneResult.Failed);
        Finish();
    }

    private void Finish()
    {
        CutsceneHandle finishedHandle = handle;
        bool announce = started && !quitting;

        video.Stop();
        screen.SetActive(false);
        ReleaseTexture();

        handle = null;
        started = false;

        finishedHandle.Complete(result);
        if (announce) Finished?.Invoke(finishedHandle.Cutscene, result);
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

    private void HandleQuitting()
    {
        quitting = true;
    }
}
