using ShiftHappens.Dialogue;
using ShiftHappens.Sequences;
using UnityEngine;

public class DialogueStep : SequenceStep
{
    [SerializeField] private DialogueData dialogue;

    private DialogueHandle handle;

    protected override void OnEnter()
    {
        handle = DialogueServices.Presenter.Play(dialogue, Complete);
    }

    protected override void OnExit()
    {
        DialogueServices.Presenter.Hide(handle);
        handle = null;
    }
}
