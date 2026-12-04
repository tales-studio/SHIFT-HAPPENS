using System;

public interface IClockSource
{
    string TimeString { get; }
    bool IsFastForwarding { get; }

    event Action<float> OnTimeAdvanced;
    event Action<int> OnHourChanged;
}
