using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftHappens.Input
{
    [DisallowMultipleComponent]
    public class InputDeviceTracker : MonoBehaviour, IInputDevice
    {
        public InputDeviceKind Current { get; private set; } = InputDeviceKind.KeyboardMouse;

        public event Action<InputDeviceKind> Changed;

        private void Awake()
        {
            InputServices.RegisterDevice(this);
        }

        private void OnEnable()
        {
            InputSystem.onActionChange += HandleActionChange;
        }

        private void OnDisable()
        {
            InputSystem.onActionChange -= HandleActionChange;
        }

        private void OnDestroy()
        {
            InputServices.Unregister(this);
        }

        private void HandleActionChange(object target, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed) return;
            if (!(target is InputAction action)) return;

            InputControl control = action.activeControl;
            if (control == null) return;

            SetCurrent(control.device is Gamepad ? InputDeviceKind.Gamepad : InputDeviceKind.KeyboardMouse);
        }

        private void SetCurrent(InputDeviceKind kind)
        {
            if (kind == Current) return;

            Current = kind;
            Changed?.Invoke(kind);
        }
    }
}
