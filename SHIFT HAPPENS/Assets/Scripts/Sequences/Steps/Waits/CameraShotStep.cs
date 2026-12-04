using System.Collections;
using ShiftHappens.Dialogue;
using ShiftHappens.Sequences;
using Unity.Cinemachine;
using UnityEngine;

public class CameraShotStep : SequenceStep
{
    [SerializeField] private CinemachineCamera shot;
    [SerializeField] private DialogueData dialogue;
    [SerializeField] private bool returnToPlayer = true;
    [SerializeField, Min(0f)] private float fadeDuration = 0.4f;

    private CameraShots shots;
    private Coroutine routine;
    private DialogueHandle dialogueHandle;
    private bool finished;

    private void Awake()
    {
        shots = GetComponentInParent<CameraShots>();
        if (shots == null) Debug.LogWarning($"{name}: no CameraShots on a parent, the camera won't change.", this);
    }

    protected override void OnEnter()
    {
        finished = false;
        routine = StartCoroutine(CutTo(shot, PlayDialogue));
    }

    protected override void OnExit()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        DialogueServices.Presenter.Hide(dialogueHandle);
        dialogueHandle = null;

        if (!finished) ReturnToPlayerNow();
    }

    protected override void OnFastForward()
    {
        ReturnToPlayerNow();
    }

    private void PlayDialogue()
    {
        dialogueHandle = DialogueServices.Presenter.Play(dialogue, HandleDialogueFinished);
    }

    private void HandleDialogueFinished()
    {
        if (!IsRunning) return;

        if (returnToPlayer) routine = StartCoroutine(CutTo(null, Finish));
        else Finish();
    }

    private void Finish()
    {
        finished = true;
        Complete();
    }

    private IEnumerator CutTo(CinemachineCamera target, System.Action then)
    {
        IScreenFader fader = SceneServices.Fader;

        yield return fader.FadeOut(fadeDuration);
        ShowShot(target);
        yield return null;
        yield return fader.FadeIn(fadeDuration);

        routine = null;
        then();
    }

    private void ReturnToPlayerNow()
    {
        ShowShot(null);
        SceneServices.Fader.ClearNow();
    }

    private void ShowShot(CinemachineCamera target)
    {
        if (shots != null) shots.Show(target);
    }
}
