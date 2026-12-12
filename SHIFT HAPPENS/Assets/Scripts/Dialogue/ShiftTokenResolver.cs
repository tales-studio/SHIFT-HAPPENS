using System;
using ShiftHappens.Dialogue;

public sealed class ShiftTokenResolver : ITokenResolver
{
    private const string ShiftEndToken = "ShiftEnd";

    public event Action Changed
    {
        add { }
        remove { }
    }

    private static ShiftClock Clock => GameManager.Instance != null ? GameManager.Instance.Clock : null;

    public bool TryResolve(string token, out string value)
    {
        value = token == ShiftEndToken && Clock != null ? Clock.EndTimeString : null;
        return value != null;
    }
}
