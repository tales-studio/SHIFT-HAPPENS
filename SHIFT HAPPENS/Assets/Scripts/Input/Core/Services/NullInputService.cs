using System;
using UnityEngine.InputSystem;

namespace ShiftHappens.Input
{
    public sealed class NullInputService : IInputDevice, IInputPrompts, IInputContexts, IInputBindings
    {
        public static readonly NullInputService Instance = new NullInputService();

        private NullInputService() { }

        InputDeviceKind IInputDevice.Current => InputDeviceKind.KeyboardMouse;
        InputContextProfile IInputContexts.Current => null;

        event Action<InputDeviceKind> IInputDevice.Changed { add { } remove { } }
        event Action IInputPrompts.Changed { add { } remove { } }
        event Action<InputContextProfile> IInputContexts.Changed { add { } remove { } }

        public string GetLabel(InputAction action) => action != null ? action.GetBindingDisplayString() : string.Empty;
        public string GetLabel(InputActionReference reference) => reference != null ? GetLabel(reference.action) : string.Empty;

        public bool TryGetLabel(string actionName, out string label)
        {
            label = null;
            return false;
        }

        public void Push(InputContextProfile profile, object owner) { }
        public void Release(object owner) { }

        public bool IsRebinding => false;

        public void Rebind(InputAction action, int bindingIndex, Action finished) => finished?.Invoke();
        public void CancelRebind() { }
        public void ResetAll() { }
    }
}
