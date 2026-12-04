using System;

public interface IInputDevice
{
    InputDeviceKind Current { get; }

    event Action<InputDeviceKind> Changed;
}
