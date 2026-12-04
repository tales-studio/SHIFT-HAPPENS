using System.Collections;
using ShiftHappens.Sequences;
using UnityEngine;

public class FadeScreenStep : SequenceStep
{
    [SerializeField] private bool toBlack = true;
    [SerializeField, Min(0f)] private float duration = 0.4f;

    private Coroutine routine;

    protected override void OnEnter()
    {
        routine = StartCoroutine(Fade());
    }

    protected override void OnExit()
    {
        if (routine == null) return;

        StopCoroutine(routine);
        routine = null;
        SceneServices.Fader.ClearNow();
    }

    protected override void OnFastForward()
    {
        if (!toBlack) SceneServices.Fader.ClearNow();
    }

    private IEnumerator Fade()
    {
        IScreenFader fader = SceneServices.Fader;
        yield return toBlack ? fader.FadeOut(duration) : fader.FadeIn(duration);

        routine = null;
        Complete();
    }
}
