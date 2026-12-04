using System;

namespace ShiftHappens.Input
{
    public interface IInputDevice
    {
        InputDeviceKind Current { get; }

        event Action<InputDeviceKind> Changed;
    }
}
