using System;

public interface ITokenResolver
{
    event Action Changed;

    bool TryResolve(string token, out string value);
}
