using System;

namespace ShiftHappens.Dialogue
{
    public interface IDialoguePresenter
    {
        bool IsShowing { get; }

        DialogueHandle Play(IDialogueSource source, Action finished = null, DialogueEndMode endMode = DialogueEndMode.WaitForAdvance);
        void Hide(DialogueHandle handle);
    }
}
