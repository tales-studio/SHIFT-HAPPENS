using System;

namespace ShiftHappens.Dialogue
{
    public sealed class NullDialoguePresenter : IDialoguePresenter
    {
        public static readonly NullDialoguePresenter Instance = new NullDialoguePresenter();

        private NullDialoguePresenter() { }

        public bool IsShowing => false;

        public DialogueHandle Play(IDialogueSource source, Action finished = null, DialogueEndMode endMode = DialogueEndMode.WaitForAdvance)
        {
            return DialogueHandle.Completed(finished);
        }

        public void Hide(DialogueHandle handle) { }
    }
}
