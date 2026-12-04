using System;
using ShiftHappens.Sequences;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Sequence))]
public class TutorialDirector : MonoBehaviour, IShiftIntro
{
    [SerializeField] private TutorialProgress progress;
    [SerializeField] private GameObject[] firstRunOnly = new GameObject[0];

    private Sequence sequence;
    private ISnapshot beforeReplay;
    private Action onIntroFinished;

    public bool CanReplay => Game != null && Game.IsShiftRunning && !sequence.IsPlaying;

    private static GameManager Game => GameManager.Instance;
    private bool Replaying => beforeReplay != null;
    private bool HasSeen => progress != null && progress.HasSeen;

    private void Awake()
    {
        sequence = GetComponent<Sequence>();
        if (progress == null) Debug.LogWarning($"{name}: no TutorialProgress asset, the tutorial will play every time.", this);
    }

    public void Play(Action started, Action finished)
    {
        if (sequence.IsPlaying) return;

        onIntroFinished = finished;
        SetFirstRunOnly(true);

        if (HasSeen)
        {
            sequence.FastForward(Finish);
            return;
        }

        started?.Invoke();
        sequence.Play(Finish);
    }

    public void Replay()
    {
        if (!CanReplay) return;

        beforeReplay = SceneSnapshot.Capture();
        Game.BeginTutorialReplay(this);
        SetFirstRunOnly(false);
        sequence.Play(Finish);
    }

    private void Finish()
    {
        if (progress != null) progress.MarkSeen();

        if (Replaying) EndReplay();
        else EndIntro();
    }

    private void EndIntro()
    {
        Action finished = onIntroFinished;
        onIntroFinished = null;
        finished?.Invoke();
    }

    private void EndReplay()
    {
        ISnapshot snapshot = beforeReplay;
        beforeReplay = null;

        snapshot.Restore();
        SetFirstRunOnly(true);
        if (Game != null) Game.EndTutorialReplay(this);
    }

    private void SetFirstRunOnly(bool active)
    {
        foreach (GameObject target in firstRunOnly)
        {
            if (target != null) target.SetActive(active);
        }
    }

    [ContextMenu("Reset Tutorial Progress")]
    private void ResetProgress()
    {
        if (progress != null) progress.Reset();
    }
}
