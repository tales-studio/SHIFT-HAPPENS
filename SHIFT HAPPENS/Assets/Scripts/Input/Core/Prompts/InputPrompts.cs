using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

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
            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
            InputSystem.onActionChange += HandleActionChange;
            RaiseWhenLocalizationReady();
        }

        private void OnDisable()
        {
            tracker.Changed -= HandleDeviceChanged;
            LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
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
            if (labels == null) return action.GetBindingDisplayString();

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

        private void HandleLocaleChanged(Locale locale)
        {
            RaiseWhenLocalizationReady();
        }

        private void RaiseWhenLocalizationReady()
        {
            AsyncOperationHandle<LocalizationSettings> operation = LocalizationSettings.InitializationOperation;
            if (operation.IsDone) Changed?.Invoke();
            else operation.Completed += HandleLocalizationReady;
        }

        private void HandleLocalizationReady(AsyncOperationHandle<LocalizationSettings> operation)
        {
            Changed?.Invoke();
        }
    }
}
