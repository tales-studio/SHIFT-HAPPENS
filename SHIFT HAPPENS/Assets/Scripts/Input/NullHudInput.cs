using System;

public sealed class NullHudInput : IHudInput
{
    public static readonly NullHudInput Instance = new NullHudInput();

    private NullHudInput() { }

    public event Action PausePressed { add { } remove { } }
    public event Action BackPressed { add { } remove { } }
    public event Action PhoneToggled { add { } remove { } }
    public event Action<float> TasksScrolled { add { } remove { } }
}
