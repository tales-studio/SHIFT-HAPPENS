using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace ShiftHappens.Input
{
    [CreateAssetMenu(fileName = "PromptLabels", menuName = "Shift Happens/Input Prompt Labels")]
    public class InputPromptLabels : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public InputActionReference action;
            public LocalizedString keyboardLabel;
            public LocalizedString gamepadLabel;
            public LocalizedString webKeyboardLabel;
        }

        [SerializeField] private string keyboardMouseGroup = "Keyboard&Mouse";
        [SerializeField] private string gamepadGroup = "Gamepad";
        [SerializeField] private Entry[] entries = new Entry[0];

        public string GetLabel(InputAction action, InputDeviceKind device)
        {
            Entry entry = Find(action);
            string label = entry != null ? Localize(Pick(entry, device)) : null;

            return string.IsNullOrEmpty(label) ? FromBindings(action, device) : label;
        }

        private Entry Find(InputAction action)
        {
            foreach (Entry entry in entries)
            {
                if (entry.action != null && entry.action.action != null && entry.action.action.id == action.id)
                    return entry;
            }

            return null;
        }

        private static LocalizedString Pick(Entry entry, InputDeviceKind device)
        {
            if (device == InputDeviceKind.Gamepad) return entry.gamepadLabel;

#if UNITY_WEBGL
            if (entry.webKeyboardLabel != null && !entry.webKeyboardLabel.IsEmpty) return entry.webKeyboardLabel;
#endif
            return entry.keyboardLabel;
        }

        private static string Localize(LocalizedString text)
        {
            if (text == null || text.IsEmpty || !LocalizationSettings.InitializationOperation.IsDone) return string.Empty;
            return text.GetLocalizedString();
        }

        private string FromBindings(InputAction action, InputDeviceKind device)
        {
            string group = device == InputDeviceKind.Gamepad ? gamepadGroup : keyboardMouseGroup;
            return action.GetBindingDisplayString(InputBinding.MaskByGroup(group));
        }
    }
}
