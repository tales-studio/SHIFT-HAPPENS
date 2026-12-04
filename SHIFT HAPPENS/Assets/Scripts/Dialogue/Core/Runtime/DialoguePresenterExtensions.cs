using System;

namespace ShiftHappens.Dialogue
{
    public static class DialoguePresenterExtensions
    {
        public static DialogueHandle Play(this IDialoguePresenter presenter, DialogueData data, Action finished = null, DialogueEndMode endMode = DialogueEndMode.WaitForAdvance)
        {
            IDialogueSource source = data != null ? new DialogueDataSource(data) : null;
            return presenter.Play(source, finished, endMode);
        }
    }
}
