using System;

public interface IDialogueEvents
{
    event Action Started;
    event Action<int> LineStarted;
    event Action Closed;
}
