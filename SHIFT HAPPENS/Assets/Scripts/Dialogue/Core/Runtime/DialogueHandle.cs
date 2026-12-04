using System;

namespace ShiftHappens.Dialogue
{
    public sealed class DialogueHandle
    {
        private Action finished;

        public DialogueHandle(Action finished)
        {
            this.finished = finished;
        }

        public bool IsDone { get; private set; }

        public DialogueEnd Result { get; private set; }

        public bool WasInterrupted => IsDone && Result == DialogueEnd.Interrupted;

        public static DialogueHandle Completed(Action finished)
        {
            DialogueHandle handle = new DialogueHandle(finished);
            handle.End(DialogueEnd.Completed);
            return handle;
        }

        internal void End(DialogueEnd result)
        {
            if (IsDone) return;

            IsDone = true;
            Result = result;

            Action callback = finished;
            finished = null;
            callback?.Invoke();
        }
    }
}
