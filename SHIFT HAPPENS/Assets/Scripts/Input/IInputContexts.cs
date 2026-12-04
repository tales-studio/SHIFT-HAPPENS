using System;

public interface IInputContexts
{
    InputContext Current { get; }

    event Action<InputContext> Changed;
}
