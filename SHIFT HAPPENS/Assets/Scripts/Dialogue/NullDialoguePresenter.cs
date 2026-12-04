using System;

public sealed class NullDialoguePresenter : IDialoguePresenter
{
    public static readonly NullDialoguePresenter Instance = new NullDialoguePresenter();

    private NullDialoguePresenter() { }

    public bool IsShowing => false;

    public DialogueHandle Play(DialogueData data, Action finished = null, DialogueEndMode endMode = DialogueEndMode.WaitForAdvance)
    {
        return DialogueHandle.Completed(finished);
    }

    public DialogueHandle PlayText(string speaker, string[] lines, Action finished = null)
    {
        return DialogueHandle.Completed(finished);
    }

    public void Hide(DialogueHandle handle) { }
}
