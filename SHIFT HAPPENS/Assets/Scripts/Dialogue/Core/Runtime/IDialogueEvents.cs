using System;

namespace ShiftHappens.Dialogue
{
    public interface IDialogueEvents
    {
        event Action Started;
        event Action<int> LineStarted;
        event Action Closed;
    }
}
