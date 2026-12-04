using System;

namespace ShiftHappens.Dialogue
{
    public sealed class DialogueRunner : IDialoguePresenter, IDialogueEvents
    {
        private readonly IDialogueView view;

        private ILineFormatter[] formatters = Array.Empty<ILineFormatter>();
        private IDialogueSource source;
        private DialogueHandle activeHandle;
        private DialogueEndMode endMode;
        private int lineIndex;
        private bool isHolding;
        private bool formatChanged;

        public DialogueRunner(IDialogueView view)
        {
            this.view = view;
            view.TypingFinished += HandleTypingFinished;
        }

        public event Action Started;

        public event Action<int> LineStarted;

        public event Action Closed;

        public bool IsShowing => source != null;

        private bool IsLastLine => lineIndex >= source.LineCount - 1;

        private string CurrentLine => Format(source.LineAt(lineIndex));

        public void SetFormatters(params ILineFormatter[] lineFormatters)
        {
            formatters = lineFormatters ?? Array.Empty<ILineFormatter>();
        }

        public DialogueHandle Play(IDialogueSource dialogue, Action finished = null, DialogueEndMode mode = DialogueEndMode.WaitForAdvance)
        {
            if (dialogue == null || dialogue.LineCount == 0) return DialogueHandle.Completed(finished);

            DialogueHandle previous = TakeActiveHandle();
            DialogueHandle handle = new DialogueHandle(finished);
            activeHandle = handle;

            source = dialogue;
            endMode = mode;
            isHolding = false;
            lineIndex = 0;

            view.Open();
            Started?.Invoke();
            ShowLine();

            previous?.End(DialogueEnd.Interrupted);
            return handle;
        }

        public void Hide(DialogueHandle handle)
        {
            if (handle == null || handle != activeHandle) return;

            Close();
        }

        public void Advance()
        {
            if (!IsShowing || isHolding) return;

            if (view.IsTyping)
            {
                view.CompleteTyping();
                return;
            }

            if (IsLastLine)
            {
                DialogueHandle handle = TakeActiveHandle();
                Close();
                handle?.End(DialogueEnd.Completed);
                return;
            }

            lineIndex++;
            ShowLine();
        }

        public void Refresh()
        {
            if (!IsShowing) return;

            ShowSpeaker();

            if (view.IsTyping)
            {
                formatChanged = true;
                return;
            }

            view.SetLine(CurrentLine);
        }

        private DialogueHandle TakeActiveHandle()
        {
            DialogueHandle handle = activeHandle;
            activeHandle = null;
            return handle;
        }

        private void Close()
        {
            DialogueHandle previous = TakeActiveHandle();

            source = null;
            isHolding = false;
            view.Close();
            Closed?.Invoke();

            previous?.End(DialogueEnd.Interrupted);
        }

        private void ShowLine()
        {
            formatChanged = false;
            view.ShowContinue(false);
            ShowSpeaker();
            view.TypeLine(CurrentLine);
            LineStarted?.Invoke(lineIndex);
        }

        private void ShowSpeaker()
        {
            view.SetSpeaker(source.SpeakerAt(lineIndex), source.PortraitAt(lineIndex));
        }

        private string Format(string line)
        {
            foreach (ILineFormatter formatter in formatters) line = formatter.Format(line);
            return line;
        }

        private void HandleTypingFinished()
        {
            if (!IsShowing) return;

            if (formatChanged)
            {
                formatChanged = false;
                view.SetLine(CurrentLine);
            }

            if (endMode == DialogueEndMode.HoldLastLine && IsLastLine)
            {
                isHolding = true;
                activeHandle?.End(DialogueEnd.Completed);
                return;
            }

            view.ShowContinue(true);
        }
    }
}
