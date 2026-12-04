using System;
using UnityEngine.InputSystem;

public sealed class NullInputService : IInputDevice, IInputPrompts, IInputContexts
{
    public static readonly NullInputService Instance = new NullInputService();

    private NullInputService() { }

    InputDeviceKind IInputDevice.Current => InputDeviceKind.KeyboardMouse;
    InputContext IInputContexts.Current => InputContext.Idle;

    event Action<InputDeviceKind> IInputDevice.Changed { add { } remove { } }
    event Action IInputPrompts.Changed { add { } remove { } }
    event Action<InputContext> IInputContexts.Changed { add { } remove { } }

    public string GetLabel(InputAction action) => action != null ? action.GetBindingDisplayString() : string.Empty;
    public string GetLabel(InputActionReference reference) => reference != null ? GetLabel(reference.action) : string.Empty;

    public bool TryGetLabel(string actionName, out string label)
    {
        label = null;
        return false;
    }
}
