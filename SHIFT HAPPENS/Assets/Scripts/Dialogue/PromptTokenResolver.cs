using System;
using ShiftHappens.Dialogue;
using ShiftHappens.Input;

public sealed class PromptTokenResolver : ITokenResolver
{
    private readonly IInputPrompts prompts;

    public PromptTokenResolver(IInputPrompts prompts)
    {
        this.prompts = prompts;
    }

    public event Action Changed
    {
        add => prompts.Changed += value;
        remove => prompts.Changed -= value;
    }

    public bool TryResolve(string token, out string value) => prompts.TryGetLabel(token, out value);
}
