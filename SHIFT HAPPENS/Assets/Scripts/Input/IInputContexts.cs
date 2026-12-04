using System;

public interface IInputContexts
{
    InputContextProfile Current { get; }

    event Action<InputContextProfile> Changed;

    void Push(InputContextProfile profile, object owner);
    void Release(object owner);
}
