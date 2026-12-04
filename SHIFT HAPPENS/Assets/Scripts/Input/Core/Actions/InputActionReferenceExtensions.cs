using System;
using UnityEngine.InputSystem;

namespace ShiftHappens.Input
{
    public static class InputActionReferenceExtensions
    {
        public static bool TryGetAction(this InputActionReference reference, out InputAction action)
        {
            action = reference != null ? reference.action : null;
            return action != null;
        }

        public static void AddPerformed(this InputActionReference reference, Action<InputAction.CallbackContext> handler)
        {
            if (reference.TryGetAction(out InputAction action)) action.performed += handler;
        }

        public static void RemovePerformed(this InputActionReference reference, Action<InputAction.CallbackContext> handler)
        {
            if (reference.TryGetAction(out InputAction action)) action.performed -= handler;
        }
    }
}
