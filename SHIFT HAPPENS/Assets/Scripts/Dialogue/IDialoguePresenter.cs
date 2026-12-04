using System;

public interface IDialoguePresenter
{
    bool IsShowing { get; }

    DialogueHandle Play(DialogueData data, Action finished = null, DialogueEndMode endMode = DialogueEndMode.WaitForAdvance);
    DialogueHandle PlayText(string speaker, string[] lines, Action finished = null);
    void Hide(DialogueHandle handle);
}
