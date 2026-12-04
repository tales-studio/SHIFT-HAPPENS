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

        public static bool IsEnabled(this InputActionReference reference) => reference.TryGetAction(out InputAction action) && action.enabled;

        public static bool IsHeld(this InputActionReference reference) => reference.TryGetAction(out InputAction action) && action.enabled && action.IsPressed();

        public static T ReadValueOrDefault<T>(this InputActionReference reference) where T : struct
        {
            return reference.TryGetAction(out InputAction action) ? action.ReadValue<T>() : default;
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
