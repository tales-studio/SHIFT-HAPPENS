using System;
using ShiftHappens.Localization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftHappens.Input
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(InputDeviceTracker))]
    public class InputPrompts : MonoBehaviour, IInputPrompts
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private InputPromptLabels labels;

        private IInputDevice tracker;

        private InputDeviceKind Device => tracker != null ? tracker.Current : InputDeviceKind.KeyboardMouse;

        public event Action Changed;

        private void Awake()
        {
            tracker = GetComponent<IInputDevice>();
            InputServices.RegisterPrompts(this);
        }

        private void OnEnable()
        {
            tracker.Changed += HandleDeviceChanged;
            Translations.Changed += HandleTranslationsChanged;
            InputSystem.onActionChange += HandleActionChange;
            if (Translations.IsReady) Changed?.Invoke();
        }

        private void OnDisable()
        {
            tracker.Changed -= HandleDeviceChanged;
            Translations.Changed -= HandleTranslationsChanged;
            InputSystem.onActionChange -= HandleActionChange;
        }

        private void OnDestroy()
        {
            InputServices.Unregister(this);
        }

        public string GetLabel(InputActionReference reference)
        {
            if (reference == null || reference.action == null) return string.Empty;

            return GetLabel(reference.action);
        }

        public string GetLabel(InputAction action)
        {
            if (action == null) return string.Empty;
            if (labels == null) return InputKeyNames.For(action, default(InputBinding));

            return labels.GetLabel(action, Device);
        }

        public bool TryGetLabel(string actionName, out string label)
        {
            InputAction action = actions != null ? actions.FindAction(actionName) : null;
            label = action != null ? GetLabel(action) : null;

            return action != null;
        }

        private void HandleDeviceChanged(InputDeviceKind device)
        {
            Changed?.Invoke();
        }

        private void HandleActionChange(object target, InputActionChange change)
        {
            if (change == InputActionChange.BoundControlsChanged) Changed?.Invoke();
        }

        private void HandleTranslationsChanged()
        {
            Changed?.Invoke();
        }
    }
}
