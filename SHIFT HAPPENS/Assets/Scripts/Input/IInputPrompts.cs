using System;
using UnityEngine.InputSystem;

public interface IInputPrompts
{
    event Action Changed;

    string GetLabel(InputAction action);
    string GetLabel(InputActionReference reference);
    bool TryGetLabel(string actionName, out string label);
}
