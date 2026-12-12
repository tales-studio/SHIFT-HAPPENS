using System;

public interface IShiftFlowEvents
{
    bool IsShiftEnded { get; }

    event Action<ShiftResult> OnShiftEnded;
}
