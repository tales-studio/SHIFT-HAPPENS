using ShiftHappens.Dialogue;
using UnityEngine;

namespace ShiftHappens.Sequences
{
    public abstract class PromptedStep : SequenceStep
    {
        [SerializeField] private DialogueData prompt;

        private DialogueHandle promptHandle;

        protected sealed override void OnEnter()
        {
            if (prompt != null) promptHandle = DialogueServices.Presenter.Play(prompt, null, DialogueEndMode.HoldLastLine);
            BeginWait();
        }

        protected sealed override void OnExit()
        {
            EndWait();
            DialogueServices.Presenter.Hide(promptHandle);
            promptHandle = null;
        }

        protected abstract void BeginWait();

        protected virtual void EndWait() { }
    }
}
