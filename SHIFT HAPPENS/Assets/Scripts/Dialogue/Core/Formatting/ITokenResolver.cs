using System;

namespace ShiftHappens.Dialogue
{
    public interface ITokenResolver
    {
        event Action Changed;

        bool TryResolve(string token, out string value);
    }
}
