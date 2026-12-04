using System;

public interface IHudInput
{
    event Action PausePressed;
    event Action BackPressed;
    event Action PhoneToggled;
    event Action<float> TasksScrolled;
}
